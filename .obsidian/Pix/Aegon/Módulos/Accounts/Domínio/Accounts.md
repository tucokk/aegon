# Accounts: domínio

**Status:** rascunho para validação. As decisões (D-xx) e as perguntas em aberto (P-xx) precisam do seu aceite antes de virarem código.
**Tarefas:** KAN-14, KAN-18, KAN-19, KAN-20, KAN-21 e as novas listadas no fim.
**Fundamentação de cada regra:** [[Accounts - Fundamentação]]

O módulo guarda a conta do cliente, o saldo e as movimentações dela. Fala a língua do banco: recebe pedidos de reservar, debitar e creditar, sempre identificados por um **identificador de conciliação** opaco, e não sabe de qual forma de pagamento eles vêm.

Esta nota não pode conter termos de nenhum arranjo de pagamento. Quando uma regra nasce de uma exigência externa, a origem fica na Fundamentação.

## Linguagem

| Termo | No código | Definição |
|---|---|---|
| Conta | `Account` | Conta de pagamento pré-paga de um cliente, onde ficam o saldo e os movimentos. |
| Identificador da conta | `Account.Id` | GUID interno e estável, usado pelos outros módulos. Não muda nunca. |
| Cliente | `Customer` | Pessoa ou empresa dona de contas no banco. Entidade própria, com documento, nome, nome fantasia (só empresa) e endereço. Fica dentro do Accounts por enquanto e pode virar um módulo Customers no futuro (D-01). |
| Identificador do cliente | `Account.CustomerId` | Único dado do cliente que a conta guarda. |
| Documento | `Customer.Document` | CPF (11 dígitos) ou CNPJ (14 caracteres alfanuméricos) válido. |
| Tipo de documento | `DocumentType` | `CPF` ou `CNPJ`. |
| Nome do cliente | `Customer.Name` | Nome civil ou razão social, até 120 caracteres. |
| Nome fantasia | `Customer.TradingName` | Nome pelo qual a empresa é conhecida. Obrigatório para CNPJ, proibido para CPF, até 120 caracteres. |
| Endereço | `Customer.Address` | CEP, estado, cidade e rua. Por enquanto sem validação de formato. |
| Situação do cliente | `CustomerStatus` | `Active` ou `Inactive`. Cliente inativo não abre conta. |
| Agência | `Account.Agency` | Código da agência. Hoje é sempre `0001`. |
| Número da conta | `AccountNumber` (VO) | Número de 8 dígitos (`Sequence`) mais 1 dígito verificador (`Digit`). Único no banco. |
| Criar número | `AccountNumber.Create(sequence)` | Monta o número de uma conta nova a partir do valor da sequência do banco: completa com zeros à esquerda e calcula o dígito. |
| Ler número | `AccountNumber.Parse(sequence, digit)` | Confere um número que já existe (consulta, leitura do banco): 8 dígitos e dígito correto. |
| Tipo de conta | `AccountType` | Hoje só `Payment` (conta de pagamento pré-paga). |
| Data de abertura | `Account.OpenedAtUtc` | Instante, em UTC, em que a conta foi aberta. |
| Situação | `AccountStatus` | `Active`, `AwaitingBlock`, `Blocked`, `AwaitingClosing` ou `Closed` (D-15). |
| Aguardando bloqueio | `AccountStatus.AwaitingBlock` | Bloqueio pedido, mas ainda há reserva ou crédito pendente aberto. A conta já recusa operações novas. |
| Aguardando encerramento | `AccountStatus.AwaitingClosing` | Encerramento pedido, mas ainda há saldo ou algo aberto. A conta já recusa operações novas. |
| Abrir conta | `Account.Open` | Cria a conta ativa de um titular, com saldo zero. |
| Pedir / concluir bloqueio | `Account.RequestBlock` / `Account.CompleteBlock` | Pede o bloqueio e, quando não há nada aberto, o conclui. |
| Desbloquear | `Account.Unblock` | Volta a permitir movimentos. Também cancela um bloqueio ainda em andamento. |
| Pedir / concluir encerramento | `Account.RequestClosing` / `Account.CompleteClosing` | Pede o encerramento e, com a conta zerada e nada aberto, o conclui em definitivo. |
| Saldo | `Balance` | Dinheiro efetivado na conta, igual à soma das movimentações. |
| Reservado | `ReservedBalance` | Soma das reservas abertas. |
| Disponível | `AvailableBalance` | Saldo menos reservado. Nunca é negativo. |
| Pendente | `PendingCreditAmount` | Soma dos créditos pendentes. Não entra no saldo nem no disponível. Existe só na resposta da consulta de saldo (RN-63), calculado direto no banco, e não na `Account` (D-18). |
| Reserva | `Reservation` | Parte do disponível separada para um débito que ainda vai acontecer. Entidade filha da conta (D-17). |
| Confirmar reserva | `Account.ConfirmReservation` | Transforma a reserva em débito efetivo. |
| Liberar reserva | `Account.ReleaseReservation` | Desfaz a reserva e devolve o valor ao disponível. |
| Vencimento da reserva | `Reservation.ExpiresAtUtc` | Instante a partir do qual a reserva aberta é liberada automaticamente. |
| Crédito pendente | `PendingCredit` | Valor anunciado para a conta que ainda não pode ser usado. |
| Confirmar crédito | `Account.ConfirmPendingCredit` | Transforma o crédito pendente em saldo. |
| Desfazer crédito | `Account.ReversePendingCredit` | Cancela o crédito pendente sem mexer no saldo. |
| Movimentação | `AccountMovement` | Registro imutável de um débito ou crédito no saldo. É o extrato oficial da conta. Filha da `Account`, só de inserção. Campos: tipo, valor (`Amount`), saldo resultante (`BalanceAfter`), identificador de conciliação e instante (`OccurredAtUtc`). |
| Tipo da movimentação | `AccountMovementType` | `Credit` ou `Debit`. |
| Movimentação contrária | `AccountMovement.ReversesMovementId` | Movimentação que corrige outra, apontando a original. Nunca se edita uma movimentação. Fora do M1. |
| Transferência interna | `InternalTransfer` (serviço de domínio) | Débito numa conta do banco e crédito em outra, na mesma transação. |
| Identificador de conciliação | `ReconciliationIdentifier` (VO) | Texto opaco, informado por quem chama, que identifica a operação. Serve para conciliar o extrato da conta com os registros de quem chamou **e** garante a idempotência: a mesma operação repetida com o mesmo identificador não produz novo efeito. |
| Dinheiro | `Money` | Valor em reais, maior ou igual a zero, com até 2 casas decimais. |
| Moeda | `Currency` | Hoje só `Brl`. O `Money` recebe a moeda como parâmetro (D-02). |
| Saldo insuficiente | `Accounts.InsufficientBalance` | O pedido passa do disponível. |

