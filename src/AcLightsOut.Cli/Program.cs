using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AcLightsOut.Core;

namespace AcLightsOut.Cli
{
    /// <summary>Command-line twin of the Windows app, for scripting and testing.</summary>
    internal static class Program
    {
        private const string Usage = @"AC Lights Out (command line)
Powered by Claude - https://github.com/LAVMendonca-labs/ac-lights-out

The token is read from the SMARTTHINGS_TOKEN environment variable.

  acl list                         List air conditioners
  acl status [--device X]          Show current state and the saved automation
  acl build  [--device X] OPTIONS  Print the rule JSON without saving
  acl apply  [--device X] OPTIONS  Save the automation (create or update)
  acl now    [--device X] OPTIONS  Send the settings to the AC right now
  acl remove [--device X] [--delete-switch]

OPTIONS (all optional; leave out to keep the AC's own value)
  --display off|on|switch    switch = follow a virtual switch in the SmartThings app
  --beep off|on
  --mode cool|dry|wind|auto|heat
  --special off|windFree|windFreeSleep|sleep|quiet|smart|speed
  --temp N                   target temperature in the unit the AC uses
  --fan auto|low|medium|high|turbo
  --direction fixed|vertical|horizontal|all
  --delay N                  seconds to wait after power-on (default 3)
  --switch-label TEXT        name of the virtual switch (display switch)

--device accepts the device id or its exact name. It can be left out when
the account has only one air conditioner.";

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            try
            {
                return RunAsync(args).GetAwaiter().GetResult();
            }
            catch (ApiException ex)
            {
                Console.Error.WriteLine("SmartThings error: " + ex.Message);
                return 2;
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                return 1;
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                return 1;
            }
        }

        private static async Task<int> RunAsync(string[] args)
        {
            if (args.Length == 0 || args[0] == "-h" || args[0] == "--help")
            {
                Console.WriteLine(Usage);
                return 0;
            }

            var command = args[0];
            var options = ParseOptions(args.Skip(1).ToArray());
            var token = Environment.GetEnvironmentVariable("SMARTTHINGS_TOKEN");
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("Set the SMARTTHINGS_TOKEN environment variable first.");
            }

            using (var service = new AcService(token))
            {
                var devices = await service.GetAirConditionersAsync();
                if (command == "list")
                {
                    foreach (var d in devices)
                    {
                        Console.WriteLine(d.Label + "  (" + d.Id + ")");
                    }
                    if (devices.Count == 0)
                    {
                        Console.WriteLine("No air conditioners found.");
                    }
                    return 0;
                }

                var ac = PickDevice(devices, Option(options, "device"));
                switch (command)
                {
                    case "status":
                        await PrintStatusAsync(service, ac);
                        return 0;
                    case "build":
                    {
                        var settings = SettingsFrom(options);
                        if (settings.Display == DisplayChoice.FollowSwitch)
                        {
                            var info = await service.GetAutomationAsync(ac);
                            settings.SwitchDeviceId = info.Settings != null && info.Settings.SwitchDeviceId != null
                                ? info.Settings.SwitchDeviceId
                                : "<virtual-switch-id>";
                        }
                        Console.WriteLine(Json.Write(RuleBuilder.Build(ac, settings)));
                        return 0;
                    }
                    case "apply":
                    {
                        var settings = SettingsFrom(options);
                        var existing = await service.GetAutomationAsync(ac);
                        if (existing.Settings != null)
                        {
                            settings.SwitchDeviceId = existing.Settings.SwitchDeviceId;
                        }
                        var id = await service.SaveAsync(ac, settings, SwitchLabel(options, ac));
                        Console.WriteLine("Saved rule " + id + " for " + ac.Label + ": " + RuleBuilder.Describe(settings));
                        return 0;
                    }
                    case "now":
                    {
                        var settings = SettingsFrom(options);
                        var existing = await service.GetAutomationAsync(ac);
                        if (existing.Settings != null)
                        {
                            settings.SwitchDeviceId = existing.Settings.SwitchDeviceId;
                        }
                        await service.ApplyNowAsync(ac, settings);
                        Console.WriteLine("Sent to " + ac.Label + ": " + RuleBuilder.Describe(settings));
                        return 0;
                    }
                    case "remove":
                    {
                        var removed = await service.RemoveAsync(ac, options.ContainsKey("delete-switch"));
                        Console.WriteLine(removed ? "Removed the automation for " + ac.Label + "." : "No automation from this app for " + ac.Label + ".");
                        return 0;
                    }
                    default:
                        throw new ArgumentException("Unknown command '" + command + "'. Run with --help.");
                }
            }
        }

