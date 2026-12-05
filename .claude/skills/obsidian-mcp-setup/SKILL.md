---
name: obsidian-mcp-setup
description: Configura e verifica o servidor MCP do Obsidian (plugin Local REST API with MCP) no Claude Code. Use quando o usuário pedir para conectar, configurar, testar ou consertar o MCP do Obsidian, ou quando ferramentas mcp__obsidian__* falharem com ECONNREFUSED.
---

# Configurar o MCP do Obsidian

Objetivo: conectar o Claude Code ao plugin **Local REST API with MCP** do Obsidian, com a API Key guardada no escopo de usuário, nunca no repositório.

## Dados fixos

- Plugin: `obsidian-local-rest-api` (Local REST API with MCP, autor Adam Coddington, v5.6.0).
- Porta HTTP insegura do plugin: `27123`. Endpoint MCP: `http://127.0.0.1:27123/mcp/`.
- Nome do servidor no Claude Code: `obsidian`.
- Config do plugin do vault: `<vault>/.obsidian/plugins/obsidian-local-rest-api/data.json`. Esse arquivo contém a API Key. **Não leia o campo `apiKey` nem o exiba.**

## Passos

### 1. Verificar o estado atual

- Rode `claude mcp list` e veja se `obsidian` já está conectado.
- Se já estiver conectado, avise o usuário e pare. Não reconfigure.
- Teste a porta: `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:27123/` — qualquer resposta HTTP significa que o servidor está no ar. Erro de conexão significa que o Obsidian está fechado, o plugin está desligado ou o servidor insecuro está desativado.

### 2. Diagnosticar se a conexão falhar

Peça ao usuário para confirmar, no Obsidian:
1. O Obsidian está aberto com o vault correto.
2. O plugin **Local REST API with MCP** está ativado em Community plugins.
3. Em Configurações do plugin, **Enable insecure HTTP server** está ligado, na porta 27123.

Se o plugin não estiver instalado, oriente a instalação pela seção "Instalar o plugin Local REST API with MCP" do README da raiz do repositório.

### 3. Obter a API Key

Peça ao usuário para **colar a API Key** que aparece nas configurações do plugin. Não tente lê-la de arquivos. Se o usuário já tiver fornecido a chave nesta conversa, use-a, mas não a repita nas respostas nem a grave em arquivos do repositório.

### 4. Registrar o servidor (escopo de usuário)

```bash
claude mcp add --transport http --scope user obsidian http://127.0.0.1:27123/mcp/ --header "Authorization: Bearer <API_KEY>"
```

Se já existir uma entrada `obsidian` com chave antiga, remova antes com `claude mcp remove obsidian --scope user` e depois adicione de novo.

**Nunca** adicione a chave a `.mcp.json`, `.claude/settings*.json` ou qualquer arquivo do projeto, porque esses arquivos podem ir para o git.

### 5. Verificar

- Rode `claude mcp list` e confirme `obsidian` como conectado.
- Peça ao Claude para usar `mcp__obsidian__vault_list` (ferramenta que lista a raiz do vault). Lista vazia não é erro; significa que o vault não tem arquivos na raiz ou que é outro vault.
- Se as ferramentas `mcp__obsidian__*` não aparecerem na sessão atual, avise que é preciso **reiniciar a sessão do Claude Code** para carregar o servidor.

## Regras

- Não exiba a API Key em respostas, logs ou arquivos do projeto.
- Não apague nem altere outras entradas de `~/.claude.json`.
- Se o usuário pedir para remover a configuração, use `claude mcp remove obsidian --scope user` e confirme antes.
