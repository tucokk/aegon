---
name: create-new-module
argument-hint: "<NomeDoModulo>"
description: Cria um novo módulo no monolito modular do Aegon, com projetos, testes, registro na API, banco, Docker, Bruno e documentação. Use quando o usuário pedir para criar, adicionar ou scaffoldar um módulo de negócio.
---

# Criar um módulo

Objetivo: criar um módulo novo com a mesma estrutura do `Example`, adaptada às escolhas do usuário, e deixar a solução compilando e os testes passando.

Execução:
- Não faça mapeamento nem exploração do repositório. Não use advisor, subagentes ou Explore. Todo o conteúdo necessário está nesta skill, inclusive os modelos da seção "Modelos", no fim.
- Faça as perguntas da seção 1 e depois execute as seções 2 a 9 na ordem, sem pausas para revisão de plano.
- Leia `CLAUDE.md` apenas na seção 8, para editá-lo. Não o leia antes.
- Ao final, reporte o que foi criado e o resultado da seção 9.

## 1. Perguntas obrigatórias

Faça estas perguntas com `AskUserQuestion`, nesta ordem. Não assuma respostas.

**a) Nome do módulo.** A skill pode ser chamada como `/create-new-module <NomeDoModulo>`. Se o argumento vier preenchido (`$ARGUMENTS`), use-o como nome e não pergunte. Se estiver vazio, pergunte com `AskUserQuestion`.

Valide o nome antes de seguir: PascalCase, singular, sem espaços, como `Orders` ou `Customers`. Se for inválido, pergunte de novo com `AskUserQuestion` e explique o motivo. O nome é usado em tudo: pasta, namespace, schema do banco, `modules.<nome>.json` (em minúsculas) e pasta do Bruno. Valide também que não existe `src/Modules/<Nome>/` nem schema com esse nome.

**b) Estilo interno.** Pergunte se o módulo usa Clean Architecture.
- "Sim, Clean Architecture": cria as camadas Domain, Application, Infrastructure, Presentation e IntegrationEvents, mais os projetos de teste.
- "Não, vertical slices": cria um único projeto de código com pastas por funcionalidade (ver seção 3B).

**c) Comunicação com outros módulos.** Pergunte entre as opções abaixo. A recomendação padrão é Integration Events, e ela deve vir como primeira opção, marcada "(Recomendado)".
- "Integration Events (Recomendado)": o módulo publica eventos. Nenhum projeto `PublicApi` é criado.
- "PublicApi com facade": cria também o projeto `PublicApi`, com somente uma interface de métodos e os tipos que ela usa.

**d) Outbox.** Pergunte apenas se o módulo tiver domain events (a maioria terá). A pergunta é só se o Outbox deve ser configurado automaticamente. Não pergunte nada sobre tornar o job genérico: essa questão não faz parte da criação do módulo. Opções:
- "Sim, configurar o Outbox automaticamente": a skill cria o job, a configuração e as opções do módulo (seção 5).
- "Não, configurar o Outbox depois": a skill não cria nada relacionado ao Outbox. Avise o usuário que o módulo ficará sem publicação de domain events até isso ser feito.

## 2. Projetos em comum

Todos os projetos ficam em `src/Modules/<Nome>/` e usam os mesmos `.csproj` do `Example`: SDK-style, sem versões de pacote (elas vêm de `Directory.Packages.props`). Adicione cada projeto ao `Aegon.slnx`, na pasta `/src/Modules/<Nome>/` ou `/src/Modules/<Nome>/tests/` conforme o caso.

