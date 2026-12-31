using System;
using System.Drawing;

namespace MasaoPlus
{
    public partial class GUIDesigner
    {
        private int PreviewMapValue(Point cell)
        {
            string value = StageText.GetStageChar(cell);
            int code;
            if (Global.state.Use3rdMapDataCurrently)
            {
                if (!int.TryParse(value, out code)) return 0;
            }
            else
            {
                if (string.IsNullOrEmpty(value)) return 0;
                code = value[0];
            }

            int athletic = -1;
            if (TryResolvePenChipByStageChar(value, out ChipsData chips))
                athletic = ObjectAnimationPreview.GetAthleticNumber(chips, ResolveChipData(chips));
            if (athletic is 263 or 264) return athletic == 263 ? 18 : 19;
            if (athletic is >= 1001 and <= 1249) return athletic - 1000;
            if (athletic >= 2)
                return PreviewMapBlockedAt(cell.X * 32, cell.Y * 32, true) ? 40 : 0;
            if (code is >= 49 and <= 57) return code - 48;
            if (code is >= 97 and <= 106) return code - 77;
            if (code == 91) return 15;
            if (code == 93) return 10;
            if (code is 60 or 62) return code == 60 ? 18 : 19;
            if (code == 122) return 69;
            if (code is >= 107 and <= 116 or 121)
                return objectPreviewAbility is "14" or "15" ? 0 : 40;
            return PreviewMapBlockedAt(cell.X * 32, cell.Y * 32, true) ? 40 : 0;
        }

        private void InitializeQuestionMapEffects(Point origin)
        {
            void AddEffect(Point cell, int mapValue)
            {
                if (StageText.IsOverflow(cell)) return;
                objectPreviewMapEffects[cell] = mapValue;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds, new Rectangle(cell, new Size(1, 1)));
                string value = StageText.GetStageChar(cell);
                if (PreviewMapValue(cell) != 0 && TryResolvePenChipByStageChar(value, out ChipsData chips))
                    objectPreviewBounds = Rectangle.Union(objectPreviewBounds, GetPenChipStageRect(cell, chips));
            }

            if (objectPreviewVariant == 39)
            {
                AddEffect(new Point(origin.X, origin.Y - 1), 5);
            }
            else if (objectPreviewVariant is >= 40 and <= 42)
            {
                int source = objectPreviewVariant == 42 ? 20 : 5;
                int result = objectPreviewVariant == 41 ? 20 : 9;
                for (int y = Math.Max(0, origin.Y - 10); y <= Math.Min(Global.state.GetCSSize.y - 1, origin.Y + 10); y++)
                    for (int x = Math.Max(0, origin.X - 10); x <= Math.Min(Global.state.GetCSSize.x - 1, origin.X + 10); x++)
                    {
                        Point cell = new(x, y);
                        if (PreviewMapValue(cell) == source) AddEffect(cell, result);
                    }
            }
            else
            {
                Point step = objectPreviewVariant switch
                {
                    22 or 36 => new Point(1, 0),
                    23 or 37 => new Point(-1, 0),
                    _ => new Point(0, -1)
                };
                int count = objectPreviewVariant is 22 or 23 or 24 or 34 ? 10 : 2;
                for (int i = 1; i <= count; i++)
                {
                    Point cell = new(origin.X + step.X * i, origin.Y + step.Y * i);
                    if (StageText.IsOverflow(cell) || PreviewMapValue(cell) is not (0 or 4)) break;
                    AddEffect(cell, objectPreviewVariant == 24 ? 10 : 20);
                }
            }
        }

        private bool PreviewMapBlockedAt(int x, int y, bool includeSlopes)
        {
            if (x < 0 || y < 0) return false;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return false;
            string value = StageText.GetStageChar(cell);
            int code;
            if (Global.state.Use3rdMapDataCurrently)
            {
                if (!int.TryParse(value, out code)) return false;
            }
            else
            {
                if (string.IsNullOrEmpty(value)) return false;
                code = value[0];
            }
            if (code is >= 97 and <= 106 or 121 or 122) return true;
            if (includeSlopes && code is 60 or 62) return true;
            int athletic = -1;
            if (TryResolvePenChipByStageChar(value, out ChipsData chips))
                athletic = ObjectAnimationPreview.GetAthleticNumber(chips, ResolveChipData(chips));
            if (code is 107 or 108 && athletic < 2 || code is >= 109 and <= 116)
                return !Global.state.ChipRegister.TryGetValue("tokugi", out string ability) || ability is not ("14" or "15");
            if (athletic == 1 && (code is 85 or 86 or 1001)) return true;
            if (athletic is >= 1001 and <= 1249)
                return athletic - 1000 >= (includeSlopes ? 18 : 20);
            return athletic is >= 18 and <= 20 or >= 22 and <= 24 or >= 28 and <= 43 or
                56 or 57 or 60 or 61 or >= 67 and <= 70 or >= 87 and <= 89 or >= 91 and <= 95 or
                >= 151 and <= 154 or >= 167 and <= 170 or 182 or >= 213 and <= 216 or
                >= 219 and <= 234 or 247 or 248 or >= 251 and <= 253 or 260 or 261 ||
                includeSlopes && athletic is 263 or 264;
        }

