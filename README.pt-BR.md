<p align="center">
  <img src="assets/icon.png" width="104" alt="">
</p>

<h1 align="center">AC Lights Out</h1>

<p align="center">
  <b>O seu ar-condicionado Samsung acende o LED de novo toda santa vez que liga.<br>
  Isto mantém o LED apagado, e ainda deixa você escolher bipe, modo, temperatura e vento ao ligar.</b>
</p>

<p align="center">
  <a href="../../releases/latest"><img alt="Baixar para Windows" src="https://img.shields.io/badge/baixar-Windows%2010%2F11-2563eb?style=for-the-badge&logo=windows&logoColor=white"></a>
  <img alt="Roda na nuvem do SmartThings" src="https://img.shields.io/badge/roda%20na-nuvem%20SmartThings-0f172a?style=for-the-badge">
  <img alt="Sem PC, sem consultas" src="https://img.shields.io/badge/sem%20PC-sem%20consultas-16a34a?style=for-the-badge">
  <img alt="Licença MIT" src="https://img.shields.io/badge/licen%C3%A7a-MIT-64748b?style=for-the-badge">
  <img alt="Feito com Claude" src="https://img.shields.io/badge/powered%20by-Claude-d97757?style=for-the-badge">
  <a href="https://ko-fi.com/lavmendoncalabs"><img alt="Me paga uma cerveja no Ko-fi" src="https://img.shields.io/badge/me%20paga%20uma-cerveja-fbbf24?style=for-the-badge&logo=ko-fi&logoColor=white"></a>
</p>

<p align="center"><a href="README.md">🇺🇸 Read in English</a></p>

---

## O problema

Os ares-condicionados Samsung WindFree ligados ao SmartThings voltam o LED (a "Iluminação") para **aceso** sempre que ligam. Você apaga pelo app SmartThings e, na próxima vez que o ar liga, ele está aceso de novo. À noite, essa luz basta para acordar alguém.

O próprio app também não deixa automatizar. O ar declara a função de iluminação como *desativada*, então as **Rotinas** não oferecem essa opção, e o comando oficial da API responde "COMPLETED" sem fazer nada.

Tem gente pedindo solução há anos:

