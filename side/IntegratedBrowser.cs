using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using MasaoPlus.Properties;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

namespace MasaoPlus
{
    public class IntegratedBrowser : UserControl
    {
        private string traceUri;
        private Project traceProject;

        public IntegratedBrowser()
        {
            InitializeComponent();
            InitializeAsync();
        }

        private void Browser_StatusTextChanged(object sender, object e)
        {
            Status.Text = Browser.CoreWebView2.StatusBarText;
        }

        public bool Navigate(string str)
        {
            traceUri = null;
            if (!Global.config.testRun.UseIntegratedBrowser)
            {
                try
                {
                    if (Global.config.localSystem.UsingWebBrowser != "" && Global.config.localSystem.UsingWebBrowser != null)
                    {
                        Global.state.Testrun = Process.Start(Global.config.localSystem.UsingWebBrowser, str);
                    }
                    else
                    {
                        Global.state.Testrun = Process.Start(new ProcessStartInfo { FileName = str, UseShellExecute = true });
                    }
                    Process testrun = Global.state.Testrun;
                    Enabled = false;
                    Status.Text = CoreText.Get("Core044");
                    return false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(CoreText.Format("Core045", Environment.NewLine, ex.Message), CoreText.Get("Core046"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                }
                return true;
            }
            Browser.Visible = true;
            Enabled = true;
            PlaytestTrace.Clear();
            traceProject = Global.cpd.project;
            traceUri = new Uri(Path.GetFullPath(str)).AbsoluteUri;
            Browser.CoreWebView2.Navigate(str);
            return true;
        }

        public void TrySuspendAsync()
        {
            Browser.Visible = false;
            Browser.CoreWebView2.TrySuspendAsync();
        }

        /*
		private void Browser_ProgressChanged(object sender, WebBrowserProgressChangedEventArgs e)
		{
			this.Progress.Value = (int)((double)e.CurrentProgress / (double)e.MaximumProgress) * 100;
		}
		*/

        private void Browser_Navigating(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (!string.Equals(e.Uri, traceUri, StringComparison.OrdinalIgnoreCase))
                traceUri = null;
            //this.Progress.Visible = true;
            URL.Text = e.Uri.ToString();
        }

        /*
		private void Browser_Navigated(object sender, WebBrowserNavigatedEventArgs e)
		{
			this.URL.Text = e.Url.ToString();
		}
		*/

        /*
		private void Browser_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
		{
			this.Progress.Visible = false;
		}
		*/
        private void CoreWebView2_NewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.NewWindow = (CoreWebView2)sender;
            //e.Handled= true;
        }

        private void Back_Click(object sender, EventArgs e)
        {
            Browser.GoBack();
        }

        private void Forward_Click(object sender, EventArgs e)
        {
            Browser.GoForward();
        }

        public void Reload_Click(object sender, EventArgs e)
        {
            PlaytestTrace.Clear();
            Browser.Reload();
        }

        private void ReRun_Click(object sender, EventArgs e)
        {
            if (Global.config.testRun.UseIntegratedBrowser)
            {
                try
                {
                    Subsystem.MakeTestrun(0);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show(ex.Message, Localization.Get("VirtualPad_ExportError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                Navigate(Subsystem.GetTempFileWhere());
            }
        }

        public void OnWeb_Click(object sender, EventArgs e)
        {
            try
            {
                if (Global.config.localSystem.UsingWebBrowser != "" && Global.config.localSystem.UsingWebBrowser != null)
                {
                    Global.state.Testrun = Process.Start(Global.config.localSystem.UsingWebBrowser, Browser.Source.ToString());
                }
                else
                {
                    Global.state.Testrun = Process.Start(new ProcessStartInfo { FileName = Browser.Source.ToString(), UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(CoreText.Format("Core045", Environment.NewLine, ex.Message), CoreText.Get("Core046"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            components = new Container();
            MainToolStrip = new ToolStrip();
            Back = new ToolStripButton();
            Forward = new ToolStripButton();
            toolStripSeparator1 = new ToolStripSeparator();
            Reload = new ToolStripButton();
            ReRun = new ToolStripButton();
            toolStripSeparator2 = new ToolStripSeparator();
            URL = new ToolStripLabel();
            OnWeb = new ToolStripButton();
            MainStatusStrip = new StatusStrip();
            Status = new ToolStripStatusLabel();
            //this.Progress = new ToolStripProgressBar();
            Browser = new WebView2();
            //this.contextMenuStrip1 = new ContextMenuStrip(this.components);
            //this.testToolStripMenuItem = new ToolStripMenuItem();
            MainToolStrip.SuspendLayout();
            MainStatusStrip.SuspendLayout();
            //this.contextMenuStrip1.SuspendLayout();
            SuspendLayout();
            MainToolStrip.Items.AddRange(
            [
                Back,
                Forward,
                toolStripSeparator1,
                Reload,
                ReRun,
                toolStripSeparator2,
                URL,
                OnWeb
            ]);
            MainToolStrip.Location = new Point(0, 0);
            MainToolStrip.Name = "MainToolStrip";
            MainToolStrip.Size = LogicalToDeviceUnits(new Size(414, 25));
            MainToolStrip.TabIndex = 0;
            MainToolStrip.Text = "toolStrip1";
            Back.DisplayStyle = ToolStripItemDisplayStyle.Image;
            Back.Image = new IconImageView(DeviceDpi, Resources.back).View();
            Back.ImageTransparentColor = Color.Magenta;
            Back.Name = "Back";
            Back.Size = LogicalToDeviceUnits(new Size(23, 22));
            Back.Text = CoreText.Get("Core047");
            Back.Click += Back_Click;
            Forward.DisplayStyle = ToolStripItemDisplayStyle.Image;
            Forward.Image = new IconImageView(DeviceDpi, Resources.next).View();
            Forward.ImageTransparentColor = Color.Magenta;
            Forward.Name = "Forward";
            Forward.Size = LogicalToDeviceUnits(new Size(23, 22));
            Forward.Text = CoreText.Get("Core048");
            Forward.Click += Forward_Click;
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = LogicalToDeviceUnits(new Size(6, 25));
            Reload.DisplayStyle = ToolStripItemDisplayStyle.Image;
            Reload.Image = new IconImageView(DeviceDpi, Resources.refresh).View();
            Reload.ImageTransparentColor = Color.Magenta;
            Reload.Name = "Reload";
            Reload.Size = LogicalToDeviceUnits(new Size(23, 22));
            Reload.Text = CoreText.Get("Core049");
            Reload.Click += Reload_Click;
            ReRun.DisplayStyle = ToolStripItemDisplayStyle.Image;
            ReRun.Image = new IconImageView(DeviceDpi, Resources.testrunstage).View();
            ReRun.ImageTransparentColor = Color.Magenta;
            ReRun.Name = "ReRun";
            ReRun.Size = LogicalToDeviceUnits(new Size(23, 22));
            ReRun.Text = CoreText.Get("Core050");
            ReRun.Click += ReRun_Click;
            toolStripSeparator2.Name = "toolStripSeparator2";
            toolStripSeparator2.Size = new Size(6, 25);
            URL.Name = "URL";
            URL.Size = LogicalToDeviceUnits(new Size(48, 22));
            URL.Text = "No File";
            URL.TextAlign = ContentAlignment.MiddleLeft;
            OnWeb.Alignment = ToolStripItemAlignment.Right;
            OnWeb.DisplayStyle = ToolStripItemDisplayStyle.Image;
            OnWeb.Image = new IconImageView(DeviceDpi, Resources.web).View();
            OnWeb.ImageTransparentColor = Color.Magenta;
            OnWeb.Name = "OnWeb";
            OnWeb.Size = LogicalToDeviceUnits(new Size(23, 22));
            OnWeb.Text = CoreText.Get("Core051");
            OnWeb.Click += OnWeb_Click;
            MainStatusStrip.Items.AddRange(
            [
                Status,
				//this.Progress
			]);
            MainStatusStrip.Location = new Point(0, LogicalToDeviceUnits(197));
            MainStatusStrip.Name = "MainStatusStrip";
            MainStatusStrip.Size = LogicalToDeviceUnits(new Size(414, 23));
            MainStatusStrip.TabIndex = 1;
            MainStatusStrip.Text = "statusStrip1";
            Status.Name = "Status";
            Status.Size = LogicalToDeviceUnits(new Size(297, 18));
            Status.Spring = true;
            Status.Text = CoreText.Get("Core052");
            Status.TextAlign = ContentAlignment.MiddleLeft;
            //this.Progress.Name = "Progress";
            //this.Progress.Size = new Size(100, 17);
            //this.Browser.ContextMenuStrip = this.contextMenuStrip1;
            Browser.Dock = DockStyle.Fill;
            Browser.Location = new Point(0, LogicalToDeviceUnits(25));
            Browser.MinimumSize = LogicalToDeviceUnits(new Size(20, 20));
            Browser.Name = "Browser";
            Browser.Size = LogicalToDeviceUnits(new Size(414, 172));
            Browser.TabIndex = 2;
            //this.Browser.ProgressChanged += this.Browser_ProgressChanged;
            //this.Browser.DocumentCompleted += this.Browser_DocumentCompleted;
            //this.Browser.Navigated += this.Browser_Navigated;
            /*
			this.contextMenuStrip1.Items.AddRange(new ToolStripItem[]
			{
				this.testToolStripMenuItem
			});
			*/
            //this.contextMenuStrip1.Name = "contextMenuStrip1";
            //this.contextMenuStrip1.Size = new Size(102, 26);
            //this.testToolStripMenuItem.Name = "testToolStripMenuItem";
            //this.testToolStripMenuItem.Size = new Size(101, 22);
            //this.testToolStripMenuItem.Text = "Test";
            //AutoScaleDimensions = new SizeF(6f, 12f);
            //AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(Browser);
            Controls.Add(MainStatusStrip);
            Controls.Add(MainToolStrip);
            Name = "IntegratedBrowser";
            Size = LogicalToDeviceUnits(new Size(414, 220));
            MainToolStrip.ResumeLayout(false);
            MainToolStrip.PerformLayout();
            MainStatusStrip.ResumeLayout(false);
            MainStatusStrip.PerformLayout();
            //this.contextMenuStrip1.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }
        async void InitializeAsync()
        {
            try
            {
                string userDataDir = GetWebView2UserDataDirectory();
                Directory.CreateDirectory(userDataDir);

                var webView2Environment = await CoreWebView2Environment.CreateAsync(null, userDataDir);
                await Browser.EnsureCoreWebView2Async(webView2Environment);
                Browser.CoreWebView2.IsMuted = false;
                Browser.CoreWebView2.StatusBarTextChanged += Browser_StatusTextChanged;
                Browser.CoreWebView2.NavigationStarting += Browser_Navigating;
                Browser.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
                Browser.CoreWebView2.WebMessageReceived += Browser_WebMessageReceived;
            }
            catch (Exception ex)
            {
                MessageBox.Show(CoreText.Format("Core053", Environment.NewLine, ex.Message), CoreText.Get("Core054"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Browser_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (traceUri == null || !ReferenceEquals(traceProject, Global.cpd.project) ||
                !string.Equals(e.Source, traceUri, StringComparison.OrdinalIgnoreCase))
                return;
            using JsonDocument document = JsonDocument.Parse(e.WebMessageAsJson);
            PlaytestTrace.Add(document.RootElement);
        }

        internal static string GetWebView2UserDataDirectory()
        {
            try
            {
                string localAppDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string sideDataDir = Path.Combine(localAppDataPath, "Side", "WebView2Data");
                return sideDataDir;
            }
            catch
            {
                return Path.Combine(Application.StartupPath, "cache", "EBWebView");
            }
        }

        private Container components;

        private ToolStrip MainToolStrip;

        private StatusStrip MainStatusStrip;

        private ToolStripStatusLabel Status;

        private ToolStripButton Back;

        private ToolStripButton Forward;

        private ToolStripSeparator toolStripSeparator1;

        private ToolStripButton Reload;

        private ToolStripButton ReRun;

        private ToolStripSeparator toolStripSeparator2;

        private ToolStripButton OnWeb;

        //private ToolStripProgressBar Progress;

        private WebView2 Browser;

        private ToolStripLabel URL;

        //private ContextMenuStrip contextMenuStrip1;

        //private ToolStripMenuItem testToolStripMenuItem;
    }
}
