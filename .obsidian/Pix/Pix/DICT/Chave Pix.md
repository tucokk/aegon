# Chave Pix

Identificador que aponta para uma conta. O pagador usa a chave em vez de dados bancários.

## Tipos
| Tipo | Formato |
|---|---|
| Celular | +E.164 |
| E-mail | até 77 caracteres |
| CPF | 11 dígitos |
| CNPJ | 14 caracteres alfanuméricos |
| Aleatória | UUID gerado pelo [[DICT]] |

## Ciclo de vida
1. Registro — `createEntry` no [[DICT]], precedido de [[Posse da chave]].
2. Uso — consulta (`getEntry`) feita pelo PSP do pagador.
3. Mudança de titular ou de instituição — [[Portabilidade]] ou [[Reivindicação de posse]].
4. Exclusão — `deleteEntry`.

## Limites
- [[Limite de chaves por conta]]

Ligada a: [[Vínculo chave-conta]], [[Bloqueio judicial]], [[Infração]].

Fonte: `Manual_Operacional_do_DICT.pdf` (v8.5), seção 1.

Relacionados: [[Pix - Índice]]
