# CLAUDE.md

Guia para o Claude Code neste repositório. O [README](README.md) tem o objetivo, a arquitetura e a configuração local. Aqui ficam o jeito de trabalhar e as regras do código.

## Visão geral

O Aegon é um projeto de estudo: um PSP participante direto do Pix, rodando contra um Banco Central simulado. É um monolito modular. A API é o único processo e hospeda todos os módulos, e cada módulo tem o próprio schema no PostgreSQL.

| Módulo | Papel |
|---|---|
| `Accounts` | Cliente, conta, saldo e movimentações. Fala a língua do banco e não conhece o Pix. |
| `Spi` | Pix e mensagens ISO 20022 do SPI. |
| `Bacen` | Planejado. Simula o Banco Central (SPI e o PSP do outro lado). |
| `Dict` | Planejado. Chaves Pix. |
| `Example` | Módulo de referência para criar os próximos. |

Idioma: código e nomes em inglês. Documentação, issues e conversa em português.

## Como o trabalho é planejado

- O roadmap fica em `docs/produto/roadmap.md`: releases R1 a R4 e features F1 a F16. Ele é a fonte do backlog e registra as decisões de produto.
- Cada feature é implementada de ponta a ponta (endpoint, caso de uso, domínio, persistência, testes e Bruno), nunca por camada.
- O plano não parte do código. As features são planejadas do zero, e o código existente se adapta ao plano.
- O backlog fica no Jira, projeto `KAN` (aegonbank.atlassian.net), e é só de produto:
  - épico é uma feature, e história é um PR;
  - spike é uma decisão (tipo `Tarefa`, título `Spike: ...`, label `spike`);
  - não há subtarefas nem tarefas de implementação, e tarefa técnica só existe quando o usuário pede;
  - o projeto é team-managed: release e módulo são labels (`r1`, `accounts`, `spi`, `bacen`, `dict`), e dependências são links `Blocks`.
- O agente `pix-pm` (`.claude/agents/pix-pm/AGENT.md`) rascunha épicos e histórias a partir do roadmap e só publica no Jira com aprovação explícita.
- Ao implementar uma história, os critérios de aceite dela são a especificação. Se o código atual contradiz a história, mude o código.

## Documentação do Pix

- O acervo oficial do Banco Central está em `docs/pix/`, com índice em `docs/pix/README.md`. Pesquise nele antes da web.
- Os agentes `pix-spi-regras` (SPI e mensagens) e `pix-dict-researcher` (DICT) fazem essa pesquisa e citam a fonte.
- Não altere nada em `docs/pix/`. Texto extraído de PDF ou planilha vai para o scratchpad da sessão.
- Mensagens do SPI seguem o catálogo 5.13.2 (`docs/pix/spi/mensageria/spi-5.13.2/`: XSD, planilhas e exemplos).

## Stack

- .NET 11 (`net11.0`), nullable e ImplicitUsings ativos (`Directory.Build.props`).
- ASP.NET Core com endpoints minimal, OpenAPI e Scalar.
- MediatR para commands e queries, com FluentValidation no pipeline.
- EF Core 10 com Npgsql (PostgreSQL 17), nomes em snake_case e um schema por módulo.
- Dapper só para SQL cru: `ProcessOutboxJob` (usa `FOR UPDATE`) e `IdempotentDomainEventHandler`. O resto é EF Core com LINQ.
- Quartz para jobs, MassTransit em memória para eventos de integração, Redis para cache, Serilog com Seq.
- Testes: xUnit, Shouldly, NSubstitute, EF Core InMemory, Testcontainers.PostgreSql e NetArchTest.

MassTransit fica na 8.5.12. A versão 9 exige licença (`MT_LICENSE`) e a API não sobe sem ela. Não atualize sem pedido explícito.

## Estrutura

- `src/API/Aegon.Api`: host. Registra os módulos e os health checks. Em Development aplica as migrations e expõe o Scalar. `Program` é `public partial` por causa do `WebApplicationFactory`.
- `src/Common/*`: Domain (`Result`, `Error`, `Entity`), Application (pipeline, contratos de command e query, clock), Infrastructure (jobs, outbox, inbox, cache, event bus) e Presentation (endpoints e respostas).
- `src/Modules/<Módulo>/`: camadas Domain, Application, Infrastructure, Presentation e IntegrationEvents, e os projetos de teste do módulo.
- `test/Aegon.ArchitectureTests`: só regras que valem para a solução inteira.

