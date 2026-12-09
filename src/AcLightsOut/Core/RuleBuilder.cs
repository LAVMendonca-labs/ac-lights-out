using System;
using System.Collections.Generic;
using System.Globalization;

namespace AcLightsOut.Core
{
    /// <summary>
    /// Builds (and reads back) the SmartThings Rules API rule that runs in Samsung's cloud
    /// every time the air conditioner reports switch = on.
    /// </summary>
    internal static class RuleBuilder
    {
        public const string NamePrefix = "AC Lights Out - ";

        // Samsung's hidden option names are inverted: "Light_On" turns the display OFF.
        public const string DisplayOffOption = "Light_On";
        public const string DisplayOnOption = "Light_Off";
        public const string BeepOffOption = "Volume_Mute";
        public const string BeepOnOption = "Volume_100";

        /// <summary>The proprietary resource the AC's own plugin writes these options to.</summary>
        public const string OptionsResource = "mode/vs/0";

        public static string RuleName(AcDevice ac)
        {
            return NamePrefix + ac.Label;
        }

        public static Dictionary<string, object> Build(AcDevice ac, PowerOnSettings s)
        {
            if (s.Display == DisplayChoice.FollowSwitch && string.IsNullOrEmpty(s.SwitchDeviceId))
            {
                throw new InvalidOperationException("FollowSwitch needs a virtual switch device id.");
            }

            var then = new List<object> { Sleep(Math.Max(0, s.DelaySeconds)) };

            // Mute first so the commands below do not beep.
            if (s.Beep == BeepChoice.Off)
            {
                then.Add(Command(ac.Id, ExecuteEntry(BeepOffOption)));
            }

            // Changing mode makes the AC restore that mode's own temperature and fan, so it goes first.
            var changesMode = s.Mode != null || s.OptionalMode != null;
            if (s.Mode != null)
            {
                then.Add(Command(ac.Id, Entry("airConditionerMode", "setAirConditionerMode", Text(s.Mode))));
            }
            if (s.OptionalMode != null)
            {
                then.Add(Command(ac.Id, Entry("custom.airConditionerOptionalMode", "setAcOptionalMode", Text(s.OptionalMode))));
            }

            var airflow = new List<object>();
            if (s.Temperature.HasValue)
            {
                airflow.Add(Entry("thermostatCoolingSetpoint", "setCoolingSetpoint", Integer(s.Temperature.Value)));
            }
            if (s.FanMode != null && !s.OptionalModeControlsAirflow)
            {
                airflow.Add(Entry("airConditionerFanMode", "setFanMode", Text(s.FanMode)));
            }
            if (s.Oscillation != null && !s.OptionalModeControlsAirflow)
            {
                airflow.Add(Entry("fanOscillationMode", "setFanOscillationMode", Text(s.Oscillation)));
            }
            if (airflow.Count > 0)
            {
                if (changesMode)
                {
                    then.Add(Sleep(1));
                }
                then.Add(Command(ac.Id, airflow.ToArray()));
            }

            if (s.Beep == BeepChoice.On)
            {
                then.Add(Command(ac.Id, ExecuteEntry(BeepOnOption)));
            }

            // Display last: it is the setting the AC resets on its own at power-on.
            switch (s.Display)
            {
                case DisplayChoice.Off:
                    then.Add(Command(ac.Id, DisplayEntry(false, s.UseOfficialLighting)));
                    break;
                case DisplayChoice.On:
                    then.Add(Command(ac.Id, DisplayEntry(true, s.UseOfficialLighting)));
                    break;
                case DisplayChoice.FollowSwitch:
                    then.Add(Json.Obj("if", Json.Obj(
                        "equals", Json.Obj(
                            "left", Json.Obj("device", Json.Obj(
                                "devices", Json.Arr(s.SwitchDeviceId),
                                "component", "main",
                                "capability", "switch",
                                "attribute", "switch",
                                // Flipping the preference must not run the rule by itself.
                                "trigger", "Never")),
                            "right", Text("on")),
                        "then", Json.Arr(Command(ac.Id, DisplayEntry(true, s.UseOfficialLighting))),
                        "else", Json.Arr(Command(ac.Id, DisplayEntry(false, s.UseOfficialLighting))))));
                    break;
            }

            var trigger = Json.Obj("changes", Json.Obj("equals", Json.Obj(
                "left", Json.Obj("device", Json.Obj(
                    "devices", Json.Arr(ac.Id),
                    "component", "main",
                    "capability", "switch",
                    "attribute", "switch")),
                "right", Text("on"))));
            trigger["then"] = then;

            return Json.Obj("name", RuleName(ac), "actions", Json.Arr(Json.Obj("if", trigger)));
        }

