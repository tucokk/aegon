# Aegon

Implementação de um PSP no arranjo Pix, rodando contra um Banco Central (BCB) simulado.

## Sumário

- [Pré-requisitos](#pré-requisitos)
- [Instalar o Bruno](#instalar-o-bruno)
- [Instalar o Obsidian e o plugin MCP](#instalar-o-obsidian-e-o-plugin-mcp)
- [Configurar o servidor MCP no Claude Code](#configurar-o-servidor-mcp-no-claude-code)
- [Estrutura do projeto](#estrutura-do-projeto)
- [Segurança](#segurança)

## Pré-requisitos

| Ferramenta | Para quê |
|---|---|
| [Bruno](https://www.usebruno.com/) | Cliente de API. Contém a coleção do projeto em `.bruno/`. |
| [Obsidian](https://obsidian.md/) | Base de conhecimento do Pix (vault). Versão desktop. |
| [Claude Code](https://claude.com/claude-code) | Agentes e skills do projeto, incluindo a integração com o Obsidian. |

## Instalar o Bruno

<details>
<summary>Passo a passo</summary>

1. Baixe o Bruno em [usebruno.com](https://www.usebruno.com/downloads) e instale para o seu sistema.
2. Abra o Bruno e escolha **Open Collection**.
3. Selecione a pasta raiz do repositório. A coleção está em `.bruno/opencollection.yml`.

</details>

## Instalar o Obsidian e o plugin MCP

<details>
<summary>1. Instalar o Obsidian</summary>

1. Instale o Obsidian pelo [site oficial](https://obsidian.md/) (versão desktop).
2. Abra o vault que será usado para o conhecimento do Pix.

</details>

<details>
<summary>2. Instalar o plugin Local REST API with MCP</summary>

1. Em **Settings → Community plugins**, desative o modo restrito e clique em **Browse**.
2. Procure por **Local REST API with MCP** (autor: Adam Coddington) e clique em **Install** e depois **Enable**.
3. Abra as configurações do plugin e faça:
   - Ative **Enable insecure HTTP server** e confirme a porta **27123**. Esse servidor responde em `http://127.0.0.1:27123`.
   - Copie a **API Key** exibida nas configurações. Ela é um segredo: não cole em arquivos do repositório nem em commits.
4. Mantenha o Obsidian aberto enquanto usar o MCP. Se ele estiver fechado, a conexão é recusada (`ECONNREFUSED`).

> O plugin não funciona em Obsidian mobile.

</details>

## Configurar o servidor MCP no Claude Code

<details>
<summary>Registrar o servidor e verificar</summary>

O endpoint MCP do plugin fica em `http://127.0.0.1:27123/mcp/`, autenticado por Bearer token. Registre-o no escopo de usuário, para que a chave não vá para o repositório:

```bash
claude mcp add --transport http --scope user obsidian http://127.0.0.1:27123/mcp/ --header "Authorization: Bearer <SUA_API_KEY>"
```

Substitua `<SUA_API_KEY>` pela chave copiada no passo do plugin.

Para verificar:

```bash
claude mcp list
```

O servidor `obsidian` deve aparecer como conectado. Se aparecer como falha, confira se o Obsidian está aberto, se o plugin está ativo e se a porta 27123 bate com a configuração.

</details>

<details>
<summary>Configurar com a skill do projeto</summary>

A skill `obsidian-mcp-setup` (em `.claude/skills/`) guia o passo a passo: verifica o estado atual, diagnostica falhas de conexão e registra o servidor no escopo de usuário.

</details>

## Estrutura do projeto

<details>
<summary>Ver árvore de pastas</summary>

```
.bruno/          coleção do Bruno
.claude/
  agents/        subagentes de pesquisa (SPI e DICT)
  skills/        skills do projeto (ex.: obsidian-mcp-setup)
docs/pix/        acervo oficial do Pix (índice em docs/pix/README.md)
```

</details>

## Segurança

- Nunca commite a API Key do Obsidian nem tokens de qualquer serviço. Use o escopo de usuário do Claude Code, como na seção de configuração do MCP.
- Arquivos `.env*` já estão no `.gitignore`.
