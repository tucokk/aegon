# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Projeto

O Aegon é um projeto de estudo: um PSP participante direto do Pix, seguindo a documentação oficial do BCB em `docs/bacen/`. O BCB (SPI e DICT) e o PSP do outro lado são simulados, porque o ambiente de homologação é fechado. O BCB é simulado pelo módulo `Bacen` (ver `docs/decisions/bacen-simulation.md`).

- `README.md`: objetivo, arquitetura, estado dos módulos e configuração local.
- `docs/IDEA.md`: milestones, jornadas e requisitos. É a fonte do escopo.
- `docs/rules/RULES.md`: regras do repositório.

Idioma: código e nomes em inglês. Documentação, issues e conversa em português.

## Comandos

```bash
docker compose up -d                                        # PostgreSQL, Redis e Aspire Dashboard (telemetria em http://localhost:18888)
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj     # API em http://localhost:5141 (Scalar em /scalar) e ICOM simulada em http://localhost:5142
dotnet build Aegon.slnx
dotnet test Aegon.slnx                                      # os IntegrationTests precisam de Docker (Testcontainers)
dotnet test <caminho do .csproj> --filter "FullyQualifiedName~NomeDoTeste"   # um teste ou classe
```

- Em Development a API aplica as migrations de todos os módulos na inicialização (`app.ApplyMigrations()`).
- Migration: use a skill `add-database-migration` (usa `dotnet-ef` global, `--startup-project` da API e `--context <Modulo>DbContext`).
- A CI roda `dotnet test Aegon.slnx --configuration Release` em todo PR, exceto quando o PR só mexe em `docs/`, `.claude/`, `.bruno/` ou arquivos `.md` (o job é pulado e o check obrigatório conta como aprovado).
- `docker compose -f deploy/docker-compose.yml up -d --build` sobe tudo em containers, inclusive a API. Pare o compose da raiz antes (mesmas portas).

## Arquitetura

Monolito modular: `src/API/Aegon.Api` é o único processo e hospeda todos os módulos. Cada módulo tem schema próprio no PostgreSQL e não referencia código interno de outro.

- `src/Common/*`: blocos compartilhados. Domain (`Result`, `Error`, `Entity`, domain events), Application (pipeline do MediatR, contratos de command/query, clock, cache, event bus), Infrastructure (jobs Quartz, outbox, inbox, event bus) e Presentation (endpoints e `ApiResults`).
- `src/Modules/<Módulo>/`: camadas `Domain`, `Application`, `Infrastructure`, `Presentation`, `IntegrationEvents`, opcionalmente `PublicApi`, e os projetos de teste do módulo. O `Example` é o módulo de referência (Clean Architecture + DDD); cada módulo escolhe o próprio estilo. O `Backoffice` ainda não existe (só pastas `bin`/`obj`); hoje o backoffice são os endpoints `backoffice/...` dentro do `Accounts`.
- `Accounts` é o core bancário (cliente, conta, reserva, movimentação) e não conhece o Pix. `Bacen` simula o BCB (ICOM do SPI e o PSP do outro lado): vertical slices num projeto só (as slices em `Features/` usam o `BacenDbContext` e as interfaces de `Application/Abstractions/`; ISO 20022, mensageria e outbox ficam em `Infrastructure/`), sem `PublicApi` nem `IntegrationEvents`, com as rotas da ICOM (`IIcomEndpoint`) numa porta própria (`Bacen:Icom:Port`, `RequireHost`). `Spi` é o lado do banco no Pix (mensagens ISO 20022 com o SPI), em Clean Architecture como o `Accounts`, sem `PublicApi` (publica eventos de integração); por enquanto só tem a estrutura. `Dict` é planejado. O `Spi` e o `Bacen` se falam só por HTTP, nunca por referência, em nenhum sentido (`ModuleTests`).
- Registrar um módulo exige mexer em `Program.cs` em quatro pontos: assembly de Application em `AddApplication`, `ConfigureConsumers` em `AddInfrastructure`, o nome em `AddModuleConfiguration` e `Add<Modulo>Module`. Para criar um módulo inteiro, use a skill `create-new-module`.
- Opções de cada módulo vêm de `modules.<nome>.json` (e `.Development.json`) em `src/API/Aegon.Api`.

### Comunicação entre módulos

- Padrão: eventos de integração (MassTransit em memória), publicados pelo projeto `IntegrationEvents` do módulo.
- Exceção, quando é preciso resposta imediata: chamada síncrona pela interface do projeto `PublicApi` do destino (ex.: `Spi` reservando/debitando saldo via `Accounts.PublicApi`). Um módulo só pode referenciar `*.PublicApi` de outro; os testes de arquitetura (`ModuleTests`) garantem isso.
- Dentro do módulo, domain events vão para a outbox (`InsertOutboxMessagesInterceptor`, mesma transação do `SaveChanges`) e são processados pelo `ProcessOutboxJob`, que usa Dapper com `FOR UPDATE` de propósito. Handlers de domain event são registrados no `*Module.cs` envoltos por `IdempotentDomainEventHandler`.
- Tracing com OpenTelemetry (`src/API/Aegon.Api/Telemetry/`, seção `OpenTelemetry` do appsettings): a outbox e a inbox guardam o `trace_context` de quem levantou o evento, e o job continua o mesmo trace (`MessageTracing`). Commands e queries ganham span pelo `TracingPipelineBehavior`, só dentro de um trace. Os testes de integração não exportam nada.

