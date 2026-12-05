# Vínculo chave-conta

O registro no [[DICT]] que liga uma [[Chave Pix]] aos dados da conta transacional: [[PSP]] (ISPB), agência, número da conta, tipo de conta e titular.

- Criado por `createEntry`.
- Consultado por `getEntry`, que retorna os dados do titular permitidos ao usuário.
- Só pode existir um vínculo por chave. Se a chave já existe, o registro é recusado.
- Transferir o vínculo para outro PSP é a [[Portabilidade]].

Obs.: o manual não traz uma definição formal de "vínculo" em parágrafo próprio. O sentido aqui é inferido do fluxo de registro (seção 3).

Fonte: `Manual_Operacional_do_DICT.pdf` (v8.5), seções 3 e 8.

Relacionados: [[Pix - Índice]]