Saldo, reservado, disponível e pendente têm a definição acima. O **saldo** fica guardado na `Account`. O **reservado** e o **disponível** são calculados na própria `Account` a partir das reservas abertas. O **pendente** é calculado só na consulta (D-16, D-18). Ver a seção "Como o saldo funciona".

## Histórias

1. **Maria paga alguém em outro banco.** O banco reserva o valor na conta da Maria. Quando o pagamento se confirma, a reserva vira débito. Se o pagamento falha, a reserva é liberada e o disponível volta ao que era.
2. **Saldo insuficiente.** Maria tem R$ 100 e pede uma reserva de R$ 150. O banco recusa. Saldo e disponível continuam em R$ 100.
3. **Pagamento parado.** A reserva da Maria não é confirmada nem liberada. No vencimento, o banco a libera sozinho.
4. **Uma empresa recebe de outro banco.** O crédito chega primeiro como pendente, e a empresa ainda não pode usá-lo. Quando é confirmado, o saldo aumenta. Se for desfeito, o saldo nunca mudou.
5. **Maria paga João, que também é cliente do banco.** O valor sai da conta da Maria e entra na do João de uma vez, sem reserva. As duas movimentações apontam para a mesma transferência.
6. **Pedido repetido.** O mesmo pedido de reserva chega duas vezes com o mesmo identificador de conciliação. A segunda chamada devolve a reserva já criada e não reserva de novo.
7. **Conta bloqueada.** A conta do João está bloqueada. Um crédito novo para ela é recusado.
8. **Cliente abre conta.** Cadastra-se com CPF e nome e abre a conta. Recebe agência, número e uma conta ativa com saldo zero.
9. **Cliente pede para fechar a conta.** Ainda há uma reserva aberta. A conta passa a recusar operações novas, e só é encerrada quando a reserva se resolve e o saldo é zerado.

## Regras

Teste: **Dom** = `Domain.UnitTests`, **App** = `Application.UnitTests`, **Int** = `IntegrationTests` com PostgreSQL. Todas as regras abaixo entram no M1, salvo indicação.

Os códigos de erro seguem o padrão do repositório: nome da entidade no plural (`Moneys.*`, `Documents.*`, `Accounts.*`, `Customers.*`, `Reservations.*`, `PendingCredits.*`, `Transfers.*`, `AccountNumbers.*`).

### Dinheiro (KAN-14)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-01 | Um `Money` com mais de 2 casas decimais não é criado. | `Moneys.InvalidScale` | Dom |
| RN-02 | Um `Money` negativo não é criado. | `Moneys.NegativeAmount` | Dom |
| RN-03 | Hoje só existe a moeda `Brl`. O `Money` recebe a moeda, e somar ou subtrair moedas diferentes seria recusado (`Moneys.ConcurrentCurrencies`), mas esse caminho só é testável quando houver uma segunda moeda. | `Moneys.ConcurrentCurrencies` | Dom (parcial) |
| RN-04 | Somar dois `Money` dá a soma exata dos valores. | n/a | Dom |
| RN-05 | Subtrair um valor maior falha. Subtrair um valor igual dá zero. | `Moneys.NegativeAmount` | Dom |
| RN-06 | Todo valor de operação (movimentação, reserva, transferência) é maior que zero. | `AccountMovements.NonPositiveAmount`, `Reservations.NonPositiveAmount` | Dom |

