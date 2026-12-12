# Roadmap do Aegon

O Aegon é um PSP participante direto do Pix, rodando contra um Banco Central simulado. O roadmap é organizado por **features verticais**: cada uma é implementada de ponta a ponta (endpoint, caso de uso, domínio, persistência, testes e request no Bruno) e termina em algo demonstrável.

Este arquivo é a fonte do backlog. O agente `pix-pm` (`.claude/agents/pix-pm/AGENT.md`) transforma cada feature em épico e histórias no Jira.

## Releases

| Release | Nome | Features | Valor entregue |
|---|---|---|---|
| R1 | Pix por agência e conta | F1 a F5 | O cliente paga e recebe Pix informando banco, agência e conta, sem cobrança duplicada |
| R2 | Pix confiável | F6 e F7 | Falhas não deixam dinheiro preso ou duplicado, e o cliente pode devolver um Pix |
| R3 | Pix por chave | F8 a F12 | O cliente paga e recebe pela chave Pix, e o Aegon mantém as chaves em dia com o DICT |
| R4 | Operação e fraude | F13 a F16 | A Conta PI concilia, a rotina do participante roda, o MED funciona e há QR Code |

## Features

| # | Feature | Release | Componentes | Ler antes |
|---|---|---|---|---|
| F1 | Abrir conta, ver saldo e movimentações, e gestão da conta pelo operador (crédito, bloqueio, encerramento) | R1 | Accounts | Manual do DICT §2.1 a §2.3 (dados do titular) |
| F2 | Enviar Pix por agência e conta (caminho feliz e recusas locais) | R1 | Spi, Accounts, Bacen | Manual de Fluxos §2.1.1 e §3.1.1; Catálogo Vol. VI p.9 a 18 e Diagrama 10 (p.35); `pacs.008` e `pacs.002` (xlsx, XSD e exemplos) |
| F3 | Enviar Pix recusado pelo SPI ou pelo recebedor | R1 | Spi, Accounts, Bacen | Exemplos `pacs002`; `Erros20260904.xls` |
| F4 | Receber Pix | R1 | Spi, Accounts, Bacen | Manual de Fluxos (lado recebedor); XSDs de `pacs.008` e `pacs.002` |
| F5 | Idempotência, timeout e registro das mensagens trocadas | R1 | Spi, Bacen | Manual de Tempos (40 s, 24 h); Catálogo Vol. VI |
| F6 | Erros não terminativos, resposta perdida e duplicata | R2 | Spi, Bacen | Catálogo Vol. VI p.15 a 17; exemplos `admi002` |
| F7 | Devolução enviada e recebida (`pacs.004`) | R2 | Spi, Accounts, Bacen | Manual de Fluxos §4.1; Catálogo Vol. VI p.14 e p.18 |
| F8 | Consultar chave e pagar por ela | R3 | Dict, Spi | Manual do DICT §8 e §13; OpenAPI do DICT |
| F9 | Registrar chave (posse, limite, CID) | R3 | Dict | Manual do DICT §1 a §3 e §9 |
| F10 | Excluir e alterar chave | R3 | Dict | Manual do DICT §4 e §7 |
| F11 | Sincronismo com o DICT (VSync e reconciliação) | R3 | Dict | Manual do DICT §9 e §22 |
| F12 | Portabilidade e reivindicação de posse | R3 | Dict | Manual do DICT §5 e §6 |
| F13 | Saldo e extrato da Conta PI e conciliação | R4 | Spi | Catálogo Vol. VI p.17 a 28 |
| F14 | Conectividade e avisos do BC | R4 | Spi | Catálogo Vol. VI p.17 a 22 |
| F15 | MED: devolução especial, infração e recuperação de valores | R4 | Dict, Spi | Manual do DICT §10, §17 e §20 |
| F16 | Iniciação por QR Code e cobrança | R4 | Spi | Manual de Padrões para Iniciação; `docs/pix/api/` |

As referências da F2 foram conferidas nos PDFs. As das demais features ainda não; confirme ao detalhar cada uma.

## Decisões que valem para todas as features

- Módulos: `Accounts` (conta e saldo, linguagem de banco), `Spi` (linguagem do Pix e mensagens do BC), `Dict` (chaves) e `Bacen` (simulador do Banco Central: faz o papel do SPI e do PSP do outro lado, recebe as mensagens do Aegon e devolve respostas e callbacks).
- O `Spi` chama o `Accounts` de forma síncrona pela `Accounts.PublicApi`. O resto da comunicação é por eventos de integração.
- O plano não parte do código existente. Cada feature é planejada do zero, e o código já escrito se adapta ao plano.

- No R1, o cliente se identifica informando a conta no pedido, sem autenticação.
- Recusas locais (dados inválidos, saldo insuficiente, conta bloqueada ou encerrada) ficam na feature de envio, porque nenhuma mensagem sai. As recusas vindas do SPI ou do recebedor ficam na F3.
- Na `pacs.008`, a conta de pagamento do Aegon vai como `TRAN`; o recebedor pode ter qualquer tipo de conta menos `SLRY`; pagador pessoa jurídica vai com a razão social.

- Conta: o próprio cliente se cadastra e recebe agência e conta na mesma operação; agência única `0001` e uma conta por CPF ou CNPJ; o cadastro coleta só documento, nome e nome fantasia; CPF e CNPJ (inclusive alfanumérico) são validados pelos dígitos verificadores.
- O operador usa rotas de backoffice, sem autenticação no R1.
- Bloqueio de conta pelo operador vale na hora; Pix já enviado ao SPI termina normalmente. Só se encerra conta com saldo zero e sem Pix em andamento, e o encerramento é definitivo.

## Em aberto

- O `Bacen` também vai simular o DICT no R3, ou o DICT fica com WireMock? Decidir antes da F8.
- Pix para outra conta do próprio Aegon segue outro fluxo (Manual de Fluxos §3.3) e ainda não tem feature no roadmap.
- Inativar o cliente (bloquear tudo, controlado pelo backoffice) ficou fora da F1. Hoje, com uma conta por documento, bloquear a conta tem o mesmo efeito. Ainda sem feature no roadmap.
