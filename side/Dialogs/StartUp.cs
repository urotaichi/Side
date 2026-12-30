using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MasaoPlus.Controls;
using MasaoPlus.Properties;

namespace MasaoPlus.Dialogs
{
    public partial class StartUp : Form
    {
        private readonly Label languageLabel = new();

        private readonly ComboBox languageSelector = new();

        private readonly CommandLinkButton masaoSpaceImport = new();

        public StartUp()
        {
            InitializeComponent();
            ApplyLocalization();
            InitializeLanguageSelector();
            DialogResult = DialogResult.None;
        }

        private void ApplyLocalization()
        {
            Text = Localization.Get("StartupTitle");
            Exit.Text = Localization.Get("StartupExit");
            CallConfig.Text = Localization.Get("StartupSettings");
            CallRuntimeManager.Text = Localization.Get("StartupRuntimeManager");
#if MICROSOFT_STORE
            CallSideUpdate.Text = Localization.Get("StartupUpdateStore");
#else
            CallSideUpdate.Text = Localization.Get("StartupUpdate");
#endif
            ExMenu.Text = Localization.Get("StartupMore");
            CmdNewProj.Text = Localization.Get("StartupNewProject");
            CmdNewProj.Description = Localization.Get("StartupNewProjectDescription");
            CmdOpenFile.Text = Localization.Get("StartupOpenProject");
            CmdOpenFile.Description = Localization.Get("StartupOpenProjectDescription");
            CmdInheritNew.Text = Localization.Get("StartupInheritProject");
            CmdInheritNew.Description = Localization.Get("StartupInheritProjectDescription");
            masaoSpaceImport.Text = Localization.Get("StartupMasaoSpace");
            masaoSpaceImport.Description = Localization.Get("StartupMasaoSpaceDescription");
        }

        private void InitializeLanguageSelector()
        {
            languageLabel.AutoSize = true;
            masaoSpaceImport.Location = new Point(LogicalToDeviceUnits(12), LogicalToDeviceUnits(163));
            masaoSpaceImport.Size = CmdNewProj.Size;
            masaoSpaceImport.Image = new IconImageView(DeviceDpi, Resources.world_add).View();
            masaoSpaceImport.TabIndex = 4;
            masaoSpaceImport.Click += MasaoSpaceImport_Click;
            Controls.Add(masaoSpaceImport);

            ExMenu.Location = new Point(LogicalToDeviceUnits(12), LogicalToDeviceUnits(204));
            ExMenu.TabIndex = 5;
            Exit.Location = new Point(LogicalToDeviceUnits(147), LogicalToDeviceUnits(204));
            Exit.TabIndex = 6;

            languageLabel.Location = new Point(LogicalToDeviceUnits(12), LogicalToDeviceUnits(241));
            languageLabel.Text = Localization.Get("LanguageLabel");

            languageSelector.DropDownStyle = ComboBoxStyle.DropDownList;
            languageSelector.Items.Add(Localization.Get("LanguageJapanese"));
            languageSelector.Items.Add(Localization.Get("LanguageEnglish"));
            languageSelector.Location = new Point(LogicalToDeviceUnits(150), LogicalToDeviceUnits(236));
            languageSelector.Size = LogicalToDeviceUnits(new Size(234, 23));
            languageSelector.SelectedIndex = Localization.NormalizeLanguage(Global.config.localSystem.UiLanguage) == "en-US" ? 1 : 0;
            languageSelector.SelectedIndexChanged += LanguageSelector_SelectedIndexChanged;

            ClientSize = LogicalToDeviceUnits(new Size(396, 272));
            Controls.Add(languageLabel);
            Controls.Add(languageSelector);
        }

        private void LanguageSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            string language = languageSelector.SelectedIndex == 1 ? "en-US" : "ja-JP";
            if (language == Localization.NormalizeLanguage(Global.config.localSystem.UiLanguage))
            {
                return;
            }

