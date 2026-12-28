using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class MainText
    {
        private static readonly ResourceManager ResourceManager = new("MasaoPlus.Properties.MainText", typeof(MainText).Assembly);

        public static string Get(string name) =>
            ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
            ?? throw new MissingManifestResourceException($"UI text resource '{name}' is missing.");

        public static string Format(string name, params object[] args) => string.Format(Get(name), args);
    }
}
