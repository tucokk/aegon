# Documentação oficial do Pix (BCB)

Cópias locais de documentos publicados pelo Banco Central do Brasil. A origem é `bcb.gov.br` e a organização `bacen` no GitHub. O conteúdo dos arquivos não foi alterado. As exceções são as normas e a API do DICT, que o BCB publica só como página web e que foram salvas como descrito na tabela de cada uma.

- Última verificação completa contra o site do BCB: **19/12/2026**.
- Nas tabelas, "Origem" é relativa a `https://www.bcb.gov.br/content/estabilidadefinanceira/`, salvo quando indicado.
- "Vigente" é a versão em vigor na data da verificação. "Futura" tem data de vigência e ainda não vale. "Histórico" é uma versão superada, mantida para comparação.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `regulamento/` | Manuais do Regulamento do Pix (I a XII) e normas (resoluções e instruções normativas) |
| `sfn/` | Documentos do SFN que o Regulamento incorpora (V a VIII): Redes, Segurança, Catálogo de Serviços com a mensageria do SPI e Interfaces de Comunicação |
| `spi/` | Participação direta no SPI, SPB-Web, canal secundário e Informes SPI |
| `dict/` | API do DICT (especificação 2.13.0 e histórico 1.8.0) e quickstart Java |
| `med/` | Devoluções e Mecanismo Especial de Devolução (MED) |
| `guias/` | Guias de implementação: Pix Automático, Saque e Troco, Pix por aproximação |
| `api/` | API Pix (cobranças e pagamentos), do repositório `github.com/bacen/pix-api` |
| `remessa-informacoes/` | Remessa de informações do Pix ao BC (APIX001) |
| `apresentacoes/` | Fórum Pix e Circuitos Pix |
| `participantes/` | Listas de participantes (dado que muda com frequência) |
| `outros/` | Outros documentos |

## Regulamento do Pix

O Regulamento (Resolução BCB nº 1) tem os manuais abaixo como anexos. Os itens V a VIII são documentos do SFN e ficam em `sfn/`.