### Cliente e abertura da conta (KAN-14)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-07 | Abrir conta exige um cliente existente. | `Accounts.CustomerNotFound` | App |
| RN-75 | Cadastrar cliente exige documento válido. | `Documents.InvalidFormat` | Dom |
| RN-76 | Cadastrar cliente exige nome não vazio depois de remover espaços. | `Customers.NameRequired` | Dom |
| RN-77 | O nome do cliente tem no máximo 120 caracteres, depois de remover espaços. | `Customers.NameTooLong` | Dom |
| RN-78 | Não existem dois clientes com o mesmo documento. | `Customers.AlreadyExists` (Conflict) | App, Int |
| RN-79 | Cliente com CNPJ exige nome fantasia não vazio. | `Customers.TradingNameRequired` | Dom |
| RN-80 | Cliente com CPF não pode ter nome fantasia. Nome fantasia só com espaços é guardado como vazio (`null`). | `Customers.InvalidTradingName` | Dom |
| RN-81 | O nome fantasia tem no máximo 120 caracteres, depois de remover espaços. | `Customers.TradingNameTooLong` | Dom |
| RN-82 | O cliente nasce `Active`. Inativar um cliente ativo registra a data e o evento. Inativar um inativo é recusado. | `Customers.AlreadyInactive` (Conflict) | Dom |
| RN-83 | Reativar um cliente inativo volta a `Active` e limpa a data de inativação. Reativar um ativo é recusado. | `Customers.InvalidStatus` | Dom |
| RN-84 | Só cliente `Active` abre conta. | `Customers.NotActive` | Dom |
| RN-10 | A conta nova nasce `Active`, com saldo zero, nada reservado, nada pendente, tipo `Payment`, agência `0001` e `OpenedAtUtc` igual ao instante informado. | n/a | Dom |
| RN-11 | O número da conta tem 8 dígitos mais um dígito verificador módulo 11. Cálculo (decisão de projeto, I): cada dígito da sequência é multiplicado por um peso de 9 a 2, da esquerda para a direita; o dígito é `11 − (soma mod 11)`, e 10 ou 11 viram 0. Número com dígito errado é recusado. | `AccountNumbers.InvalidCheckDigit` | Dom |
| RN-85 | A sequência do número tem exatamente 8 caracteres, todos dígitos de 0 a 9. | `AccountNumbers.InvalidSequence` | Dom |
| RN-86 | Ao criar o número de uma conta nova, o valor da sequência fica entre 1 e 99.999.999, o que cabe em 8 dígitos. Fora disso é recusado. | `AccountNumbers.SequenceOutOfRange` | Dom |
| RN-12 | Não existem duas contas com o mesmo número (sequência e índice único). | n/a | Int (KAN-21) |
| RN-13 | Um cliente tem no máximo uma conta de cada tipo (P-04). | `Accounts.AlreadyExists` (Conflict) | App, Int |

### Saldo e movimentações (KAN-14 e a nova tarefa Movimentações)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-14 | Disponível é saldo menos reservado e nunca fica negativo depois de qualquer operação. Um débito direto (`Debit`) é conferido contra o **disponível**, não contra o saldo, para não gastar dinheiro reservado. Confirmar uma reserva debita o valor da própria reserva, que já está dentro do reservado. | `Accounts.InsufficientBalance` | Dom |
| RN-15 | Crédito pendente não altera o saldo nem o disponível. | n/a | Dom |
| RN-16 | Toda alteração de saldo gera exatamente uma movimentação, com valor maior que zero, tipo (`Credit` ou `Debit`), saldo resultante (`BalanceAfter`) e identificador de conciliação. | n/a | Dom |
| RN-17 | O saldo da conta é igual à soma dos créditos menos a soma dos débitos das suas movimentações. | n/a | Int (invariante) |
| RN-18 | Uma movimentação nunca é alterada nem excluída. A correção é uma movimentação contrária apontando a original. A movimentação contrária em si fica fora do M1. | n/a | Int |
| RN-87 | O identificador de conciliação é um VO: tem os espaços das pontas removidos, não pode ser vazio e tem no máximo 64 caracteres, contados depois de remover os espaços (P-05). Toda movimentação e toda operação o recebem já validado. | `ReconciliationIdentifiers.Required`, `ReconciliationIdentifiers.TooLong` | Dom |

### Reserva (KAN-18)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-20 | Reservar valor menor ou igual ao disponível cria uma reserva `Open`, aumenta o reservado e não altera o saldo. | n/a | Dom |
| RN-21 | Reservar acima do disponível falha e a conta fica igual. | `Accounts.InsufficientBalance` | Dom |
| RN-22 | A reserva exige um identificador de conciliação válido (RN-87). | `ReconciliationIdentifiers.Required`, `ReconciliationIdentifiers.TooLong` | Dom |
| RN-23 | Confirmar uma reserva `Open` reduz saldo e reservado pelo valor dela, gera uma movimentação de débito e a deixa `Confirmed`. | n/a | Dom |
| RN-24 | Liberar uma reserva `Open` reduz o reservado, mantém o saldo, não gera movimentação e a deixa `Released`. | n/a | Dom |
| RN-25 | Confirmar uma reserva já `Confirmed` devolve sucesso sem novo efeito. Liberar uma já `Released` também. | n/a | Dom |
| RN-26 | Confirmar uma reserva `Released` falha. Liberar uma `Confirmed` falha. | `Reservations.AlreadyReleased`, `Reservations.AlreadyConfirmed` (Conflict) | Dom |
| RN-27 | Confirmar ou liberar um identificador de conciliação sem reserva falha. | `Reservations.NotFound` | Dom, App |
| RN-28 | A confirmação é sempre do valor total da reserva. Não existe confirmação parcial. | n/a | Dom |
| RN-29 | Toda reserva tem vencimento. Sem vencimento informado, vale o padrão da configuração. Vencimento no passado falha. | `Reservations.InvalidExpiration` | Dom |
| RN-30 | Uma reserva `Open` com vencimento passado é liberada pelo job, como na RN-24. Enquanto o job não roda, ela ainda pode ser confirmada. | n/a | Dom, Int |

### Crédito pendente (KAN-19) — adiado (D-19)

> **Não será construído agora.** Não há, no acervo do Pix, regra que exija crédito provisório ao recebedor, e a liquidação no SPI é imediata. As regras abaixo ficam registradas para o caso de surgir um fluxo que as exija (por exemplo, compensação). Enquanto isso, o dinheiro entra pelo `Credit` (P-07).

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-35 | Registrar um crédito pendente cria um `PendingCredit` `Pending`, aumenta o pendente e não altera saldo nem disponível. | n/a | Dom |
| RN-36 | Confirmar um crédito `Pending` aumenta o saldo, reduz o pendente, gera uma movimentação de crédito e o deixa `Confirmed`. | n/a | Dom |
| RN-37 | Desfazer um crédito `Pending` reduz o pendente, não altera o saldo, não gera movimentação e o deixa `Reversed`. | n/a | Dom |
| RN-38 | Repetir a confirmação de um `Confirmed`, ou o desfazer de um `Reversed`, devolve sucesso sem novo efeito. Confirmar um `Reversed` ou desfazer um `Confirmed` falha. | `PendingCredits.AlreadyReversed`, `PendingCredits.AlreadyConfirmed` (Conflict) | Dom |
| RN-39 | Identificador de conciliação sem crédito pendente falha. | `PendingCredits.NotFound` | Dom, App |
| RN-40 | O valor pendente não pode ser reservado, debitado nem transferido (decorre de RN-14 e RN-15). | n/a | Dom |