Referências de pacote que os projetos usam: `Microsoft.EntityFrameworkCore` em Application, e a suíte de testes com `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `coverlet.collector` e `Shouldly`. Testes de unidade também usam `NSubstitute`, e os de integração usam `Microsoft.AspNetCore.Mvc.Testing` e `Testcontainers.PostgreSql`.

## 3A. Clean Architecture (resposta "Sim" em 1b)

| Projeto | Referências de projeto |
|---|---|
| `Aegon.Modules.<Nome>.Domain` | `Common/Aegon.Common.Domain` |
| `Aegon.Modules.<Nome>.IntegrationEvents` | `Common/Aegon.Common.Application` |
| `Aegon.Modules.<Nome>.Application` | `Common/Aegon.Common.Application`, `Domain`, `IntegrationEvents`. Pacote `Microsoft.EntityFrameworkCore`. `InternalsVisibleTo` para `Aegon.Modules.<Nome>.Application.UnitTests` |
| `Aegon.Modules.<Nome>.Presentation` | `Common/Aegon.Common.Presentation`, `Application` |
| `Aegon.Modules.<Nome>.Infrastructure` | `Common/Aegon.Common.Infrastructure`, `Common/Aegon.Common.Presentation`, `Application`, `Presentation` |
| `Aegon.Modules.<Nome>.Domain.UnitTests` | `Domain` (pacotes de teste de unidade) |
| `Aegon.Modules.<Nome>.Application.UnitTests` | `Application` (pacotes de teste de unidade e `Microsoft.EntityFrameworkCore.InMemory`) |
| `Aegon.Modules.<Nome>.IntegrationTests` | `src/API/Aegon.Api` (pacotes de teste de integração) |
| `Aegon.Modules.<Nome>.ArchitectureTests` | `Infrastructure` (pacotes de teste, mais `NetArchTest.Rules`) |

Os projetos de teste (`Domain.UnitTests`, `Application.UnitTests`, `IntegrationTests` e `ArchitectureTests`) vão para uma pasta de solução chamada `/src/Modules/<Nome>/tests/`, no `Aegon.slnx`, como no `Example`. Os projetos de produção ficam na pasta `/src/Modules/<Nome>/`.

Use `Presentation` e `Infrastructure` como os `.csproj` do `Example`. Projetos com `net11.0`, `ImplicitUsings` e `Nullable` ativos.

Se a escolha em 1c for "PublicApi com facade", crie também `Aegon.Modules.<Nome>.PublicApi`, referenciando somente `Common/Aegon.Common.Application`. Ele contém a interface e os tipos de retorno, e nada de implementação. A implementação fica em `Application` ou `Infrastructure`.

## 3B. Vertical slices (resposta "Não" em 1b)

- Dois projetos de produção:
  - `Aegon.Modules.<Nome>` (o nome do módulo, sem sufixo de camada), em `src/Modules/<Nome>/Aegon.Modules.<Nome>/`. Referencia o projeto `IntegrationEvents`.
  - `Aegon.Modules.<Nome>.IntegrationEvents`, em `src/Modules/<Nome>/Aegon.Modules.<Nome>.IntegrationEvents/`. Referencia `Common/Aegon.Common.Application`.
- O `IntegrationEvents` é sempre um projeto separado, em Clean Architecture e em vertical slices. Não pergunte sobre isso.
- Dentro desse projeto:
  - `Domain/`: as entidades do módulo, com regras e erros. Não depende de nenhuma pasta de feature.
  - `Features/`: a Feature Folder. Cada funcionalidade tem a própria pasta, com endpoint, command ou query, handler, validator e o que mais for preciso, por exemplo `Features/Items/CreateItem/` e `Features/Items/GetItem/`.
  - Os contratos de integração não ficam dentro do projeto principal. Ficam no projeto `IntegrationEvents`.
- Três projetos de teste, na pasta de solução `/src/Modules/<Nome>/tests/`: `Aegon.Modules.<Nome>.UnitTests`, `Aegon.Modules.<Nome>.IntegrationTests` e `Aegon.Modules.<Nome>.ArchitectureTests`. O de arquitetura verifica as regras do próprio módulo, como a de não referenciar outro módulo.
- As pastas `Domain/` e `Features/` são obrigatórias dentro do projeto principal, mesmo sem conteúdo. Como o Git não rastreia pastas vazias, crie um arquivo `.gitkeep` em cada uma.
- Em vertical slices não existe projeto `Application`. Por isso, as interfaces de dados e o `IUnitOfWork` ficam em `Abstractions/Data/` dentro do projeto principal. Também ficam no projeto principal: `Database/` (DbContext, Schemas e migrations), `Outbox/` (se a escolha em 1d for "Sim") e `<Nome>Module.cs`.
- Nos arquivos copiados do `Example` para o Outbox, troque `Application.AssemblyReference.Assembly` pelo `AssemblyReference.Assembly` do projeto principal.
- Se a escolha em 1c for "PublicApi com facade", crie o `PublicApi` como em 3A.

**Regra:** o `IntegrationEvents` é sempre projeto separado. Isso protege a regra de que outros módulos não dependem do código interno de um módulo. Não pergunte ao usuário se ele quer uma exceção a essa regra.

## 4. Registro na solução e no host

1. Adicione os projetos ao `Aegon.slnx`.
2. `src/API/Aegon.Api/Aegon.Api.csproj`: adicione a referência ao projeto `Infrastructure` do módulo (em Clean Architecture) ou ao projeto principal `Aegon.Modules.<Nome>` (em vertical slices).
3. `src/API/Aegon.Api/Dockerfile`: adicione um `COPY` para o `.csproj` de cada projeto de produção do módulo, na lista de restore, antes do `RUN dotnet restore`. Sem isso o build da imagem falha.
4. `src/API/Aegon.Api/Program.cs`:
   - `builder.Services.AddApplication([...])`: inclua o assembly da Application do módulo.
   - `builder.Configuration.AddModuleConfiguration(["example", "<nome em minúsculas>"])`.
   - Chame `builder.Services.Add<Nome>Module(builder.Configuration);`, no mesmo padrão de `AddExampleModule`.

## 5. Configuração, banco e migration

- Crie `src/API/Aegon.Api/modules.<nome>.json` com as opções do módulo. Se não houver nenhuma, use `{}`.
- Crie também `src/API/Aegon.Api/modules.<nome>.Development.json`, com os valores de desenvolvimento das mesmas seções (ver "Modelos"). Se não houver nenhuma opção, use `{}`.
- Crie `Schemas.cs` no módulo (padrão do `Example`) com a constante do schema, em minúsculas.
- Crie o `<Nome>DbContext`, com `UseSnakeCaseNamingConvention()` e `MigrationsHistoryTable` no schema do módulo. Implemente `IUnitOfWork` e as interfaces de contexto de `Application`, como o `ExampleDbContext`.
- No `OnModelCreating` do `<Nome>DbContext`, aplique sempre as quatro configurações de infraestrutura, independentemente das escolhas de 1d, para que a migration inicial crie as tabelas de Outbox e Inbox:
  - `OutboxMessageConfiguration` (`outbox_messages`)
  - `OutboxMessageConsumerConfiguration` (`outbox_message_consumers`)
  - `InboxMessageConfiguration` (`inbox_messages`)
  - `InboxMessageConsumerConfiguration` (`inbox_message_consumers`)
  
  Essas classes ficam em `Common.Infrastructure` (`Outbox/` e `Inbox/`). Sem a aplicação delas, a tabela não é criada, mesmo que o código do Outbox ou do Inbox exista.
- Aplicar a migration no startup da API: em `src/API/Aegon.Api/Extensions/MigrationExtensions.cs`, adicione `ApplyMigration<<Nome>DbContext>(scope);` dentro de `ApplyMigrations`, e o `using` do namespace do DbContext do módulo. Sem isso, o schema do módulo não é criado em Development, mesmo com a migration gerada.
- Na factory de teste de integração do módulo (`IntegrationTestWebAppFactory`), o `InitializeAsync` precisa migrar o `<Nome>DbContext` também. Sem isso, os testes de integração rodam sem as tabelas.
- Crie o método `Add<Nome>Module` em `<Nome>Module.cs` (Infrastructure), registrando o DbContext e as interfaces, e chamando `AddDomainEventHandlers` e `AddEndpoints`.
- Gere a migration inicial no projeto `Infrastructure` do módulo. O nome da migration deve descrever a criação do schema.
- Se a escolha em 1d for "Sim", copie estes quatro arquivos do `Example` para `src/Modules/<Nome>/Aegon.Modules.<Nome>.Infrastructure/Outbox/`: `ProcessOutboxJob.cs`, `ConfigureProcessOutboxJob.cs`, `OutboxOptions.cs` e `IdempotentDomainEventHandler.cs`. Copie o `IdempotentDomainEventHandler` somente se o módulo tiver domain events, porque o `AddDomainEventHandlers` depende dele. Sem domain events, não copie. Nos três, troque o namespace para `Aegon.Modules.<Nome>.Infrastructure.Outbox`, a string `example.outbox_messages` por `{Schemas.<Nome>}.outbox_messages` (todo SQL cru do módulo usa a constante de `Schemas.cs`, nunca o nome do schema escrito à mão; transforme o literal em `$"""..."""`), `ModuleName = "Example"` por `"<Nome>"`, e a referência à `Application.AssemblyReference` pela do módulo novo. Não copie `OutboxMessage`: ela fica em `Common.Infrastructure`. No `IdempotentDomainEventHandler`, troque `example.outbox_message_consumers` por `{Schemas.<Nome>}.outbox_message_consumers`. Em vertical slices o decorator fica no mesmo assembly dos handlers: no `AddDomainEventHandlers`, filtre `t is { IsAbstract: false, IsGenericTypeDefinition: false }`, senão o próprio `IdempotentDomainEventHandler<>` é registrado como handler e a API não sobe. As opções ficam na seção `<Nome>:Outbox` do `modules.<nome>.json` (ver "Modelos").

## 6. Testes de arquitetura da solução

Em `test/Aegon.ArchitectureTests/Layers/ModuleTests.cs`, há um teste para o `Example` (`ExampleModule_ShouldNotReferenceAnyOtherModule`). Adicione um teste análogo para o módulo novo, com os assemblies dele. Assim a regra de não referenciar outros módulos vale para todos.

Se o módulo usar Clean Architecture, o `ArchitectureTests` do módulo também deve ter a classe de camadas (`LayerTests`), copiada do `Example` e com os nomes trocados.

## 7. Bruno

Crie `.bruno/Modules/<Nome>/folder.yml`, no formato do `.bruno/Modules/Examples/folder.yml`. Os endpoints do módulo são criados depois, pela skill `bruno-collection`. Não crie requests aqui.

## 8. Documentação

- `CLAUDE.md`: adicione o módulo na seção "Visão geral" e em "Estrutura", e registre a escolha de comunicação e de estilo, se for diferente do padrão.
- `docs/architecture/`: atualize o SVG de visão geral (`modular-monolith.svg`) e o de fronteiras (`module-boundaries.svg`) para incluir o módulo. Use o mesmo estilo dos existentes. Não desenhe setas de eventos (publicação ou consumo) enquanto o módulo não publicar nem consumir eventos de fato. O módulo aparece na fronteira, sem seta, e a seta é adicionada quando o código correspondente existir.
- `README.md`: adicione o módulo na árvore de `src/Modules/` da seção "Estrutura de pastas".

## 9. Verificação

Rode os testes sem esperar pedido do usuário. A skill só termina quando todos os passos abaixo passarem:

- Os passos 1 e 2 são obrigatórios. Se algum falhar, leia o erro, corrija a causa no código ou na configuração, e rode de novo. Repita até passar.
- Se o mesmo passo falhar três vezes seguidas, pare, mostre o erro ao usuário e liste o que ainda falha. Não marque a skill como concluída.
- Os passos 3 a 5 são verificações adicionais, na mesma ordem.
- Projetos de teste vazios são aceitos quando o módulo ainda não tem lógica. Nesse caso, `dotnet test` sai com código 0 e mostra "No test is available" para eles. Não crie testes fictícios para preencher. Informe isso no resumo final.

1. `dotnet build Aegon.slnx`: deve compilar sem erros.
2. `dotnet test Aegon.slnx`: todos os testes devem passar, inclusive os de arquitetura.
3. Conferir o Dockerfile: a lista de `COPY` deve bater com os projetos de produção do módulo.
4. Se Docker estiver disponível, rodar `docker build -f src/API/Aegon.Api/Dockerfile .` para validar a imagem.
5. Confirmar que a skill `bruno-collection` foi usada quando houver endpoints.

Se algum passo não puder ser executado (por exemplo, Docker parado), diga isso ao usuário e liste o que ficou sem verificação.

## Modelos

Substitua `<Nome>` (PascalCase) e `<nome>` (minúsculas) em todos os modelos. Os caminhos relativos são os de um projeto em `src/Modules/<Nome>/<Projeto>/`.

### Projeto de produção (`.csproj`)

`net11.0`, `ImplicitUsings` e `Nullable` vêm de `Directory.Build.props`, então o `.csproj` só precisa de `Sdk`, as referências e os pacotes sem versão. Para referência a Common use `..\..\..\Common\<Projeto>\<Projeto>.csproj`. Para referência a outro projeto do módulo use `..\<Projeto do módulo>\<Projeto do módulo>.csproj`.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore" />   <!-- só se o projeto usar EF Core -->
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\..\Common\Aegon.Common.Domain\Aegon.Common.Domain.csproj" />
  </ItemGroup>
</Project>
```

