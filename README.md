<p align="center">
  <img src="assets/icon.png" width="104" alt="">
</p>

<h1 align="center">AC Lights Out</h1>

<p align="center">
  <b>Your Samsung air conditioner turns its display light back on every single time it powers on.<br>
  This keeps it off, and lets you choose the beep, mode, temperature and fan it starts with.</b>
</p>

<p align="center">
  <a href="../../releases/latest"><img alt="Download for Windows" src="https://img.shields.io/badge/download-Windows%2010%2F11-2563eb?style=for-the-badge&logo=windows&logoColor=white"></a>
  <img alt="Runs in the SmartThings cloud" src="https://img.shields.io/badge/runs%20in-SmartThings%20cloud-0f172a?style=for-the-badge">
  <img alt="No PC, no polling" src="https://img.shields.io/badge/no%20PC-no%20polling-16a34a?style=for-the-badge">
  <img alt="MIT license" src="https://img.shields.io/badge/license-MIT-64748b?style=for-the-badge">
  <img alt="Powered by Claude" src="https://img.shields.io/badge/powered%20by-Claude-d97757?style=for-the-badge">
  <a href="https://ko-fi.com/lavmendoncalabs"><img alt="Buy me a beer on Ko-fi" src="https://img.shields.io/badge/buy%20me%20a-beer-fbbf24?style=for-the-badge&logo=ko-fi&logoColor=white"></a>
</p>

<p align="center"><a href="README.pt-BR.md">🇧🇷 Leia em português</a></p>

---

## The problem

Samsung WindFree air conditioners connected to SmartThings reset the display light ("Lighting") to **on** whenever they turn on. You switch it off in the SmartThings app, and the next time the AC starts, it is back. At night that light is enough to wake people up.

The SmartThings app can't automate it either. The AC reports its lighting capability as *disabled*, so **Routines** don't offer it, and the official API command returns "COMPLETED" while doing nothing.

People have been asking for a fix for years:

