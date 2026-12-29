using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class CoreText
    {
        private static readonly ResourceManager ResourceManager = new(
            "MasaoPlus.Properties.CoreText",
            typeof(CoreText).Assembly);

        public static string Get(string name)
        {
            return ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
                ?? throw new MissingManifestResourceException($"Core text resource '{name}' is missing.");
        }

        public static string Format(string name, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, Get(name), args);
        }
    }
}
