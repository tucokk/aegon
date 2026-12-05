# Documentação oficial do Pix (BCB)

Cópias locais de documentos publicados pelo Banco Central do Brasil, organizadas por assunto. Os arquivos foram baixados dos endereços oficiais `bcb.gov.br` e do repositório `bacen` no GitHub. O conteúdo não foi alterado.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `spi/` | SPI: interfaces de comunicação, fluxos, tempos, acesso SPB-Web, ISO 20022, MED, CADIP e informes SPI |
| `dict/` | Manual Operacional do DICT |
| `regulamento/` | Regulamento do Pix: marca, padrões de iniciação, fluxos, requisitos de usuário, disputa |
| `api/` | Especificação OpenAPI da API Pix, changelog e readme (repositório `github.com/bacen/pix-api`) |
| `participantes/` | Lista de instituições em adesão ao Pix (dado, muda com frequência) |
| `apresentacoes/` | Apresentações do Fórum Pix (2025 e 2026) |
| `outros/` | Outros documentos oficiais relacionados ao Pix |

## Inventário

### spi/
- `Manual_das_Interfaces_de_Comunicacao-1.12.pdf`: interfaces de comunicação do SPI e do DICT (versão 1.12)
- `Manual_SPI_SPB-Web-40.pdf`: acesso ao módulo SPI do SPB-Web
- `Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf`: fluxos de efetivação (versão sem sufixo)
- `Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix-versao2-2.pdf`: fluxos, versão 2.2 (`versoes_futuras`)
- `Manual_de_Tempos_do_Pix.pdf`: prazos e tempos do Pix
- `Manual_CADIP.pdf`: manual do CADIP (cadastro de instituições participantes)
- `MED_2-0_Circuito_Pix-Dia_1.pdf`: material do MED 2.0
- `Documento_Final_SG_ISO20022-TF.pdf`, `Informe_SG-ISO20022-TF.pdf`: grupo de trabalho ISO 20022 (estudo de 2017, não é especificação atual)
- `InformeSPI-005-2022.pdf`, `InformeSPI-010-2025.pdf`, `InformeSPI-003-2026.pdf`: informes SPI
- `Principios_Infraestruturas_Mercado_Financeiro.pdf`: princípios para infraestruturas do mercado financeiro

### spi/mensageria/spi-5.13.2/ (catálogo de mensagens SPI, versão 5.13.2, 02/10/2026)
- `xsd/`: 28 schemas XSD, um por mensagem, por exemplo `pacs.008.spi.1.16.xsd`, `pacs.002.spi.1.18.xsd`, `pacs.004.spi.1.5.xsd`, `pain.009/011/012/013/014`, `camt.025/029/052/053/054/055/060`, `admi.002/004`, `reda.*`, `trck.002`, `pibr.001/002`
- `xlsx/`: 28 planilhas com a especificação campo a campo de cada mensagem
- `exemplos/`: 75 exemplos XML por mensagem (inclui cenários de aceite, rejeição e cancelamento)
- `NotasVersaoDiff/`: diferenças entre 5.13.1 e 5.13.2
- `NotasDeVersao.pdf`

### spi/catalogo-sfn/
- `versao-5.13/`: Volume VI (Pagamentos Instantâneos) e Volumes I a V, versão 5.13; ZIP do pacote de mensageria 5.13.2; XSDs dos Volumes I a III (`XSDDOCV513.zip`)
- `versao-5.12/`: Volume VI 5.12; pacote de mensageria 5.12.1; XSDs 5.12 (versão anterior, para referência)
- `auxiliares/`: dicionário de domínios (09/10/2026), relação de códigos de erro (04/09/2026) e planilha de alterações 5.13 vs 5.12
- `drn/`: documentos de requisitos de negócio aprovados (ZIPs)

### dict/
- `Manual_Operacional_do_DICT.pdf`: manual operacional do DICT, versão 8.5 (146 páginas; último registro do histórico em 26/10/2026)
- `api-spec/`: especificação da API do DICT, do repositório `github.com/bacen/pix-dict-api` (`openapi/openapi.yaml`, `openapi/schemas*.yaml`, exemplos XML em `openapi/examples/`, `CHANGELOG.md`). Declara a versão **1.8.0** (2022) e 32 operações (criar/consultar/alterar/excluir vínculo, reivindicação de posse, notificação de infração, devolução, estatísticas, baldes e políticas).
- `quickstart-java/`: projeto de referência em Java do repositório `github.com/bacen/pix-dict-quickstart`, com exemplo de assinatura XML

