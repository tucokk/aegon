## Projeto

O Aegon é um projeto de estudo que implementa um PSP (prestador de serviços de pagamento) participante direto do
arranjo Pix, seguindo a documentação oficial do Banco Central do Brasil (BCB) em `docs/bacen/`.

O objetivo principal do Aegon é implementar a estrutura necessária para simular comunicação real do arranjo Pix do BCB.
Como o ambiente de homologação do BCB é fechado para participantes oficiais do Pix, a comunicação com ele será mockada.

## Core Bancário

Para o Pix poder ser implementado, é necessário que exista um core bancário que permita creditar e debitar saldo de
uma conta de pessoa física ou pessoa jurídica. O módulo `Accounts` representa esse core bancário. Sua estrutura pode
ser alterada de acordo com o necessário.

## Mocks do BCB (Banco Central do Brasil)

A implementação real dos mocks está em aberto. Seguem abaixo algumas opções possíveis:
- Criação de um módulo com fins de simular o BCB
- Utilizar ferramentas pré-existentes para mocks, como o Wiremock
- Utilização de filas ou outros meios de comunicação assíncrona

## Atores
- **Pagador**: o cliente que envia o Pix
- **Recebedor**: o cliente que recebe
- **Banco**: nós, o PSP participante direto do SPI e do DICT
- **Outro PSP**: o PSP pagador ou recebedor do outro lado, conforme o caso
- **SPI**: infraestrutura de liquidação instantânea operada pelo BCB
- **DICT**: diretório que liga as chaves Pix às contas

## Milestones

Cada milestone possui uma tag identificadora e seus requisitos. Os requisitos representam os casos de uso que devem estar funcionais
para que uma milestone seja considerada como concluída.

Cada milestone é subdividida em **jornadas** com seus **requisitos**.

### MILE-01 - Pix por dados bancários

Meta: enviar e receber Pix informando banco, agência e conta.

Receber
- Conta apta a receber (ativa, cadastro completo)
- Localizar conta pelos dados: ISPB, agência, conta, tipo e documento
- Validar titularidade e responder aceite ou recusa com o motivo padronizado dentro do limite de tempo do SPI (40 s do pedido do pagador à liquidação; o recebedor responde em cerca de 1,4 s no percentil 50 e 2,3 s no 95)
- Creditar na hora e notificar o recebedor

Enviar
- Pagador informa o PSP (nome ou ISPB), agência, conta, tipo, se é a mesma titularidade e o documento do destinatário, o valor e uma mensagem de até 140 caracteres
- Mostrar o nome do recebedor antes da confirmação e permitir cancelar antes de concluir
- Gerar o identificador fim a fim (E2E) de 32 caracteres, prefixo E, no início do pedido, antes de qualquer consulta ao DICT
- Debitar e enviar a ordem assinada ao SPI
- Acompanhar a liquidação, estornar se for recusada e emitir comprovante com nome, documento e PSP de pagador e recebedor, valor, data e hora, descrição e E2E
- Decidir o tratamento de destino no mesmo ISPB (decisão de projeto, a regra de roteamento não consta no acervo)

Limites e risco
- Validar saldo, limites e risco antes de seguir
- Gestão de limites pelo cliente, com período diurno (06h-20h) e noturno (20h-06h): aumento em 24 a 48h e redução imediata
- Análise de fraude em transação suspeita por até 30 min (8h-20h em dias úteis) ou 60 min nos demais horários, com opção de cancelar para o cliente durante a análise

Comunicação com o SPI
- Assinar as mensagens e validar as recebidas contra os XSDs do catálogo
- Enviar e receber pelo canal primário, com stream de saída por long polling
- Tratar erros de validação e assinatura devolvidos pelo SPI (`admi.002`)

Segurança operacional
- Um pedido do cliente nunca gera duas ordens
- Em timeout ou resultado incerto, o banco reenvia a mesma mensagem (idempotência) e não debita nem credita duas vezes
- O mesmo crédito (mesmo E2E e mesmo conteúdo) recebido duas vezes recebe a mesma resposta já enviada, sem creditar de novo. Mesmo E2E com conteúdo diferente é erro

Liquidez e conciliação
- Conciliar entre o SPI, a conta PI e o livro interno (boa prática, sem periodicidade exigida pela documentação)
- Acompanhar o saldo da conta PI e acionar aporte antes de faltar
- Manter a lista de participantes do SPI atualizada

Regulatório
- Registrar, desde o primeiro Pix, os tempos e volumes por operação para os indicadores de nível de serviço (ANS) do SPI

### MILE-02 - Pix por chave