            if (MessageBox.Show(
                Localization.Get("LanguageRestartPrompt"),
                Localization.Get("LanguageChangeTitle"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            {
                languageSelector.SelectedIndex = Localization.NormalizeLanguage(Global.config.localSystem.UiLanguage) == "en-US" ? 1 : 0;
                return;
            }

            Global.config.localSystem.UiLanguage = language;
            Global.config.SaveXML(Global.definition.GetUserDataPath(Global.definition.ConfigFile));
            Application.Restart();
        }

        private void StartUp_Load(object sender, EventArgs e)
        {
            WelcomeLabel.Text = $"{Global.definition.AppNameFull} v{Global.definition.Version}";
        }

        private void StartUp_Shown(object sender, EventArgs e)
        {
            Application.DoEvents();
#if MICROSOFT_STORE
            if (Global.state.IsFirstLaunch)
            {
                string sideDataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Global.definition.StoreDataDir);
                MessageBox.Show(
                    string.Format(Localization.Get("StartupStoreFolderMessage"), Global.definition.StoreDataDir, sideDataRoot),
                    Localization.Get("StartupStoreFolderTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Asterisk);
            }
#endif
            if (Global.config.localSystem.CheckAutoUpdate)
            {
                Subsystem.UpdateAutoCheck();
            }
        }

        private void StartUp_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (DialogResult != DialogResult.OK)
            {
                Application.Exit();
            }
        }

        private void Exit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void NewProj_Click(object sender, EventArgs e)
        {
            using NewProject newProject = new();
            if (newProject.ShowDialog() == DialogResult.OK)
            {
                ProjectPath = newProject.CreatedProject;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void OpenFile_Click(object sender, EventArgs e)
        {
            using OpenFileDialog openFileDialog = new();
            openFileDialog.Filter = string.Format(
                Localization.Get("StartupOpenFileFilter"),
                Global.definition.AppName,
                Global.definition.ProjExt);
            openFileDialog.InitialDirectory = Global.config.lastData.ProjDirF;
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                if (Path.GetExtension(openFileDialog.FileName) == Global.definition.ProjExt)
                {
                    ProjectPath = openFileDialog.FileName;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    using HTMLInheritance htmlinheritance = new(openFileDialog.FileName);
                    if (htmlinheritance.ShowDialog() == DialogResult.OK)
                    {
                        ProjectPath = htmlinheritance.ProjectFile;
                        DialogResult = DialogResult.OK;
                        Close();
                    }
                }
            }
        }

        private void ExMenu_Click(object sender, EventArgs e)
        {
            ExMenuStrip.Show(ExMenu, new Point(0, ExMenu.Height));
        }

        private void CallConfig_Click(object sender, EventArgs e)
        {
            using SideConfig sideConfig = new();
            sideConfig.ShowDialog();
            languageSelector.SelectedIndex = Localization.NormalizeLanguage(Global.config.localSystem.UiLanguage) == "en-US" ? 1 : 0;
        }

        private void CallRuntimeManager_Click(object sender, EventArgs e)
        {
            DialogResult dialogResult = DialogResult.Retry;
            while (dialogResult == DialogResult.Retry)
            {
                using RuntimeManager runtimeManager = new();
                dialogResult = runtimeManager.ShowDialog();
            }
        }

        private void CallSideUpdate_Click(object sender, EventArgs e)
        {
            using WebUpdate webUpdate = new();
            if (webUpdate.ShowDialog() == DialogResult.Retry)
            {
                Global.state.RunFile = (string)webUpdate.runfile.Clone();
                Close();
            }
        }

        private void InheritNew_Click(object sender, EventArgs e)
        {
            using OpenFileDialog openFileDialog = new();
            openFileDialog.Filter = MainText.Format("ProjectOnlyFilter", Global.definition.AppName, Global.definition.ProjExt);
            openFileDialog.InitialDirectory = Global.config.lastData.ProjDirF;
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                using ProjInheritance projInheritance = new(openFileDialog.FileName);
                if (projInheritance.DialogResult != DialogResult.Abort && projInheritance.ShowDialog() == DialogResult.OK)
                {
                    ProjectPath = projInheritance.NewProjectName;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
        }

        private void MasaoSpaceImport_Click(object sender, EventArgs e)
        {
            string project = MasaoSpaceImportWorkflow.CreateProjectFromList(this);
            if (project == null) return;
            ProjectPath = project;
            DialogResult = DialogResult.OK;
            Close();
        }

        public string ProjectPath = "";
    }
}
