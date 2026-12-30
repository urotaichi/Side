using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Xml.Serialization;

namespace MasaoPlus
{
    public class VirtualPadPoint
    {
        [XmlAttribute] public int X { get; set; }
        [XmlAttribute] public int Y { get; set; }
        public VirtualPadPoint() { }
        public VirtualPadPoint(int x, int y) { X = x; Y = y; }
    }

    public class VirtualPadButton
    {
        public string Label { get; set; } = "";
        public int KeyCode { get; set; }
        [XmlArrayItem("Point")]
        public List<VirtualPadPoint> Points { get; set; } = [];
    }

    public class VirtualPadColor
    {
        [XmlAttribute] public byte R { get; set; }
        [XmlAttribute] public byte G { get; set; }
        [XmlAttribute] public byte B { get; set; }
        [XmlAttribute] public byte A { get; set; }
        public VirtualPadColor() { }
        public VirtualPadColor(byte r, byte g, byte b, byte a) { R = r; G = g; B = b; A = a; }
        public System.Drawing.Color ToColor() => System.Drawing.Color.FromArgb(A, R, G, B);
        public string ToCss() => string.Format(CultureInfo.InvariantCulture, "rgba({0},{1},{2},{3})", R, G, B, A / 255.0);
    }

    public class VirtualPad
    {
        public bool Enabled { get; set; } = true;
        public double Rate { get; set; } = 0.4;
        public bool AvoidAD { get; set; }
        public VirtualPadColor Background { get; set; } = new(0, 0, 0, 0);
        public VirtualPadColor ButtonColor { get; set; } = new(128, 128, 128, 128);
        public VirtualPadColor ActiveColor { get; set; } = new(0, 0, 0, 128);
        public VirtualPadColor TextColor { get; set; } = new(0, 0, 0, 255);
        public VirtualPadColor BorderColor { get; set; } = new(0, 0, 0, 255);
        [XmlArrayItem("Button")]
        public List<VirtualPadButton> Buttons { get; set; } = [];

        public static VirtualPad CreateDefault()
        {
            VirtualPad pad = new();
            pad.Buttons.Add(Rectangle("X", 88, 410, 30, 80, 140));
            pad.Buttons.Add(Rectangle("Z", 90, 320, 30, 80, 140));
            pad.Buttons.Add(Rectangle("T", 84, 250, 30, 40, 40));
            pad.Buttons.Add(Rectangle("P", 80, 200, 30, 40, 40));
            pad.Buttons.Add(Rectangle("←", 37, 5, 60, 82, 80));
            pad.Buttons.Add(Rectangle("→", 39, 93, 60, 82, 80));
            pad.Buttons.Add(Rectangle("↑", 38, 30, 5, 120, 75));
            pad.Buttons.Add(Rectangle("↓", 40, 30, 120, 120, 75));
            return pad;
        }

        public static VirtualPadButton Rectangle(string label, int keyCode, int x, int y, int width, int height) => new()
        {
            Label = label,
            KeyCode = keyCode,
            Points = [new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)]
        };

        public string ToJavaScript()
        {
            if (!double.IsFinite(Rate) || Rate <= 0 || Buttons == null ||
                Background == null || ButtonColor == null || ActiveColor == null || TextColor == null || BorderColor == null ||
                Buttons.Any(b => b == null || b.Points == null || b.Points.Count < 3 || b.Points.Any(p => p == null)))
                throw new InvalidOperationException(Localization.Get("VirtualPad_Invalid"));

            var value = new
            {
                coords = Buttons.Select(b => b.Points.SelectMany(p => new[] { p.X, p.Y }).ToArray()).ToArray(),
                chars = Buttons.Select(b => b.Label ?? "").ToArray(),
                codes = Buttons.Select(b => b.KeyCode).ToArray(),
                style = new
                {
                    rate = Rate,
                    back = Background.ToCss(),
                    button = ButtonColor.ToCss(),
                    active = ActiveColor.ToCss(),
                    text = TextColor.ToCss(),
                    border = BorderColor.ToCss()
                },
                avoidAD = AvoidAD
            };
            return "CanvasMasao.Game.pad = " + JsonSerializer.Serialize(value) + ";";
        }
    }
}
