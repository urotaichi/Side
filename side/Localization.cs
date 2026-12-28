using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class Localization
    {
        private static readonly ResourceManager ResourceManager = new(
            "MasaoPlus.Properties.UiText",
            typeof(Localization).Assembly);

        public static string NormalizeLanguage(string language)
        {
            return language == "en-US" ? "en-US" : "ja-JP";
        }

        public static void SetLanguage(string language)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(NormalizeLanguage(language));
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        public static string Get(string name)
        {
            return ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
                ?? throw new MissingManifestResourceException($"UI text resource '{name}' is missing.");
        }
    }
}