        /// <summary>Reads settings back from a rule built by <see cref="Build"/>.</summary>
        public static PowerOnSettings Parse(object rule)
        {
            var settings = new PowerOnSettings { Display = DisplayChoice.NoChange };
            var actions = Json.AsList(Json.Get(rule, "actions"));
            if (actions == null || actions.Count == 0)
            {
                return settings;
            }

            var then = Json.AsList(Json.Get(actions[0], "if", "then"));
            if (then == null)
            {
                return settings;
            }

            var firstSleep = true;
            foreach (var action in then)
            {
                var seconds = Json.GetNumber(action, "sleep", "duration", "value", "integer");
                if (seconds.HasValue)
                {
                    if (firstSleep)
                    {
                        settings.DelaySeconds = (int)seconds.Value;
                    }
                    firstSleep = false;
                    continue;
                }

                var nested = Json.Get(action, "if");
                if (nested != null)
                {
                    settings.Display = DisplayChoice.FollowSwitch;
                    var devices = Json.GetStrings(nested, "equals", "left", "device", "devices");
                    settings.SwitchDeviceId = devices.Count > 0 ? devices[0] : null;
                    continue;
                }

                var commands = Json.AsList(Json.Get(action, "command", "commands"));
                if (commands == null)
                {
                    continue;
                }
                foreach (var command in commands)
                {
                    ReadCommand(command, settings);
                }
            }
            return settings;
        }

        private static void ReadCommand(object command, PowerOnSettings settings)
        {
            var capability = Json.GetString(command, "capability");
            var arguments = Json.AsList(Json.Get(command, "arguments"));
            var first = arguments != null && arguments.Count > 0 ? arguments[0] : null;
            switch (capability)
            {
                case "execute":
                    var map = arguments != null && arguments.Count > 1 ? arguments[1] : null;
                    var operands = Json.AsList(Json.Get(map, "map", "x.com.samsung.da.options", "array", "operands"));
                    if (operands == null)
                    {
                        return;
                    }
                    foreach (var operand in operands)
                    {
                        switch (Json.GetString(operand, "string"))
                        {
                            case DisplayOffOption: settings.Display = DisplayChoice.Off; break;
                            case DisplayOnOption: settings.Display = DisplayChoice.On; break;
                            case BeepOffOption: settings.Beep = BeepChoice.Off; break;
                            case BeepOnOption: settings.Beep = BeepChoice.On; break;
                        }
                    }
                    break;
                case "samsungce.airConditionerLighting":
                    settings.Display = Json.GetString(command, "command") == "on" ? DisplayChoice.On : DisplayChoice.Off;
                    settings.UseOfficialLighting = true;
                    break;
                case "airConditionerMode":
                    settings.Mode = Json.GetString(first, "string");
                    break;
                case "custom.airConditionerOptionalMode":
                    settings.OptionalMode = Json.GetString(first, "string");
                    break;
                case "thermostatCoolingSetpoint":
                    var value = Json.GetNumber(first, "integer") ?? Json.GetNumber(first, "decimal");
                    settings.Temperature = value.HasValue ? (int?)Math.Round(value.Value) : null;
                    break;
                case "airConditionerFanMode":
                    settings.FanMode = Json.GetString(first, "string");
                    break;
                case "fanOscillationMode":
                    settings.Oscillation = Json.GetString(first, "string");
                    break;
            }
        }

