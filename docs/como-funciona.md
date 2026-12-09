# Como funciona

[English](how-it-works.md)

Notas técnicas da engenharia reversa de um ar-condicionado Samsung WindFree (`AR09CVFAAWKNAZ`) pelo app SmartThings para Android e pela API pública do SmartThings. Tudo aqui foi observado nesse aparelho em novembro de 2026.

## 1. Observando o que o app oficial envia

A tela do ar dentro do app SmartThings é um plugin web (`com.samsung.da.plugin.rac`, versão RAC 5.3.20) baixado em tempo de execução. Os arquivos dele ficam numa área privada do app, mas ele registra cada chamada no log do Android com a marca `[DAPLUGIN]`, o que facilita achar o que importa.

Com a depuração USB ligada e a tela do ar aberta no SmartThings:

```bash
adb logcat -v time | grep DAPLUGIN
# Windows: adb logcat -v time | findstr DAPLUGIN
```

Apagar a **Iluminação** pelo app gerou:

```
[API call - ocfDevice.setRemoteRepresentation]: ["/mode/vs/0"]
[API Res. - ocfDevice.setRemoteRepresentation]: [{"result":"OCF_RESOURCE_CHANGED","uri":"/mode/vs/0",
  "representation":{"rt":["x.com.samsung.da.mode"],"x.com.samsung.da.options":["Light_On"]}}]
[ComponentLightingUnit]: ["lighting: Off"]
```

O app fala OCF (CoAP sobre TLS) com a nuvem da Samsung, não direto com o ar. O aparelho não tinha nenhuma porta de controle local aberta na rede.

## 2. Opções escondidas que o plugin grava

| Botão no app | Recurso | Valor gravado |
|---|---|---|
| Iluminação desligada / ligada | `/mode/vs/0`, `x.com.samsung.da.options` | `["Light_On"]` / `["Light_Off"]` (nomes invertidos) |
| Bipe desligado / ligado | `/mode/vs/0`, `x.com.samsung.da.options` | `["Volume_Mute"]` / `["Volume_100"]` |
| Temperatura | `/temperatures/vs/0`, `items[0].desired` | `"22.0"` |
| WindFree | `/mode/convenient/vs/0`, `x.com.samsung.da.modes` | `"Nano"` |
| Máx. (rápido) | idem | `"Speed"` |
| Silencioso | idem | `"Quiet"` |
| Econômico | idem | `"Smart"` |
| Desligar qualquer um dos quatro | idem | `"Off"` |
| Limpar automaticamente | `/option/autoclean/vs/0`, `x.com.samsung.da.settingStatus` | `"On"` / `"Off"` |

Recursos só de leitura que valem conhecer: `/power/vs/0`, `/wind/strength/vs/0`, `/wind/direction/vs/0`, `/humidity/vs/0`, `/energy/consumption/vs/0`, `/filter/airdustfilter/vs/0`.

## 3. O mesmo pela API pública

| O quê | Capacidade e comando | Funciona neste ar |
|---|---|---|
| LED apagado / aceso | `execute` → `execute("mode/vs/0", {"x.com.samsung.da.options": ["Light_On"]})` | ✅ |
| LED apagado (oficial) | `samsungce.airConditionerLighting` → `off` | ❌ responde COMPLETED e nada acontece |
| Bipe mudo / ligado | `execute` com `Volume_Mute` / `Volume_100` | ✅ e continua assim depois de religar |
| Ligar / desligar | `switch` → `on` / `off` | ✅ |
| Modo | `airConditionerMode` → `setAirConditionerMode("cool")` | ✅ |
| WindFree e afins | `custom.airConditionerOptionalMode` → `setAcOptionalMode("windFree")` | ✅ |
| Temperatura | `thermostatCoolingSetpoint` → `setCoolingSetpoint(21)` | ✅ |
| Velocidade do vento | `airConditionerFanMode` → `setFanMode("medium")` | ✅ |
| Direção do vento | `fanOscillationMode` → `setFanOscillationMode("all")` | ✅ |

