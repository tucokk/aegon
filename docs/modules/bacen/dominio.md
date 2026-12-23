# Domínio

O módulo tem cinco entidades, todas no schema `bacen` do PostgreSQL. Elas não se referenciam por chave estrangeira: o que liga uma à outra é o **ISPB** do participante e, nos pagamentos, o **EndToEndId**.

```mermaid
erDiagram
    PiAccount ||--o{ Payment : "bloqueia, debita e credita"
    InboundMessage ||--o{ Payment : "pacs.008 cria / pacs.002 conclui"
    Payment ||--o{ OutboundMessage : "gera avisos"
    InboundMessage ||--o| OutboundMessage : "admi.002 se inválida"
    OutboundStream ||--o{ OutboundMessage : "entrega e confirma"
```

## `PiAccount`: conta PI

A conta de cada participante no BCB. É onde o SPI reserva e movimenta o dinheiro dos Pix.

- **Campos:** `Ispb` (único), `Balance`, `BlockedAmount`, `Status` (`Active` ou `Inactive`). O saldo disponível é `Balance - BlockedAmount`.
- **Abertura:** na inicialização da API, para cada participante de `Bacen:PiAccounts:Participants` que ainda não tem conta (`OpenConfiguredPiAccounts`).
- **Operações:**
  - `Deposit`: aporte pelo simulador (`POST /api/v1/simulator/pi-accounts/{ispb}/deposits`).
  - `Block`: reserva o valor de um Pix ao receber a ordem. Falha sem saldo disponível.
  - `Release`: devolve o bloqueio quando o Pix é recusado ou expira.
  - `Debit` e `Credit`: a liquidação. Debita o valor bloqueado do pagador e credita o recebedor.
- **Concorrência:** toda movimentação trava as contas envolvidas com `SELECT ... FOR UPDATE`, em ordem de ISPB (`LockPiAccountsAsync`), na mesma transação que altera o pagamento.

## `Payment`: pagamento

Um Pix que passou pelo SPI. Nasce de cada transação de um pacs.008 aceito na validação.

- **Campos:** `EndToEndIdentifier` (único), `PayerIspb`, `ReceiverIspb`, `Amount`, `Priority`, `ServiceLevel`, `OriginalInstruction` (o XML da transação e o hash dele), `Status`, `RejectionReason`, `RejectionDetails` e os instantes `AcceptedAtUtc` (t0', o `AccptncDtTm` do pacs.008), `ReceivedAtUtc` (t1'), `SettledAtUtc` e `RejectedAtUtc`.

```mermaid
stateDiagram-v2
    [*] --> AwaitingReceiver: pacs.008 válido, valor bloqueado
    [*] --> Rejected: regra do SPI quebrada
    AwaitingReceiver --> Settled: pacs.002 ACSP do recebedor
    AwaitingReceiver --> RejectedByReceiver: pacs.002 RJCT do recebedor
    AwaitingReceiver --> Rejected: timeout de 40 s (AB03)
    Settled --> [*]
    Rejected --> [*]
    RejectedByReceiver --> [*]
```

- **`Initiate`** valida a ordem, nesta ordem, e rejeita com o primeiro motivo encontrado:

  | Regra | Motivo |
  |---|---|
  | Pagador sem conta PI | `UnknownPayerParticipant` (RC09) |
  | Recebedor sem conta PI | `UnknownReceiverParticipant` (RC10) |
  | Conta PI inativa | `ParticipantNotActive` (DS27) |
  | Pagador diferente de quem enviou a mensagem | `IncorrectSettlementAgent` (AGNT) |
  | Pagador e recebedor com o mesmo ISPB | `SameParticipant` (AG12) |
  | Valor zero ou negativo | `ZeroAmount` (AM01) |
  | EndToEndId criado há mais de 12 h ou daqui a mais de 12 h | `InvalidEndToEndIdentifier` (FF08) |
  | Pix agendado (`PAGAGD`), que só existe no canal secundário | `ContentIncompatibleWithRules` (CH16) |
  | Saldo disponível insuficiente | `InsufficientFunds` (AM04) |

  Passando em tudo, o valor fica bloqueado na conta do pagador e o pagamento espera o recebedor.