### Transferência interna (nova tarefa)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-45 | Transferir debita a origem, credita o destino, gera duas movimentações com o mesmo identificador de conciliação da transferência e grava tudo numa transação só. | n/a | Dom, Int |
| RN-46 | Origem e destino são contas diferentes. | `Transfers.SameAccount` | Dom |
| RN-47 | Transferir acima do disponível da origem falha e nenhuma das duas contas muda. | `Accounts.InsufficientBalance` | Dom |
| RN-48 | A soma dos saldos das duas contas é a mesma antes e depois da transferência. | n/a | Dom |
| RN-49 | A transferência não usa reserva. | n/a | Dom |

### Situação da conta (nova tarefa)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-50 | Conta em `AwaitingBlock` ou `Blocked` recusa **operação nova** (`Credit`, `Debit`, reserva nova, crédito pendente novo e transferência), como origem e como destino. Toda operação nova exige conta `Active`. | `Accounts.Blocked` | Dom |
| RN-51 | Conta em `AwaitingClosing` ou `Closed` recusa os mesmos movimentos novos. | `Accounts.Closed` | Dom |
| RN-52 | Em `AwaitingBlock` e `AwaitingClosing`, confirmar ou liberar reserva aberta e confirmar ou desfazer crédito pendente continuam permitidos, porque concluem operações já aceitas. Essas **operações de conclusão** não exigem `Active`. Em `Blocked` e `Closed` não há nada aberto. | n/a | Dom |
| RN-53 | Pedir bloqueio só vale em conta `Active` e a leva a `AwaitingBlock`. Desbloquear só vale em `Blocked` ou `AwaitingBlock` e a leva a `Active`. | `Accounts.InvalidStatusTransition` | Dom |
| RN-54 | Concluir o bloqueio exige nenhuma reserva aberta (e nenhum crédito pendente, quando existir, D-19). A conta passa a `Blocked`. | `Accounts.HasOpenReservations`, `Accounts.HasPendingCredits` | Dom |
| RN-55 | Pedir encerramento vale em conta `Active` ou `Blocked` e a leva a `AwaitingClosing`. | `Accounts.InvalidStatusTransition` | Dom |
| RN-56 | Concluir o encerramento exige saldo zero e nenhuma reserva aberta (e nenhum crédito pendente, quando existir, D-19). A conta passa a `Closed`. | `Accounts.HasBalance`, `Accounts.HasOpenReservations`, `Accounts.HasPendingCredits` | Dom |
| RN-57 | Conta `Closed` não volta a nenhuma outra situação. | `Accounts.InvalidStatusTransition` | Dom |

### Consulta (KAN-20)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-60 | Consultar a conta por agência e número, ou pelo Id, devolve Id, agência, número, tipo, `CustomerId`, documento e nome do cliente, data de abertura, situação e se aceita crédito (só quando `Active`). Não devolve saldo. | n/a | App |
| RN-61 | Conta inexistente gera erro de não encontrado. | `Accounts.NotFound` | App |
| RN-62 | Verificar titularidade com documento diferente do documento do cliente da conta falha. | `Accounts.CustomerMismatch` | App |
| RN-63 | Consultar o saldo devolve saldo, reservado, disponível e pendente. | n/a | App |

### Idempotência e concorrência (KAN-20 e KAN-21)

| RN | Regra | Erro | Teste |
|---|---|---|---|
| RN-70 | Repetir uma operação com a mesma conta, operação, identificador de conciliação e valor devolve o resultado original sem novo efeito. | n/a | App, Int |
| RN-71 | Repetir a mesma conta, operação e identificador de conciliação com outro valor ou outro destino falha. | `Accounts.ReconciliationIdentifierConflict` (Conflict) | Dom, App |
| RN-72 | Identificadores de conciliação são únicos por conta e por tipo de operação (índice único). | n/a | Int |
| RN-73 | Duas operações concorrentes na mesma conta nunca deixam o disponível negativo. A perdedora falha por versão e é reexecutada. | n/a | Int (PostgreSQL) |

## Como o saldo funciona

Esta seção explica o mecanismo. As duas escolhas que estavam abertas foram decididas (P-08: saldo guardado, opção B; P-09: reserva como entidade filha). Ver D-16, D-17 e D-18.

### Os números de uma conta

| Número | O que é | Muda quando |
|---|---|---|
| **Saldo** | Dinheiro efetivado. É a soma dos créditos menos a soma dos débitos das movimentações. | Confirmar reserva (cai), confirmar crédito (sobe), transferência. |
| **Reservado** | Soma das reservas abertas. | Reservar (sobe), confirmar ou liberar reserva (cai). |
| **Disponível** | Saldo menos reservado. É o que a conta pode gastar agora. | Sempre que saldo ou reservado mudam. |
| **Pendente** | Soma dos créditos pendentes abertos. Não entra em nenhum dos outros. | Registrar crédito (sobe), confirmar ou desfazer (cai). |

Só o **saldo** tem movimentação. Reserva e crédito pendente são promessas, e só viram movimentação quando confirmadas.

### Exemplo

Maria abre a conta, recebe R$ 100 e depois paga R$ 30 a alguém.

