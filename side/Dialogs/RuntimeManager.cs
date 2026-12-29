using Microsoft.WindowsAPICodePack.Taskbar;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MasaoPlus.Dialogs
{
    public partial class RuntimeManager : Form
    {
        public RuntimeManager()
        {
            InitializeComponent();
        }

        private void InstalledRuntime_Shown(object sender, EventArgs e)
        {
            Application.DoEvents();
            Text = DialogText.Get("RuntimeLoading");
            Enabled = false;
            string runtimeDirectory = Global.definition.GetRuntimeDirectoryPath();
            if (!Directory.Exists(runtimeDirectory))
            {
                MessageBox.Show(DialogText.Get("RuntimeFolderMissing", Environment.NewLine), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
            string[] files = Directory.GetFiles(runtimeDirectory, "*.xml", SearchOption.TopDirectoryOnly);
            try
            {
                foreach (string text in files)
                {
                    try
                    {
                        string text2 = Path.Combine(Path.GetDirectoryName(text), Path.GetFileNameWithoutExtension(text));
                        if (Directory.Exists(text2))
                        {
                            Runtime runtime = Runtime.ParseXML(text);
                            if (runtime != null)
                            {
                                string[] array2 = Runtime.CheckFiles(text2, runtime);
                                if (array2.Length == 0)
                                {
                                    runtimedatas.Add(runtime);
                                    runtimefiles.Add(text);
                                    RuntimeViewer.Items.Add(new ListViewItem(
                                    [
                                        runtime.Definitions.DisplayName,
                                        runtime.Definitions.Author,
                                        runtime.Definitions.Package,
                                        (runtime.Definitions.LayerSize.bytesize != 0) ? "○" : "×",
                                        runtime.Definitions.DefVersion.ToString("F2")
                                    ]));
                                }
                                else
                                {
                                    MessageBox.Show(DialogText.Get("RequiredFilesMissing", Environment.NewLine, Path.GetFileName(text), string.Join(",", array2)), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                                }
                            }
                        }
                        else
                        {
                            MessageBox.Show(DialogText.Get("RuntimeFolderForFileMissing", Path.GetFileName(text)), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(DialogText.Get("RuntimeLoadFailed", Path.GetFileName(text), Environment.NewLine, ex.Message), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                    }
                }
            }
            finally
            {
                Text = DialogText.Get("RuntimeManagerTitle");
                Enabled = true;
            }
            if (RuntimeViewer.Items.Count == 0)
            {
                MessageBox.Show(DialogText.Get("NoAvailableRuntime"), DialogText.Get("RuntimeLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        private void NewRuntimeInstall_Click(object sender, EventArgs e)
        {
            using OpenFileDialog openFileDialog = new();
            openFileDialog.Filter = DialogText.Get("RuntimePackageFilter", Global.definition.AppName, Global.definition.RuntimeArchiveExt);
            openFileDialog.InitialDirectory = Global.config.lastData.ProjDirF;
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    Enabled = false;
                    Text = DialogText.Get("RuntimeInstallProgress");
                    if (Subsystem.InstallRuntime(openFileDialog.FileName))
                    {
                        MessageBox.Show(DialogText.Get("RuntimeInstallComplete"), DialogText.Get("InstallSuccessTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                    }
                }
                finally
                {
                    DialogResult = DialogResult.Retry;
                    Close();
                }
            }
        }

        private void RuntimeViewer_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (RuntimeViewer.SelectedIndices.Count == 0)
            {
                NetworkUpdate.Enabled = false;
                Uninstall.Enabled = false;
                return;
            }
            if (runtimedatas[RuntimeViewer.SelectedIndices[0]].Definitions.Update != null && runtimedatas[RuntimeViewer.SelectedIndices[0]].Definitions.Update != "")
            {
                NetworkUpdate.Enabled = Global.definition.IsAutoUpdateEnabled;
            }
            else
            {
                NetworkUpdate.Enabled = false;
            }
            Uninstall.Enabled = true;
        }

        private async void NetworkUpdate_Click(object sender, EventArgs e)
        {
            if (RuntimeViewer.SelectedIndices.Count == 0)
            {
                MessageBox.Show(DialogText.Get("NoSelection"), DialogText.Get("UpdateErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                return;
            }
            Runtime runtime = runtimedatas[RuntimeViewer.SelectedIndices[0]];
            if (runtime.Definitions.Update == null || runtime.Definitions.Update == "")
            {
                MessageBox.Show(DialogText.Get("UpdateTargetMissing"), DialogText.Get("UpdateErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                return;
            }
            ur = runtimedatas[RuntimeViewer.SelectedIndices[0]];
            if (MessageBox.Show(DialogText.Get("UpdateConfirmationPrompt", ur.Definitions.DisplayName), DialogText.Get("UpdateConfirmationTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                return;
            }
            string update = runtimedatas[RuntimeViewer.SelectedIndices[0]].Definitions.Update;
            Text = DialogText.Get("ReceivingUpdate");
            DownProgress.Visible = true;
            Enabled = false;
            tempfile = Path.GetTempFileName();
            HttpClientManager.InitializeDownloadProgress(DownProgress);
            try
            {
                await HttpClientManager.DownloadFileAsync(update, tempfile);
                await dlClient_DownloadFileCompleted();
            }
            catch (Exception ex)
            {
                HttpClientManager.HandleDownloadError(ex, this);
            }
            finally
            {
                if (File.Exists(tempfile))
                {
                    try { File.Delete(tempfile); } catch { }
                }
            }
        }

        private async Task dlClient_DownloadFileCompleted()
        {
            UpdateData updateData = UpdateData.ParseXML(tempfile);
            if (ur.Definitions.DefVersion >= updateData.DefVersion)
            {
                MessageBox.Show(DialogText.Get("LatestRuntime"), DialogText.Get("UpdateResultTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            }
            else if (Global.definition.CheckVersion < updateData.RequireLower)
            {
                MessageBox.Show(DialogText.Get("RuntimeUpdateNotSupported", Global.definition.AppName, Environment.NewLine), DialogText.Get("UpdateResultTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            }
            else if (MessageBox.Show(DialogText.Get("NewRuntimeAvailable", Environment.NewLine, ur.Definitions.DefVersion, updateData.DefVersion), DialogText.Get("UpdateConfirmTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
            {
                tempfile = Path.GetTempFileName();
                try
                {
                    Text = DialogText.Get("DownloadingRuntime");
                    await HttpClientManager.DownloadFileAsync(updateData.Update, tempfile);
                    dlClient_DownloadFileCompleted_Package();
                    return;
                }
                catch (Exception ex)
                {
                    HttpClientManager.HandleDownloadError(ex, this);
                }
            }
            TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
            DialogResult = DialogResult.Retry;
            Close();
        }

        private void dlClient_DownloadFileCompleted_Package()
        {
            Text = DialogText.Get("RuntimeInstallProgress");
            Subsystem.InstallRuntime(tempfile);
            TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
            DialogResult = DialogResult.Retry;
            Close();
        }

        private void Uninstall_Click(object sender, EventArgs e)
        {
            if (RuntimeViewer.SelectedIndices.Count == 0)
            {
                MessageBox.Show(DialogText.Get("NoSelection"), DialogText.Get("UninstallErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                return;
            }
            Runtime runtime = runtimedatas[RuntimeViewer.SelectedIndices[0]];
            if (MessageBox.Show(DialogText.Get("UninstallPrompt", runtime.Definitions.DisplayName, Environment.NewLine), DialogText.Get("UninstallWarningTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) == DialogResult.Cancel)
            {
                return;
            }
            string path = runtimefiles[RuntimeViewer.SelectedIndices[0]];
            File.Delete(path);
            string path2 = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path));
            Directory.Delete(path2, true);
            MessageBox.Show(DialogText.Get("UninstallComplete"), DialogText.Get("UninstallCompleteTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            DialogResult = DialogResult.Retry;
            Close();
        }

        private string tempfile;

        private Runtime ur;

        public List<Runtime> runtimedatas = [];

        private readonly List<string> runtimefiles = [];
    }
}
