# How it works

[Português](como-funciona.md)

Technical notes from reverse-engineering a Samsung WindFree air conditioner (`AR09CVFAAWKNAZ`) through the SmartThings Android app and the SmartThings public API. Everything here was observed on that unit in November 2026.

## 1. Watching what the official app sends

The AC's control screen inside the SmartThings app is a web plugin (`com.samsung.da.plugin.rac`, version RAC 5.3.20) that is downloaded at runtime. Its files are private to the app, but it logs every call it makes to Android's log with the `[DAPLUGIN]` tag. The tag makes the calls easy to find.

With USB debugging on and the AC's screen open in SmartThings:

```bash
adb logcat -v time | grep DAPLUGIN
# Windows: adb logcat -v time | findstr DAPLUGIN
```

Toggling **Lighting** off in the app produced:

```
[API call - ocfDevice.setRemoteRepresentation]: ["/mode/vs/0"]
[API Res. - ocfDevice.setRemoteRepresentation]: [{"result":"OCF_RESOURCE_CHANGED","uri":"/mode/vs/0",
  "representation":{"rt":["x.com.samsung.da.mode"],"x.com.samsung.da.options":["Light_On"]}}]
[ComponentLightingUnit]: ["lighting: Off"]
```

The app speaks OCF (CoAP over TLS) to Samsung's cloud, not to the AC directly. The unit had no local control port open on the network.

## 2. Hidden options the plugin writes

| Button in the app | Resource | Value written |
|---|---|---|
| Lighting off / on | `/mode/vs/0`, `x.com.samsung.da.options` | `["Light_On"]` / `["Light_Off"]` (inverted names) |
| Beep off / on | `/mode/vs/0`, `x.com.samsung.da.options` | `["Volume_Mute"]` / `["Volume_100"]` |
| Temperature | `/temperatures/vs/0`, `items[0].desired` | `"22.0"` |
| WindFree | `/mode/convenient/vs/0`, `x.com.samsung.da.modes` | `"Nano"` |
| Max (fast) | same | `"Speed"` |
| Quiet | same | `"Quiet"` |
| Eco | same | `"Smart"` |
| Any of the four off | same | `"Off"` |
| Auto clean | `/option/autoclean/vs/0`, `x.com.samsung.da.settingStatus` | `"On"` / `"Off"` |

Read-only resources worth knowing: `/power/vs/0`, `/wind/strength/vs/0`, `/wind/direction/vs/0`, `/humidity/vs/0`, `/energy/consumption/vs/0`, `/filter/airdustfilter/vs/0`.

## 3. The same thing through the public API

| What | Capability and command | Works on this unit |
|---|---|---|
| Display off / on | `execute` → `execute("mode/vs/0", {"x.com.samsung.da.options": ["Light_On"]})` | ✅ |
| Display off (official) | `samsungce.airConditionerLighting` → `off` | ❌ returns COMPLETED, nothing happens |
| Beep muted / on | `execute` with `Volume_Mute` / `Volume_100` | ✅ and it survives power cycles |
| Power | `switch` → `on` / `off` | ✅ |
| Mode | `airConditionerMode` → `setAirConditionerMode("cool")` | ✅ |
| WindFree and friends | `custom.airConditionerOptionalMode` → `setAcOptionalMode("windFree")` | ✅ |
| Temperature | `thermostatCoolingSetpoint` → `setCoolingSetpoint(21)` | ✅ |
| Fan speed | `airConditionerFanMode` → `setFanMode("medium")` | ✅ |
| Air direction | `fanOscillationMode` → `setFanOscillationMode("all")` | ✅ |

The official lighting and beep capabilities are listed in `custom.disabledCapabilities`. That is why Routines can't offer them. Their attributes still report the state correctly, so they are useful for reading.

Device command example:

```bash
curl -X POST "https://api.smartthings.com/v1/devices/$DEVICE_ID/commands" \
  -H "Authorization: Bearer $SMARTTHINGS_TOKEN" -H "Content-Type: application/json" \
  -d '{"commands":[{"component":"main","capability":"execute","command":"execute",
       "arguments":["mode/vs/0",{"x.com.samsung.da.options":["Light_On"]}]}]}'
```

## 4. The rule

The full rule the app saves is in [rule-example.json](rule-example.json). Its shape:

```
if switch CHANGES to "on"            <- only the transition, so manual changes later are left alone
  sleep 3 s                          <- the AC lights its display ~1 s after reporting "on"
  [mute beep]                        <- first, so the commands below are silent
  [mode] [special mode]              <- changing mode restores that mode's own temperature and fan
  [sleep 1 s if a mode changed]
  [temperature, fan, direction]
  [beep on]
  display: Light_On / Light_Off, or read a virtual switch with "trigger": "Never"
```

Inside rules, command arguments are typed operands. The `execute` call becomes:

```json
"arguments": [
  { "string": "mode/vs/0" },
  { "map": { "x.com.samsung.da.options": { "array": { "operands": [ { "string": "Light_On" } ] } } } }
]
```

The operand type matters. Sending the option as `{"string": "Light_On"}` or as a nested `map` saves fine in the Rules API, but nothing happens when the rule runs (see the [SmartThings Community thread](https://community.smartthings.com/t/keep-the-light-display-off-when-ac-turns-on/283628), where those variants were tried). It has to be an `array` operand, as above.

`"trigger": "Never"` on the virtual switch operand means flipping the preference doesn't run the rule by itself; it is only read when the AC turns on.

Create it with `POST /v1/rules?locationId=…`, update with `PUT /v1/rules/{id}?locationId=…`. The API reports `executionLocation: "Cloud"` and `ownerType: "Location"` for it.

## 5. Things that surprised us

- **The AC restores a stored temperature at power-on.** This unit came back at 19 °C every time, about 2 seconds after turning on, whatever it was set to before. A temperature in the rule fixes that.
- **Eco (`Smart`) changes other settings.** Turning it on moved the temperature to 24 °C and the direction to up-and-down, and turning it off didn't undo that.
- **WindFree takes over the airflow.** It switches the fan to auto and the direction to fixed, so the rule skips fan and direction when WindFree is chosen.
- **Each mode remembers its own temperature and fan.** Going from Cool to Dry and back restored Cool's values.
- **"COMPLETED" doesn't mean it worked.** Commands to disabled capabilities are accepted silently. Check the state afterwards.
- **Rate limit.** Reading a device's status more than about 10 times in a few seconds returns `429 Too Many Requests` with an `X-RateLimit-Reset` header in milliseconds.
- **History lags.** `/v1/history/devices` took a few minutes to show new events, while `/devices/{id}/status` updated within a second.
- **Personal access tokens last 24 hours** (tokens created since December 2024).
