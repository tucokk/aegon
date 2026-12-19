# Template de história

Usado pela skill `plan-milestone`. Cada história do Jira segue esta estrutura, na ordem. Seções sem conteúdo real (por exemplo, "Dúvidas em aberto" quando não há nenhuma) podem ser omitidas, mas nunca preenchidas com texto vazio.

```markdown
Como <papel>, quero <o que>, para <por quê>.

## Contexto

Por que isso existe e o que acontece se der errado. Dois a quatro períodos curtos, em linguagem de produto.

## Como funciona

1. Passo do fluxo, do ponto de vista do que o sistema faz.
2. ...

## Regras

* Regra de negócio ou do BCB, uma por linha
* ...

## Critérios de aceite

* Dado <situação>, quando <ação>, então <resultado observável>
* ...

## Dúvidas em aberto

* Pergunta que ainda não tem resposta e que pode mudar a história

## Depende de

KAN-xxx (descrição curta) e KAN-yyy

## Referências

* Nome do documento oficial, versão, seção e página
```

## Regras de escrita

- A história descreve comportamento. Nunca diga em que módulo, classe, tabela ou endpoint algo mora. O desenho vem depois, na hora de desenvolver (skill `breakdown-story`).
- Papéis: pagador, recebedor, cliente, banco, PSP recebedor. Evite "usuário" e "sistema".
- Critérios de aceite sempre em Dado/Quando/Então, com resultado que alguém consiga observar. Inclua o caminho de falha, não só o feliz.
- Regra que a documentação do BCB não confirma entra como "ainda precisa ser confirmado", nunca como fato. Dúvida que muda a história vai em "Dúvidas em aberto".
- Referências são documentos oficiais do BCB com versão, seção e página. Nunca caminhos do repositório. Pesquise em `docs/bacen/`, sem alterar nada ali.
- Sem negrito e sem travessão no texto. Frases curtas, estilo produto.
- Escreva em português com acentuação correta.

## Spike

Tarefa com o rótulo `spike`, no lugar de história, quando a pergunta precisa de decisão antes de qualquer desenvolvimento.

```markdown
## Pergunta

## O que decidir

## Insumos

## Resultado esperado

Decisão registrada num comentário do spike, com a opção escolhida e o porquê.

## Referências
```

## Tarefa sem história

Trabalho necessário que não é comportamento para um papel (por exemplo, o simulador do BCB). Use `## Objetivo`, `## Observação` e `## Referências`. Não cite subtarefas: elas nascem só no desenvolvimento.
