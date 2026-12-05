# Pix - Índice (estrutura básica)

Hub do mapa. Cada conceito tem nota própria; leia pelos links.

## Diretório de chaves (DICT)
- [[DICT]] — diretório central chave → conta
- [[Chave Pix]] — identificador (celular, e-mail, CPF, CNPJ, aleatória)
- [[Vínculo chave-conta]] — o registro que liga a chave à conta
- [[Limite de chaves por conta]]
- [[Posse da chave]] — validação antes do registro
- [[Portabilidade]] — mudança de PSP da chave (7 dias)
- [[Reivindicação de posse]] — tomada da chave após 7 dias
- [[Infração]] — notificação de fraude em transação
- [[Bloqueio judicial]] — chave bloqueada por ordem

## Liquidação (SPI)
- [[SPI]] — sistema que liquida as transações
- [[Conta PI]] — conta de liquidação no Banco Central
- [[Participante direto]] e [[Participante indireto]]
- [[PSP]] — pagador e recebedor
- [[Transação Pix]] — o fluxo ponta a ponta
- [[pacs.008]] — iniciação
- [[pacs.002]] — status e confirmação
- [[pacs.004]] — devolução
- [[admi.002]] — erro não terminativo
- [[Canal CPM]] e [[Canal CSM]] — prazos de liquidação
- [[Idempotência]] — janela de 24 h
- [[Agendamento camt.055]] — cancelamento de agendamento
- [[MED 2.0 rastreio]] — rastreio fora do SPI

## Transversal
- [[Prazos do Pix]]
- [[Divergências e pendências]]
- [[ISO 20022]] — padrão das mensagens

## Fontes principais
- `docs/pix/dict/Manual_Operacional_do_DICT.pdf` (v8.5)
- `docs/pix/spi/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` (v2.1)
- `docs/pix/spi/Manual_de_Tempos_do_Pix.pdf` (v7.0)
- `docs/pix/spi/catalogo-sfn/versao-5.13/...Volume_VI...pdf`
- `docs/pix/dict/api-spec/openapi/openapi.yaml`
