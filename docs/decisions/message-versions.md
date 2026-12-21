# Versões das mensagens do SPI

Data: 19/12/2026

## Decisão

O Aegon e o simulador do BCB usam as **versões de mensagem do catálogo 5.13.2** e combinam essas versões **pelo catálogo da ICOM** (`/in/catalog` e `/out/catalog`), como fariam com o BCB real.

## Por quê

- Cada mensagem tem a sua própria versão, independente da versão do catálogo (Catálogo de Serviços do SFN, Volume VI, versão 5.13, p. 11). A versão aparece no namespace do envelope (`https://www.bcb.gov.br/pi/pacs.008/1.16`) e no `AppHdr/MsgDefIdr` (`pacs.008.spi.1.16`). Como o namespace muda a cada versão, uma mensagem em outra versão não valida contra o XSD.
- O 5.13 é o catálogo vigente: o SPI está em produção com ele desde 25/10/2026. O pacote de mensageria 5.13.2, publicado em 02/10/2026, tem XSD e exemplos para todas as mensagens.
- As versões citadas no Manual das Interfaces 1.12 (p. 26), como `pacs.008.spi.1.4` e `pacs.002.spi.1.3`, não têm XSD no acervo. O exemplo é de quando o endpoint de catálogo entrou no manual, na versão 1.3 de 2020, e nunca foi atualizado; um dos XMLs está até malformado.
- O catálogo da ICOM é a única forma documentada de saber o que o SPI aceita e o que ele envia (Manual das Interfaces 1.12, seção 2.2.3). Combinar a versão por ele mantém a regra de `bacen-simulation.md`: o `Spi` e o `Bacen` só se falam por HTTP.

## Versões adotadas

- `pacs.008.spi.1.16`
- `pacs.002.spi.1.18`
- `pacs.004.spi.1.5`, para quando a devolução entrar no escopo
- `admi.002.spi.1.5`

## Condições

1. O `Bacen` expõe `/in/catalog` e `/out/catalog` com as versões definidas em `modules.bacen.json`.
2. Ao iniciar, o `Spi` consulta o catálogo e confere se as versões que ele envia estão na lista. Se faltar alguma, registra o erro e não envia mensagens.
3. Cada módulo tem a sua cópia dos XSDs do 5.13.2, como recurso embutido, copiada de `docs/bacen/sfn/mensageria/spi-5.13.2/xsd/`. O schema é escolhido pelo namespace da mensagem, para que duas versões possam conviver. Isso vai acontecer com o catálogo 5.14: em produção, as duas versões convivem a partir de 0h de 27/06/2027, e o ciclo de liquidação passa a aceitar só a 5.14 às 12h do mesmo dia (Informe SPI 020/2026).
4. Se o simulador receber uma mensagem em versão que não aceita, responde 201 no `POST`, porque a API não valida na entrada (Manual das Interfaces 1.12, p. 14). Depois devolve um `admi.002` com o `PI-ResourceId`, como em qualquer erro de validação. Essa regra é nossa: o acervo não define o caso.
5. O KAN-187 cobre no MILE-01 só a validação das mensagens contra o XSD. O envio e o recebimento passam por um assinador e por um verificador que hoje não fazem nada, e o `<Sgntr>` continua vazio.

## Desvios do acervo no simulador

- **`<Sgntr/>` vazio.** O tipo `SignatureEnvelope` dos XSDs oficiais exige um elemento XMLDSig dentro do `<Sgntr>`, então nem os exemplos do pacote 5.13.2 validam. Enquanto a assinatura estiver fora do escopo, o `Bacen` carrega os XSDs sem alteração e, só em memória, torna esse elemento opcional (`minOccurs="0"`, `processContents="lax"`). Quando a assinatura entrar, esse ajuste sai.
- **Textos do admi.002.** O acervo não tem domínio para o `RjctgPtyRsn`. O simulador usa "XML inválido" (XML malformado ou fora do XSD, como no exemplo do pacote), "Versão de mensagem não aceita" (namespace fora do catálogo de entrada) e "Remetente incorreto" (`Fr` diferente do ISPB do envio).
- **Referência do admi.002.** Segue o `ADMI002.xlsx`: o `BizMsgIdr` da mensagem quando ele pode ser lido e está no formato do XSD; senão, `R` + `PI-ResourceId`. Um admi.002 recebido do PSP nunca é respondido com outro, para não criar um laço.
- **Mesmo EndToEndId com conteúdo diferente.** O Catálogo (Volume VI, versão 5.13, p. 15) diz que é erro, mas não diz qual. O simulador responde com admi.002 "Erro no processamento do SPI" e `AddtlData` `EndToEndId=...`, e o pagamento original segue intocado. O conteúdo é comparado pelo hash do `CdtTrfTxInf`, sem o cabeçalho.
- **Pagamento agendado (`PAGAGD`).** O simulador só tem o canal primário, então rejeita com CH16.
- **Data contábil.** Data de Brasília, com sábado e domingo levados à segunda. Feriados não são modelados.
- **Saldo das contas PI.** O acervo não modela o aporte pelo STR. As contas abrem na inicialização com o saldo de `Bacen:PiAccounts:Participants`, e a rota de controle `simulator/pi-accounts/{ispb}/deposits` faz o papel do aporte.

## Fora do escopo

- Assinatura XMLDSig. O Manual de Segurança do SFN, Volume II, versão 6.01, seção 3, define a assinatura: canonicalização exclusiva, RSA-SHA256 e três `<Reference>`, uma delas para o `<Document>`, sem URI. Ela fica para depois do MILE-01 e vai entrar no assinador e no verificador da condição 5.
- Gestão de certificados: ICP-Brasil, ativação e revogação (mesmo manual, seção 5).

## Pontos em aberto

- O manual não diz se a ICOM escolhe o schema pelo namespace ou pelo `MsgDefIdr`. Nos exemplos, os dois sempre coincidem.

## Fontes

- `docs/bacen/sfn/catalogo/versao-5.13/Catalogo_de_Servicos_do_SFN_Volume_VI_Versao_513.pdf`, versão 5.13, p. 5 e 9 a 12.
- `docs/bacen/sfn/Manual_das_Interfaces_de_Comunicacao-1.12.pdf`, versão 1.12, seção 2.2.3 (p. 26 e 27), p. 14 a 16 e histórico de revisão (p. 30 a 32).
- `docs/bacen/sfn/mensageria/spi-5.13.2/NotasDeVersao.pdf`, p. 85 a 89, e os XSDs e exemplos do mesmo pacote.
- `docs/bacen/spi/informes/InformeSPI-020-2026.pdf` (Comunicado nº 46.472, cronograma do catálogo 5.14).
- `docs/bacen/sfn/Manual_de_Seguranca_do_SFN-Vol_II-v6.01.pdf`, versão 6.01, seções 3 e 5.
- `docs/bacen/README.md`, data de produção do catálogo 5.13 (página `comunicacaodados` do BCB).
