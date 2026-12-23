# Simulação do BCB

Data: 19/12/2026

## Decisão

O BCB será simulado por um **módulo `Bacen` dentro do monolito**. Ele expõe por HTTP as mesmas rotas da ICOM, e o `Spi` chama essas rotas **só por HTTP**, como faria com o BCB real.

## Por quê

- Na ICOM, o PSP é sempre o cliente HTTP, e o SPI não chama o PSP de volta. O que o `Spi` precisa aprender a tratar é o protocolo:
  - long polling com `PI-Pull-Next`;
  - confirmação da leitura por `DELETE`;
  - reentrega da mesma mensagem, com o mesmo `PI-ResourceId`;
  - limite por token bucket, que responde 429 com `Retry-After`.

  (Manual das Interfaces de Comunicação 1.12, p. 14 a 25.)
- Wiremock não guarda estado, e filas ou chamadas entre módulos (`PublicApi` ou eventos) trocariam o protocolo. Nenhuma das duas opções reproduz esse comportamento.
- Ficar no mesmo processo mantém um só deploy e aproveita a infraestrutura do `Common` (Quartz, outbox e inbox).
- O módulo também faz o papel do PSP do outro lado, com outro ISPB.

## Condições

1. O `Spi` e o `Bacen` não se referenciam, nem por `PublicApi` nem por `IntegrationEvents`. Um teste de arquitetura garante isso. Se um dia o `Bacen` virar processo próprio, basta trocar a URL.
2. O endereço do BCB é configurável no `Spi` (em `modules.spi.json`).
3. As rotas são idênticas às do manual e ficam numa porta própria do Kestrel (5142), separadas da API do Aegon com `RequireHost`. Para poderem ser testadas à mão, aparecem no Scalar num documento próprio (`bacen`) e no Bruno na pasta `Modules/Bacen`, com a variável `icomUrl`. (Revisto no KAN-241: a versão inicial as deixava fora dos dois.)
4. Nos testes de integração, o `HttpClient` do `Spi` usa o handler do `WebApplicationFactory`.
5. Falhas do BCB são simuladas por configuração: latência, 503, 429 e reentrega.
6. O módulo tem schema próprio (`bacen`), com as contas PI de cada ISPB, as mensagens pendentes de entrega e os streams de leitura.

## Mínimo do MILE-01

- `POST /api/v1/in/{ispb}/msgs`, com uma mensagem ou até 10 em `multipart/mixed`. Responde 201 com `PI-ResourceId`.
- `GET /api/v1/out/{ispb}/stream/start` e as leituras seguintes pelo `PI-Pull-Next`. Responde 200 quando há mensagem e 204 quando a espera termina sem nenhuma. O `DELETE` encerra o stream.
- Ciclo pacs.008 e pacs.002:
  - o BCB repassa o pacs.008 ao recebedor;
  - o recebedor responde com pacs.002;
  - o BCB liquida na conta PI;
  - o BCB envia um pacs.002 de conclusão ao pagador e ao recebedor.

  (Manual de Fluxos 2.1, seção 3.1.1.)
- Conta PI com débito e crédito por ISPB.
- PSP do outro lado que aceita ou rejeita o pacs.008 por regra configurável. (Feito no KAN-246.)
  - O ISPB fica em `Bacen:SimulatedPsp`. O PSP lê tudo o que o SPI enfileira para ele.
  - Ele responde aos pacs.008 com um pacs.002 ACSP. A exceção é a conta do recebedor que esteja em `Rejections`: aí ele responde RJCT com o motivo da regra, em nome de domínio, restrito aos motivos do recebedor.
  - Ele também inicia Pix (MANU) pela rota `POST /api/v1/simulator/psp/payments`.
- Mensagens nas versões do catálogo 5.13.2 (`pacs.008.spi.1.16` e `pacs.002.spi.1.18`).

## Ligado por configuração, desligado no começo

- Reentrega de mensagens.
- Token bucket: no canal primário, 3750 tokens no máximo e reposição de 750 por segundo (MIC, p. 17).
- Prazo para o PSP recebedor responder. O Manual de Tempos fixa só os 40 segundos totais, de t0' a t4 (seção 1.1), e não traz um prazo próprio para o recebedor.
- Saldo da conta PI por camt.060 e camt.053.

## Fora do escopo

- mTLS (Manual de Redes do SFN).
- Assinatura XMLDSig: está definida no Manual de Segurança do SFN, Volume II, seção 3, mas fica fora do MILE-01 por decisão de escopo (ver `message-versions.md`). A tag `<Sgntr>` vai vazia.
- Canal secundário, ARQ, pibr.001 e pibr.002, pacs.004.

## Pontos em aberto

- Versões das mensagens: resolvido no KAN-170 (`message-versions.md`). Adotamos o catálogo 5.13.2, combinado pelo `/catalog` da ICOM.
- O manual não informa o tempo exato do long polling nem o limite de conexões simultâneas. Os dois ficam configuráveis.

## Fontes

- `docs/bacen/sfn/Manual_das_Interfaces_de_Comunicacao-1.12.pdf`, p. 7 e 14 a 27.
- `docs/bacen/regulamento/Manual_de_Tempos_do_Pix.pdf` (versão 7.0), seções 1 e 4.1.
- `docs/bacen/regulamento/Manual_de_Fluxos_do_Processo_de_Efetivacao_do_Pix.pdf` (versão 2.1), seção 3.1.1.
- `docs/bacen/sfn/catalogo/versao-5.13/Catalogo_de_Servicos_do_SFN_Volume_VI_Versao_513.pdf`, p. 13 a 18.
- `docs/bacen/sfn/Manual_de_Seguranca_do_SFN-Vol_II-v6.01.pdf`, versão 6.01, seção 3.