As capacidades oficiais de iluminação e bipe aparecem em `custom.disabledCapabilities`, e é por isso que as Rotinas não as oferecem. Os atributos delas continuam mostrando o estado certo, então servem para leitura.

Exemplo de comando direto ao aparelho:

```bash
curl -X POST "https://api.smartthings.com/v1/devices/$DEVICE_ID/commands" \
  -H "Authorization: Bearer $SMARTTHINGS_TOKEN" -H "Content-Type: application/json" \
  -d '{"commands":[{"component":"main","capability":"execute","command":"execute",
       "arguments":["mode/vs/0",{"x.com.samsung.da.options":["Light_On"]}]}]}'
```

## 4. A regra

A regra completa que o app salva está em [rule-example.json](rule-example.json). O formato:

```
se switch MUDAR para "on"            <- só a transição, então mudanças manuais depois ficam como estão
  esperar 3 s                        <- o ar acende o LED ~1 s depois de avisar que ligou
  [bipe mudo]                        <- primeiro, para os comandos seguintes não apitarem
  [modo] [modo especial]             <- trocar de modo restaura a temperatura e o vento daquele modo
  [esperar 1 s se mudou o modo]
  [temperatura, vento, direção]
  [bipe ligado]
  LED: Light_On / Light_Off, ou ler um interruptor virtual com "trigger": "Never"
```

Dentro de regras, os argumentos dos comandos são operandos com tipo. A chamada `execute` vira:

```json
"arguments": [
  { "string": "mode/vs/0" },
  { "map": { "x.com.samsung.da.options": { "array": { "operands": [ { "string": "Light_On" } ] } } } }
]
```

O tipo do operando importa. Mandar a opção como `{"string": "Light_On"}` ou como um `map` aninhado salva normalmente na API de regras, mas nada acontece quando a regra roda (veja o [tópico da Comunidade SmartThings](https://community.smartthings.com/t/keep-the-light-display-off-when-ac-turns-on/283628), onde essas variações foram testadas). Precisa ser um operando `array`, como acima.

O `"trigger": "Never"` no operando do interruptor virtual faz com que mexer na preferência não dispare a regra sozinho; ele só é lido quando o ar liga.

Cria-se com `POST /v1/rules?locationId=…` e atualiza-se com `PUT /v1/rules/{id}?locationId=…`. A API informa `executionLocation: "Cloud"` e `ownerType: "Location"` para ela.

## 5. O que nos surpreendeu

- **O ar restaura uma temperatura guardada ao ligar.** Este aparelho voltava sempre para 19 °C, uns 2 segundos depois de ligar, não importava o valor de antes. Colocar a temperatura na regra resolve.
- **O Econômico (`Smart`) muda outras coisas.** Ligá-lo levou a temperatura para 24 °C e a direção para vertical, e desligar não desfez.
- **O WindFree assume o vento.** Ele põe o vento em automático e a direção em fixo, por isso a regra ignora vento e direção quando o WindFree está escolhido.
- **Cada modo lembra a própria temperatura e vento.** Ir de Frio para Desumidificar e voltar restaurou os valores do Frio.
- **"COMPLETED" não quer dizer que funcionou.** Comandos para capacidades desativadas são aceitos em silêncio. Confira o estado depois.
- **Limite de consultas.** Ler o estado de um aparelho mais de umas 10 vezes em poucos segundos devolve `429 Too Many Requests`, com o cabeçalho `X-RateLimit-Reset` em milissegundos.
- **O histórico atrasa.** O `/v1/history/devices` levou alguns minutos para mostrar eventos novos, enquanto o `/devices/{id}/status` atualizou em menos de um segundo.
- **Tokens pessoais duram 24 horas** (os criados desde dezembro de 2024).
