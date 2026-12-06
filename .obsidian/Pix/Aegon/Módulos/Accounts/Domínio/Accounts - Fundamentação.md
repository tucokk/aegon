# Accounts: fundamentação

Liga cada regra e decisão de [[Accounts]] à sua fonte. É o **único** lugar do módulo Accounts onde termos de arranjo de pagamento são permitidos.

**Como foi levantado:** três pesquisas independentes em 05/12/2026 (regulação do BC, modelagem de saldo e o que o Pix pressupõe da conta), consolidadas num plano. Nada aqui foi validado por especialista. Confira a fonte antes de transformar qualquer linha em regra definitiva.

## Graus de confiança

| Grau | Significado |
|---|---|
| **N1** | Exigido pela norma. Texto original lido, mas versão consolidada vigente não confirmada. |
| **P1** | Exigido ou pressuposto pelo Pix, segundo o acervo local (`docs/pix/` e `.obsidian/Pix/Pix/`). |
| **M** | Prática de mercado confirmada em fonte primária. |
| **I** | Inferência ou decisão de projeto. |
| **NC** | Não confirmado. A fonte só foi lida por resumo ou não foi encontrada. |

## Correção registrada

A norma da conta de pagamento é a **Resolução BCB 96/2021** (vigor desde 01/03/2022, alterada depois). A Resolução BCB 150/2021 trata de arranjos de pagamento e **não** da conta. A Resolução CMN 4.753/2019 é de conta de depósitos e entra só como analogia.

## Rastreabilidade

| RN / D | Fonte | Trecho | Grau | Observação |
|---|---|---|---|---|
| RN-75, RN-76 | Circ. BCB 3.978/2020, art. 16, §2º | Dados mínimos: nome e CPF, ou razão social e CNPJ | N1 | Redação dada pela Res. BCB 119/2021 |
| RN-10 (tipo `Payment`) | Lei 12.865/2013, art. 6º, IV; Res. BCB 96/2021, art. 3º, I | Conta de pagamento pré-paga | N1 | Pré-paga é o modelo natural de quem só recebe e envia |
| RN-10 (conta pré-paga no Pix) | Regulamento Pix (Res. BCB 1/2020), art. 3º, VI, "a" | Conta de pagamento pré-paga conta como conta transacional | P1 | Lido na tradução em inglês de 2024 |
| RN-77 | Mensagem de pagamento: nome até 140. Diretório de chaves: nome até 120 | | P1 | Divergência entre as duas fontes **resolvida por decisão de projeto** (P-01): adotado 120, o menor dos dois limites, que cabe em ambos. |
| RN-11, D-04 | Mensagem de pagamento: conta até 20 alfanuméricos, agência opcional até 4 dígitos, tipos de conta | | P1 | O dígito verificador módulo 11 e a agência `0001` são decisão de projeto (I) |
| RN-14, RN-15, RN-20 a RN-30 (conceito) | Fluxo de efetivação do Pix: o PSP bloqueia o valor do pagador; faz crédito provisório ao recebedor e só o efetiva após a confirmação | | P1 | Mapeia para Reserva e Crédito pendente |
| RN-14 (Disponível = Saldo menos Reservado), D-09 | Modern Treasury, TigerBeetle, Stripe (autorização e captura) | | NC | Só resumos de busca |
| RN-16 a RN-18, D-06 | Fowler, Reversal Adjustment; Modern Treasury | Movimentações imutáveis, correção por movimentação contrária | NC | Só resumos de busca |
| RN-18 (guarda por 10 anos) | Circ. BCB 3.978/2020, art. 67, III | Guarda dos registros de operação | N1 | Contados do primeiro dia do ano seguinte à operação |
| RN-45 a RN-49, D-11 | Fluxos do Pix, seção 3.3.1; código de rejeição AG12 | Pagamento entre contas do mesmo participante é rejeitado pelo sistema central e liquidado nos livros do PSP, sem bloqueio | P1 | O "art. 36, §1º" vem do Regulamento: confirmar o artigo |
| RN-50 | Res. BCB 96/2021, art. 6º, III | O contrato deve prever as situações de bloqueio | N1 | |
| RN-50, RN-51 (crédito recusado) | Códigos de recusa do recebedor: conta bloqueada (AC06), encerrada (AC07), inexistente (AC03) | | P1 | `AC04` não foi encontrado |
| RN-50, RN-52 (débito em conta bloqueada) | Nenhuma | | **I** | Nenhuma norma encontrada diz o que fazer. Resolvido por D-15, ver P-03 |
| RN-56, D-15 (`AwaitingClosing`) | Res. BCB 96/2021, art. 12 | Encerrar exige transferir o saldo ao titular ou deixá-lo à disposição, com prazo de até 30 dias corridos | N1 | O estado intermediário nasce desse prazo. Proibir encerrar com reserva aberta é I |
| D-15 (`AwaitingBlock`) | Nenhuma | | I | Estado de processamento do bloqueio é decisão de projeto |
| RN-62 | Códigos de recusa do recebedor: documento do recebedor inconsistente com o titular (BE01, CH11) | | P1 | |
| RN-70 a RN-73, D-08 | Padrão de chave única com conflito de conteúdo (Stripe, TigerBeetle) | | NC/I | Como o Modern Treasury trata idempotência não foi encontrado |
| D-01 (cliente separado) | Circ. BCB 3.978/2020, art. 16: identificação do cliente é obrigação da instituição, independente da conta | | N1/I | Separar o cliente é decisão de projeto |
| D-07 | `CLAUDE.md`: tabelas com `deleted` e `version` | | I | Contraria a regra geral, precisa de aceite |
| D-10 (vencimento) | Prazo de 40 s do Pix; Stripe (autorização expira em 7 dias) | | P1 / NC | 24 h é decisão de projeto (I), ver P-02 |
| D-12 | Regulamento Pix, art. 39-B (bloqueio cautelar de 72 h, só pessoa natural não-MEI) e MED 2.0 (retenção parcial, captura de créditos futuros, liberação externa) | | P1 | Comportamento confirmado, mas fora do M1 |
| Fora do escopo (movimentação contrária) | Devolução do Pix: crédito original localizável por referência externa, devoluções parciais até o valor original, só sobre valor disponível, conta ativa | | P1 | Base para o futuro lançamento contrário |

