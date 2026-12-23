# Configuração

As opções do módulo ficam em `src/API/Aegon.Api/modules.bacen.json`, com os valores de **produção**: o comportamento mais parecido com o BCB real. O `modules.bacen.Development.json` sobrescreve só o que atrapalha o desenvolvimento.

- O `dotnet run` local e os testes carregam os dois arquivos.
- A imagem do deploy (`deploy/docker-compose.yml`) leva só o `modules.bacen.json`, porque os `modules.*.Development.json` ficam fora do publish (`Aegon.Api.csproj`).
- Os testes de integração desligam todas as falhas simuladas na `IntegrationTestWebAppFactory`, e cada teste de falha liga a sua.

## `Bacen:Icom`: a interface HTTP

| Chave | Produção | Dev | Fonte e observações |
|---|---|---|---|
| `Port` | 5142 | 5142 | Porta própria do Kestrel. A ICOM só responde nela (`RequireHost`). |
| `MaxRequestBodySizeInBytes` | 1048576 | | Acima disso, 413. O manual não fixa o limite. |

### `Bacen:Icom:Stream`

| Chave | Produção | Dev | Fonte e observações |
|---|---|---|---|
| `WaitTimeoutInMilliseconds` | 5000 | 5000 | Duração do long polling. O manual só diz "alguns segundos" (MIC 2.2.2.7). |
| `PollIntervalInMilliseconds` | 250 | 250 | De quanto em quanto tempo o long polling olha a fila. É detalhe do simulador. |
| `MaxStreamsPerIspb` | 6 | | "Atualmente limitadas a 6 por participante por canal" (MIC 2.2.2.10). O sétimo recebe 429. |
| `IdleTimeoutInSeconds` | 60 | | Stream sem leitura nesse tempo responde 410. O manual não fixa o tempo. |
| `RedeliveryTimeoutInSeconds` | 60 | | Mensagem entregue e não confirmada volta para a fila depois desse tempo. O manual não fixa o tempo. |

## `Bacen:Catalog`

| Chave | Valor | Observações |
|---|---|---|
| `In` | `pacs.008.spi.1.16`, `pacs.002.spi.1.18`, `admi.002.spi.1.5` | Versões aceitas na entrada. Fora dela, admi.002. |
| `Out` | As mesmas | Versões usadas na saída. As duas listas são publicadas pelo `/catalog`. |

## `Bacen:Failures`: falhas simuladas

Valem só para as rotas da ICOM, nunca para as do simulador (`/api/v1/simulator/...`).

| Chave | Produção | Dev | Fonte e observações |
|---|---|---|---|
| `LatencyInMilliseconds` | 50 | 0 | Espera fixa antes de cada requisição. O manual não traz um valor; 50 ms é uma estimativa de ida e volta na rede do SFN. |
| `UnavailableRate` | 0.001 | 0 | Chance, de 0 a 1, de uma requisição receber 503 sem ser processada. O manual prevê o 503 (MIC 2.1.1 e 2.2.1.2), mas sem taxa. |
| `TokenBucket:Enabled` | `true` | `true` | Limite de tokens por ISPB (MIC 2.2.1.5). |
| `TokenBucket:Capacity` | 3750 | 3750 | Saldo máximo do canal primário (MIC 2.2.1.5, p. 17). |
| `TokenBucket:RefillPerSecond` | 750 | 750 | Reposição por segundo do canal primário (MIC 2.2.1.5, p. 17). |
| `RedeliveryRate` | 0.01 | 0 | Chance, de 0 a 1, de uma mensagem confirmada sair de novo, uma vez, com o mesmo `PI-ResourceId` (MIC 2.2.2.8, sem taxa no manual). |
| `SettlementTimeoutInSeconds` | 40 | 40 | Prazo de t0' a t4 no canal primário (Manual de Tempos 7.0, seção 1.1). 0 desliga. |

Em dev ficam desligadas só as falhas aleatórias (latência, 503 e reentrega), que tornam o teste manual imprevisível. As regras do BCB (token bucket, timeout e limite de streams) ficam ligadas nos dois ambientes.

## `Bacen:PiAccounts`

| Chave | Valor | Observações |
|---|---|---|
| `Participants[].Ispb` | 99999010 e 99999020 | Participantes com conta PI aberta na inicialização, se ainda não existir. 99999010 é o Aegon; 99999020 é o PSP simulado. |
| `Participants[].InitialBalance` | 1000000.0 | Saldo inicial. Depois disso, só muda por Pix ou por aporte do simulador. |
| `Participants[].Active` | `true` (padrão) | Conta inativa rejeita os Pix com DS27. |

## `Bacen:SimulatedPsp`

| Chave | Valor | Observações |
|---|---|---|
| `Ispb` | 99999020 | O ISPB que o módulo faz como PSP do outro lado. Precisa ter conta PI. |
| `Payer` | Fulano da Silva, documento 70000000000, agência 3000, conta 500000, `Checking` | O pagador dos Pix que o PSP simulado inicia. |
| `Rejections[]` | Conta 999001 com `InvalidReceiverAccount`, 999002 com `BlockedReceiverAccount` e 999003 com `ClosedReceiverAccount` | Contas que o PSP simulado recusa ao receber um Pix. `Agency` é opcional. Só aceita os motivos do recebedor (`ReceiverRejectionReasons`), e a API não sobe se a configuração for inválida. |

## `Bacen:Outbox`

| Chave | Produção | Dev | Observações |
|---|---|---|---|
| `IntervalInSeconds` | 1 | 1 | Intervalo do `ProcessOutboxJob`. Cada passo de um Pix espera um ciclo. |
| `BatchSize` | 20 | 20 | Eventos por execução. |
| `MaxAttempts` | 5 | | Tentativas antes de desistir de um evento. |
