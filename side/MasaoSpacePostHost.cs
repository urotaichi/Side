using System;
using System.Drawing;
using System.Windows.Forms;

namespace MasaoPlus
{
    internal sealed class MasaoSpacePostHost : Form
    {
        private readonly MasaoSpacePostControl postControl;
        private readonly bool selectFromList;
        private bool running;
        internal MasaoSpaceImport ImportedGame { get; private set; }
        internal int GameId { get; private set; }

        public MasaoSpacePostHost() : this(false) { }

        internal MasaoSpacePostHost(bool selectFromList)
        {
            this.selectFromList = selectFromList;
            Text = Localization.Get(selectFromList ? "MasaoSpace_Import" : "MasaoSpace_Tab");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            ClientSize = new Size(440, 100);
            postControl = new MasaoSpacePostControl { Dock = DockStyle.Fill };
            Controls.Add(postControl);
            Shown += async (_, _) =>
            {
                running = true;
                try
                {
                    await RunWithSessionCleanupAsync(async () =>
                    {
                        if (this.selectFromList)
                            (GameId, ImportedGame) = await postControl.ImportFromListAsync();
                        else await postControl.RunAsync();
                    }, () => postControl.TemporarySession, postControl.LogoutTemporarySessionAsync);
                    if (ImportedGame != null) DialogResult = DialogResult.OK;
                }
                finally
                {
                    running = false;
                    if (!IsDisposed) Close();
                }
            };
        }

        internal static async System.Threading.Tasks.Task RunWithSessionCleanupAsync(
            Func<System.Threading.Tasks.Task> operation, Func<bool> temporarySession,
            Func<System.Threading.Tasks.Task> logout)
        {
            try { await operation(); }
            finally { if (temporarySession()) await logout(); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