Infrastructure e Presentation do `Example` declaram `TargetFramework`, `ImplicitUsings` e `Nullable` explicitamente. Use o mesmo bloco `<PropertyGroup>` neles.

### Projeto de teste (`.csproj`)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="coverlet.collector">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="Shouldly" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\Aegon.Modules.<Nome>.<Projeto testado>\Aegon.Modules.<Nome>.<Projeto testado>.csproj" />
  </ItemGroup>
</Project>
```

Pacotes extras por tipo de teste: Unit (Application) adiciona `NSubstitute` e `Microsoft.EntityFrameworkCore.InMemory`. Integration adiciona `Microsoft.AspNetCore.Mvc.Testing` e `Testcontainers.PostgreSql`, e referencia `src/API/Aegon.Api/Aegon.Api.csproj` com `..\..\..\..\..\API\Aegon.Api\Aegon.Api.csproj`. Architecture adiciona `NetArchTest.Rules`.

### AssemblyReference.cs

Crie em cada projeto de produção que tenha tipos públicos usados pelos testes de arquitetura ou pelo `Program.cs`: Domain, Application e Presentation (em Clean Architecture), ou o projeto único em vertical slices. Use o namespace do projeto:

```csharp
using System.Reflection;

namespace Aegon.Modules.<Nome>.Domain;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
```

Troque `Domain` pelo sufixo do projeto (`Application`, `Presentation`).

### Solução (`Aegon.slnx`)

```xml
  <Folder Name="/src/Modules/<Nome>/">
    <Project Path="src/Modules/<Nome>/Aegon.Modules.<Nome>.Domain/Aegon.Modules.<Nome>.Domain.csproj" />
    <!-- demais projetos de produção -->
  </Folder>
  <Folder Name="/src/Modules/<Nome>/tests/">
    <Project Path="src/Modules/<Nome>/Aegon.Modules.<Nome>.Domain.UnitTests/Aegon.Modules.<Nome>.Domain.UnitTests.csproj" />
    <!-- demais projetos de teste -->
  </Folder>
