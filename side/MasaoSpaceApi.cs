using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MasaoPlus
{
    internal sealed record MasaoSpaceGame(int Id, string Title, bool Hidden);

    internal sealed class MasaoSpacePrivateGameException : InvalidOperationException
    {
        internal MasaoSpacePrivateGameException() : base(Localization.Get("MasaoSpace_ImportPrivate")) { }
    }

    internal sealed class MasaoSpaceApi(HttpClient client, string csrf)
    {
        private readonly HttpClient client = client;
        private readonly string csrf = csrf;

        internal static async Task VerifyCredentialsAsync(string user, string password)
        {
            using var handler = new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                AllowAutoRedirect = false
            };
            using var client = new HttpClient(handler)
            {
                BaseAddress = new Uri("https://masao.space/"),
                Timeout = TimeSpan.FromSeconds(30)
            };
            await VerifyWithClientAsync(client, user, password);
        }

        internal static async Task VerifyWithClientAsync(HttpClient client, string user, string password)
        {
            using var response = await client.GetAsync("/");
            response.EnsureSuccessStatusCode();
            string html = await response.Content.ReadAsStringAsync();
            string token = ReadCsrfToken(html);
            var api = new MasaoSpaceApi(client, token);
            await api.LoginAsync(user, password);
            await api.CheckLoginAsync();
        }

        private static JsonObject ReadInitialData(string html)
        {
            foreach (Match tag in Regex.Matches(html, @"<script\b[^>]*>", RegexOptions.IgnoreCase))
            {
                string id = null;
                string data = null;
                foreach (Match attribute in Regex.Matches(tag.Value,
                    @"(?<name>[\w-]+)\s*=\s*(?<quote>['""])(?<value>.*?)\k<quote>", RegexOptions.Singleline))
                {
                    string name = attribute.Groups["name"].Value;
                    if (name.Equals("id", StringComparison.OrdinalIgnoreCase))
                        id = WebUtility.HtmlDecode(attribute.Groups["value"].Value);
                    else if (name.Equals("data-data", StringComparison.OrdinalIgnoreCase))
                        data = WebUtility.HtmlDecode(attribute.Groups["value"].Value);
                }
                if (id != "initial-data" || data == null) continue;
                return JsonNode.Parse(data) as JsonObject
                    ?? throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            }
            throw new InvalidOperationException(Localization.Get("MasaoSpace_SettingsTokenError"));
        }

        private static string ReadCsrfToken(string html)
        {
            string token = ReadInitialData(html)["csrfToken"]?.GetValue<string>();
            return !string.IsNullOrEmpty(token) ? token
                : throw new InvalidOperationException(Localization.Get("MasaoSpace_SettingsTokenError"));
        }

        internal static string GetContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".bmp" => "image/bmp",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".png" => "image/png",
            ".svg" => "image/svg+xml",
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/x-wav",
            ".ogg" => "audio/ogg",
            _ => null
        };

        internal async Task CheckLoginAsync()
        {
            using var form = new FormUrlEncodedContent([new("_csrf", csrf)]);
            var result = await SendAsync("/api/user/mydata", form);
            if (result["data"] is not JsonObject)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_NotLoggedIn"));
        }

        internal async Task<JsonObject> GetOwnedGameAsync(int id)
        {
            string userId = await GetUserIdAsync();
            var game = await GetGameAsync(id);
            string owner = (game["metadata"] as JsonObject)?["owner"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(owner))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            if (!string.Equals(userId, owner, StringComparison.Ordinal))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportNotOwned"));
            return game;
        }

        private async Task<string> GetUserIdAsync()
        {
            using var form = new FormUrlEncodedContent([new("_csrf", csrf)]);
            var user = await SendAsync("/api/user/mydata", form);
            string userId = (user["data"] as JsonObject)?["id"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            return userId;
        }

        internal async Task<IReadOnlyList<MasaoSpaceGame>> GetMyGamesAsync(int offset)
        {
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
            string userId = await GetUserIdAsync();
            using var form = new FormUrlEncodedContent([
                new("_csrf", csrf),
                new("owner", userId),
                new("skip", offset.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new("limit", "50")
            ]);
            JsonObject response = await SendAsync("/api/game/find", form);
            if (response["metadatas"] is not JsonArray metadatas || metadatas.Count > 50)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            var games = new List<MasaoSpaceGame>();
            foreach (JsonNode node in metadatas)
            {
                if (node is not JsonObject metadata ||
                    !int.TryParse(metadata["id"]?.ToString(), out int id) || id <= 0 ||
                    metadata["title"] is not JsonValue titleValue || !titleValue.TryGetValue(out string title) ||
                    metadata["hidden"] is not JsonValue hiddenValue || !hiddenValue.TryGetValue(out bool hidden) ||
                    !string.Equals(metadata["owner"]?.GetValue<string>(), userId, StringComparison.Ordinal))
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
                games.Add(new MasaoSpaceGame(id, title, hidden));
            }
            return games;
        }

        internal async Task LoginAsync(string user, string password)
        {
            using var form = new FormUrlEncodedContent([
                new("_csrf", csrf),
                new("user", user),
                new("password", password)
            ]);
            var result = await SendAsync("/api/user/login", form);
            if (string.IsNullOrEmpty(result["user"]?.GetValue<string>()))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
        }

        internal async Task LogoutAsync()
        {
            using var form = new FormUrlEncodedContent([new("_csrf", csrf)]);
            await SendAsync("/api/user/logout", form);
            using var response = await client.GetAsync("/");
            response.EnsureSuccessStatusCode();
            JsonObject data = ReadInitialData(await response.Content.ReadAsStringAsync());
            if (data["session"]?["loggedin"] is not JsonValue status ||
                !status.TryGetValue(out bool loggedIn) || loggedIn)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
        }

        internal async Task<JsonObject> GetGameAsync(int id)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            using var form = new FormUrlEncodedContent([new("_csrf", csrf), new("id", id.ToString(System.Globalization.CultureInfo.InvariantCulture))]);
            return await SendAsync("/api/game/get", form);
        }

        internal async Task<int> PostAsync(string game, string title, string description, string[] tags, bool hidden,
            IReadOnlyList<MasaoSpaceResource> resources, Action uploading, Action<int> uploaded, Action submitting)
        {
            var resourceData = new List<object>();
            var cache = new Dictionary<(string Path, string Usage), string>();
            foreach (var resource in resources)
            {
                var key = (resource.Path, resource.Usage);
                if (!cache.TryGetValue(key, out string id))
                {
                    uploading();
                    id = await UploadAsync(resource);
                    cache.Add(key, id);
                    uploaded(cache.Count);
                }
                resourceData.Add(new { target = resource.Target, id });
            }
            var metadata = new { title, description, tags, hidden };
            using var content = new FormUrlEncodedContent([
                new("_csrf", csrf),
                new("game", game),
                new("metadata", JsonSerializer.Serialize(metadata)),
                new("resources", JsonSerializer.Serialize(resourceData))
            ]);
            submitting();
            JsonObject response = await SendAsync("/api/game/new", content);
            if (!int.TryParse(response["id"]?.ToString(), out int gameId) || gameId <= 0)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            return gameId;
        }

        private async Task<string> UploadAsync(MasaoSpaceResource resource)
        {
            string contentType = GetContentType(resource.Path)
                ?? throw new InvalidOperationException(string.Format(Localization.Get("MasaoSpace_InvalidFile"), resource.Path));
            using var form = new MultipartFormDataContent();
            using var stream = File.OpenRead(resource.Path);
            using var file = new StreamContent(stream);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "file", Path.GetFileName(resource.Path));
            form.Add(new StringContent(Path.GetFileName(resource.Path)), "name");
            form.Add(new StringContent(contentType), "type");
            form.Add(new StringContent(resource.Usage), "usage");
            form.Add(new StringContent(""), "description");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/file/upload") { Content = form };
            request.Headers.Add("X-CSRF-Token", csrf);
            JsonObject result = await SendAsync(request);
            string id = result["id"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            return id;
        }

        private async Task<JsonObject> SendAsync(string path, HttpContent content)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
            return await SendAsync(request);
        }

        private async Task<JsonObject> SendAsync(HttpRequestMessage request)
        {
            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            string text = await response.Content.ReadAsStringAsync();
            JsonObject result = JsonNode.Parse(text)?.AsObject()
                ?? throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));
            if (result["error"] != null)
            {
                string error = result["error"].ToString();
                if (error == "ユーザー名またはパスワードが間違っています。")
                    error = Localization.Get("MasaoSpace_InvalidCredentials");
                else if (error == "そのゲームは非公開です。")
                    throw new MasaoSpacePrivateGameException();
                throw new InvalidOperationException(error);
            }
            return result;
        }
    }
}
