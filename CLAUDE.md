# CLAUDE.md

Guia para o Claude Code neste repositório. O README tem o passo a passo de instalação e de execução; aqui ficam as convenções e as regras do código.

## Visão geral

Aegon é um PSP no arranjo Pix, rodando contra um Banco Central simulado. É um monolito modular: um único processo (a API) hospeda todos os módulos de negócio, cada um com seu schema no banco.

Hoje existem três módulos. O `Example`, com uma entidade (`Item`), usa Clean Architecture com DDD (entidades com fábrica e regras, erros de domínio e domain events). O `Spi` também usa Clean Architecture e nasce só com a estrutura: sem entidades nem domain events ainda, então não usa `IdempotentDomainEventHandler`, e o Outbox está configurado. O `Accounts` (saldo dos clientes, separado do `Spi`) tem a mesma estrutura do `Spi`: Clean Architecture, sem entidades, endpoints nem domain events por enquanto, e com o Outbox configurado. Clean Architecture não é obrigatória: cada módulo escolhe o próprio estilo interno (por exemplo, vertical slices). O `Example` serve de referência prática, não de regra. As abstrações de `Common` foram pensadas principalmente para Clean Architecture e podem ser usadas ou ignoradas por um módulo.

Idioma: o código e os nomes de classes estão em inglês. A documentação e a conversa com o usuário são em português.

## Stack

- .NET 11 (`net11.0`), nullable e ImplicitUsings ativos (`Directory.Build.props`).
- ASP.NET Core com endpoints minimal, OpenAPI e Scalar.
- MediatR para commands e queries, FluentValidation no pipeline.
- EF Core 10 com Npgsql (PostgreSQL 17), nomes em snake_case (`EFCore.NamingConventions`), schema por módulo (`example`).
- Dapper só para SQL cru: `ProcessOutboxJob` (usa `FOR UPDATE`) e `IdempotentDomainEventHandler`. O restante do acesso a dados é EF Core com LINQ.
- Quartz para jobs, MassTransit para mensageria, Redis para cache, Serilog com Seq.
- Testes: xUnit, Shouldly, NSubstitute, EF Core InMemory, Testcontainers.PostgreSql, NetArchTest.

**MassTransit fica na 8.5.12.** A versão 9 exige licença (`MT_LICENSE`) e a API não sobe sem ela. Não atualize sem pedido explícito do usuário.

## Comandos

```bash
docker compose up -d                                          # PostgreSQL, Redis e Seq
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj       # API em http://localhost:5141
dotnet test Aegon.slnx                                        # todos os testes
dotnet test src/Modules/Example/Aegon.Modules.Example.Domain.UnitTests
```

Os testes de integração sobem um PostgreSQL com Testcontainers, então exigem Docker em execução.

## Estrutura

- `src/API/Aegon.Api`: host. `Program.cs` registra os módulos e os health checks. Em `Development`, aplica migrations e expõe Scalar. A classe `Program` é `public partial` por causa do `WebApplicationFactory` dos testes de integração.
- `src/Common/*`: blocos compartilhados. Domain (`Result`, `Error`, `Entity`), Application (pipeline, contratos de command/query, clock), Infrastructure (jobs, outbox, inbox, cache, event bus), Presentation (endpoints e respostas).
- `src/Modules/<Módulo>/`: cada módulo tem as camadas Domain, Application, Infrastructure, Presentation, IntegrationEvents, e os projetos de teste (Domain.UnitTests, Application.UnitTests, IntegrationTests, ArchitectureTests).
- `test/Aegon.ArchitectureTests`: regras de arquitetura da solução inteira.

Dependências entre camadas do `Example` (Clean Architecture): Domain não referencia nada do módulo; Application referencia Domain e IntegrationEvents; Presentation referencia Application; Infrastructure referencia Application e Presentation. A API referencia os módulos e o Common. Os testes de arquitetura do módulo verificam parte dessas regras. Lembre que a Infrastructure referencia a Presentation para registrar os endpoints, o que não é previsto pela regra de dependência pura.