```

### Dockerfile

Uma linha por projeto de produção, depois das linhas do `Example` e antes de `RUN dotnet restore`:

```dockerfile
COPY ["src/Modules/<Nome>/Aegon.Modules.<Nome>.<Projeto>/Aegon.Modules.<Nome>.<Projeto>.csproj", "src/Modules/<Nome>/Aegon.Modules.<Nome>.<Projeto>/"]
```

### Program.cs

```csharp
builder.Services.AddApplication([
    Aegon.Modules.Example.Application.AssemblyReference.Assembly,
    Aegon.Modules.<Nome>.Application.AssemblyReference.Assembly
]);

builder.Configuration.AddModuleConfiguration(
    ["example", "<nome>"]);

builder.Services.Add<Nome>Module(builder.Configuration);
```

Inclua o `Add<Nome>Module` ao lado de `AddExampleModule`. Se o módulo não tiver Application com `AssemblyReference`, crie esse arquivo com o mesmo padrão do `Example`.

### Schemas.cs (Infrastructure)

```csharp
namespace Aegon.Modules.<Nome>.Infrastructure.Database;

internal static class Schemas
{
    internal const string <Nome> = "<nome>";
}
```

### <Nome>Module.cs (Infrastructure)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.<Nome>.Infrastructure.Database;

namespace Aegon.Modules.<Nome>.Infrastructure;

public static class <Nome>Module
{
    extension(IServiceCollection services)
    {
        public IServiceCollection Add<Nome>Module(IConfiguration configuration)
        {
            services.Add<Nome>Infrastructure(configuration);
            services.AddEndpoints(Presentation.AssemblyReference.Assembly);

            return services;
        }

        private void Add<Nome>Infrastructure(IConfiguration configuration)
        {
            services.AddDbContext<<Nome>DbContext>((sp, options) =>
                options
                    .UseNpgsql(
                        configuration.GetConnectionString("Database"),
                        npgsqlOptions => npgsqlOptions
                            .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.<Nome>))
                    .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>())
                    .UseSnakeCaseNamingConvention());

            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<<Nome>DbContext>());
        }
    }
}
```

