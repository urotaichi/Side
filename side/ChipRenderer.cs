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
        /// <summary>
        /// 拡張画像を描画します
        /// </summary>
        public static void DrawExtendChip(Graphics g, Rectangle rectangle, Point xdraw, Size chipsize)
        {
            // 拡張描画画像は今のところ正方形だけだからInterpolationModeは固定
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(Global.MainWnd.MainDesigner.DrawExOrig, rectangle, new Rectangle(xdraw, chipsize), GraphicsUnit.Pixel);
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