        private bool PreviewIsBlock4(string value)
        {
            if (value == (Global.state.Use3rdMapDataCurrently ? "100" : "d")) return true;
            return TryResolvePenChipByStageChar(value, out ChipsData chips) &&
                ObjectAnimationPreview.GetAthleticNumber(chips, ResolveChipData(chips)) == 1023;
        }

        private static void AdvancePlatform(ref int position, ref int velocity, int minimum, int maximum, int speed, int acceleration = 1)
        {
            if (position <= minimum) velocity = Math.Min(velocity + acceleration, speed);
            else if (position >= maximum) velocity = Math.Max(velocity - acceleration, -speed);
            position += velocity;
        }

        private bool PreviewSolidAt(int x, int y)
        {
            if (x < 0 || y < 0) return false;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return false;
            string value = StageText.GetStageChar(cell);
            int code;
            if (Global.state.Use3rdMapDataCurrently)
            {
                if (!int.TryParse(value, out code)) return false;
            }
            else
            {
                if (string.IsNullOrEmpty(value)) return false;
                code = value[0];
            }
            if (code is >= 97 and <= 106 or 122) return true;
            if (code is >= 107 and <= 116)
                return !Global.state.ChipRegister.TryGetValue("tokugi", out string ability) ||
                    ability is not ("14" or "15");
            return code == 121;
        }

        private int PreviewSlopeAt(int x, int y)
        {
            if (x < 0 || y < 0) return 0;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return 0;
            int value = PreviewMapValue(cell);
            return value is 18 or 19 ? value : 0;
        }

        private bool PreviewGroundAt(int x, int y) =>
            PreviewSolidAt(x, y) || PreviewSlopeAt(x, y) != 0;

        private bool PreviewWalkingGroundAt(int x, int y)
            => PreviewMapValueAt(x, y) >= 10;

        private int PreviewMapValueAt(int x, int y)
        {
            if (x < 0 || y < 0) return 0;
            Point cell = new(x / 32, y / 32);
            return StageText.IsOverflow(cell) ? 0 : PreviewMapValue(cell);
        }

        private bool PreviewWalkingWallAt(int x, int y, int direction)
        {
            int value = PreviewMapValueAt(x, y);
            return value >= 20 || value == 15 || value == (direction < 0 ? 18 : 19);
        }

        private static int PreviewSlopeY(int x, int y, int slope) =>
            (y >> 5) * 32 + (slope == 18 ? -(x & 31) : (x & 31) - 31);

        private bool TryPreviewSlopeLanding(int centerX, int y, int previousY, out int landingY)
        {
            int slope = PreviewSlopeAt(centerX, y + 31);
            if (slope != 0)
            {
                landingY = PreviewSlopeY(centerX, y + 31, slope);
                return y >= landingY;
            }
            if (((y + 31) >> 5) > ((previousY + 31) >> 5))
            {
                slope = PreviewSlopeAt(centerX, previousY + 31);
                if (slope != 0)
                {
                    landingY = PreviewSlopeY(centerX, ((previousY + 31) >> 5) * 32 + 31, slope);
                    return true;
                }
            }
            landingY = 0;
            return false;
        }

        private static int PreviewCurvedSlopeY(Point origin, bool up, int centerX)
        {
            int relativeX = centerX - origin.X;
            bool firstHalf = relativeX <= 127;
            int distance = firstHalf ? relativeX : 255 - relativeX;
            int height = (int)Math.Sqrt(25600 - distance * distance);
            return (up == firstHalf) ? origin.Y - 64 + height : origin.Y + 128 - height;
        }

        private int PreviewMovingSemicircleOffset(int number)
        {
            int phase = objectPreviewTicks % 80;
            int distance = (phase <= 40 ? phase : 80 - phase) * 4;
            return number == 133 ? -distance : distance - 160;
        }

