using System.Globalization;
using System.Resources;

namespace MasaoPlus
{
    internal static class DialogText
    {
        private static readonly ResourceManager ResourceManager = new ResourceManager(
            "MasaoPlus.Properties.DialogText",
            typeof(DialogText).Assembly);

        public static string Get(string name, params object[] arguments)
        {
            string format = ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
                ?? throw new MissingManifestResourceException($"Dialog text resource '{name}' is missing.");
            return arguments.Length == 0
                ? format
                : string.Format(CultureInfo.CurrentCulture, format, arguments);
        }
    }
}
