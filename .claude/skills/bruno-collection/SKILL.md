---
name: bruno-collection
description: Mantém a collection do Bruno (.bruno/) sincronizada com os endpoints da API do Aegon. Use sempre que um endpoint for criado, alterado ou removido (controllers/endpoints em src/API ou src/Modules/*/Presentation, rotas, parâmetros, body ou respostas), ou quando o usuário pedir para criar ou atualizar requests do Bruno.
---

# Manter a collection do Bruno

Objetivo: cada endpoint exposto pela API tem um request correspondente em `.bruno/`, com a URL, os parâmetros, o body de exemplo e a documentação atualizados. A collection nunca pode ficar para trás do código.

## Quando ativar

- Um endpoint novo foi criado: crie o request.
- Um endpoint existente mudou (rota, método, parâmetro, body, nome): atualize o request.
- Um endpoint foi removido: remova o request.
- O usuário pediu para criar ou atualizar a collection.

Ao final de qualquer mudança de endpoint, a collection precisa refletir o código antes de encerrar a tarefa.

## Estrutura

A collection fica na raiz `.bruno/`, que se chama `Aegon` (`info.name` em `.bruno/opencollection.yml`).

| Origem do endpoint | Pasta no Bruno |
|---|---|
| API pública do Aegon, rotas gerais expostas ao consumidor (ex.: `/health`) | `.bruno/API/v1/` |
| APIs internas dos módulos (ex.: endpoints do módulo Example) | `.bruno/Modules/Examples/` |

- `API/` é a API pública do Aegon. Só entram aqui os endpoints que o consumidor externo usa, com versão (`v1`).
- `Modules/` são as APIs internas de cada módulo. Cada módulo tem sua pasta com os endpoints dele.
- Na dúvida se um endpoint é público ou interno, use a ferramenta `AskUserQuestion` com as opções "API pública (`API/v1`)" e "API interna do módulo (`Modules/<Módulo>`)" antes de criar o request.

Ao criar um novo módulo, adicione `.bruno/Modules/<NomeDoModulo>/` com um `folder.yml` e use a mesma convenção. Se o nome da pasta não bater com o nome do módulo no código, use o nome que o usuário escolheu e avise.

Cada pasta tem um `folder.yml`:

```yaml
info:
  name: Examples
  type: folder
  seq: 1
```

## Arquivo de request

Um arquivo `.yml` por endpoint, nomeado com o verbo e o recurso em português ou inglês conforme as pastas existentes (ex.: `Create Item.yml`, `Get Item.yml`).

```yaml
info:
  name: Get Item
  type: http
  seq: 3

http:
  method: GET
  url: "{{baseUrl}}/items/:id"
  params:
    - name: id
      value: d535abea-3d4d-4223-bbc0-ef105a198936
      type: path

settings:
  encodeUrl: true
  timeout: 0
  followRedirects: true
  maxRedirects: 5

docs: |-
  Descrição curta do endpoint e dos status codes esperados.
```

Regras:
- `seq` começa em 1 em cada pasta e segue a ordem de criação. Ao inserir um request, renumere os irmãos só se a ordem precisar mudar.
- O nome do arquivo é igual ao `info.name`.
- `url` sempre começa com `"{{baseUrl}}"` e usa aspas.

## Parâmetros

**Path params** seguem sempre este padrão:
- Na URL, use `:nome` (ex.: `"{{baseUrl}}/items/:id"`).
- No bloco `params`, declare cada um com `type: path` e um `value` de exemplo válido. Para `Guid`, use um GUID real, não um placeholder. Para IDs usados em testes manuais, use um id que exista no banco local.
- Não use `{{itemId}}` na URL. Variáveis de ambiente são para `baseUrl` e credenciais, não para parâmetros de rota.

**Query params**: declare no bloco `params` com `type: query`, `name` e `value`, e não coloque a query string na URL.

**Body**: use `type: json` e um exemplo que siga exatamente o record de request do endpoint (ex.: `CreateItemRequest`):

```yaml
http:
  method: POST
  url: "{{baseUrl}}/items"
  body:
    type: json
    data: |-
      {
        "name": "Sample item",
        "description": "Sample description"
      }
```

Campos nulos ou opcionais aparecem com `null` ou são omitidos, conforme o caso. Não inclua campos que o endpoint não aceita.

## Documentação (`docs`)

Inclua uma linha descrevendo o que o endpoint faz e os status codes esperados, por exemplo `Expects 404 Not Found`. Documente pré-requisitos (ex.: "rode Create Item antes"). Não repita o código do endpoint.

## Variáveis e ambiente

- `baseUrl` vale como padrão da collection, em `request.vars.req` de `.bruno/opencollection.yml`. Não mude esse valor sem motivo, e não remova o bloco `config.proxy` que o Bruno gerou.
- O ambiente `Local` (`.bruno/environments/Local.yml`) também define `baseUrl`. Se a URL de um ambiente novo for diferente, crie um arquivo em `environments/` em vez de editar o `Local`.
- Nunca grave tokens, senhas ou chaves de API em arquivos da collection. Use variáveis secretas.

## Schema válido

Sempre que um endpoint for criado ou alterado, gere o request com um schema válido, sem esperar pedido do usuário. Um request só é considerado correto se passar em todos estes critérios:

- `info` tem `name` (igual ao nome do arquivo), `type: http` e `seq` inteiro.
- `http` tem `method` (um de GET, POST, PUT, PATCH, DELETE) e `url` começando com `"{{baseUrl}}"`.
- Cada `:nome` na URL tem um item correspondente em `params` com `type: path`, e cada item `type: path` aparece na URL.
- Cada item de `params` com `type: query` tem `name` e `value`, e a query string não aparece na URL.
- Se houver `body`, ele tem `type: json` e o `data` é um JSON válido (confirme com `json.loads`).
- `settings` e `docs` estão presentes.

Para validar, rode este script sobre o arquivo criado ou alterado (ajuste o caminho):

```bash
python3 - <<'EOF'
import json, re, sys, yaml
path = "<caminho do request>"
d = yaml.safe_load(open(path, encoding="utf-8"))
name = path.rsplit("/", 1)[-1].removesuffix(".yml")
assert d["info"]["name"] == name, "info.name difere do nome do arquivo"
assert d["info"]["type"] == "http"
assert isinstance(d["info"]["seq"], int)
http = d["http"]
assert http["method"] in {"GET", "POST", "PUT", "PATCH", "DELETE"}
assert http["url"].startswith("{{baseUrl}}")
params = http.get("params", [])
path_in_url = set(re.findall(r":(\w+)", http["url"]))
path_declared = {p["name"] for p in params if p["type"] == "path"}
assert path_in_url == path_declared, f"path params divergentes: {path_in_url} x {path_declared}"
assert "?" not in http["url"], "query string na URL"
if "body" in http:
    assert http["body"]["type"] == "json"
    json.loads(http["body"]["data"])
assert "settings" in d and "docs" in d
print("schema OK:", path)
EOF
```

Se o script falhar, corrija o arquivo e rode de novo antes de encerrar a tarefa.

## Verificação

Depois de criar ou alterar um request:
1. Rode o script de validação do schema acima. Ele também confirma que o YAML carrega.
2. Confira que a rota, o método e o body batem com o código do endpoint.
3. Se a API estiver disponível, rode `dotnet run --project src/API/Aegon.Api/Aegon.Api.csproj --urls http://localhost:5141` e teste o request com `curl`. Compare o status code com o que está em `docs`. Pare a API depois do teste.

Se a API não puder ser executada, diga isso ao usuário e liste quais requests não foram verificados.

## Remoção

Quando um endpoint for removido, apague o arquivo `.yml` correspondente e renumere os `seq` restantes da pasta. Se a pasta ficar vazia, remova também a pasta. Avise o usuário sobre a remoção.

## Regras

- Não edite o `opencollection.yml` além do bloco `request.vars.req`, porque o Bruno reescreve o arquivo.
- Não apague requests sem relação com o endpoint alterado.
- Não crie requests para rotas que não existem no código.