| Passo | Operação | Saldo | Reservado | Disponível | Pendente | Movimentação |
|---|---|---|---|---|---|---|
| 1 | Conta aberta | 0 | 0 | 0 | 0 | nenhum |
| 2 | Registra crédito pendente de 100 (ref. A) | 0 | 0 | 0 | 100 | nenhum |
| 3 | Confirma o crédito A | 100 | 0 | 100 | 0 | crédito de 100 |
| 4 | Reserva 30 (ref. B) | 100 | 30 | 70 | 0 | nenhum |
| 5 | Tenta reservar 80 (ref. C) | 100 | 30 | 70 | 0 | recusada: passa do disponível |
| 6a | Confirma a reserva B | 70 | 0 | 70 | 0 | débito de 30 |
| 6b | (ou) libera a reserva B | 100 | 0 | 100 | 0 | nenhum |

Regra de ouro: **disponível nunca fica negativo**, e **saldo = soma das movimentações** em qualquer momento.

### Escolha 1: o que fica gravado na conta (P-08, decidida: opção B)

| Opção | O que a conta guarda | Prós | Contras |
|---|---|---|---|
| **A** | Os três valores: saldo, reservado e pendente | Leitura imediata. Disponível é uma subtração. | Três números para manter coerentes com os itens abertos. Mais invariantes a testar. |
| **B** (recomendada) | Só o saldo. Reservado e pendente são somados a partir dos itens abertos | Uma única fonte da verdade para cada número. Não existe contador que possa divergir. | A conta precisa carregar as reservas abertas para decidir. Para o pendente, basta uma consulta de soma quando a tela pedir. |

Recomendo **B**: as reservas abertas são poucas (cada uma dura minutos, ou 24 h no máximo) e a decisão de reservar já precisa olhá-las. O saldo continua gravado na conta, e um teste garante que ele bate com a soma das movimentações.

### Escolha 2: o que é a reserva (P-09, decidida: entidade filha)

| Opção | O que é | Veredito |
|---|---|---|
| **Entidade filha** da conta (recomendada) | Tem identidade (identificador de conciliação), estado (`Open`, `Confirmed`, `Released`), valor e vencimento. Vive dentro do agregado `Account`. | Cabe: a reserva tem ciclo de vida e a regra "disponível >= 0" envolve a conta e as reservas juntas. |
| **Value object** | Valor sem identidade, substituído ao mudar. | Não cabe: a reserva muda de estado ao longo do tempo e precisa ser achada pelo identificador de conciliação. |
| **Agregado próprio** | Reserva independente, referenciando a conta por Id. | Descartado: duas reservas simultâneas poderiam passar do disponível, porque nenhuma enxerga a outra. |

Campos propostos da `Reservation`: `Id`, `AccountId`, `ReconciliationIdentifier` (único por conta), `Amount`, `Status`, `ExpiresAtUtc`, `CreatedAtUtc`, `ResolvedAtUtc`. O crédito pendente segue o mesmo desenho (`PendingCredit`, entidade filha).

A conta carrega só as reservas `Open`. Para repetir uma confirmação já feita, a reserva é buscada pelo identificador de conciliação, incluindo as já resolvidas.

## Estados e transições

### Conta

```mermaid
stateDiagram-v2
    [*] --> Active: Open
    Active --> AwaitingBlock: RequestBlock
    AwaitingBlock --> Blocked: CompleteBlock [nada aberto]
    AwaitingBlock --> Active: Unblock (cancela o bloqueio)
    Blocked --> Active: Unblock
    Active --> AwaitingClosing: RequestClosing
    Blocked --> AwaitingClosing: RequestClosing
    AwaitingClosing --> Closed: CompleteClosing [saldo 0, nada aberto]
    Closed --> [*]
```

### Reserva

```mermaid
stateDiagram-v2
    [*] --> Open: Reserve [valor <= disponível]
    Open --> Confirmed: ConfirmReservation (débito + movimentação)
    Open --> Released: ReleaseReservation
    Open --> Released: vencimento (job)
    Confirmed --> [*]
    Released --> [*]
```

### Crédito pendente

```mermaid
stateDiagram-v2
    [*] --> Pending: RegisterPendingCredit
    Pending --> Confirmed: ConfirmPendingCredit (crédito + movimentação)
    Pending --> Reversed: ReversePendingCredit
    Confirmed --> [*]
    Reversed --> [*]
```

### Efeito de cada transição

| Transição | Saldo | Reservado | Pendente | Movimentação |
|---|---|---|---|---|
| Reservar | igual | + valor | igual | nenhum |
| Confirmar reserva | - valor | - valor | igual | débito |
| Liberar reserva | igual | - valor | igual | nenhum |
| Registrar crédito pendente | igual | igual | + valor | nenhum |
| Confirmar crédito | + valor | igual | - valor | crédito |
| Desfazer crédito | igual | igual | - valor | nenhum |
| Transferir (origem) | - valor | igual | igual | débito |
| Transferir (destino) | + valor | igual | igual | crédito |

## Decisões

Cada uma tem problema, escolha, alternativa descartada e motivo. Todas aguardam o seu aceite.

