using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MasaoPlus.Dialogs
{
    public partial class OutputControl : Form
    {
        public OutputControl(string MoveToDir)
        {
            InitializeComponent();
            mdir = MoveToDir;
        }

        private void OutputControl_Load(object sender, EventArgs e)
        {
            OutputSelector.Items.Clear();
            foreach (string path in Directory.GetFiles(Global.cpd.where, "*", SearchOption.TopDirectoryOnly))
            {
                OutputSelector.Items.Add(Path.GetFileName(path));
            }
        }

        private void AllCheck_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < OutputSelector.Items.Count; i++)
            {
                OutputSelector.SetItemChecked(i, true);
            }
        }

        private void AllUncheck_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < OutputSelector.Items.Count; i++)
            {
                OutputSelector.SetItemChecked(i, false);
            }
        }

        private void AllWiseCheck_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < OutputSelector.Items.Count; i++)
            {
                string text = Path.Combine(Global.cpd.where, OutputSelector.Items[i].ToString());
                text = Path.GetExtension(text);
                if (text != Global.definition.ProjExt && text != ".html" && text != ".sdx")
                {
                    OutputSelector.SetItemChecked(i, true);
                }
                else
                {
                    OutputSelector.SetItemChecked(i, false);
                }
            }
        }

        private void OK_Click(object sender, EventArgs e)
        {
            Enabled = false;
            OK.Text = DialogText.Get("OutputInProgress");
            OK.Refresh();
            Application.DoEvents();
            if (OutputSelector.CheckedItems.Count != 0)
            {
                foreach (object obj in OutputSelector.CheckedItems)
                {
                    string sourceFileName = Path.Combine(Global.cpd.where, obj.ToString());
                    string text = Path.Combine(mdir, obj.ToString());
                    if (!File.Exists(text) || MessageBox.Show(DialogText.Get("OverwriteFilePrompt", text, Environment.NewLine), DialogText.Get("OverwriteConfirmTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) != DialogResult.No)
                    {
                        File.Copy(sourceFileName, text, true);
                    }
                }
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private readonly string mdir;
    }
}
