using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MasaoPlus
{
    internal sealed class MasaoSpacePostControl : UserControl
    {
        private const string PostUrl = "https://masao.space/game/new";
        private readonly WebView2 browser;
        private Task initialization;
        private bool temporarySession;

        internal bool TemporarySession => temporarySession;

        public MasaoSpacePostControl()
        {
            browser = new WebView2 { Visible = false };
            Controls.Add(browser);
            Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = Localization.Get("MasaoSpace_Connecting")
            });
        }

        internal async Task RunAsync()
        {
            try
            {
                await OpenAsync();
                await RunPostFlowAsync(EnsureLoginAsync, PostAsync);
            }
            catch (Exception ex) when (IsSessionError(ex))
            {
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_BrowserError"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        internal static async Task RunPostFlowAsync(Func<Task<bool>> ensureLogin, Func<Task> post)
        {
            if (await ensureLogin()) await post();
        }

        internal async Task LogoutAsync()
        {
            await OpenAsync();
            var session = await CreateSessionAsync();
            using var client = session.Client;
            await new MasaoSpaceApi(client, session.Token).LogoutAsync();
            SynchronizeCookies(session.Cookies, session.Original, removeMissing: true);
        }

        internal async Task LogoutTemporarySessionAsync()
        {
            try
            {
                await LogoutAsync();
            }
            catch (Exception ex) when (IsSessionError(ex))
            {
                try
                {
                    if (!IsSitePage(browser.Source)) throw new InvalidOperationException(Localization.Get("MasaoSpace_NavigateToSite"));
                    var manager = browser.CoreWebView2.CookieManager;
                    var cookies = await manager.GetCookiesAsync("https://masao.space/");
                    foreach (var cookie in cookies)
                    {
                        if (cookie.Domain.TrimStart('.').Equals("masao.space", StringComparison.OrdinalIgnoreCase))
                            manager.DeleteCookie(cookie);
                    }
                    MessageBox.Show(this, Localization.Get("MasaoSpace_TemporaryLogoutLocal") + Environment.NewLine + ex.Message,
                        Localization.Get("MasaoSpace_TemporaryLogoutError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception clearError) when (IsSessionError(clearError))
                {
                    MessageBox.Show(this, Localization.Get("MasaoSpace_TemporaryLogoutFailed") + Environment.NewLine +
                        ex.Message + Environment.NewLine + clearError.Message,
                        Localization.Get("MasaoSpace_TemporaryLogoutError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        internal async Task<(int Id, MasaoSpaceImport Game)> ImportFromListAsync()
        {
            try
            {
                await OpenAsync();
                if (!await EnsureLoginAsync()) return (0, null);
                var session = await CreateSessionAsync();
                using var client = session.Client;
                var api = new MasaoSpaceApi(client, session.Token);
                using var list = new MasaoSpaceGameListDialog(api);
                if (list.ShowDialog(this) != DialogResult.OK) return (0, null);
                return (list.GameId, await GetImportAsync(list.GameId));
            }
            catch (Exception ex) when (IsSessionError(ex))
            {
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_ImportError"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return (0, null);
            }
        }

        private async Task<MasaoSpaceImport> GetImportAsync(int id)
        {
            var session = await CreateSessionAsync();
            using var client = session.Client;
            var response = await new MasaoSpaceApi(client, session.Token).GetOwnedGameAsync(id);
            return await MasaoSpaceImport.CreateAsync(client, response);
        }

        private async Task PostAsync()
        {
            if (Global.cpd.project == null) return;
            using var dialog = new MasaoSpacePostDialog();
            while (true)
            {
                var result = dialog.ShowDialog(this);
                if (result == DialogResult.OK) break;
                if (result != DialogResult.Retry) return;
                await PromptLoginAsync();
            }
            string game;
            List<string> compatibilityIssues;
            try
            {
                (game, compatibilityIssues) = MasaoSpaceCompatibility.Prepare(Global.cpd.project, MakePostJson());
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException ||
                ex is FormatException || ex is JsonException)
            {
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_JsonError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (compatibilityIssues.Count > 0 && !MasaoSpaceCompatibility.Confirm(this, compatibilityIssues)) return;
            string confirmation = string.Format(Localization.Get("MasaoSpace_PostWarning"), dialog.GameTitle,
                dialog.Hidden ? Localization.Get("MasaoSpace_Private") : Localization.Get("MasaoSpace_Public"), dialog.Resources.Count);
            if (MessageBox.Show(this, confirmation, Localization.Get("MasaoSpace_Tab"), MessageBoxButtons.OKCancel,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;

            int uploaded = 0;
            bool uploadAttempted = false;
            bool submitting = false;
            try
            {
                var session = await CreateSessionAsync();
                using var client = session.Client;
                var api = new MasaoSpaceApi(client, session.Token);
                await api.CheckLoginAsync();
                int id = await api.PostAsync(game, dialog.GameTitle, dialog.Description, dialog.Tags, dialog.Hidden,
                    dialog.Resources, () => uploadAttempted = true, count => uploaded = count, () => submitting = true);
                if (MessageBox.Show(this, string.Format(Localization.Get("MasaoSpace_PostSuccessOpen"), id),
                    Localization.Get("MasaoSpace_Tab"), MessageBoxButtons.YesNo, MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                {
                    try { Process.Start(new ProcessStartInfo($"https://masao.space/play/{id}") { UseShellExecute = true }); }
                    catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
                    {
                        MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_BrowserError"),
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex) when (IsSessionError(ex))
            {
                string detail = ex.Message;
                if (uploadAttempted) detail += Environment.NewLine + string.Format(Localization.Get("MasaoSpace_PartialUpload"), uploaded);
                if (submitting) detail += Environment.NewLine + Localization.Get("MasaoSpace_PostUncertain");
                MessageBox.Show(this, detail, Localization.Get("MasaoSpace_PostError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task<bool> EnsureLoginAsync()
        {
            if (await IsSignedInAsync()) return true;
            if (await TrySavedLoginAsync()) return true;
            return await PromptLoginAsync();
        }

        private async Task<bool> IsSignedInAsync()
        {
            string loggedIn = await browser.ExecuteScriptAsync(
                "location.origin === 'https://masao.space' ? JSON.parse(document.getElementById('initial-data').dataset.data).session.loggedin : null");
            if (loggedIn == "true") return true;
            if (loggedIn != "false") throw new InvalidOperationException(Localization.Get("MasaoSpace_NavigateToSite"));
            return false;
        }

        private async Task<bool> TrySavedLoginAsync()
        {
            try
            {
                var saved = MasaoSpaceCredentials.Read();
                if (saved != null)
                {
                    await LoginAsync(saved.Value.User, saved.Value.Password, remember: true);
                    return true;
                }
            }
            catch (Exception ex) when (IsSessionError(ex))
            {
                MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_AutoLoginError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return false;
        }

        private async Task<bool> PromptLoginAsync()
        {
            while (true)
            {
                using var dialog = new MasaoSpaceLoginDialog();
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                try
                {
                    await LoginAsync(dialog.User, dialog.Password, dialog.Remember);
                }
                catch (Exception ex) when (IsSessionError(ex))
                {
                    MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_LoginError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }
                try
                {
                    if (dialog.Remember) MasaoSpaceCredentials.Save(dialog.User, dialog.Password);
                    else MasaoSpaceCredentials.Delete();
                }
                catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
                {
                    MessageBox.Show(this, ex.Message, Localization.Get("MasaoSpace_CredentialError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return true;
            }
        }

        internal static bool IsSessionError(Exception ex) =>
            ex is HttpRequestException || ex is TaskCanceledException || ex is IOException ||
            ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException ||
            ex is ArgumentException || ex is FormatException || ex is System.Runtime.InteropServices.COMException || ex is Win32Exception;

        private async Task<(HttpClient Client, CookieContainer Cookies, List<CoreWebView2Cookie> Original, string Token)> CreateSessionAsync()
        {
            if (!IsSitePage(browser.Source)) throw new InvalidOperationException(Localization.Get("MasaoSpace_NavigateToSite"));
            string tokenJson = await browser.ExecuteScriptAsync(
                "location.origin === 'https://masao.space' && document.getElementById('initial-data') ? JSON.parse(document.getElementById('initial-data').dataset.data).csrfToken : null");
            string token = JsonSerializer.Deserialize<string>(tokenJson);
            if (string.IsNullOrEmpty(token) || !IsSitePage(browser.Source))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_NavigateToSite"));
            var container = new CookieContainer();
            var cookies = await browser.CoreWebView2.CookieManager.GetCookiesAsync("https://masao.space/");
            if (!IsSitePage(browser.Source)) throw new InvalidOperationException(Localization.Get("MasaoSpace_NavigateToSite"));
            foreach (var cookie in cookies)
                container.Add(new Cookie(cookie.Name, cookie.Value, cookie.Path, cookie.Domain) { Secure = cookie.IsSecure, HttpOnly = cookie.IsHttpOnly });
            var handler = new HttpClientHandler { CookieContainer = container, AllowAutoRedirect = false };
            var client = new HttpClient(handler) { BaseAddress = new Uri("https://masao.space/"), Timeout = TimeSpan.FromSeconds(60) };
            return (client, container, cookies, token);
        }

        private async Task LoginAsync(string user, string password, bool remember)
        {
            var session = await CreateSessionAsync();
            using var client = session.Client;
            var api = new MasaoSpaceApi(client, session.Token);
            await AuthenticateAsync(api, user, password, remember, () => SynchronizeCookies(session.Cookies, session.Original));
        }

        internal async Task AuthenticateAsync(MasaoSpaceApi api, string user, string password, bool remember, Action synchronize)
        {
            if (!remember) temporarySession = true;
            await api.LoginAsync(user, password);
            await api.CheckLoginAsync();
            synchronize();
            temporarySession = !remember;
        }

        private void SynchronizeCookies(CookieContainer container, List<CoreWebView2Cookie> originalCookies, bool removeMissing = false)
        {
            var manager = browser.CoreWebView2.CookieManager;
            var current = container.GetCookies(new Uri("https://masao.space/"));
            if (removeMissing) foreach (var original in originalCookies)
            {
                bool exists = false;
                foreach (Cookie cookie in current)
                    if (original.Name == cookie.Name && original.Domain == cookie.Domain && original.Path == cookie.Path)
                    {
                        exists = true;
                        break;
                    }
                if (!exists) manager.DeleteCookie(original);
            }
            foreach (Cookie cookie in current)
            {
                CoreWebView2Cookie original = originalCookies.Find(c =>
                    c.Name == cookie.Name && c.Domain == cookie.Domain && c.Path == cookie.Path);
                if (original != null && original.Value == cookie.Value) continue;
                var updated = manager.CreateCookie(cookie.Name, cookie.Value, cookie.Domain, cookie.Path);
                updated.IsSecure = cookie.Secure;
                updated.IsHttpOnly = cookie.HttpOnly;
                if (original != null) updated.SameSite = original.SameSite;
                if (cookie.Expires != DateTime.MinValue) updated.Expires = cookie.Expires.ToUniversalTime();
                manager.AddOrUpdateCookie(updated);
            }
        }

        private static bool IsSitePage(Uri uri) =>
            uri != null && uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("masao.space", StringComparison.OrdinalIgnoreCase) && uri.Port == 443;

        public Task OpenAsync()
        {
            if (initialization == null || initialization.IsFaulted)
                initialization = InitializeBrowserAsync();
            return initialization;
        }

        private async Task InitializeBrowserAsync()
        {
            try
            {
                string dataDirectory = IntegratedBrowser.GetWebView2UserDataDirectory();
                Directory.CreateDirectory(dataDirectory);
                var environment = await CoreWebView2Environment.CreateAsync(null, dataDirectory);
                await browser.EnsureCoreWebView2Async(environment);
                var loaded = new TaskCompletionSource<bool>();
                browser.CoreWebView2.NavigationCompleted += (_, e) =>
                {
                    if (e.IsSuccess && IsSitePage(browser.Source)) loaded.TrySetResult(true);
                    else loaded.TrySetException(new InvalidOperationException(
                        $"{Localization.Get("MasaoSpace_BrowserError")} ({e.WebErrorStatus})"));
                };
                browser.CoreWebView2.Navigate(PostUrl);
                if (await Task.WhenAny(loaded.Task, Task.Delay(TimeSpan.FromSeconds(30))) != loaded.Task)
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_ConnectionTimeout"));
                await loaded.Task;
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException || ex is UnauthorizedAccessException || ex is IOException)
            {
                throw new InvalidOperationException(Localization.Get("MasaoSpace_BrowserError"), ex);
            }
        }

        internal static string MakePostJson()
        {
            string package = Path.GetFileName(Global.cpd.runtime.Definitions.Package);
            string version;
            if (string.Equals(package, "CanvasMasao_v28.js", StringComparison.OrdinalIgnoreCase))
                version = "2.8";
            else if (string.Equals(package, "CanvasMasao.js", StringComparison.OrdinalIgnoreCase))
                version = "fx16";
            else if (string.Equals(package, "MasaoKani2.js", StringComparison.OrdinalIgnoreCase))
                version = "kani2";
            else
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnknownRuntime"));

            int stageStart = Global.cpd.project.Config.StageStart;
            string json;
            try
            {
                json = Subsystem.MakeHTMLCode(stageStart - 1, true);
            }
            finally
            {
                Global.cpd.project.Config.StageStart = stageStart;
            }
            var game = JsonNode.Parse(json)?.AsObject()
                ?? throw new InvalidOperationException(Localization.Get("MasaoSpace_JsonError"));
            game["version"] = version;
            return game.ToJsonString();
        }
    }
}
