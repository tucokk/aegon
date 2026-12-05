# Aegon

Implementação de um PSP no arranjo Pix, rodando contra um Banco Central (BCB) simulado.

## Sumário

- [Planejamento](#planejamento)
- [Arquitetura do sistema](#arquitetura-do-sistema)
  - [Visão geral](#visão-geral)
  - [Monolito modular](#monolito-modular)
  - [Comunicação entre módulos](#comunicação-entre-módulos)
  - [Estilo interno dos módulos](#estilo-interno-dos-módulos)
  - [Fluxo de um comando e a outbox](#fluxo-de-um-comando-e-a-outbox)
  - [Jobs em segundo plano](#jobs-em-segundo-plano)
  - [Estrutura de pastas](#estrutura-de-pastas)
- [Configurando o ambiente](#configurando-o-ambiente)
  - [Pré-requisitos](#pré-requisitos)
  - [Subir a infraestrutura](#subir-a-infraestrutura)
  - [Subir tudo com Docker (deploy)](#subir-tudo-com-docker-deploy)
  - [Rodar a API](#rodar-a-api)
  - [Configuração](#configuração)
  - [Testes](#testes)
  - [Coleção do Bruno](#coleção-do-bruno)
  - [Obsidian e o servidor MCP](#obsidian-e-o-servidor-mcp)
  - [Segurança](#segurança)

---

## Planejamento

O backlog fica no [board do Jira](https://aegonbank.atlassian.net/jira/software/projects/KAN/boards/1) (projeto `KAN`), organizado em épicos, tarefas e subtarefas. O acesso é restrito a quem foi convidado para o projeto.

- O milestone em andamento é filtrado pela label `MIL-01`. As labels `spi` e `accounts` filtram por módulo.
- Épicos e tarefas têm a ordem de execução no título (épico `1.`, tarefa `1.1`). As dependências são links `Blocks`, e uma tarefa bloqueada aparece sinalizada no board.
- As subtarefas são os passos de cada tarefa, e cada tarefa indica em Referências onde está o contexto (`docs/pix/` e as notas em `.obsidian/Pix/Pix/`).
- O panorama de todos os milestones (M1 a M7) está no canvas `.obsidian/Pix/Pix/Desenvolvimento/Milestone/Milestones Aegon.canvas`. Hoje só o M1 tem épicos no Jira.

---

## Arquitetura do sistema

O Aegon é um **monolito modular**. Um único processo (a API) hospeda todos os módulos de negócio, e cada módulo tem suas próprias camadas e seu próprio schema no banco. A comunicação entre módulos acontece, primariamente, por **eventos de integração**. Quando uma chamada direta for realmente necessária, o módulo expõe um projeto `PublicApi` com uma única interface de métodos (um facade), e somente esse projeto pode ser referenciado por outros módulos.

Hoje existem três módulos: o `Example`, com a entidade `Item`, que serve de referência prática para os próximos, o `Spi` e o `Accounts` (saldo dos clientes), que nascem só com a estrutura e ainda não têm entidades. Cada módulo escolhe a forma de organizar o próprio código interno.

Os diagramas seguem a notação do [modelo C4](https://www.milanjovanovic.tech/blog/visualize-your-software-architecture-with-the-c4-model): caixas azuis são componentes, retângulos tracejados são fronteiras (container ou módulo) e o cilindro é um banco de dados.

### Visão geral

Visão de containers: a API é o único processo, e cada módulo é um componente dentro dela. Banco de dados, cache e logs ficam fora do processo.

<p align="center">
  <img src="docs/architecture/modular-monolith.svg" alt="Monolito modular: Aegon.Api como container, com módulos Example e planejados, Common compartilhado e PostgreSQL" width="900">
</p>

Redis (cache, via `ICacheService`) e Seq (logs, via Serilog) também são usados pela API, mas não aparecem no diagrama para mantê-lo simples.

### Monolito modular

Cada módulo é um conjunto de projetos delimitado por uma fronteira. Nenhum projeto de um módulo referencia os projetos internos de outro. Os blocos em `src/Common` são compartilhados por todos os módulos e oferecem abstrações (resultados, erros, pipeline do MediatR, clock, outbox), mas o uso delas é opcional.

<p align="center">
  <img src="docs/architecture/module-boundaries.svg" alt="Fronteiras dos módulos: Example Module com Presentation, Application, Domain, Infrastructure, IntegrationEvents e PublicApi opcional; próximo módulo planejado; Common compartilhado" width="900">
</p>

A seta mostra o fluxo principal: o `Example` publica eventos de integração, e o próximo módulo os consome. O `PublicApi` é opcional e só existe quando houver uma chamada direta necessária.

Pontos importantes:

- A API é o **único** ponto de composição. Ela registra os módulos (`AddExampleModule`, `AddSpiModule` e `AddAccountsModule`) e os blocos comuns (`AddApplication`, `AddInfrastructure`).
- Hoje, o evento `ItemCreatedIntegrationEvent` é publicado no barramento, mas nenhum módulo tem consumidor registrado ainda.

### Comunicação entre módulos

A comunicação segue uma ordem de preferência:

1. **Eventos de integração (preferencial).** O módulo publica um evento em `IntegrationEvents`, que é entregue de forma assíncrona pelo barramento. O emissor não sabe quem consome.
2. **Projeto `PublicApi` (exceção).** Quando um módulo precisa de uma resposta imediata de outro, ele usa uma interface de métodos exposta pelo projeto `PublicApi` do módulo de destino. Esse projeto funciona como um facade: contém somente a interface e os tipos que ela usa, nada de implementação. Hoje só existe o `Aegon.Modules.Accounts.PublicApi` (com a `IAccountsApi` vazia); os demais são criados quando houver necessidade.

```mermaid
flowchart LR
    subgraph exm["<b>Example Module</b><br/>[Module]"]
        direction TB
        exapp["<b>Application</b><br/>[Component]<br/>publica ItemCreatedIntegrationEvent"]
        expub["<b>PublicApi</b><br/>[Component: interface facade]<br/>criado sob demanda"]
    end

    bus["<b>Message Bus</b><br/>[Component: MassTransit]"]

    subgraph futm["<b>Próximo módulo</b><br/>[Module, planejado]"]
        direction TB
        fcons["<b>Consumer</b><br/>[Component]<br/>ItemCreatedIntegrationEvent"]
        fcall["<b>Chamada direta</b><br/>[Component]<br/>apenas quando necessário"]
    end

    exapp -->|"1. evento de integração"| bus
    bus -->|"2. entrega assíncrona"| fcons
    fcall -.->|"chamada síncrona, excepcional"| expub

    classDef comp fill:#5DADE2,stroke:#2E86C1,color:#ffffff
    classDef planned fill:#f7f7f7,stroke:#bbbbbb,color:#777777,stroke-dasharray:4 3
    classDef optional fill:#ffffff,stroke:#999999,color:#555555,stroke-dasharray:3 3
    classDef ext fill:#eeeeee,stroke:#999999,color:#333333

    class exapp comp
    class fcons,fcall planned
    class expub optional
    class bus ext

    style exm fill:#ffffff,stroke:#555555,stroke-width:2px,stroke-dasharray:8 4
    style futm fill:#ffffff,stroke:#bbbbbb,stroke-dasharray:8 4
```

### Estilo interno dos módulos

Não há um estilo obrigatório. Cada módulo escolhe como organizar o próprio código, de acordo com o problema que resolve. Alguns exemplos:

- **Clean Architecture com DDD**, usada pelo `Example`: camadas Domain, Application, Infrastructure e Presentation, com dependências em uma única direção, de fora para dentro. No domínio, a entidade `Item` tem regras e fábrica (`Item.Create`), erros de domínio (`ItemErrors`) e domain events (`ItemCreatedDomainEvent`).
- **Vertical slices**: cada funcionalidade concentra o próprio endpoint, handler, validação e acesso a dados numa mesma pasta. É indicado quando as funcionalidades são relativamente independentes e a lógica de domínio é simples.

As abstrações de `Common` (`Result`, `Error`, `IApplicationDbContext`, `IUnitOfWork`, contratos de command e query) foram pensadas principalmente para Clean Architecture. Um módulo em vertical slices pode usar as que fizerem sentido, ou nenhuma delas, sem quebrar a plataforma.

<details>
<summary><strong>O que é Clean Architecture (resumo)</strong></summary>

Clean Architecture organiza o código em círculos concêntricos. A regra central é a **regra de dependência**: um círculo interno não conhece nada dos círculos externos. As dependências de código sempre apontam para dentro.

| Círculo | O que contém | Depende de |
|---|---|---|
| **Domain** (centro) | Entidades, regras de negócio, erros e domain events. | Nada do módulo (no máximo, `Common.Domain`). |
| **Application** | Casos de uso (commands e queries), validação e interfaces que descrevem o que a infraestrutura precisa fornecer, como `IApplicationDbContext`. | Domain. |
| **Presentation** e **Infrastructure** (anel externo) | Presentation expõe os casos de uso via HTTP. Infrastructure implementa as interfaces da Application com banco, mensageria e cache. | Application. |

Por que usar: a regra de negócio fica isolada de framework, banco e protocolo. Trocar o banco ou a API afeta só a borda, e os testes de domínio e de aplicação não precisam de infraestrutura.

Custo: mais projetos e mais indireção. Para um CRUD simples, pode ser mais do que o necessário, e é aí que vertical slices costumam ser mais diretos.

No código atual, a Infrastructure do `Example` também referencia a Presentation, para registrar os endpoints do módulo. Isso fica dentro da borda, mas é uma dependência que a regra acima não prevê.

</details>

Convenções adotadas pelo `Example`. São recomendações para módulos em Clean Architecture, não regras da plataforma:

- **Sem repositórios.** A Application enxerga o banco por `IApplicationDbContext`, que expõe os `DbSet` necessários. `IUnitOfWork` fica separado e expõe apenas `SaveChangesAsync`.
- **Erros são valores.** `Error` é criado por fábricas estáticas, como `Error.Validation` e `Error.NotFound`. Um `Error` converte implicitamente para `Result`, então um handler pode devolver o erro direto.
- **Validação no pipeline.** O MediatR roda os validators do FluentValidation antes de cada handler.

No módulo `Example`, cada camada tem um papel:

| Camada | Responsabilidade | Exemplo |
|---|---|---|
| **Domain** | Entidades, regras de negócio, erros (`ItemErrors`) e domain events. | `Item.Create(...)` devolve `Result<Item>` |
| **Application** | Commands, queries, handlers, validators e `IApplicationDbContext`/`IUnitOfWork`. | `CreateItemCommandHandler` |
| **Infrastructure** | `ExampleDbContext` (EF Core), migrations, configurações de entidade, outbox e jobs do módulo. | `ProcessOutboxJob` |
| **Presentation** | Endpoints HTTP que enviam commands e queries via MediatR. | `CreateItem`, `GetItem` |
| **IntegrationEvents** | Contratos publicados para outros módulos. | `ItemCreatedIntegrationEvent` |

Visão de componentes do módulo `Example`, com as camadas como fronteiras:

```mermaid
flowchart TB
    subgraph exm["<b>Example Module</b><br/>[Container: módulo]"]
        direction TB

        subgraph pres["<b>Presentation</b><br/>[Layer]"]
            endp["<b>Items Endpoints</b><br/>[Component: C# class library]<br/>CreateItem, GetItem"]
        end

        subgraph app["<b>Application</b><br/>[Layer]"]
            direction TB
            hand["<b>Command and Query Handlers</b><br/>[Component: C# class library]<br/>validators, IApplicationDbContext"]
        end

        subgraph dom["<b>Domain</b><br/>[Layer]"]
            item["<b>Item</b><br/>[Component: C# class library]<br/>ItemErrors, domain events"]
        end

        subgraph inf["<b>Infrastructure</b><br/>[Layer]"]
            direction TB
            dbctx["<b>ExampleDbContext</b><br/>[Component: EF Core]"]
            outbox["<b>ProcessOutboxJob</b><br/>[Component: Quartz job, Dapper]"]
        end

        subgraph ie["<b>IntegrationEvents</b><br/>[Layer]"]
            evt["<b>ItemCreatedIntegrationEvent</b><br/>[Component: contrato]"]
        end
    end

    db[("<b>Database</b><br/>[Database: PostgreSQL 17]<br/>schema example")]
    bus["<b>Message Bus</b><br/>[Component: MassTransit]"]

    endp -->|"envia commands e queries"| hand
    hand -->|"usa"| item
    dbctx -.->|"implementa IApplicationDbContext"| hand
    dbctx -->|"EF Core"| db
    outbox -->|"Dapper, FOR UPDATE"| db
    outbox -->|"publica eventos"| bus
    item -.->|"gera"| evt

    classDef comp fill:#5DADE2,stroke:#2E86C1,color:#ffffff
    classDef database fill:#2E86C1,stroke:#1B4F72,color:#ffffff
    classDef ext fill:#eeeeee,stroke:#999999,color:#333333

    class endp,hand,item,dbctx,outbox,evt comp
    class db database
    class bus ext

    style exm fill:#ffffff,stroke:#555555,stroke-width:2px,stroke-dasharray:8 4
    style pres fill:#ffffff,stroke:#999999,stroke-dasharray:5 4
    style app fill:#ffffff,stroke:#999999,stroke-dasharray:5 4
    style dom fill:#ffffff,stroke:#999999,stroke-dasharray:5 4
    style inf fill:#ffffff,stroke:#999999,stroke-dasharray:5 4
    style ie fill:#ffffff,stroke:#999999,stroke-dasharray:5 4
```

A dependência entre os projetos do `Example` e do `Common` fica assim:

```mermaid
flowchart TD
    subgraph host["<b>Aegon.Api</b><br/>[Container: host]"]
        api["<b>Aegon.Api</b><br/>[Component]"]
    end

    subgraph exm["<b>Example Module</b><br/>[Module]"]
        direction TB
        einf["<b>Infrastructure</b><br/>[Component]"]
        epres["<b>Presentation</b><br/>[Component]"]
        eapp["<b>Application</b><br/>[Component]"]
        edom["<b>Domain</b><br/>[Component]"]
        eie["<b>IntegrationEvents</b><br/>[Component]"]
    end

    subgraph cmn["<b>Common</b><br/>[Shared Components]"]
        direction TB
        cinf["<b>Common.Infrastructure</b><br/>[Component]"]
        cpres["<b>Common.Presentation</b><br/>[Component]"]
        capp["<b>Common.Application</b><br/>[Component]"]
        cdom["<b>Common.Domain</b><br/>[Component]"]
    end

    api --> einf
    api --> cinf
    api --> cpres

    einf --> epres
    einf --> eapp
    einf --> cinf

    epres --> eapp
    epres --> cpres

    eapp --> edom
    eapp --> eie
    eapp --> capp

    eie --> capp
    edom --> cdom

    cinf --> capp
    capp --> cdom
    cpres --> cdom

    classDef comp fill:#5DADE2,stroke:#2E86C1,color:#ffffff
    class api,einf,epres,eapp,edom,eie,cinf,cpres,capp,cdom comp

    style host fill:#ffffff,stroke:#555555,stroke-width:2px,stroke-dasharray:8 4
    style exm fill:#ffffff,stroke:#555555,stroke-width:2px,stroke-dasharray:8 4
    style cmn fill:#ffffff,stroke:#777777,stroke-dasharray:8 4
```

### Fluxo de um comando e a outbox

Para garantir que um evento de domínio não se perca, ele é gravado na **mesma transação** que a alteração de dados. Um job lê essa tabela e executa os handlers depois.

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant E as Endpoint (Presentation)
    participant H as CreateItemCommandHandler
    participant D as Item (Domain)
    participant DB as PostgreSQL
    participant Q as Quartz (ProcessOutboxJob)
    participant DH as ItemCreatedDomainEventHandler
    participant B as Barramento (IEventBus)

    C->>E: POST /items
    E->>H: CreateItemCommand (via MediatR)
    H->>D: Item.Create(name, description, utcNow)
    D-->>H: Result de Item e ItemCreatedDomainEvent
    H->>DB: SaveChangesAsync (Item e linha da outbox)
    Note over DB: InsertOutboxMessagesInterceptor<br/>grava na mesma transação
    H-->>E: Result de sucesso
    E-->>C: 201 Created + Location

    loop a cada 15 segundos (lote de 20)
        Q->>DB: SELECT ... FOR UPDATE (mensagens Pending ou Failed)
        Q->>DH: Handle (envolvido por IdempotentDomainEventHandler)
        DH->>B: PublishAsync(ItemCreatedIntegrationEvent)
        Q->>DB: UPDATE status para Processed ou Failed
    end
```

O que acontece se algo falhar:

- Se o handler lançar exceção, a mensagem vira `Failed`, com o erro gravado e um próximo horário de tentativa. Após `MaxAttempts`, ela fica parada para análise.
- O job roda com `[DisallowConcurrentExecution]`, então não há dois processamentos simultâneos. O `FOR UPDATE` protege as linhas caso isso mude no futuro.
- O `IdempotentDomainEventHandler` grava em `outbox_message_consumers` cada handler que já executou para uma mensagem, e pula os que já constam nessa tabela. A checagem e a gravação não estão na mesma transação do handler, então uma falha entre os dois passos pode executar o handler de novo.

### Jobs em segundo plano

Os jobs usam Quartz e ficam registrados no mesmo processo da API:

| Job | Tipo | Frequência | Função |
|---|---|---|---|
| `ProcessOutboxJob` (Example) | Intervalo | 15 s, lote de 20 (`modules.example.json`) | Processa a outbox do módulo. |
| `ProcessOutboxJob` (Spi) | Intervalo | 15 s, lote de 20 (`modules.spi.json`) | Processa a outbox do módulo. |
| `ProcessOutboxJob` (Accounts) | Intervalo | 15 s, lote de 20 (`modules.accounts.json`) | Processa a outbox do módulo. |

Os jobs herdam de `BaseJob<TJob>`, e os de intervalo ou cron herdam de `IntervalJob<TJob>` ou `CronJob<TJob>`. O `ProcessOutboxJob` implementa `IJob` diretamente, porque usa SQL cru para o `FOR UPDATE`.

### Estrutura de pastas

```
Aegon/
|-- src/
|   |-- API/
|   |   `-- Aegon.Api/                  host: Program.cs, Dockerfile e configurações
|   |-- Common/                         blocos compartilhados entre os módulos
|   |   |-- Aegon.Common.Domain
|   |   |-- Aegon.Common.Application
|   |   |-- Aegon.Common.Infrastructure
|   |   `-- Aegon.Common.Presentation
|   `-- Modules/
|       |-- Example/                    módulo de exemplo (entidade Item)
|       |   |-- Aegon.Modules.Example.Domain
|       |   |-- Aegon.Modules.Example.Application
|       |   |-- Aegon.Modules.Example.Infrastructure
|       |   |-- Aegon.Modules.Example.Presentation
|       |   |-- Aegon.Modules.Example.IntegrationEvents
|       |   |-- Aegon.Modules.Example.Domain.UnitTests
|       |   |-- Aegon.Modules.Example.Application.UnitTests
|       |   |-- Aegon.Modules.Example.IntegrationTests
|       |   `-- Aegon.Modules.Example.ArchitectureTests
|       |-- Spi/                        módulo do SPI (estrutura, sem entidades ainda)
|       |   |-- Aegon.Modules.Spi.Domain
|       |   |-- Aegon.Modules.Spi.Application
|       |   |-- Aegon.Modules.Spi.Infrastructure
|       |   |-- Aegon.Modules.Spi.Presentation
|       |   |-- Aegon.Modules.Spi.IntegrationEvents
|       |   |-- Aegon.Modules.Spi.Domain.UnitTests
|       |   |-- Aegon.Modules.Spi.Application.UnitTests
|       |   |-- Aegon.Modules.Spi.IntegrationTests
|       |   `-- Aegon.Modules.Spi.ArchitectureTests
|       `-- Accounts/                   módulo de contas e saldos (estrutura, sem entidades ainda)
|           |-- Aegon.Modules.Accounts.Domain
|           |-- Aegon.Modules.Accounts.Application
|           |-- Aegon.Modules.Accounts.Infrastructure
|           |-- Aegon.Modules.Accounts.Presentation
|           |-- Aegon.Modules.Accounts.IntegrationEvents
|           |-- Aegon.Modules.Accounts.Domain.UnitTests
|           |-- Aegon.Modules.Accounts.Application.UnitTests
|           |-- Aegon.Modules.Accounts.IntegrationTests
|           `-- Aegon.Modules.Accounts.ArchitectureTests
|-- test/
|   `-- Aegon.ArchitectureTests         regras de arquitetura da solução inteira
|-- deploy/
|   `-- docker-compose.yml              stack completa, com a API
|-- docs/
|   |-- architecture/                   diagramas da arquitetura (SVG)
|   `-- pix/                            acervo oficial do Pix
|-- .bruno/                             coleção do Bruno (API/ pública, Modules/ internas)
|-- .claude/
|   |-- agents/                         subagentes de pesquisa do Pix (SPI e DICT)
|   `-- skills/                         bruno-collection, create-new-module, obsidian-mcp-setup
|-- .github/
|   `-- pull_request_template.md        modelo de descrição de PR
|-- .obsidian/Pix/                      vault do Obsidian com o conhecimento do Pix
|-- Aegon.slnx                          solução
|-- Directory.Build.props               configurações comuns (net11.0, nullable, analyzers)
|-- Directory.Packages.props            versões centralizadas dos pacotes NuGet
|-- docker-compose.yml                  infraestrutura local (PostgreSQL, Redis, Seq)
|-- CLAUDE.md                           guia para o Claude Code
`-- README.md
```

---

## Configurando o ambiente

### Pré-requisitos

| Ferramenta | Para quê |
|---|---|
| [.NET SDK 11](https://dotnet.microsoft.com/download) | Build, execução e testes da solução. |
| [Docker](https://www.docker.com/) | Sobe PostgreSQL, Redis e Seq. Também é usado pelos testes de integração (Testcontainers). |
| [Bruno](https://www.usebruno.com/) | Cliente de API. A coleção está em `.bruno/`. |
| [Obsidian](https://obsidian.md/) | Base de conhecimento do Pix (vault), versão desktop. |
| [Claude Code](https://claude.com/claude-code) | Agentes e skills do projeto, incluindo a integração com o Obsidian. |

### Subir a infraestrutura

```bash
docker compose up -d
```

| Serviço | Porta | Observação |
|---|---|---|
| PostgreSQL 17 | `5432` | Banco `aegon`, usuário e senha `postgres`. |
| Redis | `6379` | Cache. |
| Seq | `5341` (ingestão), `8081` (interface) | Logs. Na interface, usuário `admin` e senha `admin`. |

### Subir tudo com Docker (deploy)

Para subir a API junto com a infraestrutura, sem rodar o `dotnet` localmente:

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

Depois que os containers estiverem saudáveis, a API responde em `http://localhost:5141/health`.

- Banco, Redis e Seq ficam só na rede do compose, sem portas publicadas no host. Apenas a API (`5141`) é acessível de fora.
- A API roda com `ASPNETCORE_ENVIRONMENT=Development`, porque as migrations só são aplicadas nesse ambiente. Por isso o Scalar também fica disponível.
- O compose de deploy não pode rodar junto com o `docker-compose.yml` da raiz, que publica as portas 5432, 6379, 5341 e 8081. Suba um por vez.
- Para derrubar a stack: `docker compose -f deploy/docker-compose.yml down`. Adicione `-v` para apagar também o volume do banco.

### Rodar a API

```bash
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj
```

Com o perfil `http` de `launchSettings.json`, a API responde em `http://localhost:5141`. O perfil `https` usa `https://localhost:7122`.

Em `Development`, a API aplica as migrations ao iniciar e expõe:

- Documentação interativa (Scalar): `http://localhost:5141/scalar`
- OpenAPI: `http://localhost:5141/openapi/v1.json`
- Health check: `http://localhost:5141/health`

### Configuração

| Arquivo | O que define |
|---|---|
| `src/API/Aegon.Api/appsettings.Development.json` | Connection strings de banco e Redis, e o envio de logs ao Seq. |
| `src/API/Aegon.Api/appsettings.json` | Padrões. As connection strings ficam vazias e devem vir do ambiente. |
| `src/API/Aegon.Api/modules.example.json` | Opções do módulo Example: intervalo e tamanho de lote da outbox. |
| `src/API/Aegon.Api/modules.spi.json` | Opções do módulo Spi: intervalo e tamanho de lote da outbox. |
| `src/API/Aegon.Api/modules.accounts.json` | Opções do módulo Accounts: intervalo e tamanho de lote da outbox. |

Não coloque segredos de produção em `appsettings*.json`. Use variáveis de ambiente ou um gerenciador de segredos.

### Testes

```bash
dotnet test Aegon.slnx
```

Os testes ficam dentro de cada módulo:

| Projeto | O que cobre |
|---|---|
| Domain.UnitTests | Regras da entidade, incluindo todos os caminhos de sucesso e de erro. |
| Application.UnitTests | Handlers, validators e handlers de domain event, com EF Core InMemory. |
| IntegrationTests | Fluxo HTTP completo com PostgreSQL real (Testcontainers). Exige Docker em execução. |
| ArchitectureTests | Regras de dependência entre camadas e módulos (NetArchTest). |

O projeto `test/Aegon.ArchitectureTests` cobre regras da solução inteira.

### Coleção do Bruno

1. Abra o Bruno e escolha **Open Collection**.
2. Selecione a pasta raiz do repositório. A coleção está em `.bruno/opencollection.yml`.
3. Use o ambiente **Local**, que define `baseUrl` como `http://localhost:5141`.

A pasta `API/` reúne os endpoints públicos do Aegon (versão `v1`), e `Modules/` reúne os endpoints internos de cada módulo. Quando um endpoint é criado, alterado ou removido, a skill `bruno-collection` mantém a coleção sincronizada.

### Obsidian e o servidor MCP

#### Instalar o Obsidian

1. Instale o Obsidian pelo [site oficial](https://obsidian.md/), na versão desktop.
2. Abra o vault que será usado para o conhecimento do Pix.

#### Instalar o plugin Local REST API with MCP

1. Em **Settings → Community plugins**, desative o modo restrito e clique em **Browse**.
2. Procure por **Local REST API with MCP** (autor: Adam Coddington), clique em **Install** e depois em **Enable**.
3. Abra as configurações do plugin:
   - Ative **Enable insecure HTTP server** e confirme a porta **27123**. O servidor responde em `http://127.0.0.1:27123`.
   - Copie a **API Key**. Ela é um segredo: não cole em arquivos do repositório nem em commits.
4. Mantenha o Obsidian aberto enquanto usar o MCP. Se ele estiver fechado, a conexão é recusada (`ECONNREFUSED`).

> O plugin não funciona em Obsidian mobile.

#### Configurar o MCP no Claude Code

A configuração do servidor MCP no Claude Code é feita pela skill `obsidian-mcp-setup` (em `.claude/skills/`). Peça ao Claude algo como "configura o MCP do Obsidian". A skill confere se o plugin está no ar, pede a API Key e registra o servidor no escopo de usuário, para que a chave não vá para o repositório.

### Segurança

- Nunca commite a API Key do Obsidian nem tokens de qualquer serviço. Use o escopo de usuário do Claude Code, como descrito acima.
- Arquivos `.env*` já estão no `.gitignore`.
- Segredos de produção não vão para `appsettings*.json`.
