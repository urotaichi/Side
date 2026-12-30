using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MasaoPlus
{
    internal sealed record MasaoSpaceResource(string Target, string Usage, string Path);

    internal sealed class MasaoSpacePostDialog : Form
    {
        private readonly TextBox title;
        private readonly TextBox description;
        private readonly TextBox tags;
        private readonly CheckBox hidden;
        private readonly DataGridView files;

        public string GameTitle => title.Text.Trim();
        public string Description => description.Text;
        public string[] Tags => tags.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        public bool Hidden => hidden.Checked;
        public List<MasaoSpaceResource> Resources { get; private set; } = [];

        internal static string ResourceUsage(string name)
        {
            if (name == "filename_pattern") return "pattern";
            if (name == "filename_title") return "title";
            if (name == "filename_ending") return "ending";
            if (name == "filename_gameover") return "gameover";
            if (name == "filename_mapchip") return "mapchip";
            if (name == "filename_chizu") return "chizu";
            if (name == "filename_haikei" || name == "filename_second_haikei" ||
                new[] { "2", "3", "4" }.Any(suffix => name == "filename_haikei" + suffix || name == "filename_second_haikei" + suffix))
                return "haikei";
            if (name.StartsWith("filename_se_", StringComparison.Ordinal) &&
                SeNames.Contains(name.Substring("filename_se_".Length))) return "se";
            if (name.StartsWith("filename_bgm_", StringComparison.Ordinal) ||
                name.StartsWith("filename_fx_bgm_", StringComparison.Ordinal))
            {
                string suffix = name[(name.LastIndexOf('_') + 1)..];
                if (BgmNames.Contains(suffix)) return "bgm";
            }
            return null;
        }

        private static readonly HashSet<string> SeNames =
        [
            "bomb", "block", "chizugamen", "clear", "coin", "dengeki", "dokan", "dosun",
            "fireball", "fumu", "gameover", "get", "grounder", "happa", "hinoko", "item", "jet", "jump",
            "kaiole", "kiki", "miss", "mizu", "mizudeppo", "senkuuza", "sjump", "start", "tobasu"
        ];
        private static readonly HashSet<string> BgmNames = ["boss", "chizu", "ending", "stage1", "stage2", "stage3", "stage4", "title"];

        public MasaoSpacePostDialog()
        {
            Text = Localization.Get("MasaoSpace_DialogTitle");
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(600, 540);
            Size = new Size(1150, 1050);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(10) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(136)));
            for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            title = new TextBox { Dock = DockStyle.Fill, MaxLength = 30, Text = Global.cpd.project.Name ?? "" };
            description = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 500, ScrollBars = ScrollBars.Vertical };
            tags = new TextBox { Dock = DockStyle.Fill };
            hidden = new CheckBox { Text = Localization.Get("MasaoSpace_Hidden"), AutoSize = true };
            AddRow(layout, 0, "MasaoSpace_Title", title);
            AddRow(layout, 1, "MasaoSpace_Description", description);
            AddRow(layout, 2, "MasaoSpace_Tags", tags);
            layout.Controls.Add(hidden, 1, 3);
            var hint = new Label { Text = Localization.Get("MasaoSpace_FilesHint"), Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 8, 0, 4) };
            layout.Controls.Add(hint, 0, 4);
            layout.SetColumnSpan(hint, 2);
            files = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false
            };
            files.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = Localization.Get("MasaoSpace_Upload"), FillWeight = 22 });
            files.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Localization.Get("MasaoSpace_Resource"), FillWeight = 78, ReadOnly = true });
            files.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Localization.Get("MasaoSpace_File"), FillWeight = 100, ReadOnly = true });
            foreach (ConfigParam param in Global.cpd.project.Config.Configurations)
            {
                string usage = ResourceUsage(param.Name ?? "");
                if (usage == null || string.IsNullOrWhiteSpace(param.Value)) continue;
                if (param.RequireStages > 1 && param.RequireStages < 5 && param.RequireStages > Global.cpd.project.Config.StageNum) continue;
                if (param.RequireStages == 5 && !Global.cpd.project.Config.UseWorldmap) continue;
                int row = files.Rows.Add(false, param.Name, param.Value);
                files.Rows[row].Tag = usage;
            }
            layout.Controls.Add(files, 0, 5);
            layout.SetColumnSpan(files, 2);
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = Localization.Get("MasaoSpace_Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
            var submit = new Button { Text = Localization.Get("MasaoSpace_Confirm"), AutoSize = true };
            var changeAccount = new Button { Text = Localization.Get("MasaoSpace_ChangeAccount"), DialogResult = DialogResult.Retry, AutoSize = true };
            submit.Click += Submit_Click;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(submit);
            buttons.Controls.Add(changeAccount);
            layout.Controls.Add(buttons, 0, 6);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            CancelButton = cancel;
        }

        private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
        {
            layout.Controls.Add(new Label { Text = Localization.Get(label), AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 4, 8, 0) }, 0, row);
            layout.Controls.Add(control, 1, row);
        }

        private void Submit_Click(object sender, EventArgs e)
        {
            files.EndEdit();
            if (GameTitle.Length == 0 || GameTitle.Length > 30 || Description.Length > 500 ||
                Tags.Length > 10 || Tags.Any(tag => tag.Length > 50))
            {
                MessageBox.Show(this, Localization.Get("MasaoSpace_InvalidMetadata"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var selected = new List<MasaoSpaceResource>();
            foreach (DataGridViewRow row in files.Rows)
            {
                if (row.Cells[0].Value is not true) continue;
                string filename = (string)row.Cells[2].Value;
                try
                {
                    string path = Path.GetFullPath(filename, Global.cpd.where);
                    string type = MasaoSpaceApi.GetContentType(path);
                    bool audio = (string)row.Tag == "bgm" || (string)row.Tag == "se";
                    if (!File.Exists(path) || type == null || !type.StartsWith(audio ? "audio/" : "image/", StringComparison.Ordinal))
                        throw new InvalidOperationException(filename);
                    selected.Add(new MasaoSpaceResource((string)row.Cells[1].Value, (string)row.Tag, path));
                }
                catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is NotSupportedException || ex is InvalidOperationException)
                {
                    MessageBox.Show(this, string.Format(Localization.Get("MasaoSpace_InvalidFile"), filename), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            Resources = selected;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
