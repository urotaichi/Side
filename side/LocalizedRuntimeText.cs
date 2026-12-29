using System;
using System.Globalization;
using System.Xml.Serialization;

namespace MasaoPlus
{
    [Serializable]
    public class LocalizedRuntimeText
    {
        [XmlAttribute("lang")]
        public string Language;

        [XmlElement("name")]
        public string Name;

        [XmlElement("description")]
        public string Description;

        [XmlElement("category")]
        public string Category;

        [XmlElement("list")]
        public string[] ListItems;

        internal static string Get(LocalizedRuntimeText[] translations, string fallback, Func<LocalizedRuntimeText, string> select)
        {
            for (CultureInfo culture = CultureInfo.CurrentUICulture; !culture.Equals(CultureInfo.InvariantCulture); culture = culture.Parent)
            {
                if (translations == null) break;
                foreach (LocalizedRuntimeText translation in translations)
                {
                    if (translation != null && string.Equals(translation.Language, culture.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        string value = select(translation);
                        if (!string.IsNullOrEmpty(value)) return value;
                    }
                }
            }
            return fallback;
        }
    }
}
