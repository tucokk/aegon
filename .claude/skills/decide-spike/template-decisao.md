# Template de decisão de spike

Usado pela skill `decide-spike`. O mesmo conteúdo vai para dois lugares:

- **Arquivo** `docs/decisions/<slug>.md`: com o título e a data no topo, e as fontes com o caminho do arquivo no acervo.
- **Comentário no spike do Jira**: sem o título e sem a data (o Jira já mostra quem e quando), com as fontes pelo nome do documento e a linha final apontando para o arquivo.

Seções marcadas como opcionais saem quando não há conteúdo real. Nunca deixe uma seção com texto vazio, "N/A" ou "não se aplica". As seções de escopo podem ser renomeadas para o que o spike pede (por exemplo, "Mínimo do MILE-01" ou "Versões adotadas").

## Arquivo

```markdown
# <Assunto da decisão>

Data: <dd/mm/aaaa>

## Decisão

<Uma ou duas frases com a opção escolhida. O essencial em **negrito**.>

## Por quê

- <Motivo, com a fonte entre parênteses quando vier do acervo (documento, versão, página).>
- <Por que cada opção descartada não serve, em uma linha.>
- <Ganho prático da opção escolhida.>

## Condições (opcional)

1. <Regra que precisa valer para a decisão continuar correta, e como ela é garantida (teste de arquitetura, configuração, convenção).>
2. ...

## <Escopo: o mínimo que entra agora> (opcional)

- <Item concreto: rota, mensagem, versão, comportamento.>
- ...

## Ligado por configuração, desligado no começo (opcional)

- <Comportamento que existe, mas começa desligado.>

## Fora do escopo (opcional)

- <O que não entra, e por quê quando não for óbvio.>

## Pontos em aberto (opcional)

- <O que o acervo não resolve, divergência entre documentos e como foi tratada por enquanto.>

## Fontes

- `docs/bacen/<caminho do arquivo>`, <versão>, <páginas ou seções>.
```

## Comentário no Jira

O corpo é igual ao do arquivo a partir de `## Decisão`, com duas diferenças:

1. Em `## Fontes`, use o nome e a versão do documento em vez do caminho (por exemplo, "Manual das Interfaces de Comunicação 1.12, p. 7 e 14 a 27").
2. Termine com a linha: `Registrado também em docs/decisions/<slug>.md.`

## Regras de escrita

- Português do Brasil com acentuação correta, frases completas e diretas.
- Cada afirmação vinda do BCB tem fonte (documento, versão, página ou seção). Sem fonte, ela vai para "Pontos em aberto".
- Número de prazo, limite, versão ou código só aparece se foi lido no acervo.
- Nomes de módulo, classe e configuração entre crases. Spike é decisão técnica, então citar módulo aqui é permitido (diferente da história).
- Cada fato aparece uma vez, na seção mais adequada.
- O slug do arquivo é curto, em inglês e em kebab-case (por exemplo, `bacen-simulation`, `message-versions`).

## Exemplo

`docs/decisions/bacen-simulation.md`, decisão do spike KAN-169.