| Item | Documento | Arquivo | Versão | Data | Situação | Origem |
|---|---|---|---|---|---|---|
| I | Manual de Uso da Marca Pix | `regulamento/Manual_de_Uso_da_Marca_Pix.pdf` | 1.6 | 14/05/2025 | vigente | `pix/Regulamento_Pix/I_manual_uso_marca_pix.pdf` |
| II | Manual de Padrões para Iniciação do Pix | `regulamento/Manual_de_Padroes_para_Iniciacao_do_Pix.pdf` | 2.11.0 | 18/12/2026 | vigente | `pix/Regulamento_Pix/II_ManualdePadroesparaIniciacaodoPix.pdf` |
| III | Manual de Fluxos do Processo de Efetivação do Pix | `regulamento/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` | 2.1 | 05/06/2025 | vigente | `pix/Regulamento_Pix/III_ManualdeFluxosdoProcessodeEfetivacaodoPix.pdf` |
| III | Manual de Fluxos | `regulamento/versoes_futuras/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix-versao2-2.pdf` | 2.2 | — | futura, a partir de 01/02/2027 | `pix/Regulamento_Pix/versoes_futuras/III_ManualdeFluxosdoProcessodeEfetivacaodoPix-versao2-2.pdf` |
| IV | Requisitos Mínimos para a Experiência do Usuário | `regulamento/Requisitos_Minimos_para_Experiencia_do_Usuario.pdf` | 7.3 | dezembro/2025 | vigente | `pix/Regulamento_Pix/IV_RequisitosMinimosparaExperienciadoUsuario.pdf` |
| IV | Requisitos Mínimos para a Experiência do Usuário | `regulamento/versoes_futuras/Requisitos_Minimos_para_Experiencia_do_Usuario-versao7-4.pdf` | 7.4 | — | futura, a partir de 01/03/2027 | `pix/Regulamento_Pix/versoes_futuras/IV_RequisitosMinimosparaExperienciadoUsuario-versao7-4.pdf` |
| V | Manual de Redes do SFN | `sfn/Manual_de_Redes_do_SFN-9.4.pdf` | 9.4 | 14/08/2026 | vigente | `cedsfn/Manual_de_Redes_do_SFN_Ver_9.4.pdf` |
| VI | Manual de Segurança do SFN (Vol. I e II) | `sfn/Manual_de_Seguranca_do_SFN-Vol_I-v6.01.pdf`, `sfn/Manual_de_Seguranca_do_SFN-Vol_II-v6.01.pdf` | 6.01 | 09/11/2026 | vigente | `cedsfn/Manual%20de%20Seguran%C3%A7a%20do%20SFN%20-%20Vol.I%20-%20v6.01.pdf` (e `Vol.II`) |
| VII | Catálogo de Serviços do SFN | `sfn/catalogo/` | 5.13 | 24/07/2026 | vigente | `cedsfn/Catalogos/` |
| VIII | Manual das Interfaces de Comunicação | `sfn/Manual_das_Interfaces_de_Comunicacao-1.12.pdf` | 1.12 | 23/12/2025 | vigente | `cedsfn/Manual%20das%20Interfaces%20de%20Comunica%C3%A7%C3%A3o-1.12.pdf` |
| IX | Manual de Tempos do Pix | `regulamento/Manual_de_Tempos_do_Pix.pdf` | 7.0 | 23/11/2025 | vigente | `pix/Regulamento_Pix/IX_ManualdeTemposdoPix.pdf` |
| X | Manual Operacional do DICT | `regulamento/Manual_Operacional_do_DICT.pdf` | 8.5 | 01/09/2026 (revisão sem nova versão em 26/10/2026) | vigente | `pix/Regulamento_Pix/X_ManualOperacionaldoDICT.pdf` |
| XI | Manual de Resolução de Disputas | `regulamento/Manual_de_Resolucao_de_Disputa.pdf` | 5.0 | 27/12/2022 | vigente | `pix/Regulamento_Pix/XI_Manual_de_resolucao_de_disputa.pdf` |
| XII | Manual de Penalidades (Resolução BCB nº 507) | `regulamento/normas/Resolucao_BCB_507-Manual_de_Penalidades.html` | normativo 2.0 | 26/09/2025 | vigente | ver "Normas" |

### Normas

O BCB publica as normas só como página. Os arquivos `.html` são o campo `Texto` da API `https://www.bcb.gov.br/api/conteudo/app/normativos/exibenormativo`, na versão consolidada, salvo sem alteração. Endereço de leitura: `https://www.bcb.gov.br/estabilidadefinanceira/exibenormativo?tipo=<tipo>&numero=<número>`.

| Norma | Assunto | Arquivo | Versão consolidada |
|---|---|---|---|
| Resolução BCB nº 1 | Regulamento do Pix | `regulamento/normas/Resolucao_BCB_1-Regulamento_do_Pix.html` | 43.0 |
| Resolução BCB nº 507 | Manual de Penalidades (item XII) | `regulamento/normas/Resolucao_BCB_507-Manual_de_Penalidades.html` | 2.0 |
| Instrução Normativa BCB nº 243 | Participação direta no SPI e abertura da Conta PI | `regulamento/normas/Instrucao_Normativa_BCB_243-Participacao_Direta_no_SPI.html` | 6.0 |
| Instrução Normativa BCB nº 491 | Cadastro de dispositivo de acesso e valor máximo em dispositivo não cadastrado (Res. BCB 1, art. 89, §§ 7º e 9º) | `regulamento/normas/Instrucao_Normativa_BCB_491-Dispositivos_de_Acesso.html` | 3.0 |
| Instrução Normativa BCB nº 508 | Testes formais de homologação no DICT | `regulamento/normas/Instrucao_Normativa_BCB_508-Homologacao_DICT.html` | 3.0 |
| Instrução Normativa BCB nº 511 | Adesão ao Pix e mudança de modalidade de participação | `regulamento/normas/Instrucao_Normativa_BCB_511-Adesao_ao_Pix.html` | 5.0 |
| Instrução Normativa BCB nº 512 | Limites de valor das transações Pix e gestão de limites (Res. BCB 1, art. 37) | `regulamento/normas/Instrucao_Normativa_BCB_512-Limites_do_Pix.html` | 5.0 |
| Instrução Normativa BCB nº 513 | Pix Automático, Pix Agendado e Pix Cobrança | `regulamento/normas/Instrucao_Normativa_BCB_513-Pix_Automatico_Agendado_Cobranca.html` | 5.0 |

