using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class DesignerText
    {
        private static readonly ResourceManager ResourceManager = new(
            "MasaoPlus.Properties.DesignerText",
            typeof(DesignerText).Assembly);

        public static string Get(string key)
        {
            return ResourceManager.GetString(key, CultureInfo.CurrentUICulture)
                ?? throw new MissingManifestResourceException($"Designer UI text resource '{key}' is missing.");
        }
    }
}