- [Como desligar o visor do ar condicionado WindFree Connect](https://r1.community.samsung.com/t5/ar-condicionado/como-desligar-o-visor-do-ar-condicionado-windfre-connect/td-p/25038939) (Comunidade Samsung Brasil)
- [Keep the light display OFF when AC turns ON?](https://community.smartthings.com/t/keep-the-light-display-off-when-ac-turns-on/283628) (Comunidade SmartThings, 2024)
- [Feature request: control Lighting mode for WindFree in Routines](https://community.smartthings.com/t/feature-request-control-lighting-mode-for-windfree-in-routines/291207) (Comunidade SmartThings, 2024)
- [REST API for display/light on Samsung WindFree AC](https://community.smartthings.com/t/rest-api-for-display-light-on-samsung-windfree-ac/195928) (Comunidade SmartThings)

## A solução

<p align="center"><img src="assets/flow-pt.svg" alt="O ar avisa que ligou, uma regra do SmartThings acorda, espera 3 segundos e manda o seu padrão de volta ao ar."></p>

O AC Lights Out salva uma **regra do SmartThings** na sua própria conta. Ela mora na nuvem da Samsung e é disparada pelo aviso de "liguei" que o próprio ar manda. Por isso funciona de qualquer jeito que você ligar o ar: pelo app, pelo controle ou por uma rotina. Nada fica rodando no seu PC ou celular.

<p align="center"><img src="assets/screenshot-pt.png" width="560" alt="Janela do AC Lights Out: token, ar-condicionado e as configurações aplicadas ao ligar"></p>

Medido num aparelho de verdade:

| Teste | Ar ligou | LED | Resultado |
|---|---|---|---|
| Ligado pelo app SmartThings do celular | 11:23:30 | apagou às 11:23:35 | ✅ |
| Preferência em "aceso" | 11:25:38 | continuou aceso | ✅ |
| LED apagado + 21 °C + vento médio | 11:32:28 | apagou às 11:32:32, já em 21 °C e médio | ✅ |
| LED aceso à mão com o ar já ligado | — | continuou aceso | ✅ a regra nunca briga com você |

## Passo a passo

> **App portátil.** O AC Lights Out é um único `.exe`: não instala nada e não grava nada no seu PC. As configurações ficam na sua conta SmartThings, então você pode apagar o arquivo depois e a automação continua funcionando.

**Antes de começar**

- Windows 10 ou 11
- O seu ar-condicionado Samsung já aparece no app **SmartThings**, na sua conta Samsung
- Uns 5 minutos

---

### Passo 1. Baixe o app

1. Abra [Releases](../../releases/latest) e baixe o **`AcLightsOut.exe`**.
2. Salve onde quiser: Área de Trabalho, Downloads, um pen drive.
3. Dê dois cliques. O arquivo ainda não tem assinatura digital, então o Windows pode mostrar *"O Windows protegeu o computador"*: clique em **Mais informações → Executar assim mesmo**.

Quer olhar antes? Rode `AcLightsOut.exe --demo`: a janela abre com dados de exemplo e nada é enviado ao SmartThings.

---

### Passo 2. Gere um token do SmartThings

O token deixa o app conversar com a sua conta SmartThings. Ele nunca é salvo e vence sozinho em 24 horas.

**2.1** Abra [account.smartthings.com/tokens](https://account.smartthings.com/tokens), entre com a sua conta Samsung e clique em **Gerar novo token**.

<p align="center"><img src="assets/token-1-generate.png" alt="Página de tokens do SmartThings com o botão Gerar novo token destacado"></p>

**2.2** Escreva qualquer nome e marque **todas as caixas** de **Dispositivos**, **Localizações** e **Rules**. Não precisa de mais nada. Clique em **Gerar Token**.

<p align="center"><img src="assets/token-2-permissions.png" alt="Formulário de novo token com as permissões de Dispositivos, Localizações e Rules marcadas"></p>

**2.3** Copie o token na hora: a página só mostra uma vez.

<p align="center"><img src="assets/token-3-copy.png" alt="Token gerado: copie na hora, ele só aparece uma vez (token escondido neste print)"></p>

<details>
<summary>Quais permissões o app usa, exatamente, e para quê</summary>

| Grupo de permissões (como aparece na página) | Escopos que ele libera | Para que o app usa |
|---|---|---|
| Dispositivos: listar, ver, gerir, controlar | `l:devices` `r:devices:*` `w:devices:*` `x:devices:*` | achar o ar, ler o estado, mandar comandos e criar o interruptor de preferência (opcional) |
| Localizações: ver, gerir, controlar | `r:locations:*` `w:locations:*` `x:locations:*` | a regra e o interruptor ficam no seu local do SmartThings |
| Rules: read, write, execute | `r:rules:*` `w:rules:*` `x:rules:*` | salvar, atualizar e remover a automação |

Marcar todas as caixas da página também funciona; o app só usa essas.
</details>

---

### Passo 3. Conecte

Cole o token no app e clique em **Conectar**.

<p align="center"><img src="assets/guide/app-1-connect-pt.png" alt="Cartão Conectar: cole o token e clique em Conectar"></p>

---

### Passo 4. Escolha o ar-condicionado

O app lista todos os ares da sua conta e mostra o estado atual: ligado, modo, temperatura, vento, LED e bipe.

<p align="center"><img src="assets/guide/app-2-device-pt.png" alt="Cartão Ar-condicionado: escolha o aparelho; um aviso amarelo aparece se existir uma regra antiga do LED"></p>

Se você já tinha feito uma automação de LED à mão (por exemplo, seguindo um fórum), o app encontra e mostra um aviso amarelo. Clique em **Remover a outra** para as duas regras não brigarem.

---

### Passo 5. Escolha o que acontece ao ligar

Escolha só o que importa para você e deixe o resto em **Não mudar**. A lista completa está em [O que dá para escolher](#o-que-dá-para-escolher).

<p align="center"><img src="assets/guide/app-3-settings-pt.png" alt="Cartão de configurações: LED, bipe, modo, modo especial, temperatura, velocidade e direção do vento, espera"></p>

A escolha mais comum: **LED / visor → Apagado**. Inclua temperatura e velocidade do vento se o seu ar sempre volta com valores que você não gosta.

---

### Passo 6. Salve

Clique em **Salvar e deixar fixo**. O rodapé confirma com *"Salvo! Vale na próxima vez que o ar ligar."* Pode fechar o app.

<p align="center"><img src="assets/guide/app-4-save-pt.png" alt="Barra de ações: clique em Salvar e deixar fixo"></p>

**Aplicar agora** manda as mesmas configurações para o ar na hora, o que ajuda a conferir se o seu modelo aceita.

---

### Passo 7. Teste

Desligue e ligue o ar de novo, pelo app, pelo controle ou por uma rotina. O LED acende por um instante e apaga uns 4 segundos depois, e o resto do seu padrão é aplicado.

---

### Opcional: trocar a preferência do LED pelo celular

No Passo 5, escolha **LED / visor → Escolher no app SmartThings (interruptor)** e salve. Aparece no app SmartThings, no mesmo cômodo do ar, um interruptor chamado *"seu ar: LED aceso ao ligar"*:

| Interruptor | Quando o ar liga |
|---|---|
| Desligado | LED apagado |
| Ligado | LED aceso |

Troque quando quiser, sem token e sem PC.

---

### Problemas comuns

| Você vê | O que fazer |
|---|---|
| *Token inválido ou vencido* | O token vale 24 horas. Gere outro (Passo 2). |
| *O token não tem permissão* | Gere um token novo marcando todas as caixas de Dispositivos, Localizações e Rules. |
| *Nenhum ar-condicionado encontrado* | O ar precisa aparecer no app SmartThings, na mesma conta Samsung. |
| O LED continua acendendo | Clique em **Aplicar agora** com o ar ligado. Se o LED não apagar, o seu modelo pode usar outro comando: [abra uma issue](../../issues/new) com o modelo. |
| *O Windows protegeu o computador* | Clique em **Mais informações → Executar assim mesmo**. |

## O que dá para escolher

Tudo é aplicado só no momento em que o ar liga. Deixe em **Não mudar** para manter o comportamento do próprio ar.

| Opção | Valores |
|---|---|
| LED / visor | Apagado · Aceso · Escolher no app SmartThings (interruptor) |
| Bipe | Mudo · Ligado |
| Modo | Frio · Desumidificar · Ventilar · Automático (o que o seu ar suportar) |
| Modo especial | WindFree · WindFree + dormir · Silencioso · Econômico · Máx. (rápido) · Dormir · Desligado |
| Temperatura | a faixa do seu ar, por exemplo de 16 a 30 °C |
| Velocidade do vento | Automático · Baixo · Médio · Alto · Turbo |
| Direção do vento | Fixo · Vertical · Horizontal · Todas as direções |
| Esperar após ligar | 3 segundos por padrão; o ar acende o LED cerca de 1 segundo depois de avisar que ligou |

Os modos WindFree controlam o vento sozinhos, então velocidade e direção são ignoradas quando um deles está escolhido.

## Como descobrimos

1. **Observamos o app oficial.** Com o celular no USB, o `adb logcat` mostrou que o plugin do ar dentro do app SmartThings registra cada chamada que faz, com a marca `[DAPLUGIN]`. Mexer na *Iluminação* gravava `x.com.samsung.da.options: ["Light_On"]` no recurso `/mode/vs/0`. Os nomes são invertidos: `Light_On` **apaga** o LED.
2. **Entendemos por que as Rotinas não conseguem.** O ar lista `samsungce.airConditionerLighting` em `custom.disabledCapabilities`. O comando `off` dessa função responde "COMPLETED" e não muda nada.
3. **Usamos o comando genérico.** A capacidade `execute` da API pública repassa a mesma gravação escondida, e a **API de regras** aceita esse comando dentro de uma regra (como operandos `map` e `array`).
4. **Medimos o tempo do ar.** Ele acende o LED sozinho cerca de um segundo depois de avisar que ligou, então a regra espera 3 segundos antes de agir.

O mapa completo dos recursos, o JSON da regra e os comandos estão em **[docs/como-funciona.md](docs/como-funciona.md)**.

## Linha de comando

A release também traz o `acl.exe`, que faz o mesmo que o app. O token vai na variável de ambiente `SMARTTHINGS_TOKEN`.

```powershell
$env:SMARTTHINGS_TOKEN = "<seu token>"
.\acl.exe status
.\acl.exe apply --display off --beep off --temp 21 --fan medium
.\acl.exe remove
```

## Bom saber

- **Comando não documentado.** O `/mode/vs/0` e o `Light_On` não são documentados pela Samsung e podem mudar numa atualização do ar ou do app.
- **Testado em um modelo até agora** (abaixo). Se você testar outro, abra uma issue com o modelo e se funcionou.
- **O token serve só para configurar.** A regra pertence ao seu local no SmartThings, não ao token, então a expectativa é que continue rodando depois que o token vence.
- **Planos pagos da API do SmartThings.** Desde novembro de 2026 a Samsung vende planos pagos da API, e parte do acesso pessoal passa a exigir o Developer Plan a partir de 15/12/2026. As regras rodam dentro do próprio SmartThings; ainda não está claro se configurá-las vai exigir plano.
- **Limite de consultas.** O SmartThings aceita cerca de 10 leituras de aparelho em poucos segundos, então o app nunca fica consultando.

### Testado em

| Modelo | Plugin do ar | App SmartThings | Funciona |
|---|---|---|---|
| AR09CVFAAWKNAZ (WindFree, só frio, 2024) | RAC 5.3.20 | 1.8.52.23 (Android) | LED, bipe, modo, WindFree, temperatura, vento, direção |

## Remover

Abra o app e clique em **Remover automação**. Isso apaga a regra e, se tiver sido criado, o interruptor. O ar volta ao comportamento de fábrica.

## Compilar

```powershell
dotnet build src/AcLightsOut/AcLightsOut.csproj -c Release
dotnet build src/AcLightsOut.Cli/AcLightsOut.Cli.csproj -c Release
```

Precisa do .NET SDK e do pacote de referência do .NET Framework 4.8 (vem com o Visual Studio, ou o "Developer Pack" da Microsoft). A janela fica em [src/AcLightsOut](src/AcLightsOut); a lógica do SmartThings, em [src/AcLightsOut/Core](src/AcLightsOut/Core).

## Queremos o seu retorno

Isto foi testado em um aparelho. Se você tem um ar Samsung no SmartThings, [abra uma issue](../../issues/new) contando:

- o modelo (etiqueta na lateral da unidade interna, por exemplo `AR12...`)
- se o LED ficou apagado depois de ligar o ar
- quais das outras opções funcionaram

## Me paga uma cerveja

O AC Lights Out é grátis e vai continuar grátis. Se ele salvou o seu sono, você pode [me pagar uma cerveja no Ko-fi](https://ko-fi.com/lavmendoncalabs). O app tem o mesmo botão no cabeçalho.

## Créditos

Ideia e testes num aparelho de verdade: [LAVMendonca-labs](https://github.com/LAVMendonca-labs).

A engenharia reversa, a regra do SmartThings, o app do Windows, a documentação e esta página foram feitos pelo **Claude** (a IA da Anthropic), trabalhando no Claude Code: lendo os logs do app SmartThings pelo `adb`, mapeando as opções escondidas do ar e testando cada comando no aparelho real.

## Aviso

Projeto independente, sem vínculo, endosso ou suporte da Samsung. Samsung, SmartThings e WindFree são marcas da Samsung Electronics. Use por sua conta e risco.

## Licença

[MIT](LICENSE)
