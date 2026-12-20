# Autenticação e identificação do cliente

Data: 19/12/2026

## Decisão

O cliente se autentica por **login e senha no Keycloak**, e a API do Aegon valida **JWT Bearer**. O vínculo entre a identidade do token e o cliente fica num **módulo `Users` novo**, que põe o `CustomerId` no token como claim. A titularidade da conta continua sendo checada no `Accounts`.

## Por quê

- O Regulamento exige mecanismos robustos de autenticação do pagador e manda rejeitar o Pix quando há problema na autenticação, mas não impõe um mecanismo (Resolução BCB nº 1, art. 89, I, e art. 38, IV). O único piso explícito é o ambiente logado com, no mínimo, login e senha para consultar o DICT (Manual Operacional do DICT 8.5, §13.2.1, p. 78).
- O PSP precisa garantir que o CPF/CNPJ enviado no `PI-PayerId` seja do cliente que vai pagar (mesma seção). A pacs.008 leva obrigatoriamente o nome, o CPF/CNPJ e a conta do pagador (catálogo 5.13.2, `pacs.008.spi.1.16`). Por isso a conta debitada tem de ser do cliente autenticado.
- O Keycloak cumpre o piso de login e senha, permite ligar 2FA depois sem código nosso e evita que o Aegon guarde senhas.
- As opções descartadas:
  - JWT emitido pela própria API: reimplementa hash de senha e refresh token, que não têm relação com o Pix.
  - Identidade simulada por header: não cumpre o piso do DICT.
- Um módulo `Users` próprio separa a identidade do core bancário. O `Accounts` continua sem conhecer o provedor de identidade.

## Condições

1. O `Users` cadastra o usuário no Keycloak (documento como login, e-mail e senha) e guarda o `IdentityId` (o `sub` do token).
2. O vínculo com o cliente é feito pelo CPF/CNPJ, em qualquer ordem:
   - o `Accounts` publica um evento de integração de cliente criado, com `CustomerId` e documento (o evento ainda não existe);
   - o `Users` mantém uma projeção documento → `CustomerId` e liga o usuário ao cliente quando os dois existem.
3. Uma claims transformation do `Users` acrescenta o `CustomerId` ao principal. O `Common` expõe `ICustomerContext`, que lê essa claim. Nenhum outro módulo referencia o `Users`, e os testes de arquitetura garantem isso.
4. Rotas de cliente exigem token e um `CustomerId` vinculado. Sem vínculo, a resposta é 403.
5. A conta vai na rota, e o `Accounts` confere que `Account.CustomerId` é o cliente do token. Se não for, nega. O `Spi` obtém os dados do pagador pelo `Accounts.PublicApi` passando o `CustomerId`, e essa mesma chamada já verifica a titularidade.
6. Rotas `backoffice/...` exigem o papel `backoffice` do Keycloak.
7. O Keycloak sobe nos dois docker compose, com realm importado de arquivo. Os testes de integração usam Testcontainers.
8. Como não há cadastro de dispositivo, todo Pix de pessoa natural é tratado como iniciado em dispositivo não cadastrado. A validação de limites aplica o teto de R$ 200,00 por transação e R$ 1.000,00 por dia, somando todos esses Pix (IN BCB nº 491, art. 9º e §1º).

## Mínimo do MILE-01

- Keycloak com o realm `aegon`, os clientes da API e os papéis `customer` e `backoffice`.
- Módulo `Users`: cadastro e vínculo com o cliente.
- Autenticação JWT Bearer na API, `ICustomerContext` no `Common` e autorização nas rotas de cliente e de backoffice.
- Bruno e Scalar com o fluxo de obtenção do token.

## Fora do escopo

- Cadastro e gestão de dispositivo de acesso (Resolução BCB nº 1, art. 89, §§6º a 9º; IN BCB nº 491, arts. 4º a 8º). O cadastro exige confirmar a identidade do titular e usar código de verificação ou 2FA, e o cliente precisa poder incluir e excluir dispositivos. Vira história de milestone futura e é ela que libera valores acima do teto da condição 8.
- 2FA na autenticação ou na efetivação do Pix.
- Contas conjuntas e operadores de conta de pessoa jurídica.

## Pontos em aberto

- O acervo não diz qual CPF vai no `Dbtr` e no `PI-PayerId` quando a conta é conjunta.
- O acervo não exige autenticação reforçada para alterar limites (Requisitos Mínimos para a Experiência do Usuário 7.3, cap. 11; IN BCB nº 512, arts. 10 a 12). O KAN-185 usa a mesma autenticação do Pix.
- O nível de autenticação usado na transação é um dos fatores de risco dos limites (IN BCB nº 512, art. 3º, §13, IV). Com um nível só de autenticação, o MILE-01 não diferencia limites por esse fator.
- O módulo `Users` ainda não tem card no MILE-01. Ele precisa entrar no épico, bloqueando o KAN-178 e o KAN-185, e a numeração tem de ser refeita.

## Fontes

- `docs/bacen/regulamento/normas/Resolucao_BCB_1-Regulamento_do_Pix.html`, versão consolidada 43.0, art. 38, IV, e art. 89, I e §§6º a 9º.
- `docs/bacen/regulamento/normas/Instrucao_Normativa_BCB_491-Dispositivos_de_Acesso.html`, versão consolidada 3.0, arts. 4º a 9º.
- `docs/bacen/regulamento/normas/Instrucao_Normativa_BCB_512-Limites_do_Pix.html`, versão consolidada 5.0, art. 3º, §13, e arts. 10 a 12.
- `docs/bacen/regulamento/Manual_Operacional_do_DICT.pdf`, versão 8.5, §13.1 (p. 76) e §13.2.1 (p. 78).
- `docs/bacen/sfn/mensageria/spi-5.13.2/xsd/pacs.008.spi.1.16.xsd` e `xlsx/PACS008.xlsx`, campos `Dbtr` e `DbtrAcct`.
- `docs/bacen/regulamento/Requisitos_Minimos_para_Experiencia_do_Usuario.pdf`, versão 7.3, cap. 11 (p. 53 a 62).
