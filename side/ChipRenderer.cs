using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace MasaoPlus
{
    /// <summary>
    /// チップの描画に関するユーティリティクラス
    /// </summary>
    public static class ChipRenderer
    {
        public static ChipData GetSwitchPreview(ChipData chip, ChipsData chips, bool switchOn)
        {
            int number;
            if (chips.relation is "Dossunsun" or "Fire1" or "Fire2" or "VMovFloor" or "HMovFloor" or "DMovFloor" or "dokan1" or "dokan2" or "dokan3" or "dokan4" or "coin1" or "coin3")
            {
                if (!int.TryParse(chip.value, out number)) return chip;
            }
            else if (int.TryParse(chips.code, out number) && number >= 1000 && number < 2000)
            {
                number -= 1000;
            }
            else return chip;

            switch (number)
            {
                case 191 or 192 or 211 or 212 or 217 or 218:
                    chip.pattern = new Point(switchOn ? 64 : 32, 32);
                    break;
                case 193 or 194:
                    chip.previewHidden = switchOn == (number == 193);
                    if (number == 194) chip.pattern = new Point(128, 672);
                    break;
                case 195 or 196:
                    chip.pattern = switchOn == (number == 195) ? new Point(96, 64) : new Point(160, 0);
                    break;
                case 197 or 199 or 201 or 203 or 235 or 256:
                    chip.previewHidden = switchOn;
                    if (number is 201 or 203) chip.pattern = new Point(0, 384);
                    break;
                case 198 or 200 or 202 or 204 or 236 or 257:
                    chip.previewHidden = !switchOn;
                    if (number is 202 or 204) chip.pattern = new Point(0, 384);
                    break;
            }
            if (switchOn)
            {
                chip.previewOffset = number switch
                {
                    205 => new Point(0, -128),
                    206 => new Point(0, 128),
                    207 => new Point(128, 0),
                    208 => new Point(-128, 0),
                    209 => new Point(0, -192),
                    210 => new Point(192, 0),
                    _ => default
                };
            }
            if (switchOn && number is >= 219 and <= 234)
            {
                chip.description = number switch
                {
                    219 or 225 or 227 or 229 => "左から",
                    220 or 226 or 228 or 230 => "右から",
                    221 or 222 or 233 or 234 => "上から",
                    _ => "下から"
                };
            }
            else if (switchOn && number is >= 237 and <= 244)
            {
                chip.description = number switch
                {
                    237 or 239 or 242 => "ＯＮで右",
                    238 or 240 or 244 => "ＯＮで左",
                    _ => "ＯＮで上から"
                };
            }
            return chip;
        }

        /// <summary>
        /// 拡張画像を描画します
        /// </summary>
        public static void DrawExtendChip(Graphics g, Rectangle rectangle, ChipData chip, Size chipsize, bool foreground, bool water)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            var designer = Global.MainWnd.MainDesigner;
            Rectangle? source = GetPatternExtensionSource(chip, chipsize, foreground, water);
            if (source.HasValue && designer.DrawPatternExtensions != null)
                g.DrawImage(designer.DrawPatternExtensions, rectangle, source.Value, GraphicsUnit.Pixel);
            else
                g.DrawImage(designer.DrawExOrig, rectangle, new Rectangle(chip.xdraw, chipsize), GraphicsUnit.Pixel);
        }

        public static Rectangle? GetPatternExtensionSource(ChipData chip, Size chipsize, bool foreground, bool water)
        {
            if (!foreground || chipsize != new Size(32, 32)) return null;
            if (chip.xdbackgrnd && chip.xdraw == new Point(160, 0)) return new Rectangle(0, 0, 32, 32);
            if (chip.xdbackgrnd && chip.xdraw == new Point(192, 0)) return new Rectangle(32, 0, 32, 32);
            if (water && !chip.xdbackgrnd && chip.xdraw == new Point(224, 0)) return new Rectangle(64, 0, 32, 32);
            return null;
        }

        public static Bitmap CreatePatternExtensions(Image pattern, Image extension, Size chipsize)
        {
            if (chipsize != new Size(32, 32) || pattern.Width < 160 || pattern.Height < 160 ||
                extension.Width < 256 || extension.Height < 32)
                return null;

            using var patternBitmap = new Bitmap(pattern);
            using var extensionBitmap = new Bitmap(extension);
            using var marker = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
            var result = new Bitmap(96, 32, PixelFormat.Format32bppArgb);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color item = patternBitmap.GetPixel(32 + x, 128 + y);
                    result.SetPixel(x, y, item);
                    result.SetPixel(32 + x, y, item);
                    // ３枚表示と通常表示の差分だけをマークとして重ねる。
                    if (extensionBitmap.GetPixel(160 + x, y).ToArgb() != extensionBitmap.GetPixel(192 + x, y).ToArgb())
                        marker.SetPixel(x, y, extensionBitmap.GetPixel(192 + x, y));
                    if (x + y >= 31)
                        result.SetPixel(64 + x, y, patternBitmap.GetPixel(128 + x, y));
                }
            }
            using (Graphics graphics = Graphics.FromImage(result))
            {
                graphics.SetClip(new Rectangle(32, 0, 32, 32));
                graphics.DrawImageUnscaled(marker, 32, 0);
            }
            return result;
        }

        /// <summary>
        /// 水チップの透明度を適用して描画します
        /// </summary>
        public static void ApplyWaterTransparency(Graphics g, Image chipImage, Rectangle destRect, Point srcPoint, Size srcSize, float waterLevel)
        {
            var colorMatrix = new ColorMatrix
            {
                Matrix00 = 1f,
                Matrix11 = 1f,
                Matrix22 = 1f,
                Matrix33 = waterLevel / 255f,
                Matrix44 = 1f
            };
            using var imageAttributes = new ImageAttributes();
            imageAttributes.SetColorMatrix(colorMatrix);
            g.DrawImage(chipImage, destRect, srcPoint.X, srcPoint.Y, srcSize.Width, srcSize.Height,
                        GraphicsUnit.Pixel, imageAttributes);
        }

        /// <summary>
        /// 水の透明設定が有効かどうかを確認し、透明度値を取得します
        /// </summary>
        public static bool ShouldApplyWaterTransparency(out float waterLevel)
        {
            waterLevel = 1.0f;
            return Global.state.ChipRegister.TryGetValue("water_clear_switch", out string water_clear_switch) &&
                   bool.Parse(water_clear_switch) == false &&
                   Global.state.ChipRegister.TryGetValue("water_clear_level", out string value) &&
                   float.TryParse(value, out waterLevel);
        }

        /// <summary>
        /// アスレチックチップかどうか判定します
        /// </summary>
        public static bool IsAthleticChip(string chipName)
        {
            return chipName switch
            {
                "一方通行" => true,
                "左右へ押せるドッスンスンのゴール" => true,
                "シーソー" => true,
                "ブランコ" => true,
                "スウィングバー" => true,
                "動くＴ字型" => true,
                "ロープ" => true,
                "長いロープ" => true,
                "ゆれる棒" => true,
                "人間大砲" => true,
                "曲線による上り坂" => true,
                "曲線による下り坂" => true,
                "乗れる円" => true,
                "跳ねる円" => true,
                "円" => true,
                "半円" => true,
                "ファイヤーバー" => true,
                "ファイヤーバー2本" => true,
                "ファイヤーバー3本　左回り" => true,
                "ファイヤーバー3本　右回り" => true,
                "スウィングファイヤーバー" => true,
                "人口太陽" => true,
                "ファイヤーリング" => true,
                "ファイヤーウォール" => true,
                "スイッチ式ファイヤーバー" => true,
                "スイッチ式動くＴ字型" => true,
                "スイッチ式速く動くＴ字型" => true,
                _ => false
            };
        }

        /// <summary>
        /// オリジナルボスの拡張描画のポイントを取得します
        /// </summary>
        public static Point GetOribossExtensionPoint(int oribossUgoki)
        {
            return oribossUgoki switch
            {
                1 => new Point(352, 256),
                2 => new Point(96, 0),
                3 => new Point(64, 0),
                4 => new Point(256, 0),
                5 => new Point(288, 0),
                6 => new Point(288, 448),
                7 => new Point(320, 448),
                8 => new Point(32, 32),
                9 => new Point(96, 0),
                10 => new Point(0, 32),
                11 => new Point(64, 0),
                12 => new Point(96, 32),
                13 => new Point(64, 0),
                14 => new Point(352, 448),
                15 => new Point(416, 448),
                16 => new Point(288, 448),
                17 => new Point(320, 448),
                18 => new Point(96, 0),
                19 => new Point(96, 0),
                20 => new Point(256, 0),
                21 => new Point(256, 0),
                22 => new Point(352, 448),
                23 => new Point(384, 448),
                24 => new Point(32, 32),
                25 => new Point(32, 32),
                26 => new Point(32, 128),
                27 => new Point(32, 128),
                _ => default,
            };
        }

        /// <summary>
        /// オリジナルボスの動作説明を取得します
        /// </summary>
        public static string GetOribossMovementDescription(int oribossUgoki)
        {
            return oribossUgoki switch
            {
                1 => CoreText.Get("Core119"),
                2 => CoreText.Get("Core120"),
                3 => CoreText.Get("Core121"),
                4 => CoreText.Get("Core122"),
                5 => CoreText.Get("Core123"),
                6 => CoreText.Get("Core124"),
                7 => CoreText.Get("Core125"),
                8 => CoreText.Get("Core126"),
                9 => CoreText.Get("Core127"),
                10 => CoreText.Get("Core128"),
                11 => CoreText.Get("Core129"),
                12 => CoreText.Get("Core130"),
                13 => CoreText.Get("Core131"),
                14 => CoreText.Get("Core132"),
                15 => CoreText.Get("Core133"),
                16 => CoreText.Get("Core134"),
                17 => CoreText.Get("Core135"),
                18 => CoreText.Get("Core136"),
                19 => CoreText.Get("Core137"),
                20 => CoreText.Get("Core138"),
                21 => CoreText.Get("Core139"),
                22 => CoreText.Get("Core140"),
                23 => CoreText.Get("Core141"),
                24 => CoreText.Get("Core142"),
                25 => CoreText.Get("Core143"),
                26 => CoreText.Get("Core144"),
                27 => CoreText.Get("Core145"),
                _ => "",
            };
        }

        public static void DrawIdColorMark(Graphics g, Point location, string idColor, Control control)
        {
            if (idColor == null) return;

            GraphicsState transState = g.Save();
            g.TranslateTransform(location.X, location.Y);
            Color col = ColorTranslator.FromHtml(idColor);
            using (Brush brush = new SolidBrush(Color.FromArgb(240, col)))
            {
                g.FillRectangle(brush, new Rectangle(new Point(0, 0), control.LogicalToDeviceUnits(new Size(10, 5))));
            }
            g.Restore(transState);
        }
    }
}
