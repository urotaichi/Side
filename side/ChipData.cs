using System;
using System.Drawing;
using System.Xml.Serialization;

namespace MasaoPlus
{
    public struct ChipData
    {
        [XmlAttribute("value")]
        public string value;

        public Point pattern;

        public Size size;

        public Size view_size;

        public Point center;

        public int rotate;

        public float scale;

        public int repeat;

        public int repeat_x;

        public int repeat_y;

        public Point xdraw;

        public bool xdbackgrnd;

        [XmlIgnore]
        public bool previewHidden;

        [XmlIgnore]
        public Point previewOffset;

        public string name;

        public string description;

        [XmlArray("translations")]
        [XmlArrayItem("text")]
        public LocalizedRuntimeText[] translations;

        [XmlIgnore]
        public readonly string DisplayName => LocalizedRuntimeText.Get(translations, name, text => text.Name);

        [XmlIgnore]
        public readonly string DisplayDescription => LocalizedRuntimeText.Get(translations, description, text => text.Description);
    }
}
