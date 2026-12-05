# SPI — Sistema de Pagamentos Instantâneos

Sistema do Banco Central que liquida as [[Transação Pix|transações Pix]].

- Recebe a iniciação do pagador (`pacs.008`), repassa ao recebedor, recebe a confirmação (`pacs.002`) e liquida.
- A liquidação troca saldos nas [[Conta PI]] dos participantes.
- Os participantes são [[Participante direto]] ou [[Participante indireto]].
- Mensagens em [[ISO 20022]].

Fontes: `Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` (v2.1); catálogo Volume VI (5.13).

Relacionados: [[Pix - Índice]]
