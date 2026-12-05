# DICT — Diretório de Identificadores de Contas Transacionais

O DICT é o diretório central do Pix. Ele guarda as [[Chave Pix|chaves]] e o [[Vínculo chave-conta|vínculo]] de cada uma com uma conta transacional.

Quem usa: os [[PSP]] participantes, via API.

## Operações da API
- `createEntry` — registrar chave (criar vínculo)
- `getEntry` — consultar chave
- `deleteEntry` — excluir chave
- `createClaim` — [[Portabilidade]] ou [[Reivindicação de posse]]
- `createInfractionReport` — [[Infração]] (ver [[Divergências e pendências]])
- `createRefund` — devolução

## Regras que se aplicam a tudo
- [[Posse da chave]] — validação antes do registro
- [[Limite de chaves por conta]]
- Situação irregular na Receita bloqueia registro, alteração, portabilidade, reivindicação e exclusão.
- [[Bloqueio judicial]] devolve `EntryBlocked` (HTTP 400).

Fonte: `docs/pix/dict/Manual_Operacional_do_DICT.pdf` (v8.5), seções 1, 2, 3, 8; `openapi.yaml`.

Relacionados: [[Pix - Índice]]
