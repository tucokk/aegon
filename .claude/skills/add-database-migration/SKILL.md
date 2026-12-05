---
name: add-database-migration
argument-hint: "[<Modulo>]"
description: Cria uma migration do EF Core para o DbContext de um módulo do Aegon, com verificação do resultado. Use quando o usuário pedir para criar, gerar ou ajustar uma migration, ou quando uma entidade, configuração de entidade ou DbSet mudar.
---

# Criar uma migration do EF Core

Objetivo: gerar uma migration única e limpa para a mudança de modelo pedida, no lugar certo, com o schema do módulo, e deixar build e testes passando.

## 1. Perguntas

A chamada pode vir como `/add-database-migration <Modulo>`. O argumento é só o módulo.

**a) Módulo.** Se o argumento não vier, liste os módulos em `src/Modules/` e pergunte com `AskUserQuestion`. Hoje o único é `Example`.

**b) Nome da migration.** Sempre infira o nome; o usuário nunca o passa como argumento:
- Olhe a mudança de modelo (entidades, configurações de entidade, `DbSet`s) e monte o nome em PascalCase com underscores, descrevendo a mudança, como `Create_Database`, `Add_Inbox` ou `Add_Item_Description`.
- Pergunte com `AskUserQuestion` para confirmar. A primeira opção é o nome sugerido, marcado "(Recomendado)". A segunda é "Outro nome", e o usuário digita o nome no campo "Other" se quiser mudar. Não inclua mais opções de nome.

## 2. Localizar o contexto

Para o módulo escolhido, use estes caminhos, que seguem o padrão do `Example`:
- DbContext: `src/Modules/<Modulo>/Aegon.Modules.<Modulo>.Infrastructure/Database/<Modulo>DbContext.cs`. Se o nome não bater, procure a classe que herda de `DbContext` nessa pasta e use-a.
- Projeto de migrations: `src/Modules/<Modulo>/Aegon.Modules.<Modulo>.Infrastructure/Aegon.Modules.<Modulo>.Infrastructure.csproj`.
- Pasta de saída: `Database/Migrations`.
- Startup: `src/API/Aegon.Api/Aegon.Api.csproj`.

Confirme também que o schema do módulo (`Schemas.cs`) é o usado em `HasDefaultSchema` no DbContext.

## 3. Gerar a migration

Antes de gerar, verifique se já existe uma migration não aplicada que cobre a mesma mudança. Se existir, não crie outra: avise o usuário e pergunte se quer ajustar a existente.

```bash
dotnet ef migrations add <NomeDaMigration> \
  --project src/Modules/<Modulo>/Aegon.Modules.<Modulo>.Infrastructure/Aegon.Modules.<Modulo>.Infrastructure.csproj \
  --startup-project src/API/Aegon.Api/Aegon.Api.csproj \
  --context <Modulo>DbContext \
  --output-dir Database/Migrations
```

## 4. Verificar o resultado

Leia o arquivo gerado (`<timestamp>_<NomeDaMigration>.cs`) e confira:
- Só há as operações da mudança pedida. Se aparecer `CreateTable`, `DropTable` ou `AlterTable` de algo que o usuário não mencionou, pare e explique antes de seguir.
- Todas as operações usam `schema: "<schema do módulo>"`. Tabela sem schema vai para `public` e quebra a separação por módulo.
- O `Down` reverte o `Up`. Em `DropColumn` e `DropTable`, a operação precisa existir no `Up` correspondente.
- Não há `DropTable` de tabelas de Outbox ou Inbox, a não ser que a mudança peça isso.

Se algo estiver errado, não edite a migration à mão para consertar um problema de modelo. Corrija o modelo e rode de novo. Para apagar a migration gerada, use:

```bash
dotnet ef migrations remove --force \
  --project src/Modules/<Modulo>/Aegon.Modules.<Modulo>.Infrastructure/Aegon.Modules.<Modulo>.Infrastructure.csproj \
  --startup-project src/API/Aegon.Api/Aegon.Api.csproj \
  --context <Modulo>DbContext
```

`remove` só é seguro se a migration nunca foi aplicada a um banco compartilhado. Se a migration já foi aplicada em algum ambiente, não remova: crie uma migration nova para a correção.

## 5. Verificação

1. `dotnet build Aegon.slnx`: deve compilar sem erros.
2. `dotnet test Aegon.slnx`: os testes de integração do módulo aplicam as migrations em um PostgreSQL novo, então eles são a verificação principal. Todos devem passar.
3. Se houver stack de deploy rodando e a migration mudou tabelas existentes, avise o usuário que o banco local precisa de reset antes de subir de novo.

Se algum passo não puder rodar, diga isso e liste o que ficou sem verificação.

## Regras

- Uma mudança de modelo = uma migration. Não gere migrations separadas para ajustes da mesma mudança sem pedido explícito.
- Não apague migrations já aplicadas em bancos compartilhados e não edite migrations antigas.
- Não rode `docker compose down -v` nem apague volumes de banco sem confirmação explícita do usuário. Se a migration exigir reset de um banco de desenvolvimento, descreva o comando e pergunte antes.
- Não altere `Directory.Build.props` nem `Directory.Packages.props`.
- Não faça commit.
