using System.Drawing;
using System.Windows.Forms;

namespace MasaoPlus
{
    internal sealed class MasaoSpaceLoginDialog : Form
    {
        private readonly TextBox user;
        private readonly TextBox password;
        private readonly CheckBox remember;
        internal string User => user.Text.Trim();
        internal string Password => password.Text;
        internal bool Remember => remember.Checked;

        public MasaoSpaceLoginDialog()
        {
            Text = Localization.Get("MasaoSpace_Login");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(700, 300);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            user = new TextBox { Dock = DockStyle.Fill, MinimumSize = new Size(240, 0) };
            password = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
            remember = new CheckBox { Text = Localization.Get("MasaoSpace_Remember"), AutoSize = true, Dock = DockStyle.Fill };
            layout.Controls.Add(new Label { Text = Localization.Get("MasaoSpace_User"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            layout.Controls.Add(user, 1, 0);
            layout.Controls.Add(new Label { Text = Localization.Get("MasaoSpace_Password"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            layout.Controls.Add(password, 1, 1);
            layout.Controls.Add(remember, 0, 2);
            layout.SetColumnSpan(remember, 2);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = Localization.Get("MasaoSpace_Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
            var login = new Button { Text = Localization.Get("MasaoSpace_Login"), AutoSize = true };
            login.Click += (_, _) =>
            {
                if (User.Length == 0 || Password.Length == 0)
                {
                    MessageBox.Show(this, Localization.Get("MasaoSpace_LoginRequired"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(login);
            layout.Controls.Add(buttons, 0, 3);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            AcceptButton = login;
            CancelButton = cancel;
        }
    }
}
