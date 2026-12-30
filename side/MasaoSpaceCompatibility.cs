using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;

namespace MasaoPlus
{
    internal static class MasaoSpaceCompatibility
    {
        private const string DefaultFont = "Helvetica,Arial,ＭＳ ゴシック,HG ゴシックB Sun,HG ゴシックB,monospace";

        private static readonly (string Key, string Setting, string Default)[] UnsupportedParameters =
        [
            ("font_score", "font_score", DefaultFont),
            ("font_message", "font_message", DefaultFont),
            ("mcs_screen_size", "mcs_screen_size", "2"),
            ("boss_destroy", "boss_destroy", "1"),
            ("message_back_red", "message_back_@", "0"),
            ("message_back_green", "message_back_@", "0"),
            ("message_back_blue", "message_back_@", "0"),
            ("message_border_red", "message_border_@", "255"),
            ("message_border_green", "message_border_@", "255"),
            ("message_border_blue", "message_border_@", "255"),
            ("message_name_red", "message_name_@", "0"),
            ("message_name_green", "message_name_@", "255"),
            ("message_name_blue", "message_name_@", "255"),
            ("message_text_red", "message_text_@", "255"),
            ("message_text_green", "message_text_@", "255"),
            ("message_text_blue", "message_text_@", "255"),
            ("gauge_border_red", "gauge_border_@", "255"),
            ("gauge_border_green", "gauge_border_@", "255"),
            ("gauge_border_blue", "gauge_border_@", "255"),
            ("gauge_back_red1", "gauge_back_@1", "255"),
            ("gauge_back_green1", "gauge_back_@1", "255"),
            ("gauge_back_blue1", "gauge_back_@1", "0"),
            ("gauge_back_red2", "gauge_back_@2", "255"),
            ("gauge_back_green2", "gauge_back_@2", "0"),
            ("gauge_back_blue2", "gauge_back_@2", "0")
        ];

        internal static (string Game, List<string> Issues) Prepare(Project project, string json)
        {
            var game = JsonNode.Parse(json)?.AsObject()
                ?? throw new InvalidOperationException(Localization.Get("MasaoSpace_JsonError"));
            var parameters = game["params"]?.AsObject()
                ?? throw new InvalidOperationException(Localization.Get("MasaoSpace_JsonError"));
            List<string> issues = [];

            void RemoveUnsupportedParameter(string key, string setting, string defaultValue)
            {
                string value = parameters[key]?.GetValue<string>();
                if (value == null) return;
                if (value != defaultValue)
                    issues.Add(SettingIssue(project, setting, key, value));
                parameters.Remove(key);
            }
            foreach (var (key, setting, defaultValue) in UnsupportedParameters)
                RemoveUnsupportedParameter(key, setting, defaultValue);
            for (int i = 1; i <= 4; i++)
                foreach (string suffix in new[] { "view_x", "x", "y" })
                {
                    string key = $"ximage{i}_{suffix}";
                    RemoveUnsupportedParameter(key, key, "0");
                }

            if (parameters["view_move_type"]?.GetValue<string>() == "3")
                issues.Add(SettingIssue(project, "view_move_type", "view_move_type", "3"));

            string version = game["version"]?.GetValue<string>();
            if (version != "2.8")
            {
                foreach (ConfigParam setting in project.Config.Configurations)
                {
                    if (setting.Name?.Trim('\'', '"') == "bc-use-rounddown" &&
                        string.Equals(setting.Value, "true", StringComparison.OrdinalIgnoreCase))
                        issues.Add(SettingIssue(project, setting.Name, "bc-use-rounddown", setting.Value));
                }
            }

            if (game["advanced-map"]?["stages"] is JsonArray stages)
            {
                for (int stageIndex = 0; stageIndex < stages.Count; stageIndex++)
                {
                    if (stages[stageIndex]?["layers"] is not JsonArray layers) continue;
                    int backgroundCount = layers.Count(layer => layer?["type"]?.GetValue<string>() == "mapchip");
                    if (backgroundCount > 1)
                        issues.Add(string.Format(Localization.Get("MasaoSpace_CompatibilityLayers"), stageIndex + 1, backgroundCount));

                    bool mainSeen = false;
                    int backgroundIndex = 0;
                    foreach (JsonNode layer in layers)
                    {
                        string type = layer?["type"]?.GetValue<string>();
                        if (type != "main" && type != "mapchip") continue;
                        if (type == "main") mainSeen = true;
                        else backgroundIndex++;
                        string layerName = type == "main" ? Localization.Get("MasaoSpace_CompatibilityMainLayer")
                            : string.Format(Localization.Get("MasaoSpace_CompatibilityBackgroundLayer"), backgroundIndex);
                        if (type == "mapchip" && !mainSeen)
                            issues.Add(string.Format(Localization.Get("MasaoSpace_CompatibilityLayerOrder"), stageIndex + 1, layerName));
                        string source = layer["src"]?.GetValue<string>();
                        string defaultSource = type == "main" ? project.Config.PatternImage : project.Config.LayerImage;
                        if (!string.IsNullOrEmpty(source) && !string.Equals(source, defaultSource, StringComparison.Ordinal))
                            issues.Add(string.Format(Localization.Get("MasaoSpace_CompatibilityLayerSource"), stageIndex + 1, layerName, source));
                    }
                }
            }

            return (game.ToJsonString(), issues);
        }

        private static string SettingIssue(Project project, string settingName, string key, string value)
        {
            foreach (ConfigParam setting in project.Config.Configurations)
            {
                if (setting.Name == settingName)
                    return string.Format(Localization.Get("MasaoSpace_CompatibilitySetting"),
                        setting.DisplayCategory, setting.DisplayDescription, key, value);
            }
            return string.Format(Localization.Get("MasaoSpace_CompatibilitySetting"), "", key, key, value);
        }

        internal static bool Confirm(IWin32Window owner, IReadOnlyList<string> issues)
        {
            using var dialog = new Form
            {
                Text = Localization.Get("MasaoSpace_CompatibilityTitle"),
                StartPosition = FormStartPosition.CenterParent,
                Size = new Size(800, 500),
                MinimumSize = new Size(500, 300),
                ShowInTaskbar = false,
                MinimizeBox = false,
                MaximizeBox = false
            };
            var details = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Text = Localization.Get("MasaoSpace_CompatibilityIntro") + Environment.NewLine + Environment.NewLine +
                    string.Join(Environment.NewLine, issues.Select(issue => "・" + issue)) + Environment.NewLine + Environment.NewLine +
                    Localization.Get("MasaoSpace_CompatibilityContinue")
            };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = Localization.Get("MasaoSpace_Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
            var proceed = new Button { Text = Localization.Get("MasaoSpace_CompatibilityProceed"), DialogResult = DialogResult.OK, AutoSize = true };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(proceed);
            dialog.Controls.Add(details);
            dialog.Controls.Add(buttons);
            dialog.AcceptButton = cancel;
            dialog.CancelButton = cancel;
            return dialog.ShowDialog(owner) == DialogResult.OK;
        }
    }
}