- **D-01 Cliente.** Problema: onde ficam os dados do dono da conta? **Escolha (sua):** entidade `Customer` própria, com documento, nome, nome fantasia (empresa) e endereço, dentro do Accounts por enquanto. A `Account` guarda só o `CustomerId`. Quando existir um módulo Customers, a entidade é extraída para ele. `PublicId` sai de `Account.cs`. **Descartado:** `Holder` como value object dentro da conta, porque o cliente tem vida própria (outras contas, outros produtos) e não deve nascer preso a uma conta. **Consequência:** a consulta da conta passa a juntar conta e cliente dentro do mesmo módulo, e a KAN-14 pode ser dividida (cliente e conta).
- **D-02 Moeda.** Problema: o caminho "moedas diferentes" não é alcançável, então não dá para testá-lo pelos métodos públicos. **Escolha:** `Money` sempre em reais, recebendo a moeda como parâmetro (`Money.Create(amount, currency)`), e `Currency` só tem `Brl`. `Moneys.ConcurrentCurrencies` continua. `decimal` com escala 2, coluna `numeric(19,2)`. **Decidido por você:** manter o parâmetro, para o `Money` já estar pronto para outra moeda. **Consequência:** o caminho de moedas diferentes não tem teste enquanto houver uma só moeda. **Descartado:** `Currency` fixa e sem parâmetro.
- **D-03 Um cliente por conta.** **Descartado:** conta conjunta. Exige vários clientes por conta, regra de titular principal e consulta por qualquer um, e nenhuma história do M1 precisa disso.
- **D-04 Identificação.** **Escolha:** `Id` (GUID) é o identificador estável entre módulos. Agência (`Agency`), número e tipo são do Accounts e podem mudar no futuro sem quebrar referências. **Descartado:** outros módulos guardarem agência e número como chave.
- **D-05 Agregado.** **Escolha:** uma `Account` só, contendo reservas e créditos pendentes, porque a regra "disponível >= 0" exige consistência transacional. A conta é carregada só com os itens abertos. `ReservedBalance` e `PendingCreditAmount` saem dos itens abertos, e só `Balance` fica gravado. **Descartado:** reserva como agregado próprio, porque a checagem de disponível ficaria sujeita a corrida.
- **D-06 Movimentações: filhas da conta, só de inserção, nunca carregadas.** **Escolha (sua):** `AccountMovement` é entidade filha do agregado `Account`, em tabela só de inserção, gravada na mesma transação. A `Account` tem uma lista privada que **chega vazia** ao ser carregada. `Account.Credit` e `Account.Debit` mudam o saldo e criam a movimentação juntos, com o saldo resultante, e o EF insere só as novas. Nenhum handler de comando faz `Include` dessa lista, e o extrato é lido direto da tabela, paginado e sem rastreamento. A conta decide só com o `Balance` guardado, então nunca precisa das movimentações antigas. `Credit` e `Debit` são públicos por enquanto e devem virar `internal` dentro de um serviço de domínio. **Descartado:** movimentação fora do agregado, porque um handler poderia esquecer de gravá-la, e saldo calculado pela soma das movimentações, porque cada leitura percorreria o histórico inteiro.
- **D-07 Exceção à regra de `deleted` e `version`.** **Escolha:** `accounts` tem `version` e `deleted`. `reservations` tem `version` e `updated_at_utc` (muda de estado, e uma confirmação e uma liberação simultâneas não podem passar as duas), mas não `deleted`. `account_movements` não tem nenhum dos dois (é imutável). `pending_credits` seguiria a `reservations`, quando existir (D-19). O `Version` e o `UpdatedAtUtc` são repetidos em `Account`, `Customer` e `Reservation`; extrair para uma classe base intermediária (e não para o `Entity`, que também serve à `AccountMovement` e ao módulo `Example`) está em estudo. **Descartado:** colunas que nunca mudam, porque enganam quem lê. **Contraria a regra geral do repositório e precisa do seu aceite (P-06).**
- **D-08 Idempotência sem tabela própria.** **Escolha:** índice único em `reservations(account_id, reconciliation_identifier)`, `pending_credits(account_id, reconciliation_identifier)` e `account_movements(account_id, operation, reconciliation_identifier)`. A repetição é detectada comparando o valor gravado. Confirmar e liberar são idempotentes pela máquina de estados. Comandos identificam reserva e crédito por `(accountId, reconciliationIdentifier)`, nunca por Id interno. **Descartado:** tabela genérica de idempotência com hash do pedido, porque duplica o que os índices garantem.
- **D-09 Crédito pendente não toca a reserva.** **Escolha:** o pendente fica fora do disponível e não pode ser reservado nem transferido até ser confirmado. **Descartado:** reservar sobre o pendente, porque criaria débito sem lastro se o crédito fosse desfeito.
- **D-19 Crédito pendente adiado.** Problema: o `PendingCredit` entrou no plano como atalho para pôr dinheiro numa conta de teste (P-07), e a única base era a linha "crédito provisório ao recebedor" da Fundamentação, não confirmada no acervo do Pix. **Escolha:** não construir agora. O `Credit` já cobre o recebimento (crédito direto depois da liquidação) e a demonstração. `RN-35` a `RN-40`, D-09 e os estados do crédito pendente ficam registrados, sem implementação. **Reabrir se:** o acervo ou o `pix-spi-regras` mostrar um fluxo que precise de crédito não definitivo. **Consequência:** `HasPendingCredits`, `PendingCreditAmount` e a checagem de créditos pendentes na conclusão de bloqueio e encerramento não existem por enquanto.
- **D-10 Vencimento da reserva.** **Escolha:** prazo padrão de 24 h, lido de `modules.accounts.json` (`Reservations:DefaultExpiration`), e quem chama pode informar um menor. Um job Quartz (`ExpireReservationsJob`, `IntervalJob`, a cada 1 minuto) libera as reservas `Open` vencidas, em lotes e de forma idempotente. A confirmação olha só o status, não o relógio. **Descartado:** o domínio recusar a confirmação depois do vencimento, porque criaria débito perdido se o pagamento já tivesse acontecido fora.
- **D-11 Transferência interna.** **Escolha:** o Accounts é o dono. Serviço de domínio `InternalTransfer` sobre duas contas, comando `TransferBetweenAccounts` na Application e operação exposta no `IAccountsApi`. As contas são carregadas em ordem crescente de `Id`. **Descartado:** quem chama montar a operação com reserva e confirmação de um lado e crédito do outro, porque seriam duas transações e o total não seria conservado.
- **D-12 Bloqueio total, sem retenção.** **Escolha:** `Blocked` barra movimentos novos nos dois sentidos (RN-50, RN-52). Reter parte do saldo por ordem externa é outro conceito (não vence, não é confirmado, acumula créditos futuros e só se libera por decisão externa) e não reaproveita a `Reservation`. Fica fora do M1.
- **D-13 Abertura de conta.** **Escolha:** `Account.Open(customerId, number, openedAtUtc)` recebe o número já pronto e o instante em UTC vindo de `IDateTimeProvider`. O número vem de `AccountNumber.Create(sequence)`, onde `sequence` é o próximo valor de uma sequência do PostgreSQL pedido pela Application. O domínio continua puro e não sabe de onde o valor vem. **No código**, `Account.Open` recebe o próprio `Customer` (e não só o `CustomerId`) para conferir que o cliente está ativo (RN-84). **Em aberto:** a implementação da sequência (valor inicial, abstração na Application, migration), que fica para a KAN-21.
- **D-14 Contrato público (`IAccountsApi`).** `RegisterCustomer(document, name)`, `OpenAccount(customerId)`, `GetAccount(id)`, `FindAccount(agency, number)`, `VerifyCustomer(id, document)`, `GetBalance(id)`, `Reserve(id, reconciliationIdentifier, amount, expiresAt?)`, `ConfirmReservation(id, reconciliationIdentifier)`, `ReleaseReservation(id, reconciliationIdentifier)`, `RegisterPendingCredit(id, reconciliationIdentifier, amount)`, `ConfirmPendingCredit(id, reconciliationIdentifier)`, `ReversePendingCredit(id, reconciliationIdentifier)` e `Transfer(fromId, toId, reconciliationIdentifier, amount)`. Todos devolvem `Result`. Valores passam como `decimal`, porque cada módulo tem o seu `Money`.