Cada módulo escolhe o estilo interno. O `Example` usa Clean Architecture com DDD e serve de referência, não de regra.

## Comunicação entre módulos

- Preferencial: eventos de integração, publicados no projeto `IntegrationEvents` do módulo e entregues pelo barramento.
- Exceção: chamada síncrona pela interface do projeto `PublicApi` do módulo de destino. O `PublicApi` contém só a interface e os tipos dela. O `Spi` usa `Accounts.PublicApi` para reservar e debitar saldo.
- Um módulo nunca referencia outra camada de outro módulo. O `ModuleTests` garante isso e só aceita `*.PublicApi`.

## Convenções de código

### Result e Error

- Erros são valores, criados por `Error.Failure`, `NotFound`, `Problem`, `Conflict` e `Validation`.
- `Error` converte para `Result` e `TValue` para `Result<TValue>`. Retorne o erro direto (`return ItemErrors.NameRequired;`).
- Erros de domínio ficam no `*Errors.cs` da entidade, com código `Entidade.Motivo`.

### Acesso a dados

- Não crie repositórios. A Application expõe `IApplicationDbContext` com os `DbSet` que os handlers usam, e o DbContext do módulo implementa a interface.
- `IUnitOfWork` fica separado e expõe só `SaveChangesAsync`.
- Queries usam `AsNoTracking()` e projetam para o response. Commands usam o `DbSet` e chamam `IUnitOfWork.SaveChangesAsync`.
- Migrations ficam em `Infrastructure/Database/Migrations` do módulo. Use a skill `add-database-migration`.
- Tabelas novas têm `deleted` (exclusão lógica) e `version` (lock otimista).

### Nomes

- Datas e instantes levam o sufixo `Utc` (ex.: `OpenedAtUtc`).
- Agência é `Agency`, nunca `Branch`.
- O titular é a entidade `Customer`; a `Account` guarda só o `CustomerId`.
- `Money` é duplicado por módulo (só BRL). Conceitos do Pix (`EndToEndId`, `Ispb`) ficam só no `Spi`.

### Domain events, outbox e jobs

- Domain events vão para a outbox pelo `InsertOutboxMessagesInterceptor`, na mesma transação do `SaveChanges`.
- O `ProcessOutboxJob` lê a outbox com SQL cru e `FOR UPDATE`, por decisão deliberada.
- Handlers de domain event são registrados no `*Module.cs` envoltos pelo `IdempotentDomainEventHandler`.
- Jobs herdam de `IntervalJob<TJob>` ou `CronJob<TJob>` (base `BaseJob<TJob>`). `JobExtensions.AddJobs` ainda não é chamado.

### Pacotes e configuração

- Versões de pacote ficam só em `Directory.Packages.props`, com pinning transitivo ligado.
- Opções de módulo vêm de `modules.<nome>.json`, carregadas por `AddModuleConfiguration`.
- Nunca grave segredos no repositório. Não leia nem copie arquivos `.env*`.

## Testes

- Os testes de um módulo ficam em `src/Modules/<Módulo>/`, nunca em `test/`.
- Domain.UnitTests cobre os caminhos das entidades pelos métodos públicos. Não teste `*Errors` nem domain events sem lógica.
- Application.UnitTests usa `TestDbContext` (InMemory) e NSubstitute.
- IntegrationTests sobe a API com `WebApplicationFactory<Program>` e PostgreSQL real (Testcontainers), então precisa de Docker. Os cenários Dado/Quando/Então das histórias são a base desses testes.
- Testes de arquitetura usam NetArchTest e os helpers de `TestResultExtensions`.

## Bruno

- A coleção fica em `.bruno/`. Sempre que um endpoint for criado, alterado ou removido, use a skill `bruno-collection` antes de encerrar a tarefa.
- `.bruno/API/` é a API pública (`v1`). `.bruno/Modules/<Módulo>/` são as APIs de cada módulo.
- Não edite `.bruno/opencollection.yml` além do bloco `request.vars.req`.

## Regras de trabalho

- Commits, pushes e PRs só com pedido explícito. Para abrir PR, use a skill `create-pr`.
- Não altere `Directory.Build.props` ou `Directory.Packages.props` sem avisar.
- Não apague `bin/` nem `obj/` para resolver problemas de build no Rider. Rode `dotnet restore Aegon.slnx` e peça para recarregar os projetos.
- O diagrama do README é um Mermaid simples. Atualize-o quando um módulo novo passar a existir ou quando a comunicação entre módulos mudar.
