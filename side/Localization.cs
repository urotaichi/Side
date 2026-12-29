using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class Localization
    {
        private static readonly ResourceManager ResourceManager = new(
            "MasaoPlus.Properties.UiText",
            typeof(Localization).Assembly);

        // SetLanguageでCurrentUICultureを書き換える前の、Windowsの表示言語を保持する
        private static readonly CultureInfo SystemCulture;

        static Localization()
        {
            SystemCulture = CultureInfo.CurrentUICulture;
        }

        public static string GetDefaultLanguage()
        {
            return SystemCulture.TwoLetterISOLanguageName == "ja" ? "ja-JP" : "en-US";
        }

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
