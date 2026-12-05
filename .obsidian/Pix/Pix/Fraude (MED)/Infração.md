# Infração

Notificação enviada quando há **fundada suspeita de fraude** em uma [[Transação Pix]].

- Só vale para transações Pix.
- Operação no [[DICT]]: o manual cita `createFundsRecovery` e `createFraudMarker`; o `openapi.yaml` usa `createInfractionReport`. Ver [[Divergências e pendências]].
- Pode levar à recuperação de valores e a bloqueios de chave.

Fonte: `Manual_Operacional_do_DICT.pdf` (v8.5), seção 10.

Relacionados: [[Pix - Índice]]