## SFN: Catálogo de Serviços e mensageria do SPI

Origem: `cedsfn/Catalogos/`, listada na página `https://www.bcb.gov.br/estabilidadefinanceira/comunicacaodados`.

| Pasta ou arquivo | Conteúdo | Versão | Data | Situação |
|---|---|---|---|---|
| `sfn/catalogo/versao-5.13/` | Volumes I a VI (Volume VI: Pagamentos Instantâneos), `XSDDOCV513.zip` e `mensageria-spi-5.13.2.zip` | 5.13 | 24/07/2026 | vigente (SPI em produção com a 5.13 desde 25/10/2026) |
| `sfn/mensageria/spi-5.13.2/` | Pacote de mensageria do SPI descompactado: `xsd/` (28 schemas, um por mensagem), `xlsx/` (especificação campo a campo), `exemplos/` (75 XMLs), `notasVersaoDiff/` e `NotasDeVersao.pdf` | 5.13.2 | 02/10/2026 | vigente |
| `sfn/catalogo/versao-5.12/` | Volume VI 5.12, `mensageria-spi-5.12.1.zip` e `XSDDOCV512.zip` | 5.12 | 27/03/2026 | histórico |
| `sfn/catalogo/auxiliares/Dom20261218.xls` | Dicionário de domínios | — | 18/12/2026 | vigente |
| `sfn/catalogo/auxiliares/Erros20260904.xls` | Relação de códigos de erro | — | 04/09/2026 | vigente |
| `sfn/catalogo/auxiliares/Alteracoes513v512.xls` | Alterações da 5.13 em relação à 5.12 | — | — | vigente |
| `sfn/catalogo/drn/` | DRNs aprovados: `DRN-aprovados-CatV513.zip`, `DRN-aprovados-Dom20261218.zip`, `DRN-aprovados-DomErros20260904.zip` | — | — | vigente |

Versões das mensagens mais usadas no pacote 5.13.2: `pacs.008.spi.1.16`, `pacs.002.spi.1.18`, `pacs.004.spi.1.5`, `admi.002.spi.1.5`, `pibr.001.spi.1.3`, `pibr.002.spi.1.3`, `camt.060.spi.1.9` e `camt.053.spi.1.4`.

**Próximo catálogo (5.14):** ainda não publicado. Pelo Comunicado nº 46.472 (Informe SPI 020/2026), a publicação é até 25/03/2027. Em homologação, as duas versões convivem a partir de 14/06/2027. Em produção, convivem a partir de 0h de 27/06/2027, e o ciclo de liquidação passa a aceitar só a 5.14 às 12h do mesmo dia.

### Outros documentos do SFN

| Arquivo | Documento | Versão | Data | Origem |
|---|---|---|---|---|
| `sfn/DRT_Alteracao_de_Manual_6.01.pdf` | DRT: alterações no Manual de Segurança do SFN, Vol. II | 1.00 | 09/11/2026 | `cedsfn/DRT_Alteracao_de_Manual_6.01.pdf` |
| `sfn/DRT-Redes-Aprovados-9.4.pdf` | DRT do Manual de Redes 9.4 (adequação à Resolução BCB nº 498) | 1.0 | 22/07/2026 | `cedsfn/DRT-Redes-Aprovados-9.4.pdf` |

## SPI

