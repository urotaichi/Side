using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;

namespace MasaoPlus
{
    internal static class UpdateManifestVerifier
    {
        private const string PublicKeyResourceName = "MasaoPlus.UpdateSigningPublicKey.pem";
        internal const long MaxManifestBytes = 1024 * 1024;
        internal const long MaxSignatureBytes = 16 * 1024;
        internal const long MaxArtifactBytes = 1024L * 1024 * 1024;

        internal static async Task<UpdateData> DownloadAndVerifyAsync(string url)
        {
            Uri manifestUri = CreateManifestUri(url);
            byte[] manifest = await HttpClientManager.DownloadBytesAsync(
                manifestUri.AbsoluteUri,
                MaxManifestBytes,
                requireHttps: true);
            byte[] signature = await HttpClientManager.DownloadBytesAsync(
                CreateSignatureUri(manifestUri).AbsoluteUri,
                MaxSignatureBytes,
                requireHttps: true);
            return VerifyAndParse(manifest, signature);
        }

        internal static Uri CreateManifestUri(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new InvalidOperationException(CoreText.Get("Core146"));
            }
            return uri;
        }

        internal static Uri CreateSignatureUri(Uri manifestUri)
        {
            var builder = new UriBuilder(manifestUri)
            {
                Path = manifestUri.AbsolutePath + ".sig"
            };
            return builder.Uri;
        }

        internal static UpdateData VerifyAndParse(byte[] manifest, byte[] signature)
        {
            if (manifest == null || manifest.Length == 0 || manifest.LongLength > MaxManifestBytes)
            {
                throw new InvalidDataException(CoreText.Get("Core147"));
            }
            if (signature == null || signature.Length == 0 || signature.LongLength > MaxSignatureBytes)
            {
                throw new InvalidDataException(CoreText.Get("Core148"));
            }
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(ReadPublicKeyPem());
            if (rsa.KeySize < 3072)
            {
                throw new CryptographicException(CoreText.Get("Core149"));
            }
            if (!rsa.VerifyData(manifest, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss))
            {
                throw new CryptographicException(CoreText.Get("Core150"));
            }

            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxManifestBytes
            };
            using var input = new MemoryStream(manifest, writable: false);
            using XmlReader reader = XmlReader.Create(input, settings);
            var serializer = new XmlSerializer(typeof(UpdateData));
            UpdateData updateData = serializer.Deserialize(reader) as UpdateData
                ?? throw new InvalidDataException(CoreText.Get("Core151"));
            Validate(updateData);
            return updateData;
        }

        internal static Uri ValidateArtifactUri(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new InvalidDataException(CoreText.Get("Core152"));
            }
            return uri;
        }

        internal static string GetArtifactFileName(Uri uri, string fallback)
        {
            string fileName = Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
            if (string.IsNullOrWhiteSpace(fileName) || fileName == "." || fileName == "..")
            {
                return fallback;
            }
            return fileName;
        }

        internal static void VerifyFile(string path, long expectedSize, string expectedSha256)
        {
            if (expectedSize <= 0 || expectedSize > MaxArtifactBytes ||
                !Regex.IsMatch(expectedSha256 ?? "", "\\A[0-9a-fA-F]{64}\\z"))
            {
                throw new InvalidDataException(CoreText.Get("Core153"));
            }

            var fileInfo = new FileInfo(path);
            if (!fileInfo.Exists || fileInfo.Length != expectedSize)
            {
                throw new InvalidDataException(CoreText.Get("Core154"));
            }

            using var stream = File.OpenRead(path);
            using SHA256 sha256 = SHA256.Create();
            byte[] actualHash = sha256.ComputeHash(stream);
            byte[] expectedHash = Convert.FromHexString(expectedSha256);
            if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
            {
                throw new CryptographicException(CoreText.Get("Core155"));
            }
        }

        private static void Validate(UpdateData updateData)
        {
            if (string.IsNullOrWhiteSpace(updateData.Name) ||
                double.IsNaN(updateData.DefVersion) ||
                double.IsInfinity(updateData.DefVersion) ||
                updateData.DefVersion <= 0 ||
                double.IsNaN(updateData.RequireLower) ||
                double.IsInfinity(updateData.RequireLower) ||
                updateData.RequireLower < 0)
            {
                throw new InvalidDataException(CoreText.Get("Core156"));
            }

            ValidateArtifactUri(updateData.Update);
            ValidateArtifactUri(updateData.Installer);
            ValidateArtifact(updateData.UpdateSize, updateData.UpdateSha256);
            ValidateArtifact(updateData.InstallerSize, updateData.InstallerSha256);
        }

        private static void ValidateArtifact(long size, string sha256)
        {
            if (size <= 0 || size > MaxArtifactBytes ||
                !Regex.IsMatch(sha256 ?? "", "\\A[0-9a-fA-F]{64}\\z"))
            {
                throw new InvalidDataException(CoreText.Get("Core157"));
            }
        }

        private static string ReadPublicKeyPem()
        {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PublicKeyResourceName)
                ?? throw new InvalidOperationException(CoreText.Get("Core158"));
            using var reader = new StreamReader(stream);
            string publicKeyPem = reader.ReadToEnd();
            if (!publicKeyPem.StartsWith("-----BEGIN PUBLIC KEY-----", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(CoreText.Get("Core159"));
            }
            return publicKeyPem;
        }
    }
}
