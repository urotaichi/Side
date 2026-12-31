using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MasaoPlus
{
    public partial class GUIDesigner
    {
        private void DrawSenkuuzaPreview(Graphics g, Point p)
        {
            bool rotate = objectPreviewKind >= ObjectAnimationPreview.Kind.BossSenkuuzaRotate;
            bool active = objectPreviewSwitchState is >= 5 and <= 25 or 30;
            GraphicsState state = g.Save();
            TranslateTransform(g, p.X * 32 + 16 + objectPreviewX, p.Y * 32 + objectPreviewY);
            if (active && rotate) g.RotateTransform(objectPreviewAngle);
            if (objectPreviewSwitchState == 30) g.ScaleTransform(-1, 1);
            g.DrawImage(DrawChipOrig,
                new Rectangle(LogicalToDeviceUnits(-32), LogicalToDeviceUnits(-32), LogicalToDeviceUnits(64), LogicalToDeviceUnits(64)),
                new Rectangle(256, 736, 64, 64), GraphicsUnit.Pixel);
            g.Restore(state);
            if (active && !rotate)
            {
                using Pen pen = new(Color.White, LogicalToDeviceUnits(1));
                for (int direction = -1; direction <= 1; direction += 2)
                {
                    Point[] polygon = new Point[6];
                    for (int i = 0; i < polygon.Length; i++)
                    {
                        double angle = (direction * objectPreviewAngle + i * 60) * Math.PI / 180;
                        polygon[i] = new Point(
                            LogicalToDeviceUnits(p.X * 32 + 16 + objectPreviewX + (int)Math.Floor(Math.Cos(angle) * 50)),
                            LogicalToDeviceUnits(p.Y * 32 + objectPreviewY + (int)Math.Floor(Math.Sin(angle) * 50)));
                    }
                    g.DrawPolygon(pen, polygon);
                }
            }
        }
        private bool StartOriginalBossSimulation(Point point)
        {
            try
            {
                var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (ConfigParam parameter in Global.cpd.project.Config.Configurations)
                    if (!string.IsNullOrEmpty(parameter.Name)) parameters[parameter.Name] = parameter.Value;
                for (int i = 1; i <= 4; i++) parameters[$"ximage{i}_view_x"] = "0";
                for (int i = 1; i <= 8; i++) parameters[$"x_backimage{i}_view_x"] = "0";
                foreach (string key in new[] { "filename_oriboss_left1", "filename_oriboss_left2",
                    "filename_oriboss_right1", "filename_oriboss_right2",
                    "filename_oriboss_tubure_left", "filename_oriboss_tubure_right" })
                {
                    if (!parameters.TryGetValue(key, out string filename) || string.IsNullOrEmpty(filename) ||
                        originalBossImages.ContainsKey(filename)) continue;
                    originalBossImages.Add(filename, LoadImageFromFile(Path.Combine(Global.cpd.where, filename)));
                }
                bool largeScreen = parameters.TryGetValue("mcs_screen_size", out string screen) && screen == "1";
                originalBossSimulation = new OriginalBossSimulation(parameters,
                    new Point((point.X + 1) * 32, (point.Y + 10) * 32),
                    new Point(objectPreviewPlayerX + 32, objectPreviewPlayerY + 320),
                    new Size(Global.state.GetCSSize.x, Global.state.GetCSSize.y),
                    largeScreen ? new Size(640, 480) : new Size(512, 320));
                originalBossFrame = null;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or Jint.JintException or TimeoutException)
            {
                System.Diagnostics.Trace.TraceError("Original boss preview could not start: {0}", ex);
                MessageBox.Show(this, ex.Message, "オリジナルボスのプレビュー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void AdvanceOriginalBossShots(OriginalBossSimulation.Shot[] spawned)
        {
            for (int i = originalBossShots.Count - 1; i >= 0; i--)
            {
                OriginalBossShot shot = originalBossShots[i];
                shot.Age++;
                if (shot.Method == 2)
                {
                    var enemy = (Position: new Point((int)shot.X - objectPreviewPoint.X * 32, (int)shot.Y - objectPreviewPoint.Y * 32),
                        Velocity: new Point((int)shot.VelocityX, (int)shot.VelocityY),
                        shot.Landed, shot.Wait, shot.Falling);
                    bool alive = AdvancePreviewThrownEnemy(ref enemy, shot.Code == 650, shot.Code == 450);
                    shot.X = objectPreviewPoint.X * 32 + enemy.Position.X;
                    shot.Y = objectPreviewPoint.Y * 32 + enemy.Position.Y;
                    shot.VelocityX = enemy.Velocity.X;
                    shot.VelocityY = enemy.Velocity.Y;
                    shot.Landed = enemy.Landed;
                    shot.Wait = enemy.Wait;
                    shot.Falling = enemy.Falling;
                    if (!alive) originalBossShots.RemoveAt(i);
                    continue;
                }
                if (shot.Blast)
                {
                    if (shot.Age >= (shot.Code is 600 or 605 or 606 ? 9 : 10)) originalBossShots.RemoveAt(i);
                    continue;
                }
                if (shot.Code is 75 or 77)
                {
                    if (shot.Age >= 15)
                    {
                        int next = Math.Max(-32, shot.BeamTip - 18);
                        if (next >= 0 && PreviewMapValueAt(next, (int)shot.Y + 15) >= 20)
                            next = (next / 32 + 1) * 32;
                        shot.BeamTip = next;
                        if (shot.Age >= 47)
                        {
                            shot.BeamEnd -= 18;
                            if (shot.BeamEnd <= shot.BeamTip + 16) originalBossShots.RemoveAt(i);
                        }
                    }
                    continue;
                }
                if (shot.Code == 90 && shot.Age == 11)
                {
                    float dx = objectPreviewPlayerX - shot.X, dy = objectPreviewPlayerY - shot.Y;
                    float distance = MathF.Floor(MathF.Sqrt(dx * dx + dy * dy));
                    shot.VelocityX = distance < 32 ? -14 : 14 * dx / distance;
                    shot.VelocityY = distance < 32 ? 0 : 14 * dy / distance;
                    shot.VelocityX = MathF.Truncate(shot.VelocityX);
                    shot.VelocityY = MathF.Truncate(shot.VelocityY);
                }
                if (shot.Code is 600 or 605 or 606)
                {
                    shot.VelocityX += shot.VelocityX > 0 ? -2 : shot.VelocityX < 0 ? 2 : 0;
                    shot.VelocityY = Math.Min(shot.VelocityY + 8, 200);
                    shot.X += (int)shot.VelocityX / 10;
                    shot.Y += (int)shot.VelocityY / 10;
                    int collisionY = (int)shot.Y + 15;
                    if (PreviewMapValueAt((int)shot.X + 15, collisionY) >= 20)
                    {
                        shot.Y = collisionY / 32 * 32 - 16;
                        shot.Blast = true;
                        shot.Age = 0;
                        continue;
                    }
                }
                else if (shot.Code is 200 or 205 or 400 or 405 or 800)
                    shot.VelocityY = Math.Min(shot.VelocityY + (shot.Code is 400 or 405 ? 2.5f : 2), 18);
                if (shot.Code is not (600 or 605 or 606 or 901 or 911 or 970 or 980) &&
                    (shot.Code != 90 || shot.Age > 11) &&
                    (shot.Code is not (95 or 96) || shot.Age > 15))
                {
                    shot.X += shot.VelocityX;
                    shot.Y += shot.VelocityY;
                }
                if (shot.Code == 800 && PreviewSolidAt((int)shot.X + 15, (int)shot.Y + 31) ||
                    shot.Code == 810 && (PreviewMapValueAt((int)shot.X, (int)shot.Y + 15) >= 20 ||
                        PreviewMapValueAt((int)shot.X + 31, (int)shot.Y + 15) >= 20))
                {
                    shot.Blast = true;
                    shot.Age = 0;
                    continue;
                }
                if (shot.Age > (shot.Code is 75 or 77 ? 65 : 100) ||
                    shot.X < -128 || shot.Y < -128 ||
                    shot.X > Global.state.GetCSSize.x * 32 + 128 || shot.Y > Global.state.GetCSSize.y * 32 + 128)
                    originalBossShots.RemoveAt(i);
            }
            foreach (OriginalBossSimulation.Shot source in spawned)
            {
                if (originalBossShots.Count >= 80) break;
                var shot = new OriginalBossShot
                {
                    Code = source.code, Method = source.method,
                    X = source.x - 32, Y = source.y - 320,
                    VelocityX = source.vx, VelocityY = source.vy, Angle = source.vx
                };
                shot.BeamTip = (int)shot.X - 16;
                shot.BeamEnd = (int)shot.X + 8;
                if (source.method == 2)
                    shot.VelocityY = source.code == 450 ? -22 : -28;
                else if (source.method == 0)
                {
                    switch (source.code)
                    {
                        case 100:
                            float dx = objectPreviewPlayerX - shot.X, dy = objectPreviewPlayerY - shot.Y;
                            float distance = MathF.Sqrt(dx * dx + dy * dy);
                            if (distance < 48) continue;
                            shot.VelocityX = 14 * dx / distance;
                            shot.VelocityY = 14 * dy / distance;
                            break;
                        case 200: case 205:
                            shot.VelocityX = source.code == 200 ? -6 : 6;
                            shot.VelocityY = -22;
                            break;
                        case 300: case 305:
                            shot.VelocityX = source.code == 300 ? -12 : 12;
                            break;
                        case 400: case 405:
                            shot.VelocityX = source.code == 400 ? -8 : 8;
                            shot.VelocityY = -22.5f;
                            break;
                        case 600: case 605:
                            shot.VelocityX = source.code == 600 ? -40 : 40;
                            break;
                        case 95: case 96:
                            shot.VelocityX = source.code == 95 ? -14 : 14;
                            break;
                    }
                }
                originalBossShots.Add(shot);
            }
        }

        private void DrawOriginalBossShots(Graphics g)
        {
            void DrawSprite(float x, float y, int patternX, int patternY, bool flip = false)
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, (int)x + 16, (int)y + 16);
                if (flip) g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(patternX, patternY, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
            }
            foreach (OriginalBossShot shot in originalBossShots)
            {
                if (shot.Blast)
                {
                    if (shot.Code is 600 or 605 or 606)
                    {
                        int blastPattern = 172 + shot.Age / 3;
                        DrawSprite(shot.X, shot.Y, blastPattern % 10 * 32, blastPattern / 10 * 32);
                        continue;
                    }
                    int radius = new[] { 20, 34, 46, 56, 64, 70, 74, 77, 79, 80 }[Math.Clamp(shot.Age, 0, 9)];
                    using Brush explosion = new SolidBrush(objectPreviewFrame < 4
                        ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2);
                    g.FillEllipse(explosion, LogicalToDeviceUnits((int)shot.X + 16 - radius),
                        LogicalToDeviceUnits((int)shot.Y + 16 - radius),
                        LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                    continue;
                }
                if (shot.Code is 75 or 77)
                {
                    Color color = shot.Code == 75 && objectPreviewFrame >= 4
                        ? Global.cpd.project.Config.Grenade2 : Global.cpd.project.Config.Grenade1;
                    if (shot.Age < 14)
                    {
                        int radius = 96 - 6 * shot.Age;
                        using Pen pen = new(color);
                        g.DrawEllipse(pen, LogicalToDeviceUnits((int)shot.X + 16 - radius),
                            LogicalToDeviceUnits((int)shot.Y + 16 - radius),
                            LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                    }
                    else
                    {
                        using Brush brush = new SolidBrush(shot.Code == 77 ? Color.FromArgb(192, color) : color);
                        g.FillRectangle(brush, LogicalToDeviceUnits(shot.BeamTip),
                            LogicalToDeviceUnits((int)shot.Y + (shot.Code == 75 ? 11 : 9)),
                            LogicalToDeviceUnits(shot.BeamEnd - shot.BeamTip + 1),
                            LogicalToDeviceUnits(shot.Code == 75 ? 10 : 14));
                    }
                    continue;
                }
                if (shot.Code is 901 or 911 or 970 or 980)
                {
                    double angle = (shot.Angle + shot.Age * (shot.Code is 901 or 970 ? 3 : -3)) * Math.PI / 180;
                    int radius = Math.Min(shot.Age * 4 + (shot.Code is 970 or 980 ? 10 : 0), 204);
                    float centerX = shot.X + (shot.Code is 970 or 980 ? (shot.Code == 970 ? -1 : 1) * Math.Max(0, shot.Age - 17) * 6 : 0);
                    DrawSprite(centerX + (float)Math.Cos(angle) * radius, shot.Y - (float)Math.Sin(angle) * radius,
                        objectPreviewFrame < 4 ? 256 : 288, 512);
                    continue;
                }
                if (shot.Code is 90 or 95 or 96)
                {
                    int radius = Math.Min(4 + shot.Age * 4, shot.Code == 90 ? 48 : 64);
                    string colorValue = Global.state.ChipRegister.TryGetValue("mizunohadou_@", out string configuredColor)
                        ? configuredColor : "0,32,255";
                    Colors color = new(colorValue);
                    using Brush brush = new SolidBrush(Color.FromArgb(shot.Code == 90 ? 255 : 176, Math.Clamp(color.r, 0, 255),
                        Math.Clamp(color.g, 0, 255), Math.Clamp(color.b, 0, 255)));
                    g.FillEllipse(brush, LogicalToDeviceUnits((int)shot.X + 16 - radius),
                        LogicalToDeviceUnits((int)shot.Y + 16 - radius), LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                    continue;
                }
                int pattern = shot.Method == 2 ? shot.Code switch
                    {
                        150 => 140 + (shot.Landed && objectPreviewFrame >= 4 ? 1 : 0),
                        450 => 152 + (shot.Landed && objectPreviewFrame >= 4 ? 1 : 0),
                        _ => shot.Landed ? 154 : shot.VelocityY < 4 ? 155 : 156
                    } :
                    shot.Code switch
                    {
                        100 => 120, 200 or 205 or 731 => 122 + objectPreviewFrame / 2,
                        300 or 305 => 126, 400 or 405 => 128,
                        600 or 605 or 606 => Math.Abs(shot.VelocityX) > 28 ? 171 : 170,
                        800 or 810 => objectPreviewFrame < 4 ? 137 : 138,
                        710 => objectPreviewFrame < 4 ? 168 : 169,
                        _ => -1
                    };
                if (pattern >= 0)
                    DrawSprite(shot.X, shot.Y, pattern % 10 * 32, pattern / 10 * 32,
                        shot.Method == 2 && (shot.VelocityX > 0 ||
                            shot.VelocityX == 0 && !shot.Landed && !shot.Falling && shot.Wait > 0) ||
                        shot.Method != 2 && shot.Code is 600 or 605 or 606 or 800 or 810 && shot.VelocityX > 0);
            }
        }

        private void DrawOriginalBossPreview(Graphics g)
        {
            var drawing = originalBossFrame?.draw;
            if (drawing == null)
            {
                if (DrawOribossOrig != null)
                    g.DrawImage(DrawOribossOrig,
                        new Rectangle(new Point(LogicalToDeviceUnits(objectPreviewPoint.X * 32),
                            LogicalToDeviceUnits(objectPreviewPoint.Y * 32)), LogicalToDeviceUnits(DrawOribossOrig.Size)));
                return;
            }
            if (!originalBossImages.TryGetValue(drawing.image, out Image image)) return;
            g.DrawImage(image, new Rectangle(
                LogicalToDeviceUnits((int)Math.Round(drawing.x - 32)),
                LogicalToDeviceUnits((int)Math.Round(drawing.y - 320)),
                LogicalToDeviceUnits((int)Math.Round(image.Width * drawing.scaleX)),
                LogicalToDeviceUnits((int)Math.Round(image.Height * drawing.scaleY))));
        }

        private void DrawAttackPreview(Graphics g, Point p, bool boss)
        {
            if (objectPreviewWaves.Count > 0)
            {
                string colorValue = Global.state.ChipRegister.TryGetValue("mizunohadou_@", out string configuredColor)
                    ? configuredColor : "0,32,255";
                Colors color = new(colorValue);
                using Brush waveBrush = new SolidBrush(Color.FromArgb(
                    objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleStraightWave ? 176 : 255,
                    Math.Clamp(color.r, 0, 255), Math.Clamp(color.g, 0, 255), Math.Clamp(color.b, 0, 255)));
                foreach (var wave in objectPreviewWaves)
                    g.FillEllipse(waveBrush,
                        LogicalToDeviceUnits(p.X * 32 + wave.Position.X + 16 - wave.Radius),
                        LogicalToDeviceUnits(p.Y * 32 + wave.Position.Y + 16 - wave.Radius),
                        LogicalToDeviceUnits(wave.Radius * 2), LogicalToDeviceUnits(wave.Radius * 2));
            }
            foreach (Point spark in objectPreviewSparks)
            {
                GraphicsState state = g.Save();
                int x = p.X * 32 + spark.X, y = p.Y * 32 + spark.Y;
                if (objectPreviewVelocity > 0)
                {
                    TranslateTransform(g, x + 32, y);
                    g.ScaleTransform(-1, 1);
                    x = 0;
                    y = 0;
                }
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(x), LogicalToDeviceUnits(y),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewFrame < 4 ? 192 : 224, 384, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
            }
            void DrawBubble(int bubbleX, int bubbleY)
            {
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(p.X * 32 + bubbleX), LogicalToDeviceUnits(p.Y * 32 + bubbleY),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewFrame < 4 ? 256 : 288, 512, 32, 32), GraphicsUnit.Pixel);
            }
            foreach (var bubble in objectPreviewBubbles)
                DrawBubble(bubble.Position.X, bubble.Position.Y);
            foreach (var rock in objectPreviewRocks)
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(p.X * 32 + rock.Position.X), LogicalToDeviceUnits(p.Y * 32 + rock.Position.Y),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewKind == ObjectAnimationPreview.Kind.BossSenkuuzaGrenade
                        ? objectPreviewFrame < 4 ? 224 : 256 : 288, 416, 32, 32), GraphicsUnit.Pixel);
            if (objectPreviewExplosions.Count > 0)
            {
                using Brush explosion = new SolidBrush(objectPreviewFrame < 4
                    ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2);
                int[] radii = [20, 34, 46, 56, 64, 70, 74, 77, 79, 80];
                foreach (var blast in objectPreviewExplosions)
                {
                    int radius = radii[blast.Age - 1];
                    g.FillEllipse(explosion,
                        LogicalToDeviceUnits(p.X * 32 + blast.Position.X + 16 - radius),
                        LogicalToDeviceUnits(p.Y * 32 + blast.Position.Y + 16 - radius),
                        LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                }
            }
            foreach (var hurricane in objectPreviewHurricanes)
                for (int angle = 0; angle < 360; angle +=
                    objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleHurricane ? 60 : 90)
                {
                    double first = (angle + hurricane.Offset + hurricane.Angle) * 3.14 / 180;
                    double second = (300 - angle - hurricane.Offset - hurricane.Angle) * 3.14 / 180;
                    bool whirlpool = objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleWhirlpool;
                    int radius = whirlpool ? Math.Min(10 + hurricane.Age * 4, 80) : hurricane.Age * 4;
                    int centerX = whirlpool ? -6 * Math.Max(0, hurricane.Age - 17) : 0;
                    DrawBubble(centerX + (int)Math.Floor(Math.Cos(first) * radius),
                        (boss ? -16 : 0) + (int)Math.Floor(-Math.Sin(first) * radius));
                    if (!whirlpool)
                        DrawBubble((int)Math.Floor(Math.Cos(second) * radius),
                            (boss ? -16 : 0) + (int)Math.Floor(-Math.Sin(second) * radius));
                }
            if (boss)
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + 16, p.Y * 32);
                if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleRotate)
                    g.RotateTransform(objectPreviewAngle);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(-32), LogicalToDeviceUnits(-32),
                        LogicalToDeviceUnits(64), LogicalToDeviceUnits(64)),
                    new Rectangle(objectPreviewKind is >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon
                        ? 192 : 256, objectPreviewKind is ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor
                        ? 736 : 576, 64, 64), GraphicsUnit.Pixel);
                g.Restore(state);
            }
            else
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + 16, p.Y * 32 + objectPreviewY + 16);
                if (objectPreviewPlayerX > p.X * 32 + 8 &&
                    (!Global.state.ChipRegister.TryGetValue("tokugi", out string ability) || ability != "14"))
                    g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewFrame is 2 or 3 or 6 or 7 ? 256 : 224, 448, 32, 32),
                    GraphicsUnit.Pixel);
                g.Restore(state);
            }
        }

        private void DrawFireWallPreview(Graphics g)
        {
            int x = objectPreviewPoint.X * 32, y = objectPreviewPoint.Y * 32;
            Rectangle outer, inner;
            if (objectPreviewVariant is 51 or 52)
            {
                x += objectPreviewX;
                y += objectPreviewY;
                outer = objectPreviewVariant == 51 ? new Rectangle(x, y, 64, 96) : new Rectangle(x, y, 96, 64);
                inner = Rectangle.Inflate(outer, -8, -8);
            }
            else
            {
                int length = objectPreviewX;
                if (length <= 0) return;
                int direction = objectPreviewVariant >= 63 ? objectPreviewVariant - 63 : objectPreviewVariant - 47;
                outer = direction switch
                {
                    0 => new Rectangle(x + 8, y + 32 - length, 48, length),
                    1 => new Rectangle(x + 8, y, 48, length),
                    2 => new Rectangle(x + 32 - length, y + 8, length, 48),
                    _ => new Rectangle(x, y + 8, length, 48)
                };
                inner = direction switch
                {
                    0 => new Rectangle(x + 16, y + 40 - length, 32, length - 8),
                    1 => new Rectangle(x + 16, y, 32, length - 8),
                    2 => new Rectangle(x + 40 - length, y + 16, length - 8, 32),
                    _ => new Rectangle(x, y + 16, length - 8, 32)
                };
            }
            using (SolidBrush brush = new(Global.cpd.project.Config.Firebar1))
                g.FillRectangle(brush, LogicalToDeviceUnits(outer.X), LogicalToDeviceUnits(outer.Y),
                    LogicalToDeviceUnits(outer.Width), LogicalToDeviceUnits(outer.Height));
            if (objectPreviewFrame % 4 >= 2 && inner.Width > 0 && inner.Height > 0)
                using (SolidBrush brush = new(Global.cpd.project.Config.Firebar2))
                    g.FillRectangle(brush, LogicalToDeviceUnits(inner.X), LogicalToDeviceUnits(inner.Y),
                        LogicalToDeviceUnits(inner.Width), LogicalToDeviceUnits(inner.Height));
        }

        private void DrawQuestionBlockPreview(Graphics g, ObjectAnimationPreview.QuestionContent content)
        {
            bool directItem = objectPreviewVariant < 2 && objectPreviewAbility is "14" or "15";
            bool hit = directItem || objectPreviewTicks >= 4;
            void DrawPattern(int pattern, int x, int y)
            {
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(x), LogicalToDeviceUnits(y),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
            }

            int x = objectPreviewPoint.X * 32, y = objectPreviewPoint.Y * 32;
            if (!directItem) DrawPattern(hit ? 41 : 40, x, y);
            if (hit && content == ObjectAnimationPreview.QuestionContent.DestructionCannon)
            {
                if (objectPreviewSwitchState == 0)
                {
                    GraphicsState state = g.Save();
                    TranslateTransform(g, x + objectPreviewX + 16, y + objectPreviewY + 16);
                    if (objectPreviewVariant != 92) g.ScaleTransform(-1, 1);
                    DrawPattern(137 + (objectPreviewFrame < 4 ? 0 : 1), -16, -16);
                    g.Restore(state);
                }
                else if (objectPreviewSwitchState <= 10)
                {
                    int[] radii = [20, 34, 46, 56, 64, 70, 74, 77, 79, 80];
                    int radius = radii[objectPreviewSwitchState - 1];
                    using Brush brush = new SolidBrush(objectPreviewFrame < 4
                        ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2);
                    g.FillEllipse(brush, LogicalToDeviceUnits(x + objectPreviewX + 16 - radius),
                        LogicalToDeviceUnits(y + objectPreviewY + 16 - radius),
                        LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                }
                return;
            }
            if (!hit || content is ObjectAnimationPreview.QuestionContent.None or ObjectAnimationPreview.QuestionContent.EraseBlock4 or ObjectAnimationPreview.QuestionContent.MapEffect) return;

            bool coin = content is ObjectAnimationPreview.QuestionContent.Coin or ObjectAnimationPreview.QuestionContent.ThreeCoins;
            if (coin && objectPreviewAbility == "14" && directItem)
            {
                DrawPattern(content == ObjectAnimationPreview.QuestionContent.Coin ? 109 : 107, x, y);
                return;
            }
            if (coin)
            {
                int count = content == ObjectAnimationPreview.QuestionContent.ThreeCoins ? 3 : 1;
                int age = Math.Min(objectPreviewTicks - (directItem ? 0 : 4), 24);
                int startY = directItem ? 0 : -32;
                for (int i = 0; i < count; i++)
                {
                    int velocity = i == 1 ? -28 : i == 2 ? -25 : -21;
                    int limit = startY - (i == 1 ? 64 : i == 2 ? 32 : 0);
                    int coinY = startY;
                    for (int frame = 0; frame < age; frame++)
                    {
                        velocity = Math.Min(velocity + 3, 18);
                        coinY += velocity;
                        if (velocity >= 0 && coinY >= limit) { coinY = limit; break; }
                    }
                    DrawPattern(90 + (objectPreviewFrame + 1) / 2 % 4, x, y + coinY);
                }
                return;
            }
            int pattern = content switch
            {
                ObjectAnimationPreview.QuestionContent.Fireball => 42,
                ObjectAnimationPreview.QuestionContent.Barrier => 43,
                ObjectAnimationPreview.QuestionContent.Time => 44,
                ObjectAnimationPreview.QuestionContent.Jet => 45,
                ObjectAnimationPreview.QuestionContent.Helmet => 46,
                ObjectAnimationPreview.QuestionContent.Tail => 47,
                ObjectAnimationPreview.QuestionContent.Drill => 48,
                ObjectAnimationPreview.QuestionContent.Grenade => 49,
                ObjectAnimationPreview.QuestionContent.OneUp => 59,
                ObjectAnimationPreview.QuestionContent.Continue => 10,
                ObjectAnimationPreview.QuestionContent.Springboard => 32,
                _ => throw new InvalidOperationException("Unsupported question block content.")
            };
            DrawPattern(pattern, x, y - (directItem ? 0 : 32));
        }

        private void DrawWalkingEnemyPreview(Graphics g, Point p)
        {
            foreach (var shock in objectPreviewShocks)
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits((int)shock.Position.X), LogicalToDeviceUnits((int)shock.Position.Y),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewFrame < 4 ? 0 : 32, 384, 32, 32), GraphicsUnit.Pixel);
            for (int i = 0; i < objectPreviewGroupCount; i++)
            {
                if (objectPreviewGroupDirection[i] == 0) continue;
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + objectPreviewGroupX[i] + 16,
                    p.Y * 32 + objectPreviewGroupY[i] + 16);
                if (objectPreviewGroupDirection[i] > 0) g.ScaleTransform(-1, 1);
                int frame = !objectPreviewGroupFalling[i] && objectPreviewFrame >= 4 ? 32 : 0;
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    objectPreviewKind == ObjectAnimationPreview.Kind.Hinorarashi
                        ? new Rectangle(64 + frame, 480, 32, 32)
                        : new Rectangle(frame, 448, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
            }
        }

        private void DrawThrownEnemyPreview(Graphics g, Point p)
        {
            bool turtle = objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderTurtle;
            bool hinorarashi = objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderHinorarashi ||
                objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin && objectPreviewEnemyVariant is 2 or 3;
            foreach (var enemy in objectPreviewThrownEnemies)
            {
                int pattern = turtle ? 140 + (enemy.Landed && objectPreviewFrame >= 4 ? 1 : 0) :
                    hinorarashi ? 152 + (enemy.Landed && objectPreviewFrame >= 4 ? 1 : 0) :
                    enemy.Landed ? 154 : enemy.Velocity.Y < 4 ? 155 : 156;
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + enemy.Position.X + 16, p.Y * 32 + enemy.Position.Y + 16);
                if (enemy.Velocity.X > 0 ||
                    enemy.Velocity.X == 0 && !enemy.Landed && !enemy.Falling && enemy.Wait > 0)
                    g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
            }
        }

        private void DrawJumpingEnemyPreview(Graphics g, Point p)
        {
            GraphicsState state = g.Save();
            TranslateTransform(g, p.X * 32 + objectPreviewX + 16, p.Y * 32 + objectPreviewY + 16);
            if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
            bool mariri = objectPreviewKind == ObjectAnimationPreview.Kind.Mariri;
            int patternX = mariri
                ? objectPreviewEnemyVariant <= 3
                    ? objectPreviewSwitchState == 0 ? 128 : objectPreviewAngle < 4 ? 160 : 192
                    : objectPreviewAngle == 0 ? 128 : objectPreviewFrame < 4 ? 160 : 192
                : objectPreviewSwitchState == 1 ? objectPreviewAngle < 0 ? 128 : 160 : 96;
            g.DrawImage(DrawChipOrig,
                new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                new Rectangle(patternX, mariri ? 480 : 448, 32, 32), GraphicsUnit.Pixel);
            g.Restore(state);
        }

        private void DrawFireBarPreview(Graphics g, ChipData chip, Size chipSize)
        {
            g.DrawImage(DrawChipOrig, new Rectangle(Point.Empty, LogicalToDeviceUnits(chipSize)),
                new Rectangle(chip.pattern, chipSize), GraphicsUnit.Pixel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TranslateTransform(g, 16, 16);
            bool longBar = objectPreviewFireBarVariant is 18 or 19 or 20 or 32 or 33 or >= 227 and <= 234;
            int count = objectPreviewFireBarVariant == 18 ? 2 : objectPreviewFireBarVariant is 19 or 20 ? 3 : 1;
            DrawPreviewFireBars(g, longBar, count);
        }

        private void DrawPreviewFireBars(Graphics g, bool longBar, int count)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool truncate = PreviewTruncatesOffsets();
            float scale = LogicalToDeviceUnits(32) / 32f;
            using SolidBrush outer = new(Global.cpd.project.Config.Firebar1);
            using SolidBrush inner = new(Global.cpd.project.Config.Firebar2);
            for (int i = 0; i < count; i++)
            {
                int angle = objectPreviewKind == ObjectAnimationPreview.Kind.FireBar &&
                    objectPreviewFireBarVariant == 18 && i == 1
                    ? -objectPreviewAngle : objectPreviewAngle + i * (360 / count);
                double radians = angle * Math.PI / 180;
                double cos = Math.Cos(radians), sin = Math.Sin(radians);
                double Round(double value) => truncate ? Math.Truncate(value) : Math.Floor(value);
                PointF[] Polygon(int start, int end, int halfWidth, bool round) =>
                [
                    new((float)((round ? Round(cos * start) : cos * start) - sin * halfWidth) * scale,
                        (float)((round ? Round(sin * start) : sin * start) + cos * halfWidth) * scale),
                    new((float)((round ? Round(cos * start) : cos * start) + sin * halfWidth) * scale,
                        (float)((round ? Round(sin * start) : sin * start) - cos * halfWidth) * scale),
                    new((float)((round ? Round(cos * end) : cos * end) + sin * halfWidth) * scale,
                        (float)((round ? Round(sin * end) : sin * end) - cos * halfWidth) * scale),
                    new((float)((round ? Round(cos * end) : cos * end) - sin * halfWidth) * scale,
                        (float)((round ? Round(sin * end) : sin * end) + cos * halfWidth) * scale)
                ];
                g.FillPolygon(outer, Polygon(25, longBar ? 172 : 140, 16, true));
                if (objectPreviewFrame % 4 >= 2)
                    g.FillPolygon(inner, Polygon(31, longBar ? 166 : 134, 10, false));
            }
        }

        private void DrawFireRingPreview(Graphics g)
        {
            bool doubleRing = objectPreviewVariant >= 142;
            int count = doubleRing ? 2 : 3;
            int arc = doubleRing ? 120 : 50;
            int innerStep = doubleRing ? 10 : 8;
            float scale = LogicalToDeviceUnits(32) / 32f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using SolidBrush outer = new(Global.cpd.project.Config.Firebar1);
            using SolidBrush inner = new(Global.cpd.project.Config.Firebar2);
            PointF Polar(int angle, int radius)
            {
                double radians = angle * Math.PI / 180;
                return new PointF((float)(Math.Cos(radians) * radius * scale),
                    (float)(Math.Sin(radians) * radius * scale));
            }
            for (int i = 0; i < count; i++)
            {
                int angle = objectPreviewAngle + i * (360 / count);
                List<PointF> points = [];
                for (int a = 0; a >= -arc; a -= 10) points.Add(Polar(angle + a, 160));
                for (int a = -arc; a <= 0; a += 10) points.Add(Polar(angle + a, 112));
                g.FillPolygon(outer, points.ToArray());
                if (objectPreviewFrame % 4 < 2) continue;
                points.Clear();
                for (int a = -5; a >= -arc + 5; a -= innerStep) points.Add(Polar(angle + a, 148));
                for (int a = -arc + 5; a <= -5; a += innerStep) points.Add(Polar(angle + a, 124));
                g.FillPolygon(inner, points.ToArray());
            }
        }

        private void DrawSwingingPreview(Graphics g, ChipData chip)
        {
            float scale = LogicalToDeviceUnits(32) / 32f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using SolidBrush outer = new(Global.cpd.project.Config.Firebar1);
            using SolidBrush inner = new(Global.cpd.project.Config.Firebar2);
            using Pen line = new(Global.cpd.project.Config.Firebar1, LogicalToDeviceUnits(1));
            using Pen surface = new(Color.White, LogicalToDeviceUnits(2));
            bool truncate = PreviewTruncatesOffsets();
            double Round(double value) => truncate ? Math.Truncate(value) : Math.Floor(value);
            PointF Polar(float x, float y, double angle, double distance) =>
                new((float)(x + Math.Cos(angle) * distance) * scale,
                    (float)(y + Math.Sin(angle) * distance) * scale);
            PointF SurfacePoint(float x, float y, int angle, int distance, int offsetAngle = 0, int offset = 0) =>
                new((float)(x + Round(Math.Cos(angle * Math.PI / 180) * distance) +
                    Round(Math.Cos(offsetAngle * Math.PI / 180) * offset)) * scale,
                    (float)(y + Round(Math.Sin(angle * Math.PI / 180) * distance) +
                    Round(Math.Sin(offsetAngle * Math.PI / 180) * offset)) * scale);
            void DrawPart(int offset, int angle)
            {
                float x = 16 + offset;
                float y = objectPreviewKind == ObjectAnimationPreview.Kind.Seesaw ? 0 :
                    objectPreviewKind == ObjectAnimationPreview.Kind.SwingingT ? 48 : 16;
                double rad = angle * Math.PI / 180;
                if (objectPreviewKind is not (ObjectAnimationPreview.Kind.Seesaw or ObjectAnimationPreview.Kind.SwingingT or ObjectAnimationPreview.Kind.SwitchT))
                    g.DrawImage(DrawChipOrig, new Rectangle(LogicalToDeviceUnits(offset), 0,
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(chip.pattern, new Size(32, 32)), GraphicsUnit.Pixel);
                if (objectPreviewKind == ObjectAnimationPreview.Kind.Seesaw)
                {
                    PointF a = Polar(x, y, rad + Math.PI, 160), b = Polar(x, y, rad, 160);
                    float dx = (float)Math.Cos(rad - Math.PI / 2) * 12 * scale;
                    float dy = (float)Math.Sin(rad - Math.PI / 2) * 12 * scale;
                    g.FillPolygon(inner, [a, b, new(b.X + dx, b.Y + dy), new(a.X + dx, a.Y + dy)]);
                    g.FillPolygon(outer, [new PointF(x * scale, y * scale), new((x - 16) * scale, (y + 128) * scale),
                        new((x + 16) * scale, (y + 128) * scale)]);
                    g.DrawLine(surface, SurfacePoint(x, y, angle + 180, 160, angle + 270, 12),
                        SurfacePoint(x, y, angle, 160, angle - 90, 12));
                }
                else if (objectPreviewKind == ObjectAnimationPreview.Kind.Swing)
                {
                    PointF a = Polar(x, y, rad + Math.PI / 9, 192), b = Polar(x, y, rad - Math.PI / 9, 192);
                    PointF near = Polar(x, y, rad, 12), middle = Polar(x, y, rad, 80);
                    float dx = (float)Math.Cos(rad) * 12 * scale, dy = (float)Math.Sin(rad) * 12 * scale;
                    g.DrawLine(line, near, middle);
                    g.DrawLine(line, a, middle);
                    g.DrawLine(line, b, middle);
                    g.FillPolygon(inner, [a, b, new(b.X + dx, b.Y + dy), new(a.X + dx, a.Y + dy)]);
                    g.DrawLine(surface, SurfacePoint(x, y, angle + 20, 192),
                        SurfacePoint(x, y, angle - 20, 192));
                }
                else if (objectPreviewKind == ObjectAnimationPreview.Kind.SwingBar)
                {
                    PointF a = Polar(x, y, rad, 192), b = Polar(x, y, rad, 60);
                    float dx = (float)-Math.Sin(rad) * 12 * scale, dy = (float)Math.Cos(rad) * 12 * scale;
                    g.FillPolygon(inner, [new PointF(a.X + dx, a.Y + dy), new(b.X + dx, b.Y + dy),
                        new(b.X - dx, b.Y - dy), new(a.X - dx, a.Y - dy)]);
                    int side = objectPreviewVariant == 30 ? 90 : -90;
                    g.DrawLine(surface, SurfacePoint(x, y, angle, 192, angle + side, 12),
                        SurfacePoint(x, y, angle, 60, angle + side, 12));
                }
                else if (objectPreviewKind is ObjectAnimationPreview.Kind.SwingingT or ObjectAnimationPreview.Kind.SwitchT)
                {
                    bool switchT = objectPreviewKind == ObjectAnimationPreview.Kind.SwitchT;
                    double halfAngle = switchT ? 17 * Math.PI / 180 : Math.PI / 9;
                    int radius = switchT ? 224 : 192;
                    double stemAngle = switchT ? Math.PI / 36 : Math.PI / 30;
                    int stemLength = switchT ? 216 : 182;
                    PointF a = Polar(x, y, rad + halfAngle, radius), b = Polar(x, y, rad - halfAngle, radius);
                    float dx = (float)Math.Cos(rad) * 12 * scale, dy = (float)Math.Sin(rad) * 12 * scale;
                    g.FillPolygon(outer, [Polar(x, y, rad + stemAngle, stemLength),
                        Polar(x, y, rad - stemAngle, stemLength), new PointF(x * scale, y * scale)]);
                    g.FillPolygon(inner, [a, b, new(b.X + dx, b.Y + dy), new(a.X + dx, a.Y + dy)]);
                    int spread = switchT ? 17 : 20;
                    g.DrawLine(surface, SurfacePoint(x, y, angle + spread, radius, angle, 12),
                        SurfacePoint(x, y, angle - spread, radius, angle, 12));
                }
                else
                {
                    int length = objectPreviewVariant is 60 or 61 ? 182 : 226;
                    PointF a = Polar(x, y, rad, 12), b = Polar(x, y, rad, length);
                    float dx = (float)-Math.Sin(rad) * 5 * scale, dy = (float)Math.Cos(rad) * 5 * scale;
                    g.FillPolygon(inner, [new PointF(a.X + dx, a.Y + dy), new(a.X - dx, a.Y - dy),
                        new(b.X - dx, b.Y - dy), new(b.X + dx, b.Y + dy)]);
                }
            }
            DrawPart(0, objectPreviewAngle);
            if (objectPreviewVariant == 29) DrawPart(384, objectPreviewSecondX);
            if (objectPreviewVariant == 59) DrawPart(416, objectPreviewSecondX);
            if (objectPreviewVariant == 61) DrawPart(320, objectPreviewSecondX);
        }

        private bool PreviewTruncatesOffsets() =>
            SupportsSwitchPreview && Global.cpd.project.Config.Configurations.Any(parameter =>
                parameter.Name?.Trim('\'', '"') == "bc-use-rounddown" &&
                string.Equals(parameter.Value, "true", StringComparison.OrdinalIgnoreCase));

    }
}
