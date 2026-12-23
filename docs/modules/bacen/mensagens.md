# Mensagens

O simulador troca mensagens ISO 20022 do catálogo **5.13.2** do SPI (XSDs e exemplos em `docs/bacen/sfn/mensageria/spi-5.13.2/`). A escolha das versões está em [`docs/decisions/message-versions.md`](../../decisions/message-versions.md). Toda mensagem vai num `Envelope` com o cabeçalho `AppHdr` (remetente em `Fr`, destino em `To`, `BizMsgIdr` e `MsgDefIdr`) e o `Document`. A assinatura `<Sgntr>` vai vazia, porque o XMLDSig está fora do escopo.

## Catálogo

O `GET /api/v1/in/catalog` e o `GET /api/v1/out/catalog` informam as versões aceitas na entrada e usadas na saída (`Bacen:Catalog`):

| Mensagem | Versão | Namespace | Nome ISO |
|---|---|---|---|
| pacs.008 | `pacs.008.spi.1.16` | `https://www.bcb.gov.br/pi/pacs.008/1.16` | FIToFICustomerCreditTransfer |
| pacs.002 | `pacs.002.spi.1.18` | `https://www.bcb.gov.br/pi/pacs.002/1.18` | FIToFIPaymentStatusReport |
| admi.002 | `admi.002.spi.1.5` | `https://www.bcb.gov.br/pi/admi.002/1.5` | MessageReject |

As constantes ficam em `Infrastructure/Iso20022/MessageDefinitions`.

## Quem envia o quê

| Mensagem | De | Para | Quando | Escrita por | Lida por |
|---|---|---|---|---|---|
| pacs.008 | PSP pagador | SPI | Ordem de pagamento, com até 10 transações | `CreditTransfer.Initiate` (PSP simulado) | `CreditTransfer.Read`, via `Iso20022PaymentInstructionReader.ReadPaymentOrders` |
| pacs.008 | SPI | PSP recebedor | Repasse da ordem aceita e com o valor bloqueado | `CreditTransfer.Forward` | `CreditTransfer.Read`, via `SimulatedPspMessages.ReadTransfers` (PSP simulado) |
| pacs.002 ACSP ou RJCT | PSP recebedor | SPI | Aceite ou recusa da ordem | `PaymentStatusReport.Answer` (PSP simulado) | `PaymentStatusReport.Read`, via `Iso20022PaymentInstructionReader.ReadReceiverResponses` |
| pacs.002 ACSC | SPI | PSP pagador | Pix liquidado | `PaymentStatusReport.Create` | O participante |
| pacs.002 ACCC | SPI | PSP recebedor | Pix liquidado | `PaymentStatusReport.Create` | O participante |
| pacs.002 RJCT | SPI | PSP pagador | Ordem rejeitada pelo SPI ou pelo recebedor, ou timeout | `PaymentStatusReport.Create` | O participante |
| pacs.002 RJCT | SPI | PSP recebedor | Recusa dele confirmada, ou timeout | `PaymentStatusReport.Create` | O participante |
| admi.002 | SPI | Remetente | Mensagem inválida, ou resposta que não corresponde a um pagamento | `MessageReject.Create` | O participante |

Todas as mensagens que o SPI escreve passam pelo `IcomParticipantNotifier`, que as põe na fila de saída do destino (`OutboundMessage`) na mesma transação da mudança de estado que as causou. O cabeçalho é montado por `SpiMessageHeader`: o SPI assina como `00038166`, e o `BizMsgIdr` é `M` + ISPB do remetente + 23 caracteres.

## pacs.008: ordem de pagamento

**Lida** por `CreditTransfer.Read`. De cada transação (`CdtTrfTxInf`), o simulador usa:

| Campo | Uso |
|---|---|
| `EndToEndId` | Identificador do `Payment`. |
| `IntrBkSttlmAmt` | Valor. |
| `AccptncDtTm` | t0', o início do prazo de 40 s (`Payment.AcceptedAtUtc`). |
| `DbtrAgt/.../MmbId` e `CdtrAgt/.../MmbId` | ISPB do pagador e do recebedor. |
| `PmtTpInf/InstrPrty` | Prioridade: `HIGH` ou `NORM`. |
| `PmtTpInf/SvcLvl/Prtry` | Nível de serviço: `PAGPRI`, `PAGFRD` ou `PAGAGD`. |
| `CdtrAcct/Id/Othr` | Conta e agência do recebedor (usadas pelo PSP simulado). |
| O XML inteiro da transação | Guardado com o hash para a idempotência (`OriginalInstruction`). |