- **`Settle`:** debita o pagador e credita o recebedor.
- **`RejectByReceiver`:** libera o bloqueio, com o motivo e o detalhe que o recebedor informou.
- **`RejectBySettlementTimeout`:** libera o bloqueio, com o motivo `SettlementTimeout` (AB03). `IsOverdue` diz se o pagamento passou do limite.
- **`Repeat`:** decide o que fazer com um pacs.008 de EndToEndId já conhecido (idempotência):

  | Situação | Resultado |
  |---|---|
  | Mais de 24 h depois do primeiro | `IdentifierExpired`: rejeita com FF08 |
  | Conteúdo diferente do primeiro | `ConflictingContent`: admi.002 |
  | Ainda esperando o recebedor | `StillInProgress`: nada a fazer |
  | Já concluído | `RepeatResponse`: repete o pacs.002 do resultado ao pagador |

## `InboundMessage`: mensagem recebida

Cada mensagem que um participante enviou à ICOM, guardada como veio.

- **Campos:** `ResourceId` (o `PI-ResourceId` devolvido no 201), `Ispb` do envio, `Content` (os bytes), `Status`, `Definition` (por exemplo `pacs.008.spi.1.16`), `ReceivedAtUtc` e `ProcessedAtUtc`.

```mermaid
stateDiagram-v2
    [*] --> Received: POST /api/v1/in/{ispb}/msgs
    Received --> Accepted: XSD, versão e remetente válidos
    Received --> Rejected: inválida, responde admi.002
```

- `Receive` levanta `InboundMessageReceivedDomainEvent`, que dispara a validação.
- `Accept` levanta `InboundMessageAcceptedDomainEvent`, que dispara o processamento de negócio (pacs.008 ou pacs.002).

## `OutboundMessage`: mensagem a entregar

Cada mensagem que o SPI tem para um participante, na fila de saída dele.

- **Campos:** `Sequence` (a ordem da fila), `ResourceId`, `Ispb` do destino, `Definition`, `Content`, `Status`, `StreamId` e `PullToken` da última entrega, e os instantes `EnqueuedAtUtc`, `DeliveredAtUtc`, `ReadAtUtc` e `ReturnedAtUtc`.

```mermaid
stateDiagram-v2
    [*] --> Pending: Enqueue
    Pending --> Delivered: lida num stream
    Delivered --> Read: confirmada pela leitura seguinte ou pelo DELETE
    Delivered --> Delivered: mesmo PI-Pull-Next repetido
    Delivered --> Pending: sem confirmação após o RedeliveryTimeout, ou não coube na releitura
    Read --> Pending: reentrega simulada (uma vez por mensagem)
```

- O `ResourceId` nunca muda, em qualquer reentrega (MIC 2.2.2.8).
- `Enqueue` levanta `OutboundMessageEnqueuedDomainEvent`, que o PSP simulado usa para ler as mensagens do ISPB dele.

## `OutboundStream`: stream de leitura

Uma sessão de leitura da fila de saída de um participante, aberta pelo `GET .../stream/start`.

- **Campos:** `Ispb`, `CurrentToken` e `PreviousToken` (os dois últimos `PI-Pull-Next`), `Status`, `CreatedAtUtc` e `LastActivityAtUtc`.

```mermaid
stateDiagram-v2
    [*] --> Open: GET stream/start
    Open --> Open: GET PI-Pull-Next
    Open --> Closed: DELETE
    Open --> Expired: sem atividade por IdleTimeout
```

- Cada leitura que entrega mensagens avança o token: o atual vira o anterior e nasce um novo. Uma leitura vazia mantém o token.
- Ler com o token atual confirma as mensagens entregues com ele. Ler com o anterior pede a mesma entrega de novo.
- Até 6 streams abertos por ISPB (MIC 2.2.2.10). O sétimo recebe 429.

## Valores do domínio

- **`Ispb`:** 8 dígitos.
- **`EndToEndIdentifier`:** 32 caracteres, `E` + ISPB do pagador + `yyyyMMddHHmm` + 11 alfanuméricos. Guarda o instante de criação, usado na regra das 12 h.
- **`ResourceId` e `PullToken`:** identificadores aleatórios gerados pelo simulador.
- **`AccountingDate`:** a data contábil de uma liquidação: a data de Brasília, ou o próximo dia útil no fim de semana (Res. BCB 195, art. 43). Feriados não são modelados.
- **Enums com código ISO:** `PaymentPriority`, `PaymentServiceLevel`, `TransactionStatus`, `AccountType` e `PaymentRejectionReason`. O mapeamento para os códigos está em [Mensagens](mensagens.md#códigos).