- **D-15 Situações com estados intermediários.** Problema: bloquear e encerrar não são instantâneos. Uma conta com reserva aberta não pode "ficar bloqueada" sem deixar a operação em andamento no ar, e uma conta com saldo não pode ser encerrada na hora. **Escolha (sua):** estados de processamento. `AwaitingBlock` e `AwaitingClosing` já recusam operações novas, mas deixam concluir o que está aberto. A conclusão (`CompleteBlock`, `CompleteClosing`) só acontece quando nada está aberto (e, no encerramento, o saldo é zero). **Descartado:** bloquear e encerrar direto, porque cortaria operações já aceitas ou deixaria o saldo preso. **Resolve a P-03.** Quem dispara a conclusão está em aberto (P-10).
- **D-16 Saldo (decidido).** Opção B: a `Account` guarda só o saldo (`Balance`), e o reservado e o pendente saem dos itens abertos. Cada mudança de saldo gera uma movimentação com `BalanceAfter`. Concorrência por `Version` (RN-73). Ver "Como o saldo funciona" e D-06.
- **D-17 Reserva (decidido).** Entidade filha do agregado `Account`, de nome `Reservation` (o nome `Hold` foi descartado por não ser claro), ver "Como o saldo funciona". O crédito pendente (`PendingCredit`) segue o mesmo desenho.
- **D-18 Sem VO dos quatro saldos.** Problema: o saldo, o reservado, o disponível e o pendente andam juntos, e surgiu a ideia de agrupá-los num value object. **Escolha:** não há VO de domínio. O `Balance` (`Money`) é guardado. `ReservedBalance` e `AvailableBalance` são propriedades calculadas da `Account`, a partir das reservas abertas que ela carrega. O pendente fica fora do agregado, porque nenhuma decisão o usa (RN-15). A consulta de saldo (RN-63) devolve os quatro números numa resposta de consulta da Application, projetada direto do banco. **Descartado:** VO guardado, porque volta à opção A (valores que podem divergir dos itens abertos), e VO calculado, porque a regra RN-14 já é imposta na operação e o agrupamento serve só para leitura. **Risco:** um handler que não carregue as reservas abertas superestima o disponível. A Application precisa de uma forma única de carregar a conta com os itens abertos, coberta por teste de integração.

## Estrutura do código (Domain)

```
Aegon.Modules.Accounts.Domain/
  Common/        Money, Currency, Document, DocumentType, ReconciliationIdentifier (+ erros)
  Customers/     Customer, Address, CustomerStatus, CustomerConstants, CustomerErrors, Events/
  Accounts/
    Account, AccountErrors, AccountStatus, AccountType, AccountNumber (VO), AccountNumberErrors
    Events/           AccountOpened, AccountBlockRequested, AccountBlocked, AccountUnblocked, AccountClosingRequested, AccountClosed
    Movements/        AccountMovement, AccountMovementType, AccountMovementErrors, Events/ (AccountMovementCreated)
    Reservations/     Reservation, ReservationStatus, ReservationErrors, Events/ (ReservationCreated)
```

- A `Account` é a raiz. `AccountMovement` e `Reservation` são filhas, criadas e alteradas só por ela (fábricas e métodos `internal`).
- As listas de filhas são **privadas** e chegam vazias do banco. Os handlers carregam só o necessário: a conta, as reservas `Open` e a reserva do identificador pedido (D-05, D-06).
- `ReservedBalance` e `AvailableBalance` são calculados a partir das reservas **carregadas** (D-18). O disponível nunca pode ficar negativo; se ficar, é bug de consistência e a propriedade lança exceção em vez de esconder.
- Operações novas (`Credit`, `Debit`, `Reserve`) exigem `Active` (`ValidateIfCanStartOperation`). Operações de conclusão (`ConfirmReservation`, `ReleaseReservation`, `ReleaseExpiredReservations`) valem em `Active`, `AwaitingBlock` e `AwaitingClosing` (`ValidateIfCanCompleteOperation`).
- `Reserve`, `ReleaseReservation` e `ReleaseExpiredReservations` atualizam `UpdatedAtUtc` mesmo sem mudar o saldo, para a linha da conta mudar e a concorrência otimista detectar conflito (RN-73).