### Convenções

- Erros são valores: `Error.Failure/NotFound/Problem/Conflict/Validation`, retornados direto (`return ItemErrors.NameRequired;`). Erros de domínio ficam em `*Errors.cs` da entidade, com código `Entidade.Motivo`.
- Sem repositórios: a Application expõe `IApplicationDbContext` (os `DbSet` usados pelos handlers), implementado pelo DbContext do módulo; `IUnitOfWork` expõe só `SaveChangesAsync`. No `Spi` não há `IUnitOfWork`: o `IApplicationDbContext` expõe `SaveChangesAsync`, `BeginTransactionAsync` e `CommitTransactionAsync`. Queries usam `AsNoTracking()` e projetam para o response.
- Nomes: instantes com sufixo `Utc` (`OpenedAtUtc`); agência é `Agency`, nunca `Branch`; titular é a entidade `Customer` e a `Account` guarda só o `CustomerId`. `Money` é duplicado por módulo (só BRL); conceitos do Pix (`EndToEndId`, `Ispb`) ficam só no `Spi`.
- Versões de pacote só em `Directory.Packages.props`. **MassTransit fica na 8.5.12**: a v9 exige licença (`MT_LICENSE`) e a API não sobe sem ela. Não atualize sem pedido explícito.

## Testes

- Testes de um módulo ficam em `src/Modules/<Módulo>/`, nunca em `test/`. `test/Aegon.ArchitectureTests` só tem regras da solução inteira.
- Domain.UnitTests cobre as entidades pelos métodos públicos (não teste `*Errors` nem domain events sem lógica). Application.UnitTests usa `TestDbContext` (EF InMemory) e NSubstitute. IntegrationTests sobe a API com `WebApplicationFactory<Program>` e PostgreSQL real. Asserções com Shouldly; arquitetura com NetArchTest.

## Documentação do Pix

- O acervo oficial está em `docs/bacen/` (índice em `docs/bacen/README.md`, com versão, data e vigência de cada documento: regulamento e normas, SFN, SPI, DICT, MED, guias, API). Pesquise nele antes da web e **não altere nada ali**, exceto pela skill `update-bacen-docs`, que atualiza o acervo inteiro ou um documento. Texto extraído de PDF vai para o scratchpad.
- O agente `pix-expert` (`.claude/agents/pix-expert/`) responde dúvidas de SPI/DICT com base nesse acervo.
- Mensagens do SPI seguem o catálogo ISO 20022 do BCB (XSD e exemplos em `docs/bacen/sfn/mensageria/`).

## Bruno e Jira

- A coleção `.bruno/` deve acompanhar os endpoints: ao criar, alterar ou remover um, use a skill `bruno-collection` antes de encerrar. Não edite `.bruno/opencollection.yml` além do bloco `request.vars.req`.
- O backlog fica no Jira (projeto `KAN`): épico = milestone (título `[MILE-01] ...`), história = requisito, subtask = componente da história, tarefa = spike ou trabalho sem história (ex.: simulador do BCB). A história descreve o comportamento, sem dizer em que módulo cada coisa mora, e as subtasks só são criadas quando a história entra em desenvolvimento, já com o desenho decidido (nunca com antecedência). Os itens de um épico levam o prefixo `NN · ` no título: a ordem sequencial de desenvolvimento, de 01 a N, sem repetição, que respeita os links "bloqueado por". Para planejar uma milestone use a skill `plan-milestone` (rascunho, sem tocar no Jira) e depois `publish-milestone-to-jira` (cria, liga e numera; também renumera). Para resolver um spike use a skill `decide-spike` (pesquisa, recomendação e registro da decisão no card e em `docs/decisions/`). Não há ticket por PR: o PR se liga à subtask pela chave na branch. Para abrir PR use a skill `create-pr`.

## Regras de trabalho

- Commits, pushes e PRs só com pedido explícito.
- Não altere `Directory.Build.props` nem `Directory.Packages.props` sem avisar.
- Não apague `bin/` nem `obj/` para resolver build no Rider: rode `dotnet restore Aegon.slnx` e peça para recarregar os projetos.
- Nunca grave segredos no repositório nem leia/copie `.env*`.
- Mantenha o diagrama Mermaid do `README.md` atualizado quando surgir módulo novo ou mudar a comunicação entre módulos.
