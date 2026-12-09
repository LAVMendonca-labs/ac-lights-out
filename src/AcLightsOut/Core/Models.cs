using System.Collections.Generic;
using System.Linq;

namespace AcLightsOut.Core
{
    internal enum DisplayChoice
    {
        NoChange,
        Off,
        On,
        /// <summary>Read a virtual switch in the SmartThings app to decide at power-on.</summary>
        FollowSwitch
    }

    internal enum BeepChoice
    {
        NoChange,
        Off,
        On
    }

    /// <summary>What the automation does each time the air conditioner turns on. Null means "leave as is".</summary>
    internal sealed class PowerOnSettings
    {
        public const int DefaultDelaySeconds = 3;

        public PowerOnSettings()
        {
            Display = DisplayChoice.Off;
            Beep = BeepChoice.NoChange;
            DelaySeconds = DefaultDelaySeconds;
        }

        public DisplayChoice Display { get; set; }
        public BeepChoice Beep { get; set; }
        public string Mode { get; set; }
        public string OptionalMode { get; set; }
        public int? Temperature { get; set; }
        public string FanMode { get; set; }
        public string Oscillation { get; set; }

        /// <summary>Wait after the AC reports "on": it lights the display about one second later by itself.</summary>
        public int DelaySeconds { get; set; }

        /// <summary>Virtual switch read when <see cref="Display"/> is FollowSwitch.</summary>
        public string SwitchDeviceId { get; set; }

        /// <summary>
        /// Use the documented samsungce.airConditionerLighting command instead of the hidden option.
        /// Set from the device's state: only models that don't report that capability as disabled.
        /// </summary>
        public bool UseOfficialLighting { get; set; }

        /// <summary>WindFree modes control fan speed and direction themselves; sending those would cancel WindFree.</summary>
        public bool OptionalModeControlsAirflow
        {
            get { return OptionalMode == "windFree" || OptionalMode == "windFreeSleep"; }
        }

        public bool DoesNothing
        {
            get
            {
                return Display == DisplayChoice.NoChange && Beep == BeepChoice.NoChange && Mode == null
                    && OptionalMode == null && Temperature == null && FanMode == null && Oscillation == null;
            }
        }
    }

    internal sealed class AcDevice
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string LocationId { get; set; }
        public string RoomId { get; set; }

        public override string ToString()
        {
            return Label;
        }
    }

    /// <summary>Current state and supported values, read from /devices/{id}/status.</summary>
    internal sealed class AcState
    {
        public AcState()
        {
            SupportedModes = new List<string>();
            SupportedOptionalModes = new List<string>();
            SupportedFanModes = new List<string>();
            SupportedOscillations = new List<string>();
            SetpointMin = 16;
            SetpointMax = 30;
        }

        public string Switch { get; set; }
        public string Mode { get; set; }
        public string OptionalMode { get; set; }
        public string FanMode { get; set; }
        public string Oscillation { get; set; }
        public string Lighting { get; set; }
        public string Beep { get; set; }
        public double? RoomTemperature { get; set; }
        public double? Setpoint { get; set; }
        public string Unit { get; set; }
        public int SetpointMin { get; set; }
        public int SetpointMax { get; set; }
        public List<string> SupportedModes { get; private set; }
        public List<string> SupportedOptionalModes { get; private set; }
        public List<string> SupportedFanModes { get; private set; }
        public List<string> SupportedOscillations { get; private set; }

        /// <summary>True when the documented lighting capability exists and is not on the disabled list.</summary>
        public bool HasOfficialLighting { get; set; }

        public static AcState FromStatus(object status)
        {
            var main = Json.Get(status, "components", "main");
            var disabled = Json.GetStrings(main, "custom.disabledCapabilities", "disabledCapabilities", "value");
            var state = new AcState
            {
                Switch = Json.GetString(main, "switch", "switch", "value"),
                Mode = Json.GetString(main, "airConditionerMode", "airConditionerMode", "value"),
                OptionalMode = Json.GetString(main, "custom.airConditionerOptionalMode", "acOptionalMode", "value"),
                FanMode = Json.GetString(main, "airConditionerFanMode", "fanMode", "value"),
                Oscillation = Json.GetString(main, "fanOscillationMode", "fanOscillationMode", "value"),
                Lighting = Json.GetString(main, "samsungce.airConditionerLighting", "lighting", "value"),
                Beep = Json.GetString(main, "samsungce.airConditionerBeep", "beep", "value"),
                RoomTemperature = Json.GetNumber(main, "temperatureMeasurement", "temperature", "value"),
                Setpoint = Json.GetNumber(main, "thermostatCoolingSetpoint", "coolingSetpoint", "value"),
                Unit = Json.GetString(main, "thermostatCoolingSetpoint", "coolingSetpoint", "unit") ?? "C",
                HasOfficialLighting = Json.Get(main, "samsungce.airConditionerLighting") != null
                    && !disabled.Contains("samsungce.airConditionerLighting")
            };

            var min = Json.GetNumber(main, "thermostatCoolingSetpoint", "coolingSetpointRange", "value", "minimum");
            var max = Json.GetNumber(main, "thermostatCoolingSetpoint", "coolingSetpointRange", "value", "maximum");
            if (min.HasValue && max.HasValue && min < max)
            {
                state.SetpointMin = (int)min.Value;
                state.SetpointMax = (int)max.Value;
            }

            state.SupportedModes.AddRange(Json.GetStrings(main, "airConditionerMode", "supportedAcModes", "value"));
            state.SupportedOptionalModes.AddRange(Json.GetStrings(main, "custom.airConditionerOptionalMode", "supportedAcOptionalMode", "value"));
            state.SupportedFanModes.AddRange(Json.GetStrings(main, "airConditionerFanMode", "supportedAcFanModes", "value"));
            state.SupportedOscillations.AddRange(Json.GetStrings(main, "fanOscillationMode", "supportedFanOscillationModes", "value"));
            return state;
        }
    }

    /// <summary>What already exists in the account for one air conditioner.</summary>
    internal sealed class AutomationInfo
    {
        public AutomationInfo()
        {
            OtherDisplayRules = new List<Dictionary<string, object>>();
        }

        /// <summary>The rule this app manages for the AC, or null.</summary>
        public Dictionary<string, object> AppRule { get; set; }

        /// <summary>Settings read back from <see cref="AppRule"/>, or null.</summary>
        public PowerOnSettings Settings { get; set; }

        /// <summary>Rules made elsewhere that also change this AC's hidden options and may conflict.</summary>
        public List<Dictionary<string, object>> OtherDisplayRules { get; private set; }

        public string SwitchState { get; set; }

        /// <summary>Name of the preference switch as it appears in the SmartThings app.</summary>
        public string SwitchLabel { get; set; }

        public string AppRuleId
        {
            get { return AppRule == null ? null : Json.GetString(AppRule, "id"); }
        }

        public IEnumerable<string> OtherRuleNames
        {
            get { return OtherDisplayRules.Select(r => Json.GetString(r, "name") ?? "?"); }
        }
    }
}