O `NbOfTxs` do `GrpHdr` precisa bater com o número de transações, e são no máximo 10. Se não bater, todas são rejeitadas com AM18.

**Repassada** por `CreditTransfer.Forward`: o SPI manda ao recebedor um pacs.008 por pagamento, mesmo que a ordem original tivesse várias transações. O cabeçalho e o `GrpHdr` são novos, do SPI, e a transação vai como o pagador a enviou.

**Iniciada** por `CreditTransfer.Initiate` quando o PSP simulado faz um Pix: uma ordem por inserção manual (MANU), com prioridade `HIGH`, `PAGPRI`, `AccptncDtTm` atual, finalidade `IPAY` e, se houver, a descrição em `RmtInf/Ustrd`.

## pacs.002: status do pagamento

**Lida** por `PaymentStatusReport.Read`: de cada `TxInfAndSts`, o `OrgnlEndToEndId`, o `TxSts` e, na recusa, o `StsRsnInf/Rsn/Cd` e o `AddtlInf`. Só ACSP e RJCT do recebedor mudam um pagamento.

**Escrita** por `PaymentStatusReport.Create` (SPI para participante) e por `PaymentStatusReport.Answer` (PSP simulado para o SPI). Os campos variam com o status:

| Status | Significado | Campos extras |
|---|---|---|
| `ACSP` | O recebedor aceitou | Nenhum |
| `ACSC` | Liquidado, para o pagador | `FctvIntrBkSttlmDt/DtTm` e `OrgnlTxRef/IntrBkSttlmDt` (data contábil) |
| `ACCC` | Liquidado, para o recebedor | `FctvIntrBkSttlmDt/DtTm` e `OrgnlTxRef/IntrBkSttlmDt` |
| `RJCT` | Rejeitado | `StsRsnInf/Rsn/Cd` (o motivo) e, se houver, `AddtlInf` |

## admi.002: mensagem rejeitada

**Escrita** por `MessageReject.Create`. O `Ref` é o `MsgId` da mensagem rejeitada, ou `R` + `PI-ResourceId` quando não dá para lê-lo. O acervo não traz um domínio para o motivo (`RjctgPtyRsn`), então os textos seguem os exemplos do pacote 5.13.2 (`MessageRejections`):

| Situação | Motivo |
|---|---|
| XML malformado | `XML inválido`, com linha e coluna |
| Namespace fora do catálogo de entrada | `Versão de mensagem não aceita` |
| Não passa no XSD | `XML inválido`, com o caminho do erro |
| `AppHdr/Fr` diferente do ISPB da rota | `Remetente incorreto` |
| pacs.002 sem pagamento esperando aquele recebedor, resposta que não corresponde à situação do pagamento, ou pacs.008 repetido com conteúdo diferente | `Erro no processamento do SPI`, com o EndToEndId |

Um admi.002 recebido nunca é respondido com outro admi.002.

## Validação

A validação roda **depois** do 201, como na ICOM real, que não valida na entrada (MIC 2.2.1). `MessageValidator.Validate` faz, nesta ordem:

1. Lê o XML, sem DTD nem resolução de entidades externas.
2. Confere o namespace do `Envelope` contra o catálogo de entrada.
3. Valida contra o XSD da versão (`MessageSchemas`). O `SignatureEnvelope` oficial exige uma assinatura XMLDSig, então o simulador aceita o `<Sgntr/>` vazio, como nos exemplos do BCB.
4. Confere se o remetente do `AppHdr` é o ISPB da rota.

O resultado (`ValidatedMessage`) aceita ou rejeita a `InboundMessage`. Uma mensagem aceita segue para o processamento de negócio pelo tipo: pacs.008 para `ProcessCreditTransfer` e pacs.002 para `ProcessPaymentStatusReport`.

## Custo no token bucket

Com o token bucket ligado, `Iso20022MessageCost` calcula o custo de cada mensagem do `POST /in` antes da validação (MIC 2.2.1.5):

| Mensagem | Custo |
|---|---|
| pacs.008 | 1 por transação (`CdtTrfTxInf`) |
| pacs.002 | 0,2 por transação (`TxInfAndSts`) |
| Qualquer outra, ou conteúdo que não é XML | 1 |

