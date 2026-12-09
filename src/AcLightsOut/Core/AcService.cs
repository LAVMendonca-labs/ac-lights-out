using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AcLightsOut.Core
{
    /// <summary>Everything the app does against one SmartThings account.</summary>
    internal sealed class AcService : IDisposable
    {
        private readonly SmartThingsClient _client;

        public AcService(string token)
        {
            _client = new SmartThingsClient(token);
        }

        public async Task<List<AcDevice>> GetAirConditionersAsync()
        {
            var devices = await _client.GetAllItemsAsync("/devices").ConfigureAwait(false);
            var result = new List<AcDevice>();
            foreach (var device in devices)
            {
                var capabilities = CapabilityIds(device);
                if (capabilities.Contains("airConditionerMode") && capabilities.Contains("switch"))
                {
                    result.Add(new AcDevice
                    {
                        Id = Json.GetString(device, "deviceId"),
                        Label = Json.GetString(device, "label") ?? Json.GetString(device, "name") ?? "?",
                        LocationId = Json.GetString(device, "locationId"),
                        RoomId = Json.GetString(device, "roomId")
                    });
                }
            }
            return result.OrderBy(d => d.Label, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public async Task<AcState> GetStateAsync(AcDevice ac)
        {
            var status = await _client.GetAsync("/devices/" + ac.Id + "/status").ConfigureAwait(false);
            return AcState.FromStatus(status);
        }

        public async Task<AutomationInfo> GetAutomationAsync(AcDevice ac)
        {
            var info = new AutomationInfo();
            var rules = await GetRulesAsync(ac.LocationId).ConfigureAwait(false);
            var appRuleName = RuleBuilder.RuleName(ac);
            foreach (var rule in rules)
            {
                var name = Json.GetString(rule, "name");
                var text = Json.Write(rule);
                if (!text.Contains(ac.Id))
                {
                    continue;
                }
                if (name == appRuleName && info.AppRule == null)
                {
                    info.AppRule = rule;
                }
                else if (text.Contains(RuleBuilder.OptionsResource))
                {
                    info.OtherDisplayRules.Add(rule);
                }
            }

            if (info.AppRule != null)
            {
                info.Settings = RuleBuilder.Parse(info.AppRule);
                if (info.Settings.Display == DisplayChoice.FollowSwitch && info.Settings.SwitchDeviceId != null)
                {
                    info.SwitchState = await TryGetSwitchStateAsync(info.Settings.SwitchDeviceId).ConfigureAwait(false);
                    info.SwitchLabel = await TryGetLabelAsync(info.Settings.SwitchDeviceId).ConfigureAwait(false);
                }
            }
            return info;
        }

        /// <summary>Creates or updates the rule. Returns the rule id.</summary>
        public async Task<string> SaveAsync(AcDevice ac, PowerOnSettings settings, string switchLabel)
        {
            if (settings.DoesNothing)
            {
                throw new InvalidOperationException("Nothing to do at power-on.");
            }

            var state = await GetStateAsync(ac).ConfigureAwait(false);
            settings.UseOfficialLighting = state.HasOfficialLighting;

            var existing = await GetAutomationAsync(ac).ConfigureAwait(false);
            var previousSwitch = existing.Settings != null && existing.Settings.Display == DisplayChoice.FollowSwitch
                ? existing.Settings.SwitchDeviceId
                : null;

            if (settings.Display == DisplayChoice.FollowSwitch)
            {
                settings.SwitchDeviceId = await EnsureSwitchAsync(ac, switchLabel, settings.SwitchDeviceId ?? previousSwitch).ConfigureAwait(false);
            }
            else
            {
                settings.SwitchDeviceId = null;
            }

            var rule = RuleBuilder.Build(ac, settings);
            object saved;
            if (existing.AppRuleId != null)
            {
                saved = await _client.PutAsync("/rules/" + existing.AppRuleId + "?locationId=" + ac.LocationId, rule).ConfigureAwait(false);
            }
            else
            {
                saved = await _client.PostAsync("/rules?locationId=" + ac.LocationId, rule).ConfigureAwait(false);
            }

            // The switch only exists for this rule; drop it once the rule stops reading it.
            if (previousSwitch != null && previousSwitch != settings.SwitchDeviceId)
            {
                await TryDeleteDeviceAsync(previousSwitch).ConfigureAwait(false);
            }
            return Json.GetString(saved, "id");
        }

        /// <summary>Deletes this app's rule and, optionally, its virtual switch.</summary>
        public async Task<bool> RemoveAsync(AcDevice ac, bool deleteSwitch)
        {
            var info = await GetAutomationAsync(ac).ConfigureAwait(false);
            if (info.AppRuleId == null)
            {
                return false;
            }
            await DeleteRuleAsync(info.AppRuleId, ac.LocationId).ConfigureAwait(false);
            if (deleteSwitch && info.Settings != null && info.Settings.SwitchDeviceId != null)
            {
                await TryDeleteDeviceAsync(info.Settings.SwitchDeviceId).ConfigureAwait(false);
            }
            return true;
        }

        private async Task TryDeleteDeviceAsync(string deviceId)
        {
            try
            {
                await _client.DeleteAsync("/devices/" + deviceId).ConfigureAwait(false);
            }
            catch (ApiException ex) when (ex.Status == 404)
            {
                // Already gone.
            }
        }

        public Task DeleteRuleAsync(string ruleId, string locationId)
        {
            return _client.DeleteAsync("/rules/" + ruleId + "?locationId=" + locationId);
        }

        /// <summary>Sends the same settings to the AC right now, step by step.</summary>
        public async Task ApplyNowAsync(AcDevice ac, PowerOnSettings settings)
        {
            settings.UseOfficialLighting = (await GetStateAsync(ac).ConfigureAwait(false)).HasOfficialLighting;
            var switchOn = false;
            if (settings.Display == DisplayChoice.FollowSwitch && settings.SwitchDeviceId != null)
            {
                switchOn = await TryGetSwitchStateAsync(settings.SwitchDeviceId).ConfigureAwait(false) == "on";
            }
            var steps = RuleBuilder.ImmediateSteps(settings, switchOn);
            for (var i = 0; i < steps.Count; i++)
            {
                if (i > 0)
                {
                    await Task.Delay(1200).ConfigureAwait(false);
                }
                await _client.PostAsync("/devices/" + ac.Id + "/commands", Json.Obj("commands", steps[i])).ConfigureAwait(false);
            }
        }

        public async Task SetSwitchAsync(string switchId, bool on)
        {
            await _client.PostAsync("/devices/" + switchId + "/commands",
                Json.Obj("commands", Json.Arr(RuleBuilder.Plain("switch", on ? "on" : "off")))).ConfigureAwait(false);
        }

        private async Task<string> EnsureSwitchAsync(AcDevice ac, string label, string knownId)
        {
            if (knownId != null && await TryGetSwitchStateAsync(knownId).ConfigureAwait(false) != null)
            {
                return knownId;
            }

            var devices = await _client.GetAllItemsAsync("/devices?locationId=" + ac.LocationId).ConfigureAwait(false);
            foreach (var device in devices)
            {
                if (Json.GetString(device, "label") == label && CapabilityIds(device).Contains("switch"))
                {
                    return Json.GetString(device, "deviceId");
                }
            }

            var body = Json.Obj(
                "name", label,
                "prototype", "VIRTUAL_SWITCH",
                "owner", Json.Obj("ownerType", "LOCATION", "ownerId", ac.LocationId));
            if (!string.IsNullOrEmpty(ac.RoomId))
            {
                body["roomId"] = ac.RoomId;
            }
            var created = await _client.PostAsync("/virtualdevices/prototypes", body).ConfigureAwait(false);
            var id = Json.GetString(created, "deviceId");
            await SetSwitchAsync(id, false).ConfigureAwait(false);
            return id;
        }

        private async Task<string> TryGetSwitchStateAsync(string switchId)
        {
            try
            {
                var status = await _client.GetAsync("/devices/" + switchId + "/status").ConfigureAwait(false);
                return Json.GetString(status, "components", "main", "switch", "switch", "value") ?? "off";
            }
            catch (ApiException ex) when (ex.Status == 404 || ex.Status == 403)
            {
                return null;
            }
        }

        private async Task<string> TryGetLabelAsync(string deviceId)
        {
            try
            {
                var device = await _client.GetAsync("/devices/" + deviceId).ConfigureAwait(false);
                return Json.GetString(device, "label");
            }
            catch (ApiException ex) when (ex.Status == 404 || ex.Status == 403)
            {
                return null;
            }
        }

        private async Task<List<Dictionary<string, object>>> GetRulesAsync(string locationId)
        {
            var rules = await _client.GetAllItemsAsync("/rules?locationId=" + locationId).ConfigureAwait(false);
            return rules.Select(Json.AsObject).Where(r => r != null).ToList();
        }

        private static HashSet<string> CapabilityIds(object device)
        {
            var result = new HashSet<string>();
            var components = Json.AsList(Json.Get(device, "components"));
            if (components == null)
            {
                return result;
            }
            foreach (var component in components)
            {
                var capabilities = Json.AsList(Json.Get(component, "capabilities"));
                if (capabilities == null)
                {
                    continue;
                }
                foreach (var capability in capabilities)
                {
                    var id = Json.GetString(capability, "id");
                    if (id != null)
                    {
                        result.Add(id);
                    }
                }
            }
            return result;
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