| Arquivo | Documento | Versão | Data | Origem |
|---|---|---|---|---|
| `spi/Roteiro_para_Participacao_Direta_no_SPI_e_abertura_de_Conta_PI.pdf` | Roteiro para participação direta no SPI e abertura de Conta PI | 1.11 | setembro/2026 | `sistemapagamentosinstantaneos_docs/Roteiro_para_Participacao_Direta_no_SPI_e_abertura_de_Conta_PI.pdf` |
| `spi/Manual_SPI_SPB-Web-40.pdf` | Manual do módulo SPI no SPB-Web | 4.0 | 16/11/2026 | `sistemapagamentosinstantaneos_docs/Manual_SPI_SPB-Web-40.pdf` |
| `spi/Guia_Implementacao_Canal_Secundario_Transmissao_Mensagens.pdf` | Guia de implementação do canal secundário de transmissão de mensagens | 1.1 | 11/10/2023 | `pix/Guia_Implementacao_Canal_Secundario_Transmissao_Mensagens.pdf` |
| `spi/Principios_Infraestruturas_Mercado_Financeiro.pdf` | Princípios para Infraestruturas do Mercado Financeiro | — | — | `sistemapagamentosinstantaneos_docs/principios_infraestruturas_mercado_financeiro.pdf` |
| `spi/informes/` | Informes SPI: 005/2022, 010 a 012/2025 e 001 a 020/2026 (o 020/2026 é de 11/12/2026) | — | — | `informesspi/InformeSPI-NNN-AAAA.pdf` |
| `spi/iso20022-gt-2017/` | Grupo de trabalho ISO 20022 (documento final e informe). Estudo de 2017, não é especificação | — | 2017 | — |

## DICT

| Pasta ou arquivo | Conteúdo | Versão | Situação | Origem |
|---|---|---|---|---|
| `dict/api/API-DICT-2.13.0.html` | Especificação da API do DICT (página Redoc, como publicada) | 2.13.0 | vigente (no site desde 22/01/2026) | `pix/API-DICT.html` |
| `dict/api/openapi-2.13.0.json` | OpenAPI 3.0 da API do DICT, com 40 paths. **Derivado:** extraído do estado embutido na página Redoc, sem alteração do conteúdo | 2.13.0 | vigente | — |
| `dict/api-1.8.0/` | Especificação da API do DICT no GitHub (`openapi/`, exemplos XML em `openapi/examples/`, `CHANGELOG.md`) | 1.8.0 | histórico: o repositório parou em 2022 e está atrás da 2.13.0 | `github.com/bacen/pix-dict-api` |
| `dict/quickstart-java/` | Projeto de referência em Java, com exemplo de assinatura XML | aponta para a API 1.0.0-RC6 | histórico (último commit em 26/08/2020) | `github.com/bacen/pix-dict-quickstart` |

O Manual Operacional do DICT (item X) fica em `regulamento/`.

## MED e devoluções

| Arquivo | Documento | Versão | Data | Origem |
|---|---|---|---|---|
| `med/Guia_MED.pdf` | Guia de implementação dos procedimentos de devolução no Pix, com ênfase no MED | 4.4 | 01/09/2026 | `pix/Guia_MED.pdf` |
| `med/MED_2-0_Circuito_Pix-Dia_1.pdf`, `Dia_2.pdf`, `Dia_3.pdf` | Circuito Pix sobre o MED 2.0 (o Dia 2 trata das mensagens trck.002 e camt.025) | — | 14 a 16/10/2025 | `pix/MED/` |

O Manual de Resolução de Disputas (item XI) fica em `regulamento/`.

## Guias de implementação

