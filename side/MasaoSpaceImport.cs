using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MasaoPlus
{
    internal sealed class MasaoSpaceImport : IDisposable
    {
        private const long MaximumFileBytes = 16 * 1024 * 1024;
        internal string Json { get; private set; }
        internal string Title { get; private set; }
        internal string Version { get; private set; }
        internal string AssetDirectory { get; private set; }
        internal bool HasScript { get; private set; }

        private MasaoSpaceImport() { }

        internal static async Task<MasaoSpaceImport> CreateAsync(HttpClient client, JsonObject response)
        {
            if (response["game"] is not JsonObject source || source["params"] is not JsonObject ||
                response["metadata"] is not JsonObject metadata || source["resources"] is not JsonArray)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_UnexpectedResponse"));

            var game = (JsonObject)source.DeepClone();
            string version = game["version"]?.GetValue<string>() switch
            {
                "2.8" => "2.8",
                "fx" or "fx16" => "fx16",
                "kani2" => "kani2",
                _ => throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportUnsupportedVersion"))
            };
            game["version"] = version;
            game["masao-json-format-version"] = "draft-4";
            string title = metadata["title"]?.GetValue<string>() ?? "";
            game["metadata"] = new JsonObject { ["title"] = title };
            var parameters = (JsonObject)game["params"];
            var resources = (JsonArray)game["resources"];
            if (resources.Count > 100)
                throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportResourcesError"));

            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonNode node in resources)
            {
                if (node is not JsonObject resource)
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportResourcesError"));
                string target = resource["target"]?.GetValue<string>();
                string id = resource["id"]?.GetValue<string>();
                string usage = target == null ? null : MasaoSpacePostDialog.ResourceUsage(target);
                string type = id == null ? null : MasaoSpaceApi.GetContentType(id);
                bool audio = usage == "bgm" || usage == "se";
                if (usage == null || type == null || !type.StartsWith(audio ? "audio/" : "image/", StringComparison.Ordinal) ||
                    !Regex.IsMatch(id, @"\A[A-Za-z0-9_-]+\.[A-Za-z0-9]+\z") || !targets.Add(target))
                    throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportResourcesError"));
                files[id] = id;
                parameters[target] = id;
            }

            var result = new MasaoSpaceImport
            {
                Title = title,
                Version = version,
                Json = game.ToJsonString(),
                HasScript = !string.IsNullOrWhiteSpace(game["script"]?.GetValue<string>()),
                AssetDirectory = Directory.CreateTempSubdirectory("SideMasaoSpace-").FullName
            };
            try
            {
                foreach (string id in files.Keys)
                {
                    using var responseFile = await client.GetAsync("/uploaded/" + Uri.EscapeDataString(id), HttpCompletionOption.ResponseHeadersRead);
                    responseFile.EnsureSuccessStatusCode();
                    if (responseFile.Content.Headers.ContentLength > MaximumFileBytes)
                        throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportFileTooLarge"));
                    using var input = await responseFile.Content.ReadAsStreamAsync();
                    using var output = new FileStream(Path.Combine(result.AssetDirectory, id), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    byte[] buffer = new byte[81920];
                    long total = 0;
                    int count;
                    while ((count = await input.ReadAsync(buffer)) > 0)
                    {
                        total += count;
                        if (total > MaximumFileBytes)
                            throw new InvalidOperationException(Localization.Get("MasaoSpace_ImportFileTooLarge"));
                        await output.WriteAsync(buffer.AsMemory(0, count));
                    }
                }
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            if (AssetDirectory != null)
            {
                Directory.Delete(AssetDirectory, true);
                AssetDirectory = null;
            }
        }
    }
}
