# Fluxos

Tudo o que acontece depois de uma requisição HTTP é assíncrono. Cada mudança de estado levanta um domain event, que vai para a outbox na mesma transação. O `ProcessOutboxJob` roda a cada segundo e entrega o evento ao handler seguinte. Um Pix completo leva alguns ciclos da outbox, cerca de 2 a 3 s no ambiente local.

Nos diagramas, **Aegon** é o participante pagador (99999010) e **PSP simulado** é o recebedor que o módulo faz (99999020, em `Bacen:SimulatedPsp`).

## 1. Envio pela ICOM e validação

```mermaid
sequenceDiagram
    autonumber
    participant P as Participante
    participant I as ICOM (POST /api/v1/in/{ispb}/msgs)
    participant DB as bacen
    participant V as ValidateMessage
    participant N as Processamento de negócio

    P->>I: 1 mensagem ou até 10 em multipart/mixed
    I->>I: latência, 503 e token bucket (se ligados)
    I->>DB: InboundMessage Received (uma por mensagem)
    I-->>P: 201 + PI-ResourceId (separados por vírgula)
    Note over DB,V: outbox: InboundMessageReceivedDomainEvent
    V->>V: XML, catálogo, XSD e remetente
    alt válida
        V->>DB: Accepted
        Note over V,N: outbox: InboundMessageAcceptedDomainEvent
        N->>N: pacs.008 ou pacs.002
    else inválida
        V->>DB: Rejected + admi.002 na fila do remetente
    end
```

A ICOM responde antes de validar (MIC 2.2.1). Os erros que saem na hora são só do protocolo HTTP:

| Status | Quando |
|---|---|
| 400 | Requisição malformada, corpo vazio, mais de 10 partes, charset diferente de UTF-8 |
| 404 | ISPB que não tem 8 dígitos, ou rota inexistente |
| 405 | Método errado |
| 411 | Sem `Content-Length` nem `chunked` |
| 413 | Corpo maior que `MaxRequestBodySizeInBytes` |
| 415 | `Content-Type` ou `Content-Encoding` inválido |
| 429 | Saldo de tokens esgotado (com `Retry-After`) |
| 503 | Indisponibilidade simulada |

Todos saem em `application/problem+xml` (RFC 7807), com o `type` `https://icom.pi.rsfn.net.br/api/v1/error/{código}`.

## 2. Leitura por stream

```mermaid
sequenceDiagram
    autonumber
    participant P as Participante
    participant S as ICOM (stream)
    participant DB as bacen

    P->>S: GET /api/v1/out/{ispb}/stream/start
    S->>DB: OutboundStream Open (token T0)
    loop long polling até WaitTimeout
        S->>DB: busca Pending (ou Delivered sem confirmação há RedeliveryTimeout)
    end
    alt há mensagens
        S->>DB: Delivered com T1 (T0 vira o anterior)
        S-->>P: 200 + PI-Pull-Next=.../T1 + PI-ResourceId
    else nenhuma
        S-->>P: 204 + PI-Pull-Next=.../T0
    end
    P->>S: GET PI-Pull-Next (T1)
    S->>DB: confirma as entregues com T1 (Read)
    S-->>P: próximas mensagens, ou 204 depois da espera
    P->>S: DELETE PI-Pull-Next
    S->>DB: confirma as últimas e fecha (Closed)
    S-->>P: 200
```

- Com `Accept: multipart/mixed`, uma leitura traz até 10 mensagens, cada parte com o seu `PI-ResourceId`. Sem ele, traz uma.
- **Token anterior:** o participante que perdeu a resposta repete o `PI-Pull-Next` anterior e recebe as mesmas mensagens, com o mesmo `PI-ResourceId`. Se não houver nada para reentregar, a leitura espera no long polling como qualquer outra (MIC 2.2.2.7).
- **Sem confirmação:** uma mensagem entregue e não confirmada volta para a fila depois de `RedeliveryTimeoutInSeconds`, mesmo em outro stream.
- **Stream ocioso:** sem leitura por `IdleTimeoutInSeconds`, o stream responde 410. O `ExpireIdleStreams` marca o stream como `Expired` a cada 30 s.
- **Limite:** até 6 streams abertos por ISPB. O sétimo `start` recebe 429.
- **Reentrega simulada:** com `RedeliveryRate`, a confirmação pode devolver a mensagem à fila uma vez, e ela sai de novo com o mesmo `PI-ResourceId`.

## 3. Ciclo de um Pix aceito

```mermaid
sequenceDiagram
    autonumber
    participant A as Aegon (pagador)
    participant SPI as SPI
    participant PI as Contas PI
    participant R as PSP simulado (recebedor)

    A->>SPI: pacs.008 (POST /in)
    SPI->>SPI: valida a mensagem
    SPI->>PI: trava as duas contas, checa as regras, bloqueia o valor
    SPI->>R: pacs.008 (fila do recebedor)
    Note over R: ConsumeMessage: lê na hora, sem stream
    R->>SPI: pacs.002 ACSP (InboundMessage)
    SPI->>SPI: valida a mensagem
    SPI->>PI: trava as contas, debita o pagador e credita o recebedor
    SPI->>R: pacs.002 ACCC
    SPI->>A: pacs.002 ACSC (fila do pagador)
    A->>SPI: GET stream
    SPI-->>A: pacs.002 ACSC
```

