# Aegon

## Sumário

- [Objetivo do sistema](#objetivo-do-sistema)
- [Arquitetura do sistema](#arquitetura-do-sistema)
- [Configuração local](#configuração-local)
  - [Comandos úteis](#comandos-úteis)

## Objetivo do sistema

O Aegon é um projeto de estudo que implementa um PSP (prestador de serviços de pagamento) participante direto do arranjo Pix, seguindo a documentação oficial do Banco Central em `docs/pix/`.

O sistema guarda as contas e o saldo dos clientes, envia e recebe Pix pelo SPI com mensagens ISO 20022 e, mais adiante, gerencia chaves Pix no DICT. Tudo roda contra um Banco Central simulado.

A evolução é por features de ponta a ponta, descritas em [`docs/produto/roadmap.md`](docs/produto/roadmap.md).

## Arquitetura do sistema

O Aegon é um monolito modular. A API é o único processo e hospeda todos os módulos. Cada módulo tem as próprias camadas e o próprio schema no PostgreSQL, e não pode referenciar o código interno de outro módulo. Os testes de arquitetura garantem essa regra.

```mermaid
flowchart LR
    subgraph API["Aegon.Api"]
        Spi["Spi<br/>(mensagens do Pix)"]
        Accounts["Accounts<br/>(contas e saldo)"]
        Example["Example<br/>(módulo de referência)"]
    end

    Spi -. "Accounts.PublicApi<br/>(síncrono, planejado)" .-> Accounts
    Accounts -. "eventos de integração<br/>(planejado)" .-> Spi

    API --> DB[("PostgreSQL<br/>um schema por módulo")]
    API --> Redis[("Redis<br/>cache")]
    API --> Seq["Seq<br/>logs"]
```

As linhas tracejadas mostram como os módulos vão se comunicar, e nenhuma delas existe ainda:

- Por padrão, os módulos conversam por eventos de integração, com MassTransit em memória.
- Quando um módulo precisa de uma resposta imediata, chama o projeto `PublicApi` do outro. O `Spi` vai reservar e debitar o saldo no `Accounts` por esse caminho.
- Dentro de cada módulo, os eventos de domínio passam por uma outbox, processada por um job.

Estado dos módulos:

| Módulo | Situação |
|---|---|
| `Accounts` | Domínio de cliente, conta, reserva e movimentação, com casos de uso de cadastro e abertura de conta. Ainda sem endpoints. |
| `Spi` | Só a estrutura do módulo. |
| `Example` | Módulo de referência para criar os próximos. |
| `Dict` | Planejado, para as chaves Pix. |
| `Bacen` | Planejado, simula o Banco Central (SPI e o PSP do outro lado). |

## Configuração local

Pré-requisitos:

- .NET SDK 11
- Docker, para a infraestrutura e os testes de integração (Testcontainers)
- `dotnet-ef` instalado globalmente, para criar migrations: `dotnet tool install --global dotnet-ef`
- [Bruno](https://www.usebruno.com/), opcional, para chamar a API pela coleção em `.bruno/`

Suba a infraestrutura (PostgreSQL, Redis e Seq):

```bash
docker compose up -d
```

Rode a API:

```bash
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj
```

Em Development, a API aplica as migrations de todos os módulos na inicialização. Não há segredos nem `.env` a configurar: as credenciais de desenvolvimento estão em `appsettings.Development.json` e no `docker-compose.yml`.

| Serviço | Endereço |
|---|---|
| API | http://localhost:5141 |
| Documentação da API (Scalar) | http://localhost:5141/scalar |
| Health check | http://localhost:5141/health |
| Seq (logs) | http://localhost:8081 |
| PostgreSQL | `localhost:5432`, banco `aegon`, usuário `postgres` e senha `postgres` |
| Redis | `localhost:6379` |

Para subir tudo em containers, inclusive a API, use o compose de `deploy/`. Pare o compose da raiz antes, porque os dois usam as mesmas portas.

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

### Comandos úteis

Build e testes:

```bash
dotnet build Aegon.slnx
```

```bash
dotnet test Aegon.slnx
```

Criar uma migration para um módulo (troque `<Modulo>` e `<NomeDaMigration>`):

```bash
dotnet ef migrations add <NomeDaMigration> \
  --project src/Modules/<Modulo>/Aegon.Modules.<Modulo>.Infrastructure/Aegon.Modules.<Modulo>.Infrastructure.csproj \
  --startup-project src/API/Aegon.Api/Aegon.Api.csproj \
  --context <Modulo>DbContext \
  --output-dir Database/Migrations
```

Parar a infraestrutura e apagar o volume do banco:

```bash
docker compose down -v
```

No Claude Code, o repositório tem skills e agentes próprios:

| Comando ou agente | Para quê |
|---|---|
| `/create-new-module` | Cria um módulo novo a partir do `Example` |
| `/add-database-migration` | Cria e confere uma migration |
| `/bruno-collection` | Atualiza a coleção do Bruno com os endpoints |
| `pix-spi-regras` | Pesquisa regras do SPI e das mensagens ISO 20022 em `docs/pix/` |
| `pix-dict-researcher` | Pesquisa regras do DICT em `docs/pix/dict/` |
| `pix-pm` | Transforma o roadmap em épicos e histórias para o Jira |
