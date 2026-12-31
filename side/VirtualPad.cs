using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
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
        private static readonly Regex JavaScriptAssignment = new(@"CanvasMasao\s*\.\s*Game\s*\.\s*pad\s*=", RegexOptions.CultureInvariant);
        private static readonly Regex CssColor = new(@"^rgba\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*([0-9]*\.?[0-9]+)\s*\)$", RegexOptions.CultureInvariant);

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

        public static bool TryParseJavaScript(string source, out VirtualPad pad)
        {
            ArgumentNullException.ThrowIfNull(source);
            pad = null;
            Match assignment = JavaScriptAssignment.Match(source);
            if (!assignment.Success) return false;

            int objectStart = assignment.Index + assignment.Length;
            while (objectStart < source.Length && char.IsWhiteSpace(source[objectStart])) objectStart++;
            if (objectStart >= source.Length || source[objectStart] != '{')
                throw new InvalidDataException("The virtual pad assignment must contain an object.");

            int objectEnd = FindObjectEnd(source, objectStart);
            if (objectEnd < 0)
                throw new InvalidDataException("The virtual pad assignment has an incomplete object.");

            using JsonDocument document = JsonDocument.Parse(source[objectStart..(objectEnd + 1)]);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("The virtual pad configuration must be an object.");

            JsonElement coords = RequiredProperty(root, "coords");
            JsonElement chars = RequiredProperty(root, "chars");
            JsonElement codes = RequiredProperty(root, "codes");
            JsonElement style = RequiredProperty(root, "style");
            if (coords.ValueKind != JsonValueKind.Array || chars.ValueKind != JsonValueKind.Array ||
                codes.ValueKind != JsonValueKind.Array || style.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("The virtual pad configuration has invalid fields.");

            JsonElement[] coordinateList = coords.EnumerateArray().ToArray();
            JsonElement[] labelList = chars.EnumerateArray().ToArray();
            JsonElement[] codeList = codes.EnumerateArray().ToArray();
            if (coordinateList.Length != labelList.Length || coordinateList.Length != codeList.Length)
                throw new InvalidDataException("The virtual pad button arrays have different lengths.");

            VirtualPad parsed = new()
            {
                Rate = RequiredProperty(style, "rate").GetDouble(),
                Background = ParseColor(RequiredProperty(style, "back").GetString()),
                ButtonColor = ParseColor(RequiredProperty(style, "button").GetString()),
                ActiveColor = ParseColor(RequiredProperty(style, "active").GetString()),
                TextColor = ParseColor(RequiredProperty(style, "text").GetString()),
                BorderColor = ParseColor(RequiredProperty(style, "border").GetString()),
                AvoidAD = root.TryGetProperty("avoidAD", out JsonElement avoidAd) && avoidAd.GetBoolean()
            };
            if (!double.IsFinite(parsed.Rate) || parsed.Rate <= 0)
                throw new InvalidDataException("The virtual pad height ratio is invalid.");

            for (int i = 0; i < coordinateList.Length; i++)
            {
                if (coordinateList[i].ValueKind != JsonValueKind.Array)
                    throw new InvalidDataException("A virtual pad button has invalid coordinates.");
                JsonElement[] points = coordinateList[i].EnumerateArray().ToArray();
                if (points.Length < 6 || points.Length % 2 != 0)
                    throw new InvalidDataException("A virtual pad button has invalid coordinates.");

                VirtualPadButton button = new()
                {
                    Label = labelList[i].GetString() ?? "",
                    KeyCode = codeList[i].GetInt32()
                };
                for (int j = 0; j < points.Length; j += 2)
                    button.Points.Add(new VirtualPadPoint(points[j].GetInt32(), points[j + 1].GetInt32()));
                parsed.Buttons.Add(button);
            }

            pad = parsed;
            return true;
        }

        private static int FindObjectEnd(string source, int objectStart)
        {
            int depth = 0;
            char quote = '\0';
            bool escaped = false;
            for (int i = objectStart; i < source.Length; i++)
            {
                char current = source[i];
                if (quote != '\0')
                {
                    if (escaped) escaped = false;
                    else if (current == '\\') escaped = true;
                    else if (current == quote) quote = '\0';
                    continue;
                }

                if (current is '"' or '\'')
                {
                    quote = current;
                    continue;
                }
                if (current == '{') depth++;
                else if (current == '}' && --depth == 0) return i;
            }
            return -1;
        }

        private static JsonElement RequiredProperty(JsonElement element, string name) =>
            element.TryGetProperty(name, out JsonElement value)
                ? value
                : throw new InvalidDataException($"The virtual pad configuration is missing '{name}'.");

        private static VirtualPadColor ParseColor(string value)
        {
            Match match = CssColor.Match(value ?? "");
            if (!match.Success ||
                !byte.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out byte red) ||
                !byte.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out byte green) ||
                !byte.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out byte blue) ||
                !double.TryParse(match.Groups[4].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double alpha) ||
                !double.IsFinite(alpha) || alpha < 0 || alpha > 1)
                throw new InvalidDataException("A virtual pad color is invalid.");

            return new VirtualPadColor(red, green, blue, (byte)Math.Round(alpha * 255, MidpointRounding.AwayFromZero));
        }
    }
}