Segue o Manual de Fluxos 2.1, seção 3.1.1. Os handlers são `ProcessCreditTransfer` (passos 3 e 4) e `ProcessPaymentStatusReport` (passos 8 a 10).

## 4. Recusa do recebedor

Igual ao ciclo aceito até o repasse. O recebedor responde pacs.002 RJCT com um motivo. O SPI libera o bloqueio do pagador (`RejectedByReceiver`), confirma a recusa ao recebedor com RJCT e avisa o pagador com RJCT, o mesmo motivo e o `AddtlInf`.

O PSP simulado recusa quando a conta do recebedor está em `Bacen:SimulatedPsp:Rejections`. Na configuração padrão, as contas 999001, 999002 e 999003 recebem AC03, AC06 e AC07.

## 5. Rejeição pelo SPI

```mermaid
sequenceDiagram
    autonumber
    participant A as Aegon (pagador)
    participant SPI as SPI
    participant R as Recebedor

    A->>SPI: pacs.008
    SPI->>SPI: regra quebrada (sem saldo, participante desconhecido, EndToEndId velho...)
    SPI->>A: pacs.002 RJCT com o motivo
    Note over R: nunca recebe a ordem
```

As regras e os motivos estão em [Domínio](dominio.md#payment-pagamento). O pagamento fica `Rejected`, e nada é bloqueado.

## 6. Ordem repetida

Um pacs.008 com um EndToEndId já conhecido não cria outro pagamento:

- **Mesmo conteúdo e pagamento concluído:** o SPI repete ao pagador o pacs.002 do resultado.
- **Mesmo conteúdo e pagamento esperando o recebedor:** nada acontece. O resultado sai quando o recebedor responder.
- **Conteúdo diferente:** admi.002.
- **Mais de 24 h depois:** RJCT FF08.

Um pacs.002 repetido do recebedor, para um pagamento já concluído no mesmo sentido, recebe de novo o resultado, sem movimentar as contas.

## 7. Timeout do ciclo (AB03)

Com `SettlementTimeoutInSeconds` ligado:

```mermaid
sequenceDiagram
    autonumber
    participant A as Aegon (pagador)
    participant SPI as SPI
    participant J as RejectOverduePayments (job de 1 s)
    participant R as Recebedor

    A->>SPI: pacs.008 (AccptncDtTm = t0')
    SPI->>R: pacs.008
    Note over R: não responde em 40 s
    J->>SPI: command RejectOverduePayments
    SPI->>SPI: trava as contas, libera o bloqueio, Rejected (AB03)
    SPI->>A: pacs.002 RJCT AB03
    SPI->>R: pacs.002 RJCT AB03
    R->>SPI: pacs.002 ACSP atrasado
    SPI->>R: pacs.002 RJCT AB03 de novo
```

- O prazo conta do `AccptncDtTm` do pacs.008 (t0') até a liquidação (t4), como no Manual de Tempos 7.0, seção 1.1.
- Se a resposta do recebedor chegar depois do prazo, mas antes do job, o `ProcessPaymentStatusReport` também rejeita com AB03 em vez de liquidar.
- O job e o processamento da resposta travam as mesmas contas PI e releem o pagamento depois do lock, então nunca liquidam e rejeitam o mesmo Pix.

## 8. PSP simulado iniciando um Pix

```mermaid
sequenceDiagram
    autonumber
    participant U as Bruno / teste
    participant SIM as POST /api/v1/simulator/psp/payments
    participant SPI as SPI
    participant A as Aegon (recebedor)

    U->>SIM: valor, recebedor (ISPB, documento, conta, tipo) e descrição
    SIM->>SPI: pacs.008 MANU como InboundMessage do PSP simulado
    SIM-->>U: 202 + endToEndIdentifier + resourceId
    SPI->>A: pacs.008 (fila do Aegon)
    A->>SPI: GET stream, depois pacs.002 ACSP ou RJCT
    SPI->>A: pacs.002 ACCC ou RJCT
```

O pagador é o de `Bacen:SimulatedPsp:Payer`. A mensagem entra pelo mesmo caminho de qualquer mensagem recebida, com validação e tudo, mas sem passar pelas falhas simuladas da ICOM.

## 9. Rotas do simulador

Ficam na porta da ICOM, mas fora do protocolo do BCB. Servem para testar à mão e não sofrem as falhas simuladas:

| Rota | Uso |
|---|---|
| `POST /api/v1/simulator/out/{ispb}/msgs` | Põe mensagens prontas na fila de saída de um participante. |
| `POST /api/v1/simulator/psp/payments` | O PSP simulado inicia um Pix. |
| `GET /api/v1/simulator/pi-accounts/{ispb}` | Saldo, valor bloqueado e situação da conta PI. |
| `POST /api/v1/simulator/pi-accounts/{ispb}/deposits` | Aporte na conta PI. |