### regulamento/
- `Manual_de_Uso_da_Marca_Pix.pdf` (I)
- `Manual_de_Padroes_para_Iniciacao_do_Pix.pdf` (II)
- `Manual_de_Fluxos` (III): ver `spi/`
- `Requisitos_Minimos_para_Experiencia_do_Usuario.pdf` (IV, versão sem sufixo, conforme a página Normas)
- `Requisitos_Minimos_para_Experiencia_do_Usuario-versao7-4.pdf` (IV, versão 7.4, `versoes_futuras`)
- `Manual_de_Tempos_do_Pix` (IX): ver `spi/`
- `Manual_Operacional_do_DICT` (X): ver `dict/`
- `Manual_de_Resolucao_de_Disputa.pdf` (XI)

### api/
- `openapi.yaml`, `changelog.md`, `readme.md`

### participantes/
- `Lista_Instituicoes_em_Adesao_ao_Pix_2026-12-04.pdf`

### apresentacoes/
- Fórum Pix: 2025-03-27, 2025-10-02, 2025-12-04, 2026-03-26, 2026-11-26

### outros/
- `Pesquisa_Alto_Renome_Pix.pdf`

## Observações

- **Duplicata:** o link `versoes_futuras/X_ManualOperacionaldoDICT-versao8-5.pdf` tem o mesmo SHA-256 do manual principal do DICT. Por isso, só há uma cópia local.
- **Versões:** os PDFs de `versoes_futuras` podem não estar em vigor. Confirme a versão e a data no cabeçalho de cada documento e na instrução normativa correspondente antes de citar.
- **Versões de mensagem divergem entre documentos:** o Manual das Interfaces 1.12 (seção 2.2.3) lista versões como `pacs.008.spi.1.4` e `pacs.002.spi.1.3`, mas o catálogo 5.13.2 traz `pacs.008.spi.1.16` e `pacs.002.spi.1.18`. Não é claro se são coisas diferentes (versão da API ICOM versus versão do XSD). Confirme antes de implementar.
- **Manual do DICT 8.5 versus API do DICT 1.8.0:** o manual cita regras de 2026 (por exemplo, contestação de transação de devolução com prazo de 80 dias, na versão 8.5), mas a especificação OpenAPI é de 2022. Para regras de negócio, a fonte é o manual. Para formato de chamadas, confirme se a API continua compatível.
- **Manual de Padrões 2.10.0:** o arquivo baixado é a versão 2.10.0 (19/08/2026), mais nova que a 2.9.0 citada antes.
- **Dois requisitos de usuário:** a versão sem sufixo (página Normas) e a 7.4 (`versoes_futuras`) são arquivos diferentes. Não tratei uma como substituta da outra.

## Não localizado

- **Regulamento do Pix, itens V a VIII:** a página Normas não lista esses documentos, e não encontrei os arquivos por busca.
- **Mensagens SPI (pacs, pain, camt, etc.): resolvido.** Estão em `spi/mensageria/spi-5.13.2/` (XSDs, planilhas e exemplos da versão 5.13.2) e no Volume VI do Catálogo de Serviços do SFN (`spi/catalogo-sfn/versao-5.13/`). Veja a seção "Mensageria" abaixo.
- **Manual de Segurança do Pix e SFN Vol. I/II, Interfaces 1.11, DRT 6.0.0:** retornaram 404 no download.
- **Versões anteriores:** não há arquivos históricos no site.

## Como o inventário foi feito

A página do Pix no BCB é uma aplicação Angular. Os links foram coletados do DOM renderizado nas páginas Normas, Participantes, Sobre o Pix, Segurança, Pix Automático e Pix Cobrança. Páginas que não estavam nessa lista (por exemplo, Pix Aproximação, Agendado, Saque e Troco, e Pix em Números) não foram varridas. Assim, a lista é do que o site expõe, não garantidamente completa.
