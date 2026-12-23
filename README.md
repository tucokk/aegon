# Aegon

## Sumário

- [Objetivo](#objetivo)
- [Arquitetura](#arquitetura)
  - [Diagrama de arquitetura](#diagrama-de-arquitetura)
- [Configuração do ambiente local](#configuração-do-ambiente-local)
  - [.NET](#net)
  - [Docker](#docker)
  - [Bruno](#bruno)
  - [Comandos úteis](#comandos-úteis)
- [Observabilidade](#observabilidade)
- [Documentação](#documentação)
  - [Decisões](#decisões)
  - [Roadmaps](#roadmaps)

## Objetivo

O Aegon é um projeto de estudo que implementa um PSP (prestador de serviços de pagamento) participante direto do arranjo Pix, seguindo a [documentação oficial do Banco Central](https://www.bcb.gov.br/estabilidadefinanceira/pix). Uma cópia dos documentos usados, com versão e vigência, fica no [acervo do repositório](docs/bacen/README.md).

O sistema guarda as contas e o saldo dos clientes, envia e recebe Pix pelo SPI com mensagens ISO 20022 e, mais adiante, gerencia chaves Pix no DICT. Como o ambiente de homologação do BCB é fechado, tudo roda contra um Banco Central simulado.

## Arquitetura

O Aegon é um **monolito modular**: um único processo, a API, hospeda vários módulos de negócio. Cada módulo é dono dos seus dados e do seu código, como se fosse um serviço separado, mas é publicado junto com os outros.

- Cada módulo tem as próprias camadas e o próprio schema no PostgreSQL. Nenhum módulo lê as tabelas de outro.
- Um módulo não referencia o código interno de outro. Os testes de arquitetura garantem essa regra.
- Por padrão, os módulos se comunicam por **eventos de integração**, de forma assíncrona, por um barramento em memória (MassTransit).
- Quando um módulo precisa de uma resposta imediata, chama a **API pública** do outro, de forma síncrona.
- Dentro do módulo, os eventos de domínio são gravados numa **outbox** na mesma transação dos dados e processados depois por um job. Assim, um evento nunca se perde nem é publicado sem que a mudança tenha sido salva.

### Diagrama de arquitetura

O diagrama usa uma loja virtual como exemplo, só para ilustrar o conceito. Os módulos do Aegon seguem o mesmo desenho.

![Diagrama de um monolito modular, com uma loja virtual como exemplo](docs/images/architecture.svg)

- **Linha cheia:** chamada síncrona. Pedidos pergunta ao Estoque, pela API pública, se o produto está disponível, porque precisa da resposta antes de seguir.
- **Linha tracejada:** evento assíncrono. Pedidos publica `PedidoCriado` e não espera ninguém; Pagamentos reage e publica `PagamentoAprovado`, que o Estoque usa para dar baixa.
- Cada módulo grava só no próprio schema.

## Configuração do ambiente local

### .NET

Pré-requisitos:

- .NET SDK 11
- `dotnet-ef` global, para criar migrations: `dotnet tool install --global dotnet-ef`

Com a infraestrutura de pé (ver [Docker](#docker)), rode a API:

```bash
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj
```

Em Development, a API aplica as migrations de todos os módulos na inicialização.

| Serviço | Endereço |
|---|---|
| API | http://localhost:5141 |
| Documentação da API (Scalar) | http://localhost:5141/scalar |
| ICOM simulada do BCB (módulo `Bacen`) | http://localhost:5142 |

### Docker

Suba a infraestrutura (PostgreSQL, Redis e Aspire Dashboard) pelo [compose da raiz](docker-compose.yml):

```bash
docker compose up -d
```

| Serviço | Endereço |
|---|---|
| PostgreSQL | `localhost:5432`, banco `aegon`, usuário `postgres` e senha `postgres` |
| Redis | `localhost:6379` |
| Aspire Dashboard (traces, logs e métricas) | http://localhost:18888 |

Para subir tudo em containers, inclusive a API, use o [compose de deploy](deploy/docker-compose.yml). Pare o compose da raiz antes, porque os dois usam as mesmas portas. No deploy, a telemetria vai para o Seq, em http://localhost:8081.

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

### Bruno

A [coleção do Bruno](.bruno/) tem as requisições da API, organizadas por módulo. Para usar:

1. Instale o [Bruno](https://www.usebruno.com/).
2. Abra a pasta da coleção no Bruno.
3. Selecione o ambiente [Local](.bruno/environments/Local.yml), que aponta para a API em http://localhost:5141 (`baseUrl`) e para a ICOM simulada em http://localhost:5142 (`icomUrl`).

A coleção acompanha os endpoints: quem cria, altera ou remove um endpoint atualiza a coleção no mesmo PR.

### Comandos úteis

Build e testes (os testes de integração precisam do Docker, por causa do Testcontainers):

```bash
dotnet build Aegon.slnx
dotnet test Aegon.slnx
```

Rodar um teste ou uma classe de testes:

```bash
dotnet test <caminho do .csproj> --filter "FullyQualifiedName~NomeDoTeste"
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

## Observabilidade

| O quê | Onde | Detalhes |
|---|---|---|
| Traces | [Aspire Dashboard](http://localhost:18888) (local) ou [Seq](http://localhost:8081) (deploy) | OpenTelemetry: requisições HTTP, commands e queries, comandos do PostgreSQL, MassTransit e cada mensagem da outbox e da inbox com os seus handlers. A outbox guarda o contexto do trace, então um Pix inteiro, do pacs.008 ao ACSC, é um trace só. |
| Logs | Os mesmos | Logs estruturados (Serilog) enviados por OTLP, ligados ao trace e ao span, e no console com o `TraceId`. Um registro por requisição HTTP. |
| Métricas | [Aspire Dashboard](http://localhost:18888) | ASP.NET Core, HttpClient, runtime do .NET e Npgsql. O Seq não recebe métricas, então o deploy não as envia. |
| Health check | http://localhost:5141/health | Verifica a conexão com o PostgreSQL e com o Redis. |

## Documentação

- [Ideia e escopo](docs/IDEA.md): milestones, jornadas e requisitos. É a fonte do escopo.
- [Acervo do BCB](docs/bacen/README.md): documentação oficial do Pix (regulamento, SFN, SPI, DICT, MED), com versão e vigência de cada documento.
- [Módulo Bacen](docs/modules/bacen/README.md): o simulador do BCB, com domínio, mensagens, fluxos e configuração.
- [Regras do repositório](docs/rules/RULES.md).

### Decisões

Cada spike termina numa decisão registrada no card do Jira e na [pasta de decisões](docs/decisions/).

### Roadmaps

As milestones e os épicos do Jira estão no [roadmap](docs/ROADMAP.md).