Projetos de outros módulos nunca são referenciados diretamente, exceto o projeto `PublicApi` (ver abaixo).

## Comunicação entre módulos

- **Preferencial: eventos de integração.** O módulo publica um evento em seu projeto `IntegrationEvents`, entregue de forma assíncrona pelo barramento. O emissor não conhece os consumidores.
- **Exceção: projeto `PublicApi`.** Quando um módulo precisa de uma chamada síncrona a outro, ele usa uma interface exposta pelo projeto `PublicApi` do módulo de destino. Esse projeto é um facade: contém somente a interface e os tipos que ela usa, sem implementação. Hoje existe só o `Aegon.Modules.Accounts.PublicApi`, com a `IAccountsApi` ainda vazia; o Spi ainda não o referencia. Os demais módulos criam o seu quando houver necessidade. O `ModuleTests` aceita referência a `*.PublicApi` de outro módulo e proíbe qualquer outra camada.
- Consumidores de eventos ainda não estão registrados em nenhum módulo. O `ItemCreatedIntegrationEvent` é publicado, mas ninguém o consome.

## Convenções de código

### Result e Error

Erros são valores, criados por fábricas estáticas.

- `Error` é um record com fábricas: `Error.Failure`, `Error.NotFound`, `Error.Problem`, `Error.Conflict` e `Error.Validation`. Cada erro tem um `ErrorType`.
- `Error` converte implicitamente para `Result`, e `TValue` para `Result<TValue>`. Retorne o erro direto (`return ItemErrors.NameRequired;`), sem `Result.Failure(...)`.
- `Result` e `Result<TValue>` têm `Match`, `Map`, `Bind`, `TryGetValue` e `ValidationFailure`. Não existe classe de extensões separada.
- Erros de domínio ficam no `*Errors.cs` da entidade, com código no formato `Entidade.Motivo` (ex.: `Items.NameTooLong`).
- Erros de validação usam `Error.Validation`. Erros de existência usam `Error.NotFound`.

### Módulos e acesso a dados

- Não crie repositórios. A camada Application expõe `IApplicationDbContext` com os `DbSet` que os handlers precisam (ex.: `DbSet<Item> Items`). O `ExampleDbContext` implementa essa interface.
- `IUnitOfWork` fica separado do `IApplicationDbContext` e expõe só `SaveChangesAsync`. Não junte os dois.
- Queries usam `AsNoTracking()` e projetam para o response. Commands usam o `DbSet` e chamam `IUnitOfWork.SaveChangesAsync`.
- Migrations ficam em `Aegon.Modules.Example.Infrastructure/Database/Migrations`. Ao criar uma migration, gere-a no projeto Infrastructure do módulo, e não na API.

### Domain events e outbox

- Domain events são registrados na entidade e gravados na outbox pelo `InsertOutboxMessagesInterceptor` (Common), na mesma transação do `SaveChanges`.
- O `ProcessOutboxJob` lê as mensagens com SQL cru (Dapper) e `FOR UPDATE`. É uma decisão deliberada do usuário, que preferiu manter assim.
- Os handlers de domain event do módulo são registrados no `ExampleModule` envoltos pelo `IdempotentDomainEventHandler`.

### Jobs (Quartz)

- Jobs herdam de `BaseJob<TJob>` (injeta `ILogger` e `IDateTimeProvider`) e implementam `Handle`. Logging é opt-in via `EnableLogging`.
- Jobs por intervalo herdam de `IntervalJob<TJob>` e jobs por cron de `CronJob<TJob>`. Cada um declara o `Interval` ou o `CronExpressions`.
- Configurações são `IntervalJobConfiguration<TJob>` e `CronJobConfiguration<TJob>`.
- `JobExtensions.AddJobs(Assembly)` descobre os jobs por reflexão. Ainda não é chamado em lugar nenhum.

### Pacotes NuGet

