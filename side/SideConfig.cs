using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MasaoPlus
{
    public partial class SideConfig : Form
    {
        private readonly string masaoSpaceCredentialTarget;
        private readonly Func<string, string, Task> verifyMasaoSpaceCredentials;
        private readonly Func<Task> logoutMasaoSpace;
        private TabPage masaoSpaceSettingsPage;
        private TextBox masaoSpaceUser;
        private TextBox masaoSpacePassword;
        private CheckBox masaoSpaceRemove;
        private Label masaoSpaceStatus;
        private string savedMasaoSpaceUser;
        private bool masaoSpaceCredentialsAvailable;
        private bool savingSettings;

        internal bool MasaoSpaceCredentialsVerified { get; private set; }

        public SideConfig() : this(MasaoSpaceCredentials.Target)
        {
        }

        internal SideConfig(string credentialTarget) : this(credentialTarget, MasaoSpaceApi.VerifyCredentialsAsync)
        {
        }

        internal SideConfig(string credentialTarget, Func<string, string, Task> verifyCredentials)
            : this(credentialTarget, verifyCredentials, null)
        {
        }

        internal SideConfig(string credentialTarget, Func<string, string, Task> verifyCredentials, Func<Task> logout)
        {
            masaoSpaceCredentialTarget = credentialTarget;
            verifyMasaoSpaceCredentials = verifyCredentials ?? throw new ArgumentNullException(nameof(verifyCredentials));
            logoutMasaoSpace = logout ?? LogoutMasaoSpaceAsync;
            InitializeComponent();
            InitializeMasaoSpaceSettings();
        }

        private void InitializeMasaoSpaceSettings()
        {
            masaoSpaceSettingsPage = new TabPage("masao.space")
            {
                Name = "masaoSpaceSettingsPage",
                AutoScroll = true,
                Padding = new Padding(LogicalToDeviceUnits(6)),
                UseVisualStyleBackColor = Global.state.DarkMode == SystemColorMode.Classic
            };
            tabControl1.TabPages.Insert(tabControl1.TabPages.IndexOf(Regist) + 1, masaoSpaceSettingsPage);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            masaoSpaceUser = new TextBox { Name = "masaoSpaceUser", Dock = DockStyle.Fill };
            masaoSpacePassword = new TextBox
            {
                Name = "masaoSpacePassword",
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true,
                PlaceholderText = Localization.Get("MasaoSpace_SettingsPasswordHint")
            };
            masaoSpaceRemove = new CheckBox
            {
                Name = "masaoSpaceRemove",
                AutoSize = true,
                Text = Localization.Get("MasaoSpace_SettingsRemove")
            };
            masaoSpaceRemove.CheckedChanged += (_, _) =>
            {
                masaoSpaceUser.Enabled = !masaoSpaceRemove.Checked;
                masaoSpacePassword.Enabled = !masaoSpaceRemove.Checked;
            };
            layout.Controls.Add(new Label { AutoSize = true, Anchor = AnchorStyles.Left, Text = Localization.Get("MasaoSpace_User") }, 0, 0);
            layout.Controls.Add(masaoSpaceUser, 1, 0);
            layout.Controls.Add(new Label { AutoSize = true, Anchor = AnchorStyles.Left, Text = Localization.Get("MasaoSpace_Password") }, 0, 1);
            layout.Controls.Add(masaoSpacePassword, 1, 1);
            layout.Controls.Add(masaoSpaceRemove, 0, 2);
            layout.SetColumnSpan(masaoSpaceRemove, 2);
            masaoSpaceStatus = new Label { AutoSize = true };
            layout.Controls.Add(masaoSpaceStatus, 0, 3);
            layout.SetColumnSpan(masaoSpaceStatus, 2);
            var hint = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(LogicalToDeviceUnits(510), 0),
                Text = Localization.Get("MasaoSpace_SettingsHint")
            };
            layout.Controls.Add(hint, 0, 4);
            layout.SetColumnSpan(hint, 2);
            masaoSpaceSettingsPage.Controls.Add(layout);
        }

        private void LoadMasaoSpaceCredentials()
        {
            var saved = MasaoSpaceCredentials.Read(masaoSpaceCredentialTarget);
            savedMasaoSpaceUser = saved?.User;
            masaoSpaceUser.Text = savedMasaoSpaceUser ?? "";
            masaoSpacePassword.Clear();
            masaoSpaceRemove.Checked = false;
            masaoSpaceRemove.Enabled = true;
            masaoSpaceCredentialsAvailable = true;
        }

        private async Task LogoutMasaoSpaceAsync()
        {
            using var control = new MasaoSpacePostControl { Visible = false };
            Controls.Add(control);
            try { await control.LogoutAsync(); }
            finally { Controls.Remove(control); }
        }

        private async Task<bool> SaveMasaoSpaceCredentialsAsync()
        {
            if (!masaoSpaceCredentialsAvailable) return false;
            if (masaoSpaceRemove.Checked)
            {
                await logoutMasaoSpace();
                MasaoSpaceCredentials.Delete(masaoSpaceCredentialTarget);
                return false;
            }
            string user = masaoSpaceUser.Text.Trim();
            string password = masaoSpacePassword.Text;
            if (password.Length == 0 && user == (savedMasaoSpaceUser ?? "")) return false;
            if (user.Length == 0 || password.Length == 0)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_SettingsCredentialsRequired"));
            MasaoSpaceCredentials.Validate(user, password);
            await verifyMasaoSpaceCredentials(user, password);
            MasaoSpaceCredentials.Save(user, password, masaoSpaceCredentialTarget);
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (savingSettings && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }

        private void SideConfig_Load(object sender, EventArgs e)
        {
            try
            {
                LoadMasaoSpaceCredentials();
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                masaoSpaceSettingsPage.Enabled = false;
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_SettingsReadError"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            OutputFileEncode.Text = Global.config.localSystem.FileEncoding.WebName;
            UseZoomInterp.Checked = Global.config.draw.StageInterpolation;
            UseClassicCLInterp.Checked = Global.config.draw.ClassicChipListInterpolation;
            CursorPageScroll.Checked = Global.config.draw.PageScroll;
            TempFileName.Text = Global.config.testRun.TempFile;
            UseIntegBrow.Checked = Global.config.testRun.UseIntegratedBrowser;
            UnuseIntegBrow.Enabled = !UseIntegBrow.Checked;
            KillExternalBrow.Checked = Global.config.testRun.KillTestrunOnFocus;
            BrowPath.Text = Global.config.localSystem.UsingWebBrowser;
            UseQTRun.Checked = Global.config.testRun.QuickTestrun;
            OperatingSystem osversion = Environment.OSVersion;
            ReversePosition.Checked = Global.config.localSystem.ReverseTabView;
            EnableAutoUpdate.Checked = Global.config.localSystem.CheckAutoUpdate;
#if MICROSOFT_STORE
            // Microsoft Store版では自動更新設定を無効化
            EnableAutoUpdate.Enabled = false;
            EnableAutoUpdate.Checked = false;
#endif
            RCContextMenu.Checked = Global.config.draw.RightClickMenu;
            ObjectPreview.Checked = Global.config.draw.ObjectPreview;
            ExDraw.Checked = Global.config.draw.ExtendDraw;
            EnableAlpha.Checked = Global.config.draw.AlphaBlending;
            ClassicSelectionMode.SelectedIndex = (int)Global.config.draw.SelDrawMode;
            BufferingDraw.Checked = Global.config.draw.UseBufferingDraw;
            ChipSkip.Checked = Global.config.draw.SkipFirstChip;
            ReuseDraw.Checked = Global.config.draw.SkipBufferedDraw;
            IntegrateEditorId.Checked = Global.config.localSystem.IntegrateEditorId;
            UsePropTextDialog.Checked = Global.config.localSystem.UsePropExTextEditor;
            OutPutInititalSourceCode.Checked = Global.config.localSystem.OutPutInititalSourceCode;
            WrapPropText.Checked = Global.config.localSystem.WrapPropText;
            DarkModeComboBox.SelectedIndex = (int)Global.config.localSystem.DarkMode;
            LanguageComboBox.SelectedIndex = Localization.NormalizeLanguage(Global.config.localSystem.UiLanguage) == "en-US" ? 1 : 0;
            StartWithCL.Checked = Global.config.draw.StartUpWithClassicCL;
            WheelHorz.Checked = Global.config.draw.HScrollDefault;
            if (!Native.CheckRegistryAddmittion())
            {
                if (osversion.Version.Major >= 6)
                {
                    RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System", false);
                    if (registryKey == null || (int)registryKey.GetValue("EnableLUA") != 0)
                    {
#if MICROSOFT_STORE
                        // Microsoft Store版では関連付けはマニフェストで自動処理
                        RegistProjFile.Enabled = false;
                        UnregistProjFile.Enabled = false;
                        RegistProjFile.Text = CoreText.Get("Core055");
                        UnregistProjFile.Text = CoreText.Get("Core056");
#else
                        Native.USER32.SendMessage(RegistProjFile.Handle, 5644U, 0, 1);
                        Native.USER32.SendMessage(UnregistProjFile.Handle, 5644U, 0, 1);
                        UseUAC = true;
#endif
                    }
                    else
                    {
                        RegistProjFile.Enabled = false;
                        UnregistProjFile.Enabled = false;
                    }
                }
                else
                {
                    RegistProjFile.Enabled = false;
                    UnregistProjFile.Enabled = false;
                }
            }
            FormShown = true;
        }

        private async void Accept_Click(object sender, EventArgs e)
        {
            if (savingSettings) return;
            if (masaoSpaceCredentialsAvailable && !masaoSpaceRemove.Checked && masaoSpacePassword.Text.Length > 0)
                tabControl1.SelectedTab = masaoSpaceSettingsPage;
            savingSettings = true;
            Accept.Enabled = false;
            Cancel.Enabled = false;
            tabControl1.Enabled = false;
            UseWaitCursor = true;
            masaoSpaceStatus.Text = Localization.Get(masaoSpaceRemove.Checked ? "MasaoSpace_SettingsSigningOut" : "MasaoSpace_SettingsVerifying");
            try
            {
                MasaoSpaceCredentialsVerified = await SaveMasaoSpaceCredentialsAsync();
            }
            catch (Exception ex) when (MasaoSpacePostControl.IsSessionError(ex))
            {
                if (!IsDisposed && !Disposing)
                {
                    string title = masaoSpaceRemove.Checked ? Localization.Get("MasaoSpace_SettingsLogoutError")
                        : ex is Win32Exception ? Localization.Get("MasaoSpace_CredentialError")
                        : Localization.Get("MasaoSpace_SettingsVerificationError");
                    MessageBox.Show(this, ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    tabControl1.SelectedTab = masaoSpaceSettingsPage;
                }
                return;
            }
            finally
            {
                savingSettings = false;
                if (!IsDisposed && !Disposing)
                {
                    Accept.Enabled = true;
                    Cancel.Enabled = true;
                    tabControl1.Enabled = true;
                    UseWaitCursor = false;
                    masaoSpaceStatus.Text = "";
                }
            }
            if (IsDisposed || Disposing) return;
            Global.config.localSystem.FileEncoding = Encoding.GetEncoding(OutputFileEncode.Items[OutputFileEncode.SelectedIndex].ToString());
            Global.config.draw.StageInterpolation = UseZoomInterp.Checked;
            Global.config.draw.ClassicChipListInterpolation = UseClassicCLInterp.Checked;
            Global.config.draw.PageScroll = CursorPageScroll.Checked;
            Global.config.testRun.TempFile = TempFileName.Text;
            Global.config.testRun.UseIntegratedBrowser = UseIntegBrow.Checked;
            Global.config.testRun.KillTestrunOnFocus = KillExternalBrow.Checked;
            Global.config.localSystem.UsingWebBrowser = BrowPath.Text;
            Global.config.testRun.QuickTestrun = UseQTRun.Checked;
            Global.config.localSystem.ReverseTabView = ReversePosition.Checked;
#if MICROSOFT_STORE
            // Microsoft Store版では自動更新設定は常にfalse
            Global.config.localSystem.CheckAutoUpdate = false;
#else
            Global.config.localSystem.CheckAutoUpdate = EnableAutoUpdate.Checked;
#endif
            Global.config.draw.RightClickMenu = RCContextMenu.Checked;
            Global.config.draw.ObjectPreview = ObjectPreview.Checked;
            Global.config.draw.ExtendDraw = ExDraw.Checked;
            Global.config.draw.AlphaBlending = EnableAlpha.Checked;
            Global.config.draw.SelDrawMode = (Config.Draw.SelectionDrawMode)ClassicSelectionMode.SelectedIndex;
            Global.config.draw.UseBufferingDraw = BufferingDraw.Checked;
            Global.config.draw.SkipFirstChip = ChipSkip.Checked;
            Global.config.draw.SkipBufferedDraw = ReuseDraw.Checked;
            Global.config.localSystem.IntegrateEditorId = IntegrateEditorId.Checked;
            Global.config.localSystem.UsePropExTextEditor = UsePropTextDialog.Checked;
            Global.config.localSystem.OutPutInititalSourceCode = OutPutInititalSourceCode.Checked;
            Global.config.localSystem.WrapPropText = WrapPropText.Checked;
            Global.config.localSystem.DarkMode = (SystemColorMode)DarkModeComboBox.SelectedIndex;
            Global.config.localSystem.UiLanguage = LanguageComboBox.SelectedIndex == 1 ? "en-US" : "ja-JP";
            Global.config.draw.StartUpWithClassicCL = StartWithCL.Checked;
            Global.config.draw.HScrollDefault = WheelHorz.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void UseIntegBrow_CheckedChanged(object sender, EventArgs e)
        {
            UnuseIntegBrow.Enabled = !UseIntegBrow.Checked;
        }

        private void RegistProjFile_Click(object sender, EventArgs e)
        {
#if MICROSOFT_STORE
            MessageBox.Show(CoreText.Get("Core057"),
                CoreText.Get("Core059"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
#endif
            try
            {
                UnregistProjFile.Enabled = false;
                RegistProjFile.Enabled = false;
                if (UseUAC)
                {
                    ProcessStartInfo processStartInfo = new()
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Application.StartupPath,
                        FileName = Path.GetFileName(Application.ExecutablePath),
                        Arguments = "/reg",
                        Verb = "runas"
                    };
                    try
                    {
                        Process process = Process.Start(processStartInfo);
                        process.WaitForExit();
                        MessageBox.Show(CoreText.Get("Core060"), CoreText.Get("Core062"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                        goto IL_AE;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(CoreText.Format("Core063", Environment.NewLine, ex.Message), CoreText.Get("Core064"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        goto IL_AE;
                    }
                }
                Native.SetSideFileRelate();
            IL_AE:;
            }
            finally
            {
                UnregistProjFile.Enabled = true;
                RegistProjFile.Enabled = true;
            }
        }

        private void UnregistProjFile_Click(object sender, EventArgs e)
        {
#if MICROSOFT_STORE
            MessageBox.Show(CoreText.Get("Core058"),
                CoreText.Get("Core059"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
#endif
            try
            {
                UnregistProjFile.Enabled = false;
                RegistProjFile.Enabled = false;
                if (UseUAC)
                {
                    ProcessStartInfo processStartInfo = new()
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Application.StartupPath,
                        FileName = Path.GetFileName(Application.ExecutablePath),
                        Arguments = "/unreg",
                        Verb = "runas"
                    };
                    try
                    {
                        Process process = Process.Start(processStartInfo);
                        process.WaitForExit();
                        MessageBox.Show(CoreText.Get("Core061"), CoreText.Get("Core062"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                        goto IL_AE;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(CoreText.Format("Core063", Environment.NewLine, ex.Message), CoreText.Get("Core064"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        goto IL_AE;
                    }
                }
                Native.DeleteSideFileRelate();
            IL_AE:;
            }
            finally
            {
                UnregistProjFile.Enabled = true;
                RegistProjFile.Enabled = true;
            }
        }

        private void ChipSkip_CheckedChanged(object sender, EventArgs e)
        {
            if (ChipSkip.Checked)
            {
                ReuseDraw.Checked = false;
            }
        }

        private void ReuseDraw_CheckedChanged(object sender, EventArgs e)
        {
            if (ReuseDraw.Checked)
            {
                if (FormShown && MessageBox.Show(CoreText.Format("Core065", Environment.NewLine), CoreText.Get("Core066"), MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.No)
                {
                    ReuseDraw.Checked = false;
                    return;
                }
                ChipSkip.Checked = false;
            }
        }

        private void BPSelect_Click(object sender, EventArgs e)
        {
            using System.Windows.Forms.OpenFileDialog openFileDialog = new();
            openFileDialog.CheckFileExists = true;
            openFileDialog.Filter = CoreText.Get("Core067");
            openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                BrowPath.Text = openFileDialog.FileName;
            }
        }

        private bool UseUAC;

        private bool FormShown;
    }
}