        private static async Task PrintStatusAsync(AcService service, AcDevice ac)
        {
            var state = await service.GetStateAsync(ac);
            Console.WriteLine(ac.Label);
            Console.WriteLine("  power " + state.Switch + ", mode " + state.Mode + ", special " + state.OptionalMode
                + ", set " + Format(state.Setpoint) + state.Unit + ", room " + Format(state.RoomTemperature) + state.Unit);
            Console.WriteLine("  fan " + state.FanMode + ", direction " + state.Oscillation + ", display " + state.Lighting + ", beep " + state.Beep);
            Console.WriteLine("  supports modes [" + string.Join(", ", state.SupportedModes) + "], special [" + string.Join(", ", state.SupportedOptionalModes)
                + "], fan [" + string.Join(", ", state.SupportedFanModes) + "], direction [" + string.Join(", ", state.SupportedOscillations)
                + "], temperature " + state.SetpointMin + "-" + state.SetpointMax);
            Console.WriteLine("  display command: " + (state.HasOfficialLighting
                ? "official (samsungce.airConditionerLighting)"
                : "hidden option (execute mode/vs/0), the official one is disabled on this model"));

            var info = await service.GetAutomationAsync(ac);
            Console.WriteLine(info.AppRule == null
                ? "  automation: none"
                : "  automation: " + info.AppRuleId + " -> " + RuleBuilder.Describe(info.Settings)
                  + (info.SwitchState != null ? " (switch is " + info.SwitchState + ")" : ""));
            foreach (var name in info.OtherRuleNames)
            {
                Console.WriteLine("  other rule touching hidden options: " + name);
            }
        }

        private static string Format(double? value)
        {
            return value.HasValue ? value.Value.ToString("0.#", CultureInfo.InvariantCulture) : "?";
        }

        private static AcDevice PickDevice(List<AcDevice> devices, string wanted)
        {
            if (devices.Count == 0)
            {
                throw new InvalidOperationException("No air conditioners found in this account.");
            }
            if (wanted == null)
            {
                if (devices.Count == 1)
                {
                    return devices[0];
                }
                throw new ArgumentException("Several air conditioners found; pass --device with one of: "
                    + string.Join(", ", devices.Select(d => d.Label)));
            }
            var match = devices.FirstOrDefault(d => d.Id == wanted)
                ?? devices.FirstOrDefault(d => string.Equals(d.Label, wanted, StringComparison.CurrentCultureIgnoreCase));
            if (match == null)
            {
                throw new ArgumentException("No air conditioner named or with id '" + wanted + "'.");
            }
            return match;
        }

        private static PowerOnSettings SettingsFrom(Dictionary<string, string> o)
        {
            var s = new PowerOnSettings { Display = DisplayChoice.NoChange };
            switch (Option(o, "display"))
            {
                case null: break;
                case "off": s.Display = DisplayChoice.Off; break;
                case "on": s.Display = DisplayChoice.On; break;
                case "switch": s.Display = DisplayChoice.FollowSwitch; break;
                default: throw new ArgumentException("--display must be off, on or switch.");
            }
            switch (Option(o, "beep"))
            {
                case null: break;
                case "off": s.Beep = BeepChoice.Off; break;
                case "on": s.Beep = BeepChoice.On; break;
                default: throw new ArgumentException("--beep must be off or on.");
            }
            s.Mode = Option(o, "mode");
            s.OptionalMode = Option(o, "special");
            s.FanMode = Option(o, "fan");
            s.Oscillation = Option(o, "direction");
            var temp = Option(o, "temp");
            if (temp != null)
            {
                int value;
                if (!int.TryParse(temp, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                {
                    throw new ArgumentException("--temp must be a whole number.");
                }
                s.Temperature = value;
            }
            var delay = Option(o, "delay");
            if (delay != null)
            {
                int value;
                if (!int.TryParse(delay, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 0 || value > 60)
                {
                    throw new ArgumentException("--delay must be between 0 and 60.");
                }
                s.DelaySeconds = value;
            }
            return s;
        }

        private static string SwitchLabel(Dictionary<string, string> o, AcDevice ac)
        {
            return Option(o, "switch-label") ?? ac.Label + ": display on at power-on";
        }

        private static string Option(Dictionary<string, string> o, string name)
        {
            string value;
            return o.TryGetValue(name, out value) ? value : null;
        }

        private static Dictionary<string, string> ParseOptions(string[] args)
        {
            var result = new Dictionary<string, string>();
            for (var i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException("Unexpected argument '" + args[i] + "'.");
                }
                var name = args[i].Substring(2);
                if (name == "delete-switch")
                {
                    result[name] = "true";
                    continue;
                }
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException("Missing value for --" + name + ".");
                }
                result[name] = args[++i];
            }
            return result;
        }
    }
}