        /// <summary>Plain device commands (not rule operands) to apply the same settings right now.</summary>
        public static List<List<object>> ImmediateSteps(PowerOnSettings s, bool switchIsOn)
        {
            var steps = new List<List<object>>();
            if (s.Beep == BeepChoice.Off)
            {
                steps.Add(Json.Arr(PlainExecute(BeepOffOption)));
            }
            if (s.Mode != null)
            {
                steps.Add(Json.Arr(Plain("airConditionerMode", "setAirConditionerMode", s.Mode)));
            }
            if (s.OptionalMode != null)
            {
                steps.Add(Json.Arr(Plain("custom.airConditionerOptionalMode", "setAcOptionalMode", s.OptionalMode)));
            }
            var airflow = new List<object>();
            if (s.Temperature.HasValue)
            {
                airflow.Add(Plain("thermostatCoolingSetpoint", "setCoolingSetpoint", s.Temperature.Value));
            }
            if (s.FanMode != null && !s.OptionalModeControlsAirflow)
            {
                airflow.Add(Plain("airConditionerFanMode", "setFanMode", s.FanMode));
            }
            if (s.Oscillation != null && !s.OptionalModeControlsAirflow)
            {
                airflow.Add(Plain("fanOscillationMode", "setFanOscillationMode", s.Oscillation));
            }
            if (airflow.Count > 0)
            {
                steps.Add(airflow);
            }
            if (s.Beep == BeepChoice.On)
            {
                steps.Add(Json.Arr(PlainExecute(BeepOnOption)));
            }
            var display = s.Display == DisplayChoice.FollowSwitch
                ? (switchIsOn ? DisplayChoice.On : DisplayChoice.Off)
                : s.Display;
            if (display == DisplayChoice.Off || display == DisplayChoice.On)
            {
                var on = display == DisplayChoice.On;
                steps.Add(Json.Arr(s.UseOfficialLighting
                    ? Plain("samsungce.airConditionerLighting", on ? "on" : "off")
                    : PlainExecute(on ? DisplayOnOption : DisplayOffOption)));
            }
            return steps;
        }

        public static Dictionary<string, object> PlainExecute(string option)
        {
            return Plain("execute", "execute", OptionsResource,
                Json.Obj("x.com.samsung.da.options", Json.Arr(option)));
        }

        public static Dictionary<string, object> Plain(string capability, string command, params object[] arguments)
        {
            return Json.Obj("component", "main", "capability", capability, "command", command,
                "arguments", new List<object>(arguments));
        }

        private static Dictionary<string, object> Sleep(int seconds)
        {
            return Json.Obj("sleep", Json.Obj("duration", Json.Obj("value", Integer(seconds), "unit", "Second")));
        }

        private static Dictionary<string, object> Command(string deviceId, params object[] entries)
        {
            return Json.Obj("command", Json.Obj("devices", Json.Arr(deviceId), "commands", new List<object>(entries)));
        }

        private static Dictionary<string, object> Entry(string capability, string command, params object[] operands)
        {
            return Json.Obj("component", "main", "capability", capability, "command", command,
                "arguments", new List<object>(operands));
        }

        /// <summary>
        /// Display command: the documented capability where the model allows it, otherwise the hidden
        /// option the AC's own plugin writes (models that list the capability as disabled).
        /// </summary>
        private static Dictionary<string, object> DisplayEntry(bool on, bool official)
        {
            return official
                ? Entry("samsungce.airConditionerLighting", on ? "on" : "off")
                : ExecuteEntry(on ? DisplayOnOption : DisplayOffOption);
        }

        private static Dictionary<string, object> ExecuteEntry(string option)
        {
            return Entry("execute", "execute",
                Text(OptionsResource),
                Json.Obj("map", Json.Obj("x.com.samsung.da.options",
                    Json.Obj("array", Json.Obj("operands", Json.Arr(Text(option)))))));
        }

        private static Dictionary<string, object> Text(string value)
        {
            return Json.Obj("string", value);
        }

        private static Dictionary<string, object> Integer(int value)
        {
            return Json.Obj("integer", value);
        }

        public static string Describe(PowerOnSettings s)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "display={0} beep={1} mode={2} optional={3} temp={4} fan={5} oscillation={6} delay={7}s switch={8}",
                s.Display, s.Beep, s.Mode ?? "-", s.OptionalMode ?? "-",
                s.Temperature.HasValue ? s.Temperature.Value.ToString(CultureInfo.InvariantCulture) : "-",
                s.FanMode ?? "-", s.Oscillation ?? "-", s.DelaySeconds, s.SwitchDeviceId ?? "-");
        }
    }
}
