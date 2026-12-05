# Transação Pix — fluxo ponta a ponta

Sequência básica:

1. PSP pagador envia [[pacs.008]] ao [[SPI]].
2. SPI repassa a `pacs.008` ao PSP recebedor.
3. PSP recebedor responde com [[pacs.002]] ao SPI.
4. SPI liquida: troca saldos nas [[Conta PI]].
5. SPI envia `pacs.002` aos dois PSPs.

Pontos de atenção:
- Canal definido pela `pacs.008` inicial: [[Canal CPM]] ou [[Canal CSM]].
- Erros não terminativos usam [[admi.002]].
- Devolução: [[pacs.004]].
- Repetição de mensagem: [[Idempotência]].
- Prazos: [[Prazos do Pix]].

Fonte: `Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` (seção 3.1.1, mapeamento inferido); catálogo Volume VI p.13–21.

Relacionados: [[Pix - Índice]]