- Versões ficam só em `Directory.Packages.props`. Os `.csproj` referenciam pacotes sem versão.
- `CentralPackageTransitivePinningEnabled` está ligado. Ao atualizar uma dependência, confira `dotnet list package --vulnerable`.

### Configuração

- Opções de módulo vêm de `modules.<nome>.json` (ex.: `modules.example.json`), carregadas por `AddModuleConfiguration`.
- Connection strings ficam em `appsettings.Development.json` para o ambiente local. Nunca grave segredos nos arquivos do repositório.

## Diagramas de arquitetura

- Diagramas de arquitetura ficam em `docs/architecture/` como SVG e são embutidos no README com `<img>`.
- O estilo segue a notação do modelo C4, como nos materiais do Milan Jovanovic: caixas azuis para componentes (`[Component: C# class libraries]`), retângulos tracejados para containers e módulos, cilindro para banco de dados.
- Os SVGs têm fundo e cores fixos, para ficar legíveis no tema claro e no escuro. Diagramas Mermaid com fronteiras de módulo ficaram ilegíveis no tema escuro, por isso não use Mermaid nessa situação.
- Ao criar um módulo, atualize os diagramas de visão geral e de fronteiras para incluí-lo.

## Testes

- Testes ficam sempre dentro de `src/Modules/<Módulo>/`, um conjunto por módulo. Não crie projetos de teste de módulo em `test/`. A pasta `test/` é só para regras que valem para a solução inteira.
- Domain.UnitTests cobre todos os caminhos da entidade (sucesso e falha) pelos métodos públicos dela. Não crie testes para o `*Errors` nem para domain events que não tenham lógica.
- Application.UnitTests cobre handlers e validators com `TestDbContext` (InMemory) e NSubstitute.
- IntegrationTests sobe a API com `WebApplicationFactory<Program>` e um PostgreSQL real, pela `IntegrationTestWebAppFactory` do projeto de integração do módulo.
- Testes de arquitetura usam `NetArchTest` e os helpers de `TestResultExtensions`.

## Bruno

A coleção de API fica em `.bruno/`. Ela é sincronizada com os endpoints pela skill `bruno-collection` (`.claude/skills/bruno-collection/SKILL.md`).

- Sempre que um endpoint for criado, alterado ou removido, ative a skill e atualize a coleção antes de encerrar a tarefa.
- `.bruno/API/` é a API pública do Aegon (versionada em `v1`). `.bruno/Modules/<Módulo>/` são as APIs internas de cada módulo. Em caso de dúvida, pergunte com `AskUserQuestion`.
- Não edite `.bruno/opencollection.yml` além do bloco `request.vars.req`, porque o Bruno reescreve o arquivo.
- Path params usam `:nome` na URL e `type: path` em `params`, com um GUID real de exemplo.

## Regras de trabalho

- Não apague `bin/` nem `obj/` para resolver problemas de build no Rider. Apagar essas pastas quebra o restore e as referências do IDE. Se for preciso, rode `dotnet restore Aegon.slnx` e peça ao usuário para recarregar os projetos.
- Não altere `Directory.Build.props` ou `Directory.Packages.props` sem avisar o usuário.
- Commits e pushes ficam a cargo do usuário, salvo pedido explícito.
- Os arquivos em `.obsidian/` e `docs/pix/` são o acervo do Pix. Pesquise neles antes de consultar a web (os subagentes `pix-spi-researcher` e `pix-dict-researcher` fazem essa pesquisa).

## Memória e segredos

- A API Key do Obsidian e qualquer token ficam no escopo de usuário do Claude Code, nunca em arquivos do repositório.
- A configuração do MCP do Obsidian é feita pela skill `obsidian-mcp-setup` (`.claude/skills/obsidian-mcp-setup/SKILL.md`). O README não tem os comandos de registro. Use a skill quando o usuário pedir para conectar, testar ou consertar o MCP.
- Arquivos `.env*` estão no `.gitignore`. Não os leia nem os copie para outros lugares.
