# pacs.008 — iniciação da transferência

Mensagem [[ISO 20022]] que inicia a [[Transação Pix]]. Enviada pelo PSP pagador ao [[SPI]] e repassada ao PSP recebedor.

- Versão no catálogo 5.13.2: `pacs.008.spi.1.16`.
- Campos citados: `tipoPrioridadePagamento`, `IdFimAFim`, `AcceptanceDateTime`, `CreationDateTime`.
- `tipoPrioridadePagamento = PAGAGD` → [[Canal CSM]]. `PAGPRI` ou `PAGFRD` → [[Canal CPM]].
- O canal dessa mensagem vale para toda a operação.

Divergência: o índice aponta `pacs.008.spi.1.4` no Manual das Interfaces 1.12. Ver [[Divergências e pendências]].

Relacionados: [[pacs.002]], [[PSP]], [[Pix - Índice]]

Fonte: XSD em `docs/pix/spi/mensageria/spi-5.13.2/xsd/`; Volume VI p.13–14.
