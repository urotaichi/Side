using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Http;
using System.Net.Http.Handlers;
using Microsoft.WindowsAPICodePack.Taskbar;

namespace MasaoPlus
{
    public class HttpClientManager
    {
        private static HttpClient CreateHttpClient(HttpMessageHandler? handler = null)
        {
            var client = handler != null ? new HttpClient(handler) : new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", _userAgent);
            return client;
        }

        private static readonly string _userAgent =
            $"{Global.definition.AppName}/{Global.definition.Version} ({Global.definition.AppNameFull}; Windows NT 10.0; Win64; x64)";

        private static readonly Lazy<HttpClient> _defaultClient = new(() => CreateHttpClient());

        private static readonly Lazy<ProgressMessageHandler> _progressHandler = new(() =>
        {
            var handler = new HttpClientHandler();
            return new ProgressMessageHandler(handler);
        });

        private static readonly Lazy<HttpClient> _progressClient = new(() =>
            CreateHttpClient(_progressHandler.Value));

        private static HttpClient DefaultClient => _defaultClient.Value;
        private static ProgressMessageHandler ProgressHandler => _progressHandler.Value;
        private static HttpClient ProgressClient => _progressClient.Value;

        public static void InitializeDownloadProgress(ProgressBar progressBar)
        {
            var progressHandler = ProgressHandler;
            var taskbarManager = TaskbarManager.Instance;

            progressHandler.HttpReceiveProgress += (_, args) =>
            {
                if (!args.TotalBytes.HasValue || args.TotalBytes.Value <= 0) return;
                UpdateDownloadProgress(progressBar, taskbarManager, args);
            };
        }

        private static void UpdateDownloadProgress(ProgressBar progressBar, TaskbarManager taskbarManager, HttpProgressEventArgs args)
        {
            int progress = (int)(100 * args.BytesTransferred / args.TotalBytes!.Value);
            UpdateProgressUI(progressBar, progress);
            UpdateTaskbarProgress(taskbarManager, progress);
        }

        private static void UpdateProgressUI(ProgressBar progressBar, int progress)
        {
            if (progressBar.InvokeRequired)
            {
                progressBar.Invoke(() => SetProgressBarValue(progressBar, progress));
            }
            else
            {
                SetProgressBarValue(progressBar, progress);
            }
        }

        private static void SetProgressBarValue(ProgressBar progressBar, int progress)
        {
            progressBar.Value = progress;
            progressBar.Refresh();
        }

        private static void UpdateTaskbarProgress(TaskbarManager taskbarManager, int progress)
        {
            taskbarManager.SetProgressState(TaskbarProgressBarState.Normal);
            taskbarManager.SetProgressValue(progress, 100);
        }

        public static void HandleDownloadError(Exception ex, Form form, DialogResult dialogResult = DialogResult.Retry)
        {
            var taskbarManager = TaskbarManager.Instance;
            taskbarManager.SetProgressState(TaskbarProgressBarState.Error);
            MessageBox.Show(CoreText.Format("Core074", Environment.NewLine, ex.Message), CoreText.Get("Core075"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
            taskbarManager.SetProgressState(TaskbarProgressBarState.NoProgress);
            form.DialogResult = dialogResult;
            form.Close();
        }

        private static Uri CreateRequestUri(string url, bool requireHttps)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri address) ||
                (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp) ||
                !string.IsNullOrEmpty(address.UserInfo))
            {
                throw new ArgumentException(CoreText.Get("Core076"), nameof(url));
            }
            if (requireHttps && address.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(CoreText.Get("Core077"));
            }
            return address;
        }

        private static void ValidateResponseUri(HttpResponseMessage response, bool requireHttps)
        {
            Uri responseUri = response.RequestMessage?.RequestUri
                ?? throw new InvalidOperationException(CoreText.Get("Core078"));
            if (requireHttps && responseUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(CoreText.Get("Core079"));
            }
        }

        private static void ValidateContentLength(HttpResponseMessage response, long maxBytes)
        {
            if (response.Content.Headers.ContentLength is long contentLength && contentLength > maxBytes)
            {
                throw new InvalidDataException(CoreText.Get("Core080"));
            }
        }

        private static async Task<long> CopyResponseToStreamAsync(HttpResponseMessage response, Stream destination, long maxBytes)
        {
            using var stream = await response.Content.ReadAsStreamAsync();
            var buffer = new byte[81920];
            long totalBytes = 0;
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) != 0)
            {
                if (totalBytes > maxBytes - bytesRead)
                {
                    throw new InvalidDataException(CoreText.Get("Core080"));
                }
                await destination.WriteAsync(buffer, 0, bytesRead);
                totalBytes += bytesRead;
            }
            return totalBytes;
        }

        private static async Task<byte[]> DownloadBytesInternalAsync(HttpClient client, string url, long maxBytes, bool requireHttps)
        {
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes));
            }
            Uri address = CreateRequestUri(url, requireHttps);
            using var response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            ValidateResponseUri(response, requireHttps);
            ValidateContentLength(response, maxBytes);

            using var output = new MemoryStream();
            await CopyResponseToStreamAsync(response, output, maxBytes);
            return output.ToArray();
        }

        private static async Task DownloadFileInternalAsync(HttpClient client, string url, string destinationPath, long maxBytes, bool requireHttps)
        {
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes));
            }
            Uri address = CreateRequestUri(url, requireHttps);
            using var response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            ValidateResponseUri(response, requireHttps);
            ValidateContentLength(response, maxBytes);

            using var fs = File.Create(destinationPath);
            await CopyResponseToStreamAsync(response, fs, maxBytes);
            await fs.FlushAsync();
        }

        public static Task<byte[]> DownloadBytesAsync(string url, long maxBytes, bool requireHttps = false)
        {
            return DownloadBytesInternalAsync(ProgressClient, url, maxBytes, requireHttps);
        }

        public static Task DownloadFileAsync(string url, string destinationPath, long maxBytes = long.MaxValue, bool requireHttps = false)
        {
            return DownloadFileInternalAsync(ProgressClient, url, destinationPath, maxBytes, requireHttps);
        }

        public static Task DownloadFileSimpleAsync(string url, string destinationPath, long maxBytes = long.MaxValue, bool requireHttps = false)
        {
            return DownloadFileInternalAsync(DefaultClient, url, destinationPath, maxBytes, requireHttps);
        }
    }
}
