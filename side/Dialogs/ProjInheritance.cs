using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MasaoPlus.Dialogs
{
    public partial class ProjInheritance : Form
    {
        public ProjInheritance(string PrevProj)
        {
            InitializeComponent();
            PrevProjPath = PrevProj;
            try
            {
                PrevProject = Project.ParseXML(PrevProj) ?? throw new Exception("Project Analysis Failured.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(DialogText.Get("ProjectReadFailedDetails", Environment.NewLine, ex.Message), DialogText.Get("ProjectLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                DialogResult = DialogResult.Abort;
                Close();
                return;
            }
            NewProjName.Text = $"{PrevProject.Name}_Inherited";
        }

        private void NewProjName_TextChanged(object sender, EventArgs e)
        {
            if (NewProjName.Text == "")
            {
                OKBtn.Enabled = false;
                return;
            }
            OKBtn.Enabled = true;
        }

        private void OKBtn_Click(object sender, EventArgs e)
        {
            string text = Path.Combine(Path.GetDirectoryName(PrevProjPath), NewProjName.Text + Global.definition.ProjExt);
            if (File.Exists(text) && MessageBox.Show(DialogText.Get("OverwriteProjectWarning", NewProjName.Text, Global.definition.ProjExt, Environment.NewLine), DialogText.Get("ProjectOverwriteWarningTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) == DialogResult.Cancel)
            {
                return;
            }
            Enabled = false;
            OKBtn.Text = DialogText.Get("GeneratingProject");
            OKBtn.Refresh();
            Project project = new()
            {
                Name = NewProjName.Text,
                Runtime = PrevProject.Runtime,
                Config = PrevProject.Config,
                CustomPartsDefinition = PrevProject.CustomPartsDefinition,
                VirtualPad = PrevProject.VirtualPad,
                Use3rdMapData = PrevProject.Use3rdMapData
            };
            Project.SetAllStageData(project, Path.GetDirectoryName(PrevProjPath), PrevProject);
            if (PrevProject.Use3rdMapData) Project.ConvertAllStageTo3rdMapData(project);
            project.SaveXML(text);
            NewProjectName = text;
            DialogResult = DialogResult.OK;
            Close();
        }

        public string NewProjectName = "";

        public string PrevProjPath;

        public Project PrevProject;
    }
}
