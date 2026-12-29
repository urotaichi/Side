using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MasaoPlus
{
    internal sealed class ChipBitmapCache : IDisposable
    {
        private const int MaxEntries = 256;
        private readonly Dictionary<(Image Source, Rectangle SourceRect, Size Size, int Rotation, bool Flip, float? WaterLevel), Bitmap> entries = [];
        private readonly Dictionary<Image, bool> animatedImages = [];

        internal bool Draw(Graphics graphics, Image source, Rectangle sourceRect, Rectangle destination,
            int rotation, bool flip, float? waterLevel)
        {
            if (destination.Width <= 0 || destination.Width != destination.Height ||
                destination.Width > 256 || destination.Width % 2 != 0 ||
                rotation % 90 != 0 || (rotation != 0 && destination.Size != sourceRect.Size) ||
                graphics.InterpolationMode != InterpolationMode.NearestNeighbor ||
                graphics.PixelOffsetMode != PixelOffsetMode.Half ||
                graphics.CompositingMode != CompositingMode.SourceOver)
                return false;

            using (Matrix transform = graphics.Transform)
            {
                if (!transform.IsIdentity)
                    return false;
            }
            if (!animatedImages.TryGetValue(source, out bool animated))
            {
                animated = ImageAnimator.CanAnimate(source);
                animatedImages.Add(source, animated);
            }
            if (animated)
                return false;

            var key = (source, sourceRect, destination.Size, rotation, flip, waterLevel);
            if (!entries.TryGetValue(key, out Bitmap bitmap))
            {
                if (entries.Count >= MaxEntries)
                    Clear();

                bitmap = new Bitmap(destination.Width, destination.Height, PixelFormat.Format32bppArgb);
                try
                {
                    using Graphics cachedGraphics = Graphics.FromImage(bitmap);
                    cachedGraphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    cachedGraphics.PixelOffsetMode = PixelOffsetMode.Half;
                    cachedGraphics.TranslateTransform(destination.Width / 2, destination.Height / 2);
                    if (flip)
                        cachedGraphics.ScaleTransform(-1, 1);
                    cachedGraphics.RotateTransform(rotation);
                    Rectangle bounds = new(-destination.Width / 2, -destination.Height / 2,
                        destination.Width, destination.Height);
                    if (waterLevel.HasValue)
                        ChipRenderer.ApplyWaterTransparency(cachedGraphics, source, bounds, sourceRect.Location, sourceRect.Size, waterLevel.Value);
                    else
                        cachedGraphics.DrawImage(source, bounds, sourceRect, GraphicsUnit.Pixel);
                    entries.Add(key, bitmap);
                }
                catch
                {
                    bitmap.Dispose();
                    throw;
                }
            }
            graphics.DrawImageUnscaled(bitmap, destination.Location);
            return true;
        }

        internal void Clear()
        {
            foreach (Bitmap bitmap in entries.Values)
                bitmap.Dispose();
            entries.Clear();
            animatedImages.Clear();
        }

        public void Dispose() => Clear();
    }
}
