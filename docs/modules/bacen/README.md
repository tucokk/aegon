# Módulo Bacen

O `Bacen` simula o Banco Central do lado de fora do Aegon: a **ICOM** (a interface HTTP do SPI), o **SPI** (que valida, liquida e repassa os Pix) e o **PSP do outro lado** de cada Pix. O ambiente de homologação do BCB é fechado, então o Aegon conversa com este simulador como conversaria com o BCB real, só por HTTP e com mensagens ISO 20022 do catálogo oficial.

A decisão de simular o BCB num módulo do monolito, e as condições dela, estão em [`docs/decisions/bacen-simulation.md`](../../decisions/bacen-simulation.md). O código e a organização interna estão em [`src/Modules/Bacen/README.md`](../../../src/Modules/Bacen/README.md).

## O que o módulo faz

- **Recebe mensagens** dos participantes pela ICOM, uma por requisição ou até 10 em `multipart/mixed`, e as valida depois de responder 201.
- **Entrega mensagens** aos participantes por **stream com long polling**, com confirmação pela leitura seguinte e reentrega do que não foi confirmado.
- **Liquida Pix** nas **contas PI** dos participantes: bloqueia o valor do pagador ao receber o pacs.008, repassa a ordem ao recebedor e liquida quando ele aceita.
- **Faz o papel do PSP recebedor e pagador** com um ISPB próprio, que responde sozinho às ordens que recebe e inicia Pix sob demanda.
- **Simula as falhas do BCB**: latência, indisponibilidade, limite de tokens, reentrega e timeout do ciclo.

## Documentos

| Documento | Conteúdo |
|---|---|
| [Domínio](dominio.md) | As entidades, o papel de cada uma, os estados e quem as altera. |
| [Mensagens](mensagens.md) | Cada mensagem ISO 20022, a classe que a lê e escreve, quem envia e quem recebe, e os códigos de motivo. |
| [Fluxos](fluxos.md) | Diagramas de sequência dos fluxos do módulo, do envio pela ICOM ao timeout. |
| [Configuração](configuracao.md) | Cada chave de `modules.bacen.json`, os valores de produção e de desenvolvimento e a fonte no manual. |
| [Decisões](decisoes.md) | O que o simulador faz por decisão nossa, onde o acervo do BCB não define a regra. |

## Glossário

| Termo | Significado |
|---|---|
| **SPI** | Sistema de Pagamentos Instantâneos, do BCB. Liquida os Pix entre os participantes. |
| **ICOM** | Interface de comunicação do SPI. É uma API HTTP: o participante envia mensagens por `POST` e lê as dele por `GET` num stream. O SPI nunca chama o participante. |
| **Participante / PSP** | Instituição ligada ao SPI, identificada pelo **ISPB** (8 dígitos). O SPI tem o ISPB `00038166`. |
| **Conta PI** | Conta de Pagamentos Instantâneos de cada participante no BCB. É nela que o SPI bloqueia, debita e credita os Pix. |
| **pacs.008** | Ordem de pagamento (`FIToFICstmrCdtTrf`). |
| **pacs.002** | Status de um pagamento (`FIToFIPmtStsRpt`): aceite ou recusa do recebedor e o resultado da liquidação. |
| **admi.002** | Rejeição de uma mensagem que não pôde ser processada (`MessageReject`). |
| **EndToEndId** | Identificador único do Pix, criado pelo pagador: `E` + ISPB + data e hora (`yyyyMMddHHmm`) + 11 caracteres. |
| **`PI-ResourceId`** | Identificador que a ICOM dá a cada mensagem. É o mesmo em todas as entregas da mesma mensagem. |
| **`PI-Pull-Next`** | Caminho da próxima leitura do stream. Usá-lo confirma as mensagens da leitura anterior. |
| **t0' a t4** | Marcos do Manual de Tempos: t0' é o aceite pelo pagador (`AccptncDtTm`), t1' o recebimento do pacs.008 pelo SPI, t3' o recebimento do pacs.002 do recebedor e t4 a liquidação. |

## Fontes

O módulo segue o acervo oficial em [`docs/bacen/`](../../bacen/README.md). As referências mais usadas:

- Manual das Interfaces de Comunicação (MIC) 1.12: ICOM, stream, reentrega e token bucket.
- Manual de Fluxos do Processo de Efetivação do Pix 2.1, seção 3.1.1: ciclo pacs.008 e pacs.002.
- Manual de Tempos do Pix 7.0: o limite de 40 s do ciclo.
- Catálogo de mensagens do SPI 5.13.2 (`docs/bacen/sfn/mensageria/spi-5.13.2/`): XSDs, exemplos e códigos.