## Códigos

Os enums do domínio têm nomes de negócio. A tradução para os códigos ISO fica só em `Infrastructure/Iso20022/PaymentCodes`, e a API JSON do simulador usa os nomes do domínio.

### Status (`TransactionStatus`)

| Enum | Código |
|---|---|
| `AcceptedByReceiver` | ACSP |
| `Rejected` | RJCT |
| `SettledForReceiver` | ACCC |
| `SettledForPayer` | ACSC |

### Prioridade, nível de serviço e tipo de conta

| Enum | Código |
|---|---|
| `PaymentPriority.High` / `Normal` | HIGH / NORM |
| `PaymentServiceLevel.Instant` | PAGPRI |
| `PaymentServiceLevel.InstantWithFraudAnalysis` | PAGFRD |
| `PaymentServiceLevel.Scheduled` | PAGAGD |
| `AccountType.Checking` / `Savings` / `Payment` / `Salary` | CACC / SVGS / TRAN / SLRY |

### Motivos de rejeição (`PaymentRejectionReason`)

Quem gera cada motivo no simulador:

- **SPI:** as regras do `Payment.Initiate` (veja [Domínio](dominio.md#payment-pagamento)), AM18 e FF08 na leitura do pacs.008, e AB03 no timeout.
- **PSP recebedor:** os motivos de `ReceiverRejectionReasons`, os únicos aceitos na configuração do PSP simulado: AC03, AC06, AC07, AC14, AG01, AG03, AM02, BE01, CH11, DS04, FRAD, RR04, AB09 e ED05.

| Enum | Código | | Enum | Código |
|---|---|---|---|---|
| `SettlementTimeout` | AB03 | | `IncorrectReceiverDocument` | CH11 |
| `ReceiverParticipantError` | AB09 | | `ContentIncompatibleWithRules` | CH16 |
| `PayerParticipantTimeout` | AB11 | | `RecurringPaymentCancelled` | CN01 |
| `InvalidReceiverAccount` | AC03 | | `BlockedByParticipantSettings` | DS02 |
| `BlockedReceiverAccount` | AC06 | | `RejectedByReceiverParticipant` | DS04 |
| `ClosedReceiverAccount` | AC07 | | `SignerNotAuthorized` | DS0G |
| `InvalidReceiverAccountType` | AC14 | | `ParticipantNotActive` | DS27 |
| `TransactionForbidden` | AG01 | | `InvalidCreationDate` | DT02 |
| `TransactionNotSupported` | AG03 | | `ReturnDeadlineExceeded` | DT05 |
| `SameParticipant` | AG12 | | `AlreadyPaid` | DU03 |
| `ReturnOfReturnNotAllowed` | AG13 | | `DuplicatePayment` | DUPL |
| `IncorrectSettlementAgent` | AGNT | | `ProcessingError` | ED05 |
| `ZeroAmount` | AM01 | | `InvalidPurpose` | FF07 |
| `AmountAboveAccountLimit` | AM02 | | `InvalidEndToEndIdentifier` | FF08 |
| `InsufficientFunds` | AM04 | | `SuspectedFraud` | FRAD |
| `ReturnAmountAbovePayment` | AM09 | | `DetailsIncompatibleWithCharge` | INDT |
| `InvalidAmountBreakdown` | AM12 | | `UnknownFacilitatorParticipant` | MD01 |
| `InvalidNumberOfTransactions` | AM18 | | `UnknownPayerParticipant` | RC09 |
| `TaxesAboveAmount` | AM23 | | `UnknownReceiverParticipant` | RC10 |
| `ReceiverDocumentInconsistentWithAccount` | BE01 | | `SanctionedPayer` | RR04 |
| `UnregisteredPaymentInitiator` | BE05 | | `InvalidTaxInformation` | RR06 |
| `InvalidReceiverReconciliationId` | BE15 | | `ReturnNotRelatedToService` | SL02 |
| `QrCodeRejected` | BE17 | | `UnduePayment` | UPAY |

A lista vem do domínio do `StsRsnInf/Rsn/Cd` no `pacs.002.spi.1.18.xsd`. Os motivos que o simulador ainda não gera, como os de devolução (pacs.004) e de QR Code, existem para ler e escrever qualquer pacs.002 válido.
