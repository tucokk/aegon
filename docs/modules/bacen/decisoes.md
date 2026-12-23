# Decisões do simulador

O que o simulador faz por escolha nossa, porque o acervo do BCB (`docs/bacen/`) não define a regra, não está completo ou fica fora do escopo. O Regulamento do SPI (Resolução BCB 195) **não está no acervo**, e é a fonte provável de várias dessas regras. Quando ele entrar, esta lista deve ser revista.

As decisões de arquitetura do módulo estão em [`docs/decisions/bacen-simulation.md`](../../decisions/bacen-simulation.md). As divergências entre documentos do próprio BCB estão em [`docs/bacen/README.md`](../../bacen/README.md#divergências-e-observações).

## Escopo

| Decisão | Motivo |
|---|---|
| Só o canal primário. Um Pix agendado (`PAGAGD`) é rejeitado com CH16. | O canal secundário (ARQ, prazo de 45 min) está fora do MILE-01. |
| A assinatura XMLDSig não é exigida: o `<Sgntr/>` vai vazio. | Está no Manual de Segurança do SFN, Vol. II, mas fora do escopo do MILE-01 (`message-versions.md`). |
| Sem mTLS. | Manual de Redes do SFN, fora do escopo. |
| Sem pacs.004 (devolução), pibr e camt. | Fora do MILE-01. A consulta do saldo da conta PI está no KAN-250. |
| Pix entre contas do mesmo participante é rejeitado com AG12. | Não passa pelo SPI (`same-ispb-routing.md`). |
| A data contábil não considera feriados. | Res. BCB 195, art. 43, só com fins de semana. |

## Mensagens e validação

| Decisão | Motivo |
|---|---|
| A validação roda depois do 201, e o erro volta em admi.002 pelo stream. | A ICOM não valida na entrada (MIC 2.2.1). |
| Os textos do admi.002 seguem os exemplos do pacote 5.13.2. | O acervo não tem domínio para `RjctgPtyRsn`. |
| O EndToEndId pode estar até 12 h longe do relógio do SPI, nos dois sentidos. Fora disso, FF08. | Tolerância do simulador para o relógio de quem cria o identificador. |
| Um pacs.008 repetido vale por 24 h a partir do recebimento. Depois disso, FF08. | Janela de idempotência do simulador, com a regra de idempotência do Catálogo Vol. VI 5.13 (p. 15). |
| O pacs.008 repassado ao recebedor leva uma transação por mensagem. | Simplifica a resposta do recebedor, que é por transação. |

## ICOM

| Decisão | Motivo |
|---|---|
| O long polling dura 5 s, os streams ociosos expiram em 60 s, e as mensagens sem confirmação voltam à fila em 60 s. | O manual não fixa esses tempos. Todos são configuráveis. |
| O limite de 6 streams responde 429. | O manual diz 429 na p. 25 (2.2.2.10) e 503 na p. 10 (2.1.4). |
| Erros sem `type` definido no manual usam códigos do simulador (`not-found`, `method-not-allowed`, `service-unavailable`, `too-many-requests`...). | O manual só exemplifica `forbidden` e `charset`. |
| O token bucket debita ao receber o `POST`, e só o `POST /in` paga. | O manual debita no processamento e só cobra mensagens. `GET` e `DELETE` do stream não são mensagens. |
| O `Retry-After` é a parte inteira do déficit dividido pela reposição, mais 1. | O manual pede o tempo até o saldo voltar a ser **positivo**. Com o déficit exato, o saldo ainda seria zero. |
| A reentrega simulada acontece no máximo uma vez por mensagem. | O manual não limita, mas sem limite a taxa 1 travaria a fila. |

## Timeout do ciclo (AB03)

O Manual de Tempos 7.0 (seção 1.1) fixa os 40 s de t0' a t4 e diz que a rejeição "é sempre efetivada pelo SPI e comunicada aos participantes". O resto é decisão nossa:

| Decisão | Motivo |
|---|---|
| O pacs.002 RJCT AB03 vai ao pagador e ao recebedor. | "Comunicada aos participantes", no plural. |
| O valor bloqueado volta ao pagador. | O Pix não liquidou. O acervo não descreve a liberação. |
| Um pacs.002 do recebedor que chega depois do AB03 recebe o AB03 de novo, e não admi.002. | A regra de idempotência do Catálogo Vol. VI (p. 15) poderia pedir um erro, porque a resposta é diferente do resultado. Preferimos repetir o resultado, que é o que o recebedor precisa saber. |
| O prazo é comparado com a hora em que o simulador processa a resposta, e não com t3'. | O manual encerra a contagem em t4, a liquidação. O atraso da outbox do simulador pode, por isso, levar ao AB03 uma resposta que chegou no limite. |
| A suspeita de fraude, que conta de t1', não é simulada. | O simulador não tem `PAGFRD` com análise. |
| O código AB03 significa timeout no SPI. | Vem da planilha `PACS002.xlsx` do pacote 5.13.2. Uma segunda leitura do acervo só encontrou o código no XSD e num exemplo, então vale conferir quando o pacote for atualizado. |

## PSP simulado

| Decisão | Motivo |
|---|---|
| Lê as mensagens dele direto da fila, sem stream. | Ele é parte do simulador. O protocolo do stream é exercitado pelo participante real. |
| Responde na hora: aceita, ou recusa pelas regras de conta em `Rejections`. | Comportamento previsível para testar os dois caminhos. |
| Só aceita motivos do recebedor (`ReceiverRejectionReasons`). | Os outros motivos são do SPI ou de outros fluxos. |
| O documento é validado só no formato, sem dígito verificador. | O dígito do CPF e do CNPJ está no KAN-249. |