- [Keep the light display OFF when AC turns ON?](https://community.smartthings.com/t/keep-the-light-display-off-when-ac-turns-on/283628) (SmartThings Community, 2024)
- [Feature request: control Lighting mode for WindFree in Routines](https://community.smartthings.com/t/feature-request-control-lighting-mode-for-windfree-in-routines/291207) (SmartThings Community, 2024)
- [REST API for display/light on Samsung WindFree AC](https://community.smartthings.com/t/rest-api-for-display-light-on-samsung-windfree-ac/195928) (SmartThings Community)
- [Como desligar o visor do ar condicionado WindFree Connect](https://r1.community.samsung.com/t5/ar-condicionado/como-desligar-o-visor-do-ar-condicionado-windfre-connect/td-p/25038939) (Samsung Community Brazil)

## The fix

<p align="center"><img src="assets/flow-en.svg" alt="The AC reports it turned on, a SmartThings rule wakes up, waits 3 seconds and sends your defaults back to the AC."></p>

AC Lights Out saves a **SmartThings rule** in your own account. It lives in Samsung's cloud and is triggered by the AC's own "I turned on" event, so it works however you turn the AC on: the app, the remote or a routine. Nothing keeps running on your PC or phone.

Measured on a real unit:

| Test | AC turned on | Display | Result |
|---|---|---|---|
| Turned on from the SmartThings phone app | 11:23:30 | off at 11:23:35 | ✅ |
| Preference set to "on" | 11:25:38 | stayed on | ✅ |
| Display off + 21 °C + fan medium | 11:32:28 | off at 11:32:32, already 21 °C and medium | ✅ |
| Display turned on by hand while the AC was running | — | stayed on | ✅ the rule never fights you |

## Get started (5 minutes)

### 1. Download the app

Grab `AcLightsOut.exe` from [Releases](../../releases/latest). Windows 10 or 11, nothing to install: it uses the .NET Framework that ships with Windows. The file is not code-signed yet, so Windows may show "Windows protected your PC": click **More info → Run anyway**.

### 2. Create a SmartThings token

Open [account.smartthings.com/tokens](https://account.smartthings.com/tokens), sign in with your Samsung account and click **Generate new token**.

<p align="center"><img src="assets/token-1-generate.png" alt="SmartThings personal access tokens page with the Generate new token button highlighted"></p>

Give it any name and tick **every box** under **Devices**, **Locations** and **Rules**. Nothing else is needed. Then click **Generate token** and copy it right away: the page shows it only once.

<p align="center"><img src="assets/token-2-permissions.png" alt="New token form with Devices, Locations and Rules permissions ticked"></p>

<p align="center"><img src="assets/token-3-copy.png" alt="Token created: copy it right away, it is shown only once (token hidden in this screenshot)"></p>

| Permission group (as shown on the page) | Scopes it grants | Why the app needs it |
|---|---|---|
| Devices: list, see, manage, control | `l:devices` `r:devices:*` `w:devices:*` `x:devices:*` | find your AC, read its state, send commands, create the optional preference switch |
| Locations: see, manage, control | `r:locations:*` `w:locations:*` `x:locations:*` | the rule and the switch live in your SmartThings location |
| Rules: read, write, execute | `r:rules:*` `w:rules:*` `x:rules:*` | save, update and remove the automation |

Ticking every box on the page also works; the app only uses these.

Tokens expire after 24 hours. That's fine: you only need one while you are changing settings. The automation itself keeps running afterwards.

### 3. Connect and choose your defaults

Open the app, paste the token, click **Connect**. Pick what the AC should do every time it turns on and click **Save and keep it**. Done: you can close the app.

<p align="center"><img src="assets/screenshot-en.png" width="560" alt="AC Lights Out window: token, air conditioner, and the settings applied at power-on"></p>

Want to look around before creating a token? Run `AcLightsOut.exe --demo`: the window fills with sample data and nothing is sent to SmartThings.

If the app finds another automation that already changes the display of that AC (for example one you made by hand following a forum post), it shows a warning and a button to remove it, so the two don't fight.

### Change the display preference without a token

Choose **Display light → Pick in the SmartThings app (switch)**. Saving adds a switch called "*your AC*: display on at power-on" to the SmartThings app. Off means the AC starts dark; on means it starts lit. Flip it whenever you like, with no token and no PC.

## What you can set

Each item is applied at power-on only. Leave it on **Don't change** to keep the AC's own behaviour.

| Setting | Values |
|---|---|
| Display light | Off · On · Pick in the SmartThings app (switch) |
| Beep | Muted · On |
| Mode | Cool · Dry · Fan only · Auto (whatever your unit supports) |
| Special mode | WindFree · WindFree sleep · Quiet · Eco · Max · Sleep · Off |
| Temperature | your unit's range, for example 16 to 30 °C |
| Fan speed | Auto · Low · Medium · High · Turbo |
| Air direction | Fixed · Up and down · Left and right · All |
| Wait after power-on | 3 seconds by default; the AC lights its display about 1 second after it reports "on" |

WindFree modes control the airflow themselves, so fan speed and direction are ignored when one of them is selected.

## How we found it

1. **Watched the official app.** With the phone on USB, `adb logcat` showed that the AC's plugin inside the SmartThings app logs every call it makes, under the `[DAPLUGIN]` tag. Toggling *Lighting* wrote `x.com.samsung.da.options: ["Light_On"]` to the resource `/mode/vs/0`. The names are inverted: `Light_On` turns the display **off**.
2. **Found why Routines can't do it.** The AC lists `samsungce.airConditionerLighting` in `custom.disabledCapabilities`. Sending its `off` command returns "COMPLETED" and changes nothing.
3. **Used the generic command instead.** The public API's `execute` capability forwards the same hidden write, and the **Rules API** accepts it inside a rule (as `map` and `array` operands).
4. **Timed the AC.** It lights the display by itself about one second after reporting "on", so the rule waits 3 seconds first.

The full resource map, the rule JSON and the commands are in **[docs/how-it-works.md](docs/how-it-works.md)**.

## Command line

The release also ships `acl.exe`, which does the same as the app. The token goes in the `SMARTTHINGS_TOKEN` environment variable.

```powershell
$env:SMARTTHINGS_TOKEN = "<your token>"
.\acl.exe status
.\acl.exe apply --display off --beep off --temp 21 --fan medium
.\acl.exe remove
```

## Good to know

- **Undocumented command.** `/mode/vs/0` and `Light_On` are not documented by Samsung and could change in a firmware or app update.
- **Tested on one model so far** (below). If you try another one, please open an issue with your model and whether it worked.
- **The token is only for setup.** The rule is owned by your SmartThings location, not by the token, so it is expected to keep running after the token expires.
- **SmartThings API plans.** Since November 2026 Samsung sells paid API plans, and some personal API access requires the Developer Plan from December 15, 2026. Rules run inside SmartThings itself; whether setting them up will need a plan is not settled yet.
- **Rate limits.** SmartThings allows about 10 device reads in a few seconds, so the app never polls.

### Tested on

| Model | AC plugin | SmartThings app | Works |
|---|---|---|---|
| AR09CVFAAWKNAZ (WindFree, cool only, 2024) | RAC 5.3.20 | 1.8.52.23 (Android) | display, beep, mode, WindFree, temperature, fan, direction |

## Remove it

Open the app and click **Remove automation**. That deletes the rule and, if one was created, the switch. Your AC goes back to its factory behaviour.

## Build from source

```powershell
dotnet build src/AcLightsOut/AcLightsOut.csproj -c Release
dotnet build src/AcLightsOut.Cli/AcLightsOut.Cli.csproj -c Release
```

You need the .NET SDK and the .NET Framework 4.8 targeting pack (included with Visual Studio, or the "Developer Pack" from Microsoft). The UI is in [src/AcLightsOut](src/AcLightsOut); the SmartThings logic is in [src/AcLightsOut/Core](src/AcLightsOut/Core).

## Feedback wanted

This was tested on one unit. If you own a Samsung AC with SmartThings, please [open an issue](../../issues/new) and tell us:

- your model (sticker on the side of the indoor unit, e.g. `AR12...`)
- whether the display stayed off after turning the AC on
- which of the other settings worked

## Buy me a beer

AC Lights Out is free and will stay free. If it saved your sleep, you can [buy me a beer on Ko-fi](https://ko-fi.com/lavmendoncalabs). The app has the same button in its header.

## Credits

Idea and testing on a real unit: [LAVMendonca-labs](https://github.com/LAVMendonca-labs).

Reverse engineering, the SmartThings rule, the Windows app, the docs and this page were built by **Claude** (Anthropic's AI), working in Claude Code: reading the SmartThings app's logs over `adb`, mapping the AC's hidden options and testing each command against the real unit.

## Disclaimer

Not affiliated with, endorsed by or supported by Samsung. Samsung, SmartThings and WindFree are trademarks of Samsung Electronics. Use at your own risk.

## License

[MIT](LICENSE)