Se a escolha em 1d for "Sim", adicione dentro de `Add<Nome>Infrastructure`:

```csharp
services.Configure<OutboxOptions>(configuration.GetSection("<Nome>:Outbox"));
services.ConfigureOptions<ConfigureProcessOutboxJob>();
```

Remova o `AddInterceptors` se a escolha em 1d for "Não". Adicione `AddDomainEventHandlers` (copiado do `ExampleModule`) apenas se houver domain events. Adicione as linhas de `Application` (`IApplicationDbContext`) somente em Clean Architecture.

### <Nome>DbContext.cs (Infrastructure)

```csharp
using Microsoft.EntityFrameworkCore;
// Clean Architecture: Application.Abstractions.Data. Em vertical slices: Abstractions.Data (projeto principal).
using Aegon.Modules.<Nome>.Application.Abstractions.Data;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;


namespace Aegon.Modules.<Nome>.Infrastructure.Database;

public sealed class <Nome>DbContext(DbContextOptions<<Nome>DbContext> options) : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.<Nome>);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
```

Os `DbSet`s e as configurações de entidade entram aqui quando o módulo tiver entidades. Implemente `IApplicationDbContext` (Application) só em Clean Architecture.

### modules.<nome>.json

```json
{}
```

Se a escolha em 1d for "Sim", substitua por:

```json
{
  "<Nome>": {
    "Outbox": {
      "IntervalInSeconds": 15,
      "BatchSize": 20,
      "MaxAttempts": 5
    }
  }
}
```

### modules.<nome>.Development.json

```json
{
  "<Nome>": {
    "Outbox": {
      "IntervalInSeconds": 15,
      "BatchSize": 20
    }
  }
}
```

Sem Outbox, use `{}`.

A chave `<Nome>` deve ser igual ao nome usado em `GetSection(...)` no `<Nome>Module.cs`, que é `<Nome>:Outbox`. Esse nome também é o que o `AddModuleConfiguration` carrega pelo arquivo `modules.<nome>.json`.

## Regras

- Não crie endpoints, handlers ou domínio além do estrutural do módulo, a não ser que o usuário peça. O módulo nasce com estrutura, não com regra de negócio.
- Não altere `Directory.Build.props` nem `Directory.Packages.props`. Se um pacote novo for necessário, avise o usuário.
- Não apague `bin/` nem `obj/`.
- Não faça commit.