## Vocabulário: Pix para banco

| No Pix | No Accounts |
|---|---|
| Bloqueio do valor do pagador | Reserva |
| Crédito provisório ao recebedor | Crédito pendente |
| Crédito efetivo, débito efetivo | Confirmar crédito, confirmar reserva |
| Liquidação nos livros do PSP | Transferência interna |
| Conta transacional | Conta |
| Bloqueio cautelar, MED | Retenção (fora do M1) |
| Devolução | Movimentação contrária (fora do M1) |

## O que não é do Accounts

Fica no Spi: montar e assinar mensagens, conta PI do participante no BC, identificador de ponta a ponta, idempotência de 24 h dos pedidos, prazos de ordem (40 s e 45 min), limites de valor por usuário e política antifraude. Fica no Dict: chaves, vínculo chave-conta, portabilidade e reivindicação, situação cadastral na Receita.

## Pendências a confirmar

1. Texto consolidado vigente da Res. BCB 96 (alterações 365/2023 e 518/2025; a 610/2026 tem uma única fonte).
2. Texto consolidado das Res. BCB 80 e 150.
3. Obrigação de extrato para conta pré-paga e prazo de guarda dele.
4. Campos de bloqueio judicial e adesão da instituição de pagamento ao Sisbajud.
5. Limites regulatórios por tipo de conta e o limite noturno do Pix.
6. ~~Nome do titular com 120 ou 140 caracteres.~~ Resolvido: 120 (P-01).
7. Existência do código `AC04` e leitura das planilhas `.xls` de erros e domínios do BC, que ninguém abriu.
8. Regra para débito em conta bloqueada.
9. Leitura primária de Fowler, Modern Treasury e TigerBeetle, para promover NC a M.
10. Norma e artigo exatos do "art. 36, §1º" do Regulamento Pix.
11. Fluxos do Pix v2.1 está vigente. A v2.2 vale a partir de 01/02/2027 e não foi comparada.

## Fontes

- Lei 12.865/2013: https://www.planalto.gov.br/ccivil_03/_ato2011-2014/2013/lei/l12865.htm
- Res. BCB 96/2021 (texto original): https://www.ancord.org.br/wp-content/uploads/2021/05/Resolucao-BCB-n-96-de-19_5_2021.pdf
- Circ. BCB 3.978/2020: https://normativos.bcb.gov.br/Lists/Normativos/Attachments/50905/Circ_3978_v6_P.pdf
- Regulamento Pix (inglês): https://www.bcb.gov.br/content/estabilidadefinanceira/pix/Pix_Regulation/Resolution_BCB_1.pdf
- Modern Treasury, ledgers: https://www.moderntreasury.com/journal/accounting-for-developers-part-i
- TigerBeetle, transferências em duas fases: https://docs.tigerbeetle.com/coding/two-phase-transfers/
- Fowler, Reversal Adjustment: https://martinfowler.com/eaaDev/ReversalAdjustment.html
- Stripe, retenção e captura: https://docs.stripe.com/payments/place-a-hold-on-a-payment-method
- Acervo local: `docs/pix/spi/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` (seções 3.1.1, 3.3.1, 4.1), `docs/pix/spi/mensageria/spi-5.13.2/xlsx/PACS002.xlsx`, `PACS008.xlsx`, `docs/pix/dict/Manual_Operacional_do_DICT.pdf`.
