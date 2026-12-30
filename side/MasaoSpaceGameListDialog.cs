using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MasaoPlus
{
    internal sealed class MasaoSpaceGameListDialog : Form
    {
        private readonly MasaoSpaceApi api;
        private readonly ListView games;
        private readonly Label status;
        private readonly Button previous;
        private readonly Button next;
        private readonly Button reload;
        private readonly Button select;
        private readonly Button cancel;
        private int page;
        private bool hasMore;
        private bool loading;
        private bool loaded;

        internal int GameId { get; private set; }

        internal MasaoSpaceGameListDialog(MasaoSpaceApi api)
        {
            this.api = api;
            Text = Localization.Get("MasaoSpace_ListTitle");
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(600, 360);
            Size = new Size(750, 520);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            status = new Label { AutoSize = true, Padding = new Padding(0, 0, 0, 8) };
            layout.Controls.Add(status, 0, 0);
            games = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false };
            games.Columns.Add(Localization.Get("MasaoSpace_Title"), 490);
            games.Columns.Add(Localization.Get("MasaoSpace_ListVisibility"), 130);
            games.SelectedIndexChanged += (_, _) => UpdateButtons();
            games.DoubleClick += (_, _) => ChooseGame();
            layout.Controls.Add(games, 0, 1);
            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            cancel = new Button { Text = Localization.Get("MasaoSpace_Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
            select = new Button { Text = Localization.Get("MasaoSpace_ListSelect"), AutoSize = true };
            reload = new Button { Text = Localization.Get("MasaoSpace_ListReload"), AutoSize = true };
            next = new Button { Text = Localization.Get("MasaoSpace_ListNext"), AutoSize = true };
            previous = new Button { Text = Localization.Get("MasaoSpace_ListPrevious"), AutoSize = true };
            select.Click += (_, _) => ChooseGame();
            reload.Click += async (_, _) => await LoadPageAsync(page);
            next.Click += async (_, _) => await LoadPageAsync(page + 1);
            previous.Click += async (_, _) => await LoadPageAsync(page - 1);
            buttons.Controls.AddRange([cancel, select, reload, next, previous]);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);
            AcceptButton = select;
            CancelButton = cancel;
            Shown += async (_, _) => await LoadPageAsync(0);
            UpdateButtons();
        }

        private async Task LoadPageAsync(int target)
        {
            if (loading || target < 0 || target > int.MaxValue / 50) return;
            loading = true;
            UpdateButtons();
            status.Text = Localization.Get("MasaoSpace_ListLoading");
            try
            {
                var result = await api.GetMyGamesAsync(target * 50);
                games.Items.Clear();
                foreach (var game in result)
                {
                    var item = new ListViewItem(game.Title) { Tag = game };
                    item.SubItems.Add(Localization.Get(game.Hidden ? "MasaoSpace_Private" : "MasaoSpace_Public"));
                    games.Items.Add(item);
                }
                page = target;
                hasMore = result.Count == 50;
                loaded = true;
                status.Text = result.Count == 0
                    ? Localization.Get("MasaoSpace_ListEmpty")
                    : string.Format(Localization.Get("MasaoSpace_ListPage"), page + 1);
            }
            catch (Exception ex) when (MasaoSpacePostControl.IsSessionError(ex))
            {
                status.Text = loaded ? string.Format(Localization.Get("MasaoSpace_ListPage"), page + 1) : Localization.Get("MasaoSpace_ListLoadFailed");
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_ImportError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loading = false;
                UpdateButtons();
            }
        }

        private void UpdateButtons()
        {
            games.Enabled = !loading;
            previous.Enabled = !loading && loaded && page > 0;
            next.Enabled = !loading && loaded && hasMore;
            reload.Enabled = !loading;
            select.Enabled = !loading && games.SelectedItems.Count == 1;
            cancel.Enabled = !loading;
        }

        private void ChooseGame()
        {
            if (loading || games.SelectedItems.Count != 1) return;
            GameId = ((MasaoSpaceGame)games.SelectedItems[0].Tag).Id;
            DialogResult = DialogResult.OK;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (loading && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
