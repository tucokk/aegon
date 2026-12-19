# Pix com destino no mesmo ISPB

Data: 19/12/2026

## Decisão

No MILE-01, o Aegon **recusa na criação** a ordem cujo ISPB de destino seja o seu próprio, antes de reservar saldo. O **Pix entre contas do Aegon fica inteiro para o MILE-04**, com liquidação no livro interno e informe ao BC pela `trck.002`.

## Por quê

- Um Pix entre usuários finais do mesmo participante é liquidado nos sistemas do próprio participante (Res. BCB 1, consolidada 43.0, art. 34). O PSP não escolhe.
- O SPI rejeita essa ordem com o código `AG12 NotAllowedBookTransfer`, gerado pelo próprio SPI (tabela de domínios do pacs.002, catálogo 5.13.2; o código existe desde a versão 5.02.1). Enviar pelo SPI simulado, portanto, não é opção.
- Liquidar dentro do banco continua sendo Pix: valem os 40 s do t0' ao t4 e a rejeição pelo próprio participante no estouro (Manual de Tempos 7.0, seção 1.3), o E2E no padrão do SPI e o envio ao BC pela `trck.002` em até 30 dias (seção 1.4). Uma liquidação interna parcial no MILE-01, sem `trck.002`, ficaria fora da norma. Uma completa traria o MILE-04 inteiro para o MILE-01.
- Recusar na criação deixa o KAN-181 simples: toda ordem que chega ao débito vai ao SPI.

## Condições

1. O ISPB do Aegon vem da configuração do `Spi`. A validação da ordem compara o ISPB de destino informado pelo pagador com ele e, se forem iguais, devolve um erro de validação que diz que o Pix para conta do próprio banco ainda não é suportado. Nada é reservado nem debitado.
2. O simulador (`Bacen`) faz o que o SPI real faz: uma pacs.008 com o ISPB do pagador igual ao do recebedor recebe pacs.002 com `AG12`. Isso é a segunda barreira caso a validação do `Spi` falhe.
3. O `Spi` trata um pacs.002 `AG12` como qualquer recusa: estorna e registra o motivo.

## Fora do escopo

- O Pix interno completo (MILE-04):
  - liquidação no livro do Aegon dentro de 40 s, ou 45 min no Pix agendado;
  - E2E no padrão do SPI e comprovante;
  - `trck.002` com cenário `BOK1` pelo canal secundário, com resposta em `camt.025` e no máximo 500 transações por mensagem (Catálogo Vol. VI 5.13, p. 13, 17 e 18);
  - detalhamento 6 da APIX001;
  - o indicador próprio de experiência fora do SPI (Manual de Tempos 7.0, seção 4.1.2.2).
- Chave Pix do próprio Aegon. O MILE-01 é só por dados bancários. Quando chaves entrarem, a busca é na base interna, sem consultar o DICT (Res. BCB 1, art. 76; Manual Operacional do DICT 8.5, seção 8.2).

## Pontos em aberto

- A IN BCB 32/2020 (art. 2-A), que fundamenta a `trck.002` e o prazo de 30 dias, não está no acervo. O escopo exato do que precisa ser informado fica para o MILE-04.
- O Manual de Fluxos 2.1 não tem fluxo de devolução "nos livros do PSP". Isso também fica para o MILE-04.

## Fontes

- `docs/bacen/regulamento/normas/Resolucao_BCB_1-Regulamento_do_Pix.html`, consolidada 43.0, arts. 14, 33, 34 e 76.
- `docs/bacen/sfn/mensageria/spi-5.13.2/xlsx/PACS002.xlsx`, tabela de domínios (`AG12`), e `NotasDeVersao.pdf`, p. 25.
- `docs/bacen/regulamento/Manual_de_Tempos_do_Pix.pdf`, versão 7.0, seções 1.3, 1.4 e 4.1.2.2.
- `docs/bacen/regulamento/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf`, versão 2.1, seção 3.3.
- `docs/bacen/sfn/catalogo/versao-5.13/Catalogo_de_Servicos_do_SFN_Volume_VI_Versao_513.pdf`, versão 5.13, p. 13, 17 e 18, e `docs/bacen/sfn/mensageria/spi-5.13.2/xlsx/TRCK002.xlsx`.
- `docs/bacen/regulamento/Manual_Operacional_do_DICT.pdf`, versão 8.5, seção 8.2.