        private int? PreviewCurvedSurfaceY((Point Origin, int Number) surface, int centerX)
        {
            Point origin = surface.Origin;
            if (surface.Number is >= 119 and <= 122)
                return centerX >= origin.X && centerX <= origin.X + 255
                    ? PreviewCurvedSlopeY(origin, surface.Number is 119 or 121, centerX) : null;
            if (surface.Number is 123 or 124 or 138 or 139 or 171 or 172)
            {
                int radius = surface.Number is 138 or 139 ? 80 : surface.Number is 123 or 171 ? 96 :
                    surface.Number == 172 ? 128 : 144;
                int center = origin.X + (surface.Number is 123 or 171 or 172 ? 16 : 0);
                int dx = centerX - center;
                if (Math.Abs(dx) > radius * 90 / 100) return null;
                int circleMovement = objectPreviewCurveMotion.TryGetValue(origin, out var motion) ? motion.Offset : 0;
                return origin.Y + 16 + circleMovement - (int)Math.Sqrt(radius * radius - dx * dx) - 32;
            }
            int relativeX = centerX - origin.X;
            if (relativeX < 0 || relativeX > 239) return null;
            int offset = 120 - relativeX;
            int movement = surface.Number is 133 or 134 ? PreviewMovingSemicircleOffset(surface.Number) :
                surface.Number == 136 ? -160 : 0;
            return origin.Y + movement + 144 - (int)Math.Sqrt(20736 - offset * offset) - 32;
        }

        private bool TryPreviewSurfaceLanding(int centerX, int y, int minimumOffset, int maximumOffset, out int surfaceY)
        {
            foreach (var surface in objectPreviewCurvedSlopes)
            {
                int? height = PreviewCurvedSurfaceY(surface, centerX);
                if (height.HasValue && height >= 0 &&
                    height + minimumOffset <= y && height + maximumOffset >= y)
                {
                    surfaceY = height.Value;
                    return true;
                }
            }
            surfaceY = 0;
            return false;
        }

        private bool PreviewWallAt(int x, int y)
        {
            if (PreviewSolidAt(x, y) || PreviewSlopeAt(x, y) != 0) return true;
            if (x < 0 || y < 0) return false;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return false;
            string value = StageText.GetStageChar(cell);
            int code;
            if (Global.state.Use3rdMapDataCurrently)
                return int.TryParse(value, out code) && code == 91;
            return value == "[";
        }

        private bool PreviewMizutaroHasFloorAt(int x, int y)
        {
            if (PreviewWallAt(x, y)) return true;
            if (x < 0 || y < 0) return false;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return false;
            string value = StageText.GetStageChar(cell);
            return Global.state.Use3rdMapDataCurrently ? value == "93" : value == "]";
        }

        private static void AdvanceSwing(ref int angle, ref int velocity, int center, int limit, int maximumVelocity)
        {
            if (angle > center + limit) velocity = Math.Max(velocity - 2, -maximumVelocity);
            else if (angle < center - limit) velocity = Math.Min(velocity + 2, maximumVelocity);
            angle += velocity > 0 ? (velocity + 5) / 10 : (velocity - 5) / 10;
        }

        private void StopObjectPreview()
        {
            bool redraw = ObjectPreviewIsCurrent && ForeLayerBmp != null;
            objectPreviewTimer.Stop();
            objectPreviewLastTimestamp = 0;
            objectPreviewElapsedMilliseconds = 0;
            objectPreviewKind = ObjectAnimationPreview.Kind.None;
            objectPreviewProject = null;
            originalBossSimulation = null;
            originalBossFrame = null;
            originalBossShots.Clear();
            foreach (Image image in originalBossImages.Values) image.Dispose();
            originalBossImages.Clear();
            if (!redraw) return;
            if (Global.state.EditingForeground)
            {
                AddDirtyStageRect(objectPreviewBounds);
                if (!StageText.IsOverflow(objectPreviewPoint))
                    AddDirtyCell(objectPreviewPoint, objectPreviewCell, StageText.GetStageChar(objectPreviewPoint));
                FlushDirtyRegion();
            }
            else
            {
                UpdateForegroundBuffer();
                if (CurrentProjectData.UseLayer && Global.state.TransparentUnactiveLayer)
                    HalfTransparentBitmap2(ForeLayerBmp);
                Refresh();
            }
        }

    }
}