| Arquivo | Documento | Versão | Data | Origem |
|---|---|---|---|---|
| `guias/Guia_Pix_Automatico.pdf` | Guia de implementação do Pix Automático | 1.3 | 19/08/2026 | `pix/automatico/guia_pix_automatico.pdf` |
| `guias/FAQ_Pix_Automatico_Participantes.pdf` | Perguntas frequentes do Pix Automático para participantes | — | — | `pix/pix-automatico-FAQ-participantes.pdf` |
| `guias/Orientacoes_Arquivo_Padronizado_Pix_Automatico.pdf` | Orientações do arquivo padronizado do Pix Automático | 1.0 | 29/11/2024 | `pix/automatico/Orientacoes_Arquivo_Padronizado_Pix_Automatico.pdf` |
| `guias/Guia_Implementacao_Pix_Saque_Troco.pdf` | Guia de implementação do Pix Saque e Pix Troco | 2.3 | 14/12/2026 | `pix/Guia_Implementacao_Pix_Saque_Troco.pdf` |
| `guias/Especificacoes_Pix_Aproximacao_Android.pdf` | Especificações do Pix por aproximação no Android | 1.0 | 05/06/2025 | `pix/especificacoes_pix_aproximacao_android.pdf` |

## API Pix

| Pasta | Conteúdo | Versão | Data | Origem |
|---|---|---|---|---|
| `api/` | `openapi.yaml`, `changelog.md` e `readme.md` da API Pix (cobranças, pagamentos, devoluções e webhooks) | 2.11.0 | 18/12/2026 | `github.com/bacen/pix-api` (release 2.11.0) |

## Remessa de informações ao BC

| Arquivo | Documento | Versão | Data | Origem |
|---|---|---|---|---|
| `remessa-informacoes/APIX001_2-7.xsd`, `APIX001_2-7.xlsx`, `APIX001-exemplos_2-7.zip` | Leiaute e exemplos do documento APIX001 | 2.7 | 14/04/2026 | `pix/Remessa_informacoes_Pix/` |
| `remessa-informacoes/Informacoes_Pix_sob_demanda.pdf` | Informações do Pix sob demanda | — | setembro/2021 | `pix/Remessa_informacoes_Pix/` |

## Apresentações

| Arquivo | Evento | Data |
|---|---|---|
| `apresentacoes/Forum_Pix_AAAA-MM-DD.pdf` | Plenárias do Fórum Pix: 27/03/2025, 26/06/2025, 02/10/2025, 04/12/2025, 26/03/2026 e 26/11/2026 | — |
| `apresentacoes/Forum_Pix_GE-Seg_2025-03-27.pdf`, `Forum_Pix_GE-Seg_2025-10-02.pdf` | Fórum Pix, Grupo Estratégico de Segurança | 27/03/2025 e 02/10/2025 |
| `apresentacoes/Forum_Pix_SubGT_Mensagens_Inapropriadas_2026-11-26.pdf` | Fórum Pix, Sub-GT de Mensagens Inapropriadas | 26/11/2026 |
| `apresentacoes/Circuito_Pix_Res_BCB_587_2026.pdf`, `Circuito_Pix_Res_BCB_603_2026.pdf` | Circuito Pix sobre as Resoluções BCB nº 587 e nº 603 | 17/11/2026 e 18/11/2026 |

As apresentações não são normas. As próximas plenárias estão marcadas para 25/03/2027 e 25/11/2027.

## Participantes

| Arquivo | Conteúdo | Data |
|---|---|---|
| `participantes/Lista_Instituicoes_em_Adesao_ao_Pix_2026-12-18.pdf` | Instituições participantes e em adesão ao Pix | 18/12/2026 |
| `participantes/Participantes_SPI_2026-12-18.pdf` | Relação de participantes do SPI | 18/12/2026 |

## Outros

| Arquivo | Conteúdo |
|---|---|
| `outros/Pesquisa_Alto_Renome_Pix.pdf` | Pesquisa de alto renome da marca Pix |

## Divergências e observações