Meta: pagar e receber usando CPF, CNPJ, celular, e-mail ou chave aleatória (EVP).

Titular da chave
- Cadastrar, listar, excluir e atualizar chave
- Chave CPF/CNPJ só do próprio titular
- Celular e e-mail confirmados por código de posse
- Máximo de 5 chaves (PF) e 20 (PJ) por conta (a contagem de reivindicações em andamento deve ser confirmada no Manual do DICT)

Pagador
- Digitar a chave e ver o nome do titular e o banco antes de confirmar. O CPF aparece mascarado e o CNPJ inteiro
- Consultar o DICT com o E2E que será usado na ordem, para o crédito de ficha valer
- Concluir pela mesma liquidação da `MILE-01`

PSP doador
- Avisar o cliente quando outro banco reivindicar a chave dele
- Responder ao DICT em 7 dias
- Sem resposta em 7 dias, o banco doador confirma a reivindicação no DICT, remove a chave e avisa o cliente do período adicional de 7 dias, em que ele ainda pode cancelar
- Responder à portabilidade (mesmo titular) como PSP doador

Proteção do diretório
- Respeitar o limite de consulta ao DICT por usuário final e por participante
- Para PF, cerca de 100 fichas com reposição de 2 por minuto. Para PJ, cerca de 1.000 fichas com reposição de 20 por minuto. Consulta inválida custa mais (20 fichas contra 1)
- Detectar varredura com indicadores que o banco calibra: cerca de 7% de consultas não encontradas no participante, ou 20% por usuário com no mínimo 100 consultas em 24h
- Usar marcações de fraude do DICT na análise de risco

Manutenção
- Excluir chave de CPF/CNPJ irregular na Receita Federal e manter o nome conforme a Receita Federal
- Manter as chaves sincronizadas com o DICT

### MILE-03 - QR Code: gerar e pagar o estático

Meta: leitura, pagamento de QR Codes, geração de QR Code estático

Pagar
- Ler QR Code de qualquer banco e mostrar recebedor, valor e vencimento
- Pagar QR Code estático, com valor possivelmente em branco
- Pagar QR Code dinâmico de terceiros: buscar o payload, validar a assinatura e mostrar multa, juros e descontos já calculados

Receber
- Gerar QR Code estático para a própria chave, com ou sem valor, aceitando vários pagamentos
- Identificar de qual QR Code veio cada crédito

### MILE-04 - Devolução e Pix interno

Meta: devolver Pix e liquidar entre clientes do mesmo banco.

Devolução
- Devolução total ou parcial em até 90 dias, com soma menor ou igual ao valor original
- Identificador da devolução com prefixo D, referenciando o E2E original, de prefixo E
- Devolução por falha operacional do banco
- Receber devolução (somos o pagador original): creditar o cliente e vincular à transação original
- O pagador é notificado e vê o vínculo com a transação original

Pix interno
- Liquida no livro interno, fora do SPI, em até 40 s
- Mesmas regras de limites, devolução e comprovante
- Informar a transação ao BCB (`trck.002`) em até 30 dias
- Entra nos indicadores regulados

### MILE-05 - MED receptor (Recuperação de Valores)

Meta: responder a fraudes recebendo notificações de infração de outro banco.

Receber a infração
- Receber a notificação de infração aberta pelo banco do pagador
- Bloquear imediatamente o valor da transação (ou o saldo disponível, se menor) e notificar o cliente suspeito
- O bloqueio só cai ao rejeitar a notificação, concluir a devolução ou cancelar a Recuperação de Valores

Análise
- Analisar em até 7 dias e aceitar ou rejeitar com justificativa
- Rejeitar a notificação cancela as notificações das camadas seguintes

Aceite
- Se aceitar, o DICT marca a fraude automaticamente
- A devolução é pedida em seguida pelo DICT, limitada ao saldo bloqueado, e o banco informa o valor efetivamente devolvido
- Em transações subsequentes, debitar o cliente e enviar a ordem com finalidade de devolução
- Aplicar restrições à conta fraudadora (a regra deve ser confirmada na documentação)

### Próximos passos

- Agendamento
- MED pagador (abrir notificação de infração e recuperar valores)
- Pix Automático (ponta pagadora)
- Pix Automático (ponta recebedora)
- Reivindicação e portabilidade ativas
- Cobranças com QR Code dinâmico
- Escala

## Releases

A primeira release (`v0.0.1`) pode ser liberada quando as cinco primeiras milestones estiverem concluídas.

## Gerenciamento

O gerenciamento do desenvolvimento será realizado no [board do projeto do Jira](https://aegonbank.atlassian.net/jira/software/projects/KAN/boards/1).
