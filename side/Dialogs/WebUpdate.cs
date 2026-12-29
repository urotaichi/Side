using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.WindowsAPICodePack.Taskbar;

namespace MasaoPlus.Dialogs
{
    public partial class WebUpdate : Form
    {
        public WebUpdate()
        {
            InitializeComponent();
        }

        private async void WebUpdate_Shown(object sender, EventArgs e)
        {
            SUpdate(DialogText.Get("UpdateChecking"));
            if (Global.config.localSystem.UpdateServer != Global.definition.BaseUpdateServer && MessageBox.Show(DialogText.Get("UpdateServerChangedPrompt", Environment.NewLine), DialogText.Get("UpdateServerChangedTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Global.config.localSystem.UpdateServer = Global.definition.BaseUpdateServer;
            }
            HttpClientManager.InitializeDownloadProgress(progressBar1);
            try
            {
                ud = await UpdateManifestVerifier.DownloadAndVerifyAsync(Global.config.localSystem.UpdateServer);
                await dlClient_DownloadFileCompleted();
            }
            catch (Exception ex)
            {
                HttpClientManager.HandleDownloadError(ex, this, DialogResult.Abort);
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempfile) && File.Exists(tempfile))
                {
                    try { File.Delete(tempfile); } catch { }
                }
            }
        }

        private async Task dlClient_DownloadFileCompleted()
        {
            SUpdate(DialogText.Get("UpdateCheckingVersion"));
            if (ud.DefVersion <= Global.definition.CheckVersion)
            {
                MessageBox.Show(DialogText.Get("LatestVersionInUse"), DialogText.Get("UpdateResultTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                DialogResult = DialogResult.Abort;
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
                Close();
                return;
            }
            if (ud.RequireLower > Global.definition.CheckVersion)
            {
                MessageBox.Show(DialogText.Get("UpdateUnsupported", Environment.NewLine), DialogText.Get("AutoUpdateUnsupportedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                DialogResult = DialogResult.Abort;
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
                Close();
                return;
            }
            if (MessageBox.Show(DialogText.Get("VersionAvailablePrompt", ud.Name, Environment.NewLine), DialogText.Get("AppUpdateTitle", Global.definition.AppName), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                DialogResult = DialogResult.Abort;
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
                Close();
                return;
            }
            progressBar1.Value = 0;
            SUpdate(DialogText.Get("DownloadingPackageFirst"));
            while (TemporaryFolder == null || Directory.Exists(TemporaryFolder))
            {
                TemporaryFolder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            }
            Directory.CreateDirectory(TemporaryFolder);
            Uri packageUri = UpdateManifestVerifier.ValidateArtifactUri(ud.Update);
            tempfile = Path.Combine(TemporaryFolder, UpdateManifestVerifier.GetArtifactFileName(packageUri, "update.package"));
            try
            {
                await HttpClientManager.DownloadFileAsync(
                    packageUri.AbsoluteUri,
                    tempfile,
                    UpdateManifestVerifier.MaxArtifactBytes,
                    requireHttps: true);
                UpdateManifestVerifier.VerifyFile(tempfile, ud.UpdateSize, ud.UpdateSha256);
                await dlClient_DownloadFileCompleted2();
            }
            catch (Exception ex)
            {
                HttpClientManager.HandleDownloadError(ex, this, DialogResult.Abort);
            }
        }

        private async Task dlClient_DownloadFileCompleted2()
        {
            progressBar1.Value = 0;
            SUpdate(DialogText.Get("DownloadingPackageSecond"));
            Uri installerUri = UpdateManifestVerifier.ValidateArtifactUri(ud.Installer);
            runfile = Path.Combine(TemporaryFolder, UpdateManifestVerifier.GetArtifactFileName(installerUri, "update-installer.exe"));
            try
            {
                await HttpClientManager.DownloadFileAsync(
                    installerUri.AbsoluteUri,
                    runfile,
                    UpdateManifestVerifier.MaxArtifactBytes,
                    requireHttps: true);
                UpdateManifestVerifier.VerifyFile(runfile, ud.InstallerSize, ud.InstallerSha256);
                await dlClient_DownloadFileCompleted3();
            }
            catch (Exception ex)
            {
                HttpClientManager.HandleDownloadError(ex, this, DialogResult.Abort);
            }
        }

        private Task dlClient_DownloadFileCompleted3()
        {
            TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
            SUpdate(DialogText.Get("PreparingUpdate"));
            string extractedUpdate = Subsystem.ExtractZipArchive(tempfile);
            if (string.IsNullOrWhiteSpace(extractedUpdate) || !Directory.Exists(extractedUpdate))
            {
                throw new InvalidDataException(DialogText.Get("UpdatePackageExtractFailed"));
            }
            string updateDataPath = Path.Combine(TemporaryFolder, Global.definition.UpdateTempData);
            new UpdateData
            {
                Installer = extractedUpdate,
                Update = Application.StartupPath,
                Name = Path.GetFileName(Application.ExecutablePath)
            }.SaveXML(updateDataPath);
            if (!File.Exists(updateDataPath) || new FileInfo(updateDataPath).Length == 0)
            {
                throw new IOException(DialogText.Get("UpdatePreparationSaveFailed"));
            }
            SUpdate(DialogText.Get("StartingUpdate"));
            DialogResult = DialogResult.Retry;
            Close();
            return Task.CompletedTask;
        }

        private void SUpdate(string state)
        {
            StateLabel.Text = state;
            StateLabel.Refresh();
        }

        private string tempfile = "";

        public string runfile;

        private string TemporaryFolder;

        private UpdateData ud;
    }
}