- **Versões de mensagem no Manual das Interfaces 1.12.** Os exemplos de `/in/catalog` e `/out/catalog` (seção 2.2.3, p. 26) listam versões antigas, como `pacs.008.spi.1.4` e `pacs.002.spi.1.3`, sem XSD no acervo, e um deles tem XML malformado (`<Message>admi.002.spi.1.3</Message`). O exemplo é da versão 1.3 do manual (2020) e nunca foi atualizado. O manual não diz se ele é ilustrativo. Cada mensagem tem a sua versão, definida no pacote de mensageria (Volume VI 5.13, p. 10 e 11).
- **Código de erro por excesso de conexões.** O Manual das Interfaces fala em 503 na p. 10 e em 429 na p. 25.
- **Planilha do cabeçalho (`xlsx/HEAD001.xlsx`).** Os nomes em português de `BizMsgIdr` e `MsgDefIdr` parecem trocados, e o exemplo de `MsgDefIdr` (`pacs.002.spi.20191108`) não segue o formato dos XMLs de exemplo.
- **Volume VI versus pacote de mensageria.** O Volume VI descreve nomes de arquivo (`pacs.008.spi.1.2_CONTA_1_msg.xml`, `xmldsig.0.1.xsd`) que não batem com os do pacote (`pacs.008_CONTA_1_msg.xml`, `xmldsig.spi.1.0.xsd`). A divergência é só de nome.
- **pibr.002.** O Volume VI escreve `EchoTxInf.OriginalData`, e os exemplos usam `OrgnlData`.
- **Manual de Segurança, Vol. II.** As páginas trazem a marca "Documento Interno", mas o arquivo é publicado no site do BCB. O antigo Manual de Segurança do Pix foi incorporado a esse volume (Informe SPI 007/2026).
- **Dicionário de domínios de 18/12/2026.** Substitui o de 09/10/2026. Pelo DRN que o acompanha, a mudança exclui o domínio FinlddSLB, do Proagro.
- **API do DICT.** Para regras de negócio, a fonte é o Manual Operacional (item X). Para o formato das chamadas, a fonte é a especificação 2.13.0. A 1.8.0 serve só pelos exemplos XML.
- **Guia do Canal Secundário.** A capa diz versão 1.0, mas o histórico de revisão vai até a 1.1 (11/10/2023). O índice registra a 1.1.
- **Cabeçalho da IN BCB nº 491.** O texto publicado pelo BCB começa com a linha "Resolução Nº 222", que não faz parte da instrução normativa. O arquivo foi mantido como entregue.
- **Duplicatas não copiadas.** O Manual do DICT em `versoes_futuras` é idêntico ao vigente. A versão 2.11.0-rc1 do Manual de Padrões e o Guia MED 4.2 foram superados.

## Não incluído

- **Templates e formulários** do Catálogo (DRN, DRT, questionário de novos serviços) e da adesão ao Pix: não são normas.
- **Tutoriais de adesão ao DICT e CCS** (10/11/2026): voltados a órgãos públicos.
- **Relatório de Gestão do Pix 2023 a 2025** e o DRT do SFTP 1.3 (2023): fora do escopo de um PSP.
- **Resoluções em inglês** (`Pix_Regulation/`, 2023): traduções desatualizadas das normas.
- **Volumes I a V do Catálogo 5.12** e os auxiliares da 5.12: o histórico guarda só o Volume VI e a mensageria.
- **Manual das Interfaces 1.11:** superado pela 1.12.

## Como verificar

O acervo é atualizado só pela skill `update-bacen-docs` (`.claude/skills/update-bacen-docs/`), que segue os passos abaixo.

1. As páginas do BCB são aplicações Angular. O conteúdo vem da API `https://www.bcb.gov.br/api/paginasite/sitebcb/estabilidadefinanceira/<página>`. As listas de documentos vêm de `https://www.bcb.gov.br/api/servico/sitebcb/{documentosdados|cronologicodados|modaldados|accordiondados}?tronco=estabilidadefinanceira&guidLista=<guid>`, e o guid de cada lista sai de `https://www.bcb.gov.br/api/servico/sitebcb/conteudosite?identificador=<id>`.
2. As URLs dos arquivos têm espaços e acentos. Sem percent-encoding (`%20`, `%C3%A7`), o site responde 404.
3. Baixe com `curl -fsSL`, para que uma página de erro não seja salva como PDF. Confira o tipo com `file`, a versão na capa com `pdftotext -l 3` e compare o `sha256sum` com o arquivo local.
4. Repositórios do GitHub: compare a release mais recente (`gh api repos/bacen/<repo>/releases`) com a cópia local.
