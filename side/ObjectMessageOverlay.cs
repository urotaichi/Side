using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace MasaoPlus
{
    internal sealed class ObjectMessageOverlay
    {
        private readonly bool shop;
        private readonly bool grenadeShop;
        private readonly bool giver;
        private readonly bool fireSelector;
        private readonly bool map;
        private readonly bool legacy;
        private readonly bool worldPerson;
        private readonly bool worldGuide;
        private readonly bool keyPerson;
        private readonly int portraitX;
        private readonly string name;
        private readonly string[] lines;
        private readonly string[] closedLines;
        private readonly string[] messages;
        private readonly (string Name, int Price)[] items;
        private readonly string[] giftItems;
        private readonly string[][] guideLines;
        private readonly string[] guideMenu;
        private readonly Color background;
        private readonly Color border;
        private readonly Color nameColor;
        private readonly Color textColor;
        private readonly string fontName;

        internal ObjectMessageOverlay(ConfigParam[] parameters, int kind, bool legacy, bool map)
        {
            string Get(string key, string fallback = "") =>
                parameters.FirstOrDefault(p => p.Name == key).Value ?? fallback;
            Color GetColor(string key, string fallback)
            {
                var value = new Colors(legacy ? fallback : Get("message_" + key + "_@", fallback));
                return Color.FromArgb(Math.Clamp(value.r, 0, 255), Math.Clamp(value.g, 0, 255), Math.Clamp(value.b, 0, 255));
            }
            string[] GetLines(string key) => Get(key).Split(["\r\n", "\n", "\r"], StringSplitOptions.None)
                .Take(3).Where(line => !IsZero(line)).ToArray();

            shop = kind == 5;
            grenadeShop = kind == 6;
            fireSelector = kind == 9;
            giver = kind is 7 or 8 or 9;
            this.map = map;
            this.legacy = legacy;
            worldPerson = map && kind is 10 or 11;
            worldGuide = map && kind == 12;
            keyPerson = kind is 13 or 14;
            string keyPrefix = $"serifu_key{kind - 12}_on";
            portraitX = map ? kind switch { 10 => 0, 11 => 64, 5 => 128, 12 => 192, _ => -1 } : -1;
            name = Get(keyPerson ? keyPrefix + "_name" : shop ? "shop_name" : grenadeShop ? "serifu_grenade_shop_name" :
                worldGuide ? "setumei_name" :
                worldPerson ? kind == 10 ? "mes1_name" : "mes2_name" :
                fireSelector ? "fs_name" : giver ? kind == 7 ? "mes1_name" : "mes2_name" : $"hitokoto{kind}_name");
            lines = GetLines(keyPerson ? keyPrefix : shop ? "serifu5" : grenadeShop ? "serifu_grenade_shop" :
                worldPerson ? kind == 10 ? "serifu1" : "serifu3" :
                fireSelector ? "serifu7" : giver ? kind == 7 ? "serifu1" : "serifu3" : $"hitokoto{kind}");
            closedLines = GetLines(keyPerson ? keyPrefix + "-8" : worldPerson ? kind == 10 ? "serifu2" : "serifu4" :
                giver ? kind == 7 ? "serifu2" : "serifu4" : "serifu8");
            messages = keyPerson
                ? Enumerable.Range(4, 4).Select(i => Get($"{keyPrefix}-{i}")).ToArray()
                : fireSelector
                ? [Get("fs_serifu1"), "", "", "", Get("fs_serifu2")]
                : grenadeShop
                ? Enumerable.Range(4, 3).Select(i => Get($"serifu_grenade_shop-{i}")).ToArray()
                : Enumerable.Range(1, 6).Select(i => Get($"shop_serifu{i}")).ToArray();
            items = Enumerable.Range(1, 9)
                .Select(i => (Name: Get($"shop_item_name{i}"),
                    Price: int.TryParse(Get($"shop_item_teika{i}"), out int price) ? price : 0))
                .Where(item => item.Price > 0).ToArray();
            giftItems = fireSelector
                ? [Get("fs_item_name1"), Get("fs_item_name2"), Get("fs_item_name3")]
                : giver
                ? kind == 7 ? [Get("shop_item_name4"), Get("shop_item_name3")]
                    : [Get("shop_item_name1"), Get("shop_item_name2")]
                : [];
            guideLines = worldGuide ? Enumerable.Range(9, 4).Select(i => GetLines($"serifu{i}")).ToArray() : [];
            guideMenu = worldGuide ? Enumerable.Range(1, 4).Select(i => Get($"setumei_menu{i}")).ToArray() : [];
            background = GetColor("back", "0,0,0");
            border = GetColor("border", "255,255,255");
            nameColor = GetColor("name", "0,255,255");
            textColor = GetColor("text", "255,255,255");
            fontName = legacy ? "Arial" : FindFont(Get("font_message", "Arial"));
        }

        private static bool IsZero(string line)
        {
            Match match = Regex.Match(line, @"^\s*[+-]?(?:0[xX][0-9a-fA-F]+|[0-9]+)");
            if (!match.Success) return false;
            string number = match.Value.Trim().TrimStart('+', '-');
            if (number.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) number = number[2..];
            return number.All(c => c == '0');
        }

        private static string FindFont(string fontList)
        {
            using var fonts = new InstalledFontCollection();
            foreach (string value in fontList.Split(','))
            {
                string candidate = value.Trim().Trim('\'', '"');
                candidate = candidate.ToLowerInvariant() switch
                {
                    "monospace" => "Consolas",
                    "sans-serif" => "Arial",
                    "serif" => "Times New Roman",
                    "system-ui" => "Segoe UI",
                    "cursive" => "Comic Sans MS",
                    "fantasy" => "Impact",
                    _ => candidate
                };
                if (fonts.Families.Any(f => string.Equals(f.Name, candidate, StringComparison.OrdinalIgnoreCase)))
                    return candidate;
            }
            return "Arial";
        }

        private int SceneCount => map ? 6 : 5;
        internal int PageCount => keyPerson ? 4 : worldGuide ? 5 : worldPerson ? 2 : grenadeShop ? 4 : giver ? 5 : shop ? SceneCount * Math.Max(1, items.Length) : 1;
        internal bool ArrowVisible { get; set; } = true;

        internal static bool IsArrowVisible(long elapsedMilliseconds, int frameInterval) =>
            elapsedMilliseconds % 2000 / frameInterval % 7 < 4;

        internal Size GetSize(int page)
        {
            Size size = GetWindowSize(page);
            if (portraitX < 0) return size;
            if (worldGuide && page > 0)
                return page == 1 ? new Size(272, 198) :
                    new Size(352, Math.Max(198, (legacy ? 149 : 139) + size.Height));
            if (shop && items.Length > 0)
            {
                int scene = page % SceneCount;
                int menuHeight = GetWindowSize(page - scene + 1).Height;
                int menuY = legacy ? 34 : 24;
                if (scene == 1) return new Size(360, Math.Max(96, menuY + menuHeight));
                if (scene is >= 2 and <= 4)
                    return new Size(432, Math.Max(menuY + menuHeight, scene == 2 ? 184 : legacy ? 238 : 228));
            }
            return new Size(Math.Max(size.Width, worldPerson || worldGuide ? 272 : 216), size.Height + 108);
        }

        private Size GetWindowSize(int page)
        {
            if (keyPerson)
                return page switch
                {
                    0 => new Size(272, 44 + lines.Length * 14),
                    1 => new Size(228, 72),
                    2 => new Size(216, 40),
                    _ => new Size(252, 44 + closedLines.Length * 14)
                };
            if (worldGuide)
                return page == 1 ? new Size(224, 90) :
                    new Size(272, 44 + guideLines[page == 0 ? 0 : page - 1].Length * 14);
            if (worldPerson) return new Size(272, 44 + (page == 0 ? lines.Length : closedLines.Length) * 14);
            if (grenadeShop)
                return page switch
                {
                    0 => new Size(272, 44 + lines.Length * 14),
                    1 => new Size(144, 30 + 10 * 14),
                    _ => new Size(224, 40)
                };
            if (giver)
                return page switch
                {
                    0 => new Size(272, 44 + lines.Length * 14),
                    1 => fireSelector ? new Size(240, 90) : new Size(160, 76),
                    4 when !fireSelector => new Size(272, 44 + closedLines.Length * 14),
                    _ => new Size(236, 40)
                };
            int scene = shop ? page % SceneCount : -1;
            return scene switch
            {
                -1 => new Size(224, 30 + lines.Length * 14),
                0 => new Size(map ? 216 : 224, 44 + lines.Length * 14),
                1 when items.Length == 0 => new Size(216, 58),
                1 => new Size(184, 30 + items.Length * 14),
                2 => new Size(236, 76),
                5 => new Size(216, 44 + closedLines.Length * 14),
                _ => new Size(236, 40)
            };
        }

        internal void Draw(Graphics graphics, PointF location, float scale, int page, Image pattern)
        {
            if (portraitX < 0)
            {
                DrawWindow(graphics, location, scale, page, pattern);
                return;
            }
            var state = graphics.Save();
            try
            {
                graphics.TranslateTransform(location.X, location.Y);
                graphics.ScaleTransform(scale, scale);
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                int scene = shop ? page % SceneCount : -1;
                bool menu = shop && items.Length > 0 && scene is >= 1 and <= 4;
                int faceX = menu && scene >= 2 ? 72 : 0;
                int portraitWidth = worldPerson || worldGuide ? 272 : 216;
                using (var frame = new SolidBrush(border))
                    graphics.FillRectangle(frame, faceX, 0, portraitWidth, 96);
                using (var fill = new SolidBrush(background))
                    graphics.FillRectangle(fill, faceX + 2, 2, portraitWidth - 4, 92);
                if (pattern != null && pattern.Width >= portraitX + 64 && pattern.Height >= 800)
                    graphics.DrawImage(pattern, new Rectangle(faceX + (portraitWidth - 64) / 2, 16, 64, 64),
                        new Rectangle(portraitX, 736, 64, 64), GraphicsUnit.Pixel);
                if (worldGuide && page > 0)
                {
                    DrawWindow(graphics, new PointF(0, 108), 1, 1, pattern, page > 1 ? page - 2 : 0, page == 1);
                    if (page > 1)
                        DrawWindow(graphics, new PointF(80, legacy ? 149 : 139), 1, page, pattern);
                }
                else if (menu)
                {
                    int basePage = page - scene;
                    DrawWindow(graphics, new PointF(faceX + 176, legacy ? 34 : 24), 1, basePage + 1, pattern, active: scene == 1);
                    if (scene >= 2)
                        DrawWindow(graphics, new PointF(0, 108), 1, basePage + 2, pattern, active: scene == 2);
                    if (scene >= 3)
                        DrawWindow(graphics, new PointF(0, legacy ? 198 : 188), 1, page, pattern);
                }
                else DrawWindow(graphics, new PointF(0, 108), 1, page, pattern);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private void DrawWindow(Graphics graphics, PointF location, float scale, int page, Image pattern,
            int selectedGuideItem = 0, bool active = true)
        {
            var state = graphics.Save();
            try
            {
                graphics.TranslateTransform(location.X, location.Y);
                graphics.ScaleTransform(scale, scale);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                using var font = new Font(fontName, 12, FontStyle.Regular, GraphicsUnit.Pixel);
                using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
                float ascent = font.Size * font.FontFamily.GetCellAscent(font.Style) / font.FontFamily.GetEmHeight(font.Style);
                void Text(string value, int x, int baseline, Color color)
                {
                    using var brush = new SolidBrush(color);
                    graphics.DrawString(value, font, brush, x, baseline - ascent, format);
                }
                void Arrow(int x, int y, int index)
                {
                    if ((!active || ArrowVisible) && pattern != null && pattern.Width >= 64 && pattern.Height >= 672)
                        graphics.DrawImage(pattern, new Rectangle(x, y, 32, 32),
                            new Rectangle((index - 200) * 32, 640, 32, 32), GraphicsUnit.Pixel);
                }
                Size size = GetWindowSize(page);
                using (var frame = new SolidBrush(border))
                    graphics.FillRectangle(frame, 0, 0, size.Width, size.Height);
                using (var fill = new SolidBrush(background))
                    graphics.FillRectangle(fill, 2, 2, size.Width - 4, size.Height - 4);

                if (keyPerson)
                {
                    if (page is 0 or 3)
                    {
                        string[] currentLines = page == 0 ? lines : closedLines;
                        Text(name, 6, 18, nameColor);
                        for (int i = 0; i < currentLines.Length; i++)
                            Text(currentLines[i], 6, 36 + i * 14, textColor);
                        Arrow((size.Width - 14) / 2, 26 + currentLines.Length * 14, 201);
                    }
                    else if (page == 1)
                    {
                        Text(messages[0], 24, 18, textColor);
                        Text(messages[1], 24, 36, textColor);
                        Text(messages[2], 24, 50, textColor);
                        Arrow(6, 24, 200);
                    }
                    else
                    {
                        Text(messages[3], 6, 18, textColor);
                        Arrow((size.Width - 14) / 2, 22, 201);
                    }
                    return;
                }
                if (worldGuide)
                {
                    if (page == 1)
                    {
                        Text(name, 24, 18, nameColor);
                        Text(guideMenu[0], 24, 36, textColor);
                        for (int i = 0; i < 3; i++)
                            Text(guideMenu[i + 1], 24, 54 + i * 14, textColor);
                        Arrow(6, 42 + selectedGuideItem * 14, 200);
                    }
                    else
                    {
                        string[] currentLines = guideLines[page == 0 ? 0 : page - 1];
                        Text(name, 6, 18, nameColor);
                        for (int i = 0; i < currentLines.Length; i++)
                            Text(currentLines[i], 6, 36 + i * 14, textColor);
                        Arrow((size.Width - 14) / 2, 26 + currentLines.Length * 14, 201);
                    }
                    return;
                }
                if (worldPerson)
                {
                    string[] currentLines = page == 0 ? lines : closedLines;
                    Text(name, 6, 18, nameColor);
                    for (int i = 0; i < currentLines.Length; i++)
                        Text(currentLines[i], 6, 36 + i * 14, textColor);
                    Arrow((size.Width - 14) / 2, 26 + currentLines.Length * 14, 201);
                    return;
                }
                if (grenadeShop)
                {
                    if (page == 0)
                    {
                        Text(name, 6, 18, nameColor);
                        for (int i = 0; i < lines.Length; i++)
                            Text(lines[i], 6, 36 + i * 14, textColor);
                        Arrow((size.Width - 14) / 2, 26 + lines.Length * 14, 201);
                    }
                    else if (page == 1)
                    {
                        Text(messages[0], 24, 18, textColor);
                        for (int i = 0; i < 10; i++)
                            Text(i == 9 ? "\uff11\uff10" : ((char)('\uff11' + i)).ToString(),
                                24, 36 + i * 14, textColor);
                        Arrow(6, 24, 200);
                    }
                    else
                    {
                        Text(messages[page - 1], 6, 18, textColor);
                        Arrow((size.Width - 14) / 2, 22, 201);
                    }
                    return;
                }
                if (giver)
                {
                    if (page == 0 || page == 4 && !fireSelector)
                    {
                        string[] currentLines = page == 0 ? lines : closedLines;
                        Text(name, 6, 18, nameColor);
                        for (int i = 0; i < currentLines.Length; i++)
                            Text(currentLines[i], 6, 36 + i * 14, textColor);
                        Arrow((size.Width - 14) / 2, 26 + currentLines.Length * 14, 201);
                    }
                    else if (page == 1)
                    {
                        Text(name, 24, 18, nameColor);
                        Text(messages[0], 24, 36, textColor);
                        Text(giftItems[0], 24, 54, textColor);
                        Text(giftItems[1], 24, 68, textColor);
                        if (fireSelector) Text(giftItems[2], 24, 82, textColor);
                        Arrow(6, 42, 200);
                    }
                    else
                    {
                        Text(giftItems[page - 2] + messages[4], 6, 18, textColor);
                        Arrow((size.Width - 14) / 2, 22, 201);
                    }
                    return;
                }

                int scene = shop ? page % SceneCount : -1;
                if (scene is -1 or 0 or 5)
                {
                    string[] currentLines = scene == 5 ? closedLines : lines;
                    Text(name, 6, 18, nameColor);
                    for (int i = 0; i < currentLines.Length; i++)
                        Text(currentLines[i], 6, 36 + i * 14, textColor);
                    if (shop) Arrow((size.Width - 14) / 2, 26 + currentLines.Length * 14, 201);
                    return;
                }
                var selected = items.Length == 0 ? ("", 0) : items[(page / SceneCount) % items.Length];
                if (scene == 1)
                {
                    if (items.Length == 0)
                    {
                        Text("Error", 6, 18, Color.Red);
                        Text("Please set any item on shop menu.", 6, 36, textColor);
                        Arrow((size.Width - 14) / 2, 40, 201);
                        return;
                    }
                    Text(messages[0], 24, 18, textColor);
                    for (int i = 0; i < items.Length; i++)
                    {
                        Text(items[i].Name, 24, 36 + i * 14, textColor);
                        Text(items[i].Price.ToString(CultureInfo.InvariantCulture), 140, 36 + i * 14, textColor);
                    }
                    Arrow(6, 24 + (page / SceneCount % items.Length) * 14, 200);
                }
                else if (scene == 2)
                {
                    Text(name, 24, 18, nameColor);
                    Text(selected.Item1 + messages[1], 24, 36, textColor);
                    Text(messages[2], 24, 54, textColor);
                    Text(messages[3], 24, 68, textColor);
                    Arrow(6, 42, 200);
                }
                else
                {
                    Text(scene == 3 ? selected.Item1 + messages[4] : messages[5], 6, 18, textColor);
                    Arrow((size.Width - 14) / 2, 22, 201);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }
    }
}