### Eventos de domínio

| Evento | Quando | Consumidor hoje |
|---|---|---|
| `AccountOpenedDomainEvent` | `Account.Open` | nenhum |
| `AccountMovementCreatedDomainEvent` | cada movimentação criada | nenhum |
| `ReservationCreatedDomainEvent` | `Reservation.Create` | nenhum |
| `CustomerCreated`, `CustomerInactivated`, `CustomerReactivated` | ciclo do cliente | nenhum |

## Fora do escopo

- **Retenção de valor por ordem externa:** conceito próprio (D-12). Entra numa tarefa futura.
- **Conta pós-paga, limite e fatura:** o M1 é só pré-pago.
- **Limites de valor por conta ou período:** política do banco, sem história no M1.
- **Extrato paginado:** as movimentações já guardam o necessário. A consulta fica para depois.
- **Movimentação contrária (estorno de movimentação efetivada):** no M1 só se desfaz crédito pendente.
- **Conta conjunta, representante legal e responsável por incapaz.**
- **Prazo máximo do encerramento e encerramento forçado por documento irregular.** O estado `AwaitingClosing` existe, mas sem prazo.
- **Módulo Customers separado e cadastro completo do cliente (KYC, atualização cadastral, validação do endereço).** O `Customer` fica no Accounts com documento, nome, nome fantasia e endereço (sem validação de formato).
- **Mudança de agência ou número.**
- **Confirmação parcial de reserva.**
- **Endpoints HTTP de bloquear, desbloquear e encerrar:** no M1 só existem os comandos.
- **Conciliação da soma dos saldos com os recursos segregados:** é conciliação contábil, fora da entidade.

## Perguntas em aberto

- ~~**P-01:** nome do cliente com 120 ou 140 caracteres?~~ **Resolvida:** 120, o menor, que cabe nos dois limites (nome e nome fantasia).
- **P-02:** o prazo padrão de 24 h da reserva é adequado ao tempo máximo de um pagamento em andamento?
- **P-03:** resolvida pelos estados intermediários (D-15): em `AwaitingBlock` e `AwaitingClosing` concluir o que já foi aceito é permitido, e em `Blocked` não há nada aberto. Confirme.
- **P-04:** a regra de uma conta por cliente e tipo (RN-13) se mantém quando existirem outros tipos de conta?
- **P-05:** qual o tamanho máximo do identificador de conciliação? 64 é provisório.
- **P-06:** aceita a exceção de `deleted` e `version` para as tabelas filhas e de movimentações (D-07)?
- ~~**P-08:** como guardar o saldo?~~ **Resolvida:** opção B (só o saldo gravado), ver D-16.
- ~~**P-09:** a reserva como entidade filha do agregado?~~ **Resolvida:** entidade filha, de nome `Reservation` (D-17).
- **P-10:** quem conclui o bloqueio e o encerramento? Um job que varre contas em `Awaiting*`, ou um handler que reage quando a última reserva ou crédito se resolve? Um crédito pendente que nunca se resolve trava o `AwaitingBlock`: precisa de prazo?
- **P-11:** pedir bloqueio durante `AwaitingClosing` é recusado (`Accounts.InvalidStatusTransition`), como está no código. **Cancelar o encerramento** (`AwaitingClosing` volta à situação de origem) ficou para depois. Quando entrar, a conta precisa lembrar de onde veio o pedido: se estava `Blocked`, voltar para `Active` desbloquearia a conta sem ninguém pedir.
- **P-07:** como colocar dinheiro numa conta para teste e demonstração? O crédito pendente foi adiado (D-19), então o caminho é o `Credit` direto. Falta decidir como expô-lo (comando interno, seed de desenvolvimento ou o recebimento de Pix).

## Mudanças nas tarefas do Jira

| Tarefa | Regras e decisões |
|---|---|
| KAN-14 | RN-01 a RN-07, RN-10, RN-11, RN-14, RN-15, RN-75 a RN-86, D-01, D-02, D-04, D-13. `Customer`, `Account.Open`, corrigir `Account.cs`. O `Money` mantém o parâmetro de moeda (D-02). Sugestão: dividir em "Cliente" e "Conta". |
| KAN-18 | RN-20 a RN-30 (a parte de domínio da RN-30). |
| KAN-19 | RN-35 a RN-40. |
| KAN-20 | RN-13 (aplicação), RN-27, RN-39, RN-60 a RN-63, RN-70, RN-71 e o `IAccountsApi` completo (D-14). |
| KAN-21 | RN-12, RN-13 (índice), RN-17, RN-18, RN-72, RN-73, D-05, D-06, D-07, D-08 (tabelas, índices, `version`, sequência do número). |
| **Nova:** Movimentações | `AccountMovement`, `AccountMovementType`, `Account.Credit`/`Debit`, RN-06, RN-14, RN-16 a RN-18, teste de invariante. |
| **Nova:** Transferência interna | RN-45 a RN-49, D-11. |
| **Nova:** Situação da conta | RN-50 a RN-57, D-15 e os comandos RequestBlock, CompleteBlock, Unblock, RequestClosing e CompleteClosing. Depende da P-10. |
| **Nova:** Vencimento de reservas | Job Quartz, chamada de `JobExtensions.AddJobs` no `AccountsModule`, configuração `Reservations:DefaultExpiration`, RN-30 (integração). |
| **Opcional:** teste de vocabulário | Teste que varre nomes de tipos, membros e códigos de erro do Accounts procurando termos proibidos. Automatiza o critério do KAN-14. |
