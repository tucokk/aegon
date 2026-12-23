# Bacen

Simulador do Banco Central: a ICOM (a API HTTP do SPI), o SPI (validação, liquidação nas contas PI e repasse dos Pix) e o PSP do outro lado de cada Pix. O Aegon fala com ele só por HTTP, como falaria com o BCB real.

A documentação de negócio, com o domínio, as mensagens, os fluxos e a configuração, está em [`docs/modules/bacen/`](../../../docs/modules/bacen/README.md).

## Como ele se encaixa

```mermaid
flowchart LR
    subgraph API["Aegon.Api (um processo)"]
        direction LR
        subgraph P1[":5141 API do Aegon"]
            Aegon["Módulos do Aegon"]
        end
        subgraph P2[":5142 ICOM simulada"]
            ICOM["Rotas da ICOM<br/>/api/v1/in, /api/v1/out"]
            SIM["Rotas do simulador<br/>/api/v1/simulator"]
        end
    end
    PSP["Participante<br/>(Aegon, Bruno, testes)"] -- "POST mensagens<br/>GET stream" --> ICOM
    Dev["Bruno / testes"] --> SIM
    ICOM --> DB[("PostgreSQL<br/>schema bacen")]
    SIM --> DB
    Outbox["ProcessOutboxJob<br/>(Quartz, 1 s)"] --> DB
```

- **Duas portas no mesmo processo.** A ICOM fica na porta de `Bacen:Icom:Port` (5142), separada da API do Aegon por `RequireHost`. As rotas da ICOM são as do manual; as do simulador (`/api/v1/simulator/...`) servem para testar à mão.
- **Problem+xml.** Toda resposta de erro na porta da ICOM sai em `application/problem+xml`, inclusive os 404 e 405 do roteamento (`UseBacenModule`, chamado antes do `UseRouting` no `Program.cs`).
- **Nenhuma referência a outros módulos.** O `Bacen` não tem `PublicApi` nem `IntegrationEvents`, e ninguém o referencia. O futuro `Spi` vai chamá-lo por HTTP.

## Organização

O módulo é um projeto só, em vertical slices:

```text
Aegon.Modules.Bacen/
├── BacenModule.cs           registro de serviços, rotas e middleware
├── Domain/                  entidades e regras: PiAccount, Payment, InboundMessage, OutboundMessage, OutboundStream
├── Features/                uma pasta por assunto, cada slice com Command, Handler e Endpoint juntos
│   ├── Messages/            POST /in, validação, fila de saída pelo simulador
│   ├── Streams/             stream com long polling, confirmação, reentrega e expiração
│   ├── Payments/            ciclo do Pix: pacs.008, pacs.002 e timeout
│   ├── PiAccounts/          contas PI: abertura, consulta e aporte
│   ├── Catalog/             versões das mensagens
│   ├── SimulatedPsp/        o PSP do outro lado
│   └── Failures/            latência, 503, token bucket e opções das falhas
├── Application/Abstractions/  interfaces que as slices usam: leitura e escrita de mensagens, validação, custo
├── Infrastructure/          ISO 20022 (XML e XSD), implementação das abstrações, outbox
├── Icom/                    problem+xml, filtros, Host, OpenAPI da ICOM
├── Simulator/               marcador das rotas do simulador
├── Database/                BacenDbContext, locks com FOR UPDATE, configurações e migrations
└── Xml/                     construtor de XML usado nas mensagens
```

**Regra de dependência** (verificada pelos `ArchitectureTests` do módulo): `Domain`, `Application` e `Features` não dependem de `Infrastructure`, `System.Xml`, Npgsql nem Dapper. Tudo o que é XML fica atrás de uma interface em `Application/Abstractions` e é implementado em `Infrastructure`.

## Como uma mensagem anda

```mermaid
sequenceDiagram
    autonumber
    participant A as Aegon (99999010)
    participant ICOM as ICOM
    participant OB as Outbox
    participant SPI as SPI (handlers)
    participant R as PSP simulado (99999020)

    A->>ICOM: POST pacs.008
    ICOM-->>A: 201 PI-ResourceId
    OB->>SPI: ValidateMessage
    OB->>SPI: ProcessCreditTransfer: bloqueia o valor na conta PI
    SPI->>R: pacs.008 na fila do recebedor
    OB->>R: ConsumeMessage: responde pacs.002 ACSP
    OB->>SPI: ValidateMessage
    OB->>SPI: ProcessPaymentStatusReport: liquida
    SPI->>A: pacs.002 ACSC na fila do pagador
    A->>ICOM: GET stream
    ICOM-->>A: pacs.002 ACSC
```

Cada passo depois do 201 é um domain event processado pela outbox, numa transação própria. As movimentações nas contas PI travam as linhas com `FOR UPDATE` (`BacenDbContext.Locks`). Os fluxos completos, incluindo recusa, rejeição do SPI, ordem repetida e timeout, estão em [`fluxos.md`](../../../docs/modules/bacen/fluxos.md).

## Jobs

| Job | Intervalo | O que faz |
|---|---|---|
| `ProcessOutboxJob` | `Bacen:Outbox:IntervalInSeconds` | Entrega os domain events aos handlers. |
| `ExpireIdleStreams` | 30 s | Marca como `Expired` os streams sem atividade. |
| `RejectOverduePayments.Job` | 1 s | Dispara o command que rejeita com AB03 os Pix fora do prazo. |

## Configuração

Fica em `src/API/Aegon.Api/modules.bacen.json` (valores do BCB real) e `modules.bacen.Development.json` (sem as falhas aleatórias). Cada chave está explicada em [`configuracao.md`](../../../docs/modules/bacen/configuracao.md).

## Rodar e testar

```bash
docker compose up -d
dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj    # ICOM em http://localhost:5142

dotnet test src/Modules/Bacen/Aegon.Modules.Bacen.UnitTests
dotnet test src/Modules/Bacen/Aegon.Modules.Bacen.ArchitectureTests
dotnet test src/Modules/Bacen/Aegon.Modules.Bacen.IntegrationTests    # precisa de Docker
```

- **À mão:** a pasta `Modules/Bacen` do Bruno (`.bruno/`) tem um request por rota, com a variável `icomUrl`. O caminho mais curto de um Pix é **Send Message**, esperar uns 3 s e **Start Stream**.
- **Scalar:** a ICOM aparece no documento `bacen`, em `http://localhost:5141/scalar`.
- **Testes de integração:** sobem a API com PostgreSQL real e desligam o Quartz. Os jobs rodam à mão (`RunProcessOutboxJobUntilIdleAsync`), e as falhas simuladas começam desligadas.
