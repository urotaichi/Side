using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sdcb.SimdCodecs.Webp;

namespace MasaoPlus
{
    public partial class GUIDesigner
    {
        private void DrawExtendSizeMap(ChipData cschip, Graphics g, Point p, bool foreground, string chara, int layerIndex,
            bool previewOverlay = false)
        {
            if (!previewOverlay && foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                (objectPreviewKind is ObjectAnimationPreview.Kind.FallingPlatform or ObjectAnimationPreview.Kind.QuestionBlock or ObjectAnimationPreview.Kind.FireWall or
                    ObjectAnimationPreview.Kind.Turtle or ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi ||
                 objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun && objectPreviewVariant is 54 or 55))
                return;
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss)
            {
                DrawOriginalBossPreview(g);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is >= ObjectAnimationPreview.Kind.BossSenkuuzaBarrier and <= ObjectAnimationPreview.Kind.BossSenkuuzaJumpRotate)
            {
                DrawSenkuuzaPreview(g, p);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor or
                    >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon or
                    ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave or
                    ObjectAnimationPreview.Kind.BossKaioleBubble or ObjectAnimationPreview.Kind.BossKaioleWhirlpool or
                    ObjectAnimationPreview.Kind.BossKaioleRapid or ObjectAnimationPreview.Kind.BossKaioleHurricane or
                    ObjectAnimationPreview.Kind.BossKaioleRotate)
            {
                DrawAttackPreview(g, p, true);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.Seaweed &&
                p == objectPreviewPoint)
            {
                GraphicsState state = g.Save();
                int originY = objectPreviewVariant == 84 ? 64 : objectPreviewVariant == 85 ? 0 : 32;
                TranslateTransform(g, p.X * 32 + 32, p.Y * 32 + originY);
                g.ScaleTransform(objectPreviewY / 100f, objectPreviewY / 100f);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(-32), LogicalToDeviceUnits(-originY),
                        LogicalToDeviceUnits(64), LogicalToDeviceUnits(64)),
                    new Rectangle(cschip.pattern, new Size(64, 64)), GraphicsUnit.Pixel);
                g.Restore(state);
                return;
            }
            bool oriboss_view = Global.state.ChipRegister.TryGetValue("oriboss_v", out string oriboss_v) && int.Parse(oriboss_v) == 3;
            GraphicsState transState;
            Size chipsize = Global.cpd.runtime.Definitions.ChipSize;
            Rectangle rectangle = new(new Point(LogicalToDeviceUnits(p.X * chipsize.Width - cschip.center.X), LogicalToDeviceUnits(p.Y * chipsize.Height - cschip.center.Y)), LogicalToDeviceUnits(chipsize));
            if (Global.config.draw.ExtendDraw && cschip.xdraw != default && cschip.xdbackgrnd)
            { // 拡張画像　背面
                ChipRenderer.DrawExtendChip(g, rectangle, cschip, chipsize, foreground && !Global.state.MapEditMode, chara == "4");
            }
            if (foreground)
            { // 標準パターン画像
                if (oriboss_view && chara == "Z")
                {
                    if (DrawOribossOrig != null) g.DrawImage(DrawOribossOrig, new Rectangle(new(LogicalToDeviceUnits(p.X * chipsize.Width), LogicalToDeviceUnits(p.Y * chipsize.Height)), LogicalToDeviceUnits(DrawOribossOrig.Size)));
                }
                else
                {
                    transState = g.Save();
                    if (cschip.view_size != default)
                        TranslateTransform(g, p.X * chipsize.Width - cschip.center.X + cschip.view_size.Width / 2 + cschip.previewOffset.X, p.Y * chipsize.Height - cschip.center.Y + cschip.view_size.Height / 2 + cschip.previewOffset.Y);
                    else
                        TranslateTransform(g, p.X * chipsize.Width - cschip.center.X + cschip.size.Width / 2 + cschip.previewOffset.X, p.Y * chipsize.Height - cschip.center.Y + cschip.size.Height / 2 + cschip.previewOffset.Y);
                    if (ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.PoppieUpDown &&
                        p == objectPreviewPoint && objectPreviewPlayerX > p.X * 32 + 8 &&
                        (!Global.state.ChipRegister.TryGetValue("tokugi", out string ability) || ability != "14"))
                        g.ScaleTransform(-1, 1);
                    if (ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.RideableKaiole &&
                        p == objectPreviewPoint)
                        g.ScaleTransform(-1, 1);
                    g.RotateTransform(cschip.rotate);
                    if (cschip.scale != default) g.ScaleTransform(cschip.scale, cschip.scale);
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(new Point(-LogicalToDeviceUnits(cschip.size.Width / 2), -LogicalToDeviceUnits(cschip.size.Height / 2)), LogicalToDeviceUnits(cschip.size)),
                        new Rectangle(cschip.pattern, cschip.size), GraphicsUnit.Pixel);
                    if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.DoublePlatform && p == objectPreviewPoint)
                    {
                        int offset = objectPreviewSecondX - objectPreviewX;
                        g.DrawImage(DrawChipOrig,
                            new Rectangle(new Point(LogicalToDeviceUnits(offset - cschip.size.Width / 2), -LogicalToDeviceUnits(cschip.size.Height / 2)), LogicalToDeviceUnits(cschip.size)),
                            new Rectangle(cschip.pattern, cschip.size), GraphicsUnit.Pixel);
                    }
                    g.Restore(transState);
                }
            }
            else
            { // 背景レイヤー画像
                g.DrawImage(DrawLayerOrig[layerIndex], rectangle, new Rectangle(cschip.pattern, cschip.size), GraphicsUnit.Pixel);
            }
            if (chara == "Z" && oriboss_view &&
                Global.state.ChipRegister.TryGetValue("oriboss_ugoki", out string value) && Global.config.draw.ExtendDraw)
            {
                Point point = ChipRenderer.GetOribossExtensionPoint(int.Parse(value));
                g.DrawImage(DrawExOrig, new Rectangle(new Point(LogicalToDeviceUnits(p.X * chipsize.Width), LogicalToDeviceUnits(p.Y * chipsize.Height)), rectangle.Size), new Rectangle(point, chipsize), GraphicsUnit.Pixel);
            }
            else if (Global.config.draw.ExtendDraw && cschip.xdraw != default && !cschip.xdbackgrnd)
            { // 拡張画像　前面
                ChipRenderer.DrawExtendChip(g, rectangle, cschip, chipsize, foreground && !Global.state.MapEditMode, chara == "4");
            }
        }
        private void DrawNormalSizeMap(ChipData cschip, Graphics g, Point p, bool foreground, string chara, int x, int layerIndex)
        {
            bool previewAtPoint = foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint;
            if (previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.FallingKey)
                return;
            Point curveOrigin = new(p.X * 32, p.Y * 32);
            if (foreground && ObjectPreviewIsCurrent && cschip.name == "跳ねる円" &&
                (previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.BouncingCircle ||
                 objectPreviewCurveMotion.ContainsKey(curveOrigin)))
            {
                int number = previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.BouncingCircle
                    ? objectPreviewVariant : objectPreviewCurvedSlopes.Find(surface => surface.Origin == curveOrigin).Number;
                int offset = previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.BouncingCircle
                    ? objectPreviewY : objectPreviewCurveMotion[curveOrigin].Offset;
                int radius = number == 171 ? 96 : 128;
                using SolidBrush brush = new(Global.cpd.project.Config.Firebar2);
                g.FillEllipse(brush, LogicalToDeviceUnits(curveOrigin.X + 16 - radius),
                    LogicalToDeviceUnits(curveOrigin.Y + 16 + offset - radius),
                    LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                return;
            }
            int movingNumber = foreground && ObjectPreviewIsCurrent && cschip.name == "半円"
                ? objectPreviewCurvedSlopes.Find(surface =>
                    surface.Number is 133 or 134 or 136 && surface.Origin == new Point(p.X * 32, p.Y * 32)).Number : 0;
            bool movingSurface = movingNumber is 133 or 134 or 136;
            if (previewAtPoint && objectPreviewKind is ObjectAnimationPreview.Kind.ArtificialSun or
                    ObjectAnimationPreview.Kind.FireRing or ObjectAnimationPreview.Kind.MovingSemicircle || movingSurface)
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32, p.Y * 32);
                if (previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.ArtificialSun)
                {
                    TranslateTransform(g, 0, 8);
                    DrawPreviewFireBars(g, true, objectPreviewVariant >= 129 ? 5 : 3);
                    using SolidBrush outer = new(Global.cpd.project.Config.Firebar1);
                    using SolidBrush inner = new(Global.cpd.project.Config.Firebar2);
                    g.FillEllipse(outer, LogicalToDeviceUnits(-64), LogicalToDeviceUnits(-64),
                        LogicalToDeviceUnits(128), LogicalToDeviceUnits(128));
                    if (objectPreviewFrame % 4 >= 2)
                        g.FillEllipse(inner, LogicalToDeviceUnits(-20), LogicalToDeviceUnits(-20),
                            LogicalToDeviceUnits(40), LogicalToDeviceUnits(40));
                }
                else if (previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.FireRing)
                {
                    TranslateTransform(g, 160, 160);
                    DrawFireRingPreview(g);
                }
                else
                {
                    int offset = previewAtPoint && objectPreviewKind == ObjectAnimationPreview.Kind.MovingSemicircle
                        ? objectPreviewY : movingNumber == 136 ? -160 : PreviewMovingSemicircleOffset(movingNumber);
                    TranslateTransform(g, 0, offset);
                    using SolidBrush column = new(Global.cpd.project.Config.Firebar1);
                    int height = Global.state.GetCSSize.y * 32 - (p.Y * 32 + offset + 64);
                    if (height > 0)
                        g.FillRectangle(column, LogicalToDeviceUnits(100), LogicalToDeviceUnits(64),
                            LogicalToDeviceUnits(40), LogicalToDeviceUnits(height));
                    cschip.description = "乗れる";
                    AthleticView.list["半円"].Max(this, cschip, g, Global.cpd.runtime.Definitions.ChipSize, this, p.Y);
                }
                g.Restore(state);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.QuestionBlock or ObjectAnimationPreview.Kind.FireWall or ObjectAnimationPreview.Kind.Turtle or
                    ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi)
                return;
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.ChasingPikachie)
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + objectPreviewX + 16, p.Y * 32 + objectPreviewY + 16);
                if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(objectPreviewFrame < 4 ? 96 : 128, 448, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.Mariri)
                return;
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Pikachie or ObjectAnimationPreview.Kind.Chikorin or ObjectAnimationPreview.Kind.Yachamo)
            {
                foreach (var blast in objectPreviewBombBlasts)
                {
                    int[] radii = [20, 34, 46, 56, 64, 70, 74, 77, 79, 80];
                    int radius = radii[blast.Age - 1];
                    using Brush brush = new SolidBrush(objectPreviewFrame < 4
                        ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2);
                    g.FillEllipse(brush,
                        LogicalToDeviceUnits(p.X * 32 + blast.Position.X + 16 - radius),
                        LogicalToDeviceUnits(p.Y * 32 + blast.Position.Y + 16 - radius),
                        LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                }
                foreach (var shot in objectPreviewDirectShots)
                {
                    int pattern = shot.Type switch
                    {
                        3 => 128,
                        4 => 120,
                        5 => 137,
                        6 => 126,
                        _ => 122 + objectPreviewFrame / 2
                    } + (objectPreviewFrame < 4 ? 0 : 1);
                    if (shot.Type >= 7) pattern = 122 + objectPreviewFrame / 2;
                    Rectangle destination = new(LogicalToDeviceUnits(p.X * 32 + shot.Position.X),
                        LogicalToDeviceUnits(p.Y * 32 + shot.Position.Y), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32));
                    GraphicsState shotState = g.Save();
                    if (shot.Type == 6 && shot.Velocity.X > 0)
                    {
                        TranslateTransform(g, p.X * 32 + shot.Position.X + 32, p.Y * 32 + shot.Position.Y);
                        g.ScaleTransform(-1, 1);
                        destination.Location = Point.Empty;
                    }
                    g.DrawImage(DrawChipOrig, destination,
                        new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
                    g.Restore(shotState);
                }
                foreach (var shock in objectPreviewShocks)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits((int)shock.Position.X), LogicalToDeviceUnits((int)shock.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(objectPreviewFrame < 4 ? 0 : 32, 384, 32, 32), GraphicsUnit.Pixel);
                foreach (var bomb in objectPreviewBombs)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(p.X * 32 + bomb.Position.X), LogicalToDeviceUnits(p.Y * 32 + bomb.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(objectPreviewFrame < 4 ? 224 : 256, 416, 32, 32), GraphicsUnit.Pixel);
                if (objectPreviewBeamAge is > 0 and <= 14)
                {
                    int radius = 96 - 6 * objectPreviewBeamAge;
                    using Pen pen = new(objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin && objectPreviewFrame >= 4
                        ? Global.cpd.project.Config.Grenade2 : Global.cpd.project.Config.Grenade1);
                    g.DrawEllipse(pen, LogicalToDeviceUnits(p.X * 32 + 16 - radius),
                        LogicalToDeviceUnits(p.Y * 32 + 16 - radius),
                        LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                }
                else if (objectPreviewBeamAge > 14 && objectPreviewKind != ObjectAnimationPreview.Kind.Yachamo)
                {
                    using Brush brush = new SolidBrush(objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin
                        ? objectPreviewFrame < 4 ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2
                        : Color.FromArgb(192, Global.cpd.project.Config.Grenade1));
                    g.FillRectangle(brush, LogicalToDeviceUnits(p.X * 32 + Math.Min(objectPreviewBeamTip, objectPreviewBeamEnd)),
                        LogicalToDeviceUnits(p.Y * 32 + (objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin ? 11 : 9)),
                        LogicalToDeviceUnits(Math.Abs(objectPreviewBeamTip - objectPreviewBeamEnd) + 1),
                        LogicalToDeviceUnits(objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin ? 10 : 14));
                }
                if (objectPreviewKind != ObjectAnimationPreview.Kind.Pikachie &&
                    (objectPreviewKind != ObjectAnimationPreview.Kind.Yachamo || objectPreviewBeamAge <= 14))
                {
                    GraphicsState state = g.Save();
                    TranslateTransform(g, p.X * 32 + objectPreviewX + 16, p.Y * 32 + objectPreviewY + 16);
                    if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
                    int patternX = objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin ? 0 : 256;
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(patternX, 480, 32, 32), GraphicsUnit.Pixel);
                    g.Restore(state);
                }
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.Airms)
            {
                foreach (var bomb in objectPreviewBombs)
                {
                    int pattern = bomb.Grenade ? 137 + (objectPreviewFrame < 4 ? 0 : 1) :
                        Math.Abs(bomb.Velocity.X) > 28 ? 171 : 170;
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(p.X * 32 + bomb.Position.X), LogicalToDeviceUnits(p.Y * 32 + bomb.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
                }
                foreach (var blast in objectPreviewBombBlasts)
                    if (blast.Grenade)
                    {
                        int[] radii = [20, 34, 46, 56, 64, 70, 74, 77, 79, 80];
                        int radius = radii[blast.Age - 1];
                        using Brush brush = new SolidBrush(objectPreviewFrame < 4
                            ? Global.cpd.project.Config.Grenade1 : Global.cpd.project.Config.Grenade2);
                        g.FillEllipse(brush,
                            LogicalToDeviceUnits(p.X * 32 + blast.Position.X + 16 - radius),
                            LogicalToDeviceUnits(p.Y * 32 + blast.Position.Y + 16 - radius),
                            LogicalToDeviceUnits(radius * 2), LogicalToDeviceUnits(radius * 2));
                    }
                    else
                    {
                        int pattern = 172 + (blast.Age - 1) / 3;
                        g.DrawImage(DrawChipOrig,
                            new Rectangle(LogicalToDeviceUnits(p.X * 32 + blast.Position.X), LogicalToDeviceUnits(p.Y * 32 + blast.Position.Y),
                                LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                            new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
                    }
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + objectPreviewX + 16, p.Y * 32 + objectPreviewY + 16);
                if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(128, 512, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Mizutaro or ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso)
            {
                foreach (var bubble in objectPreviewBubbles)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(p.X * 32 + bubble.Position.X), LogicalToDeviceUnits(p.Y * 32 + bubble.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        objectPreviewKind == ObjectAnimationPreview.Kind.Mizutaro &&
                            (objectPreviewExplicitEnemy || objectPreviewAbility != "14") && objectPreviewEnemyVariant == 2
                            ? new Rectangle(64 + objectPreviewFrame % 3 * 32, 384, 32, 32)
                            : new Rectangle(objectPreviewFrame < 4 ? 256 : 288, 512, 32, 32), GraphicsUnit.Pixel);
                foreach (var water in objectPreviewWaterShots)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(p.X * 32 + water.Position.X), LogicalToDeviceUnits(p.Y * 32 + water.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(objectPreviewFrame < 4 ? 256 : 288, 384, 32, 32), GraphicsUnit.Pixel);
                foreach (var hurricane in objectPreviewWaterHurricanes)
                    for (int angle = 0; angle < 360; angle += 90)
                    {
                        double first = (angle + hurricane.Angle) * 3.14 / 180;
                        double second = (300 - angle - hurricane.Angle) * 3.14 / 180;
                        foreach (double radians in new[] { first, second })
                            g.DrawImage(DrawChipOrig,
                                new Rectangle(
                                    LogicalToDeviceUnits(p.X * 32 + hurricane.Center.X + (int)Math.Floor(Math.Cos(radians) * hurricane.Age * 4)),
                                    LogicalToDeviceUnits(p.Y * 32 + hurricane.Center.Y + (int)Math.Floor(-Math.Sin(radians) * hurricane.Age * 4)),
                                    LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                                new Rectangle(objectPreviewFrame < 4 ? 256 : 288, 512, 32, 32), GraphicsUnit.Pixel);
                    }
                foreach (var shock in objectPreviewShocks)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits((int)shock.Position.X), LogicalToDeviceUnits((int)shock.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(objectPreviewFrame < 4 ? 0 : 32, 384, 32, 32), GraphicsUnit.Pixel);
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + objectPreviewX + 16, p.Y * 32 + objectPreviewY + 16);
                if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
                bool mizutaroStanding = objectPreviewKind == ObjectAnimationPreview.Kind.Mizutaro &&
                    (objectPreviewExplicitEnemy || objectPreviewAbility != "14"
                        ? objectPreviewSwitchState is >= 0 and < 100 or 101
                        : objectPreviewSwitchState is > 0 and <= 20);
                int patternX = objectPreviewKind == ObjectAnimationPreview.Kind.Taiking ? 192 :
                    objectPreviewKind == ObjectAnimationPreview.Kind.Kuragesso ? 224 :
                    mizutaroStanding ? 0 : objectPreviewFrame < 4 ? 32 : 64;
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(patternX, 512, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Volcano or ObjectAnimationPreview.Kind.InverseVolcano)
            {
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(p.X * 32), LogicalToDeviceUnits(p.Y * 32),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(192, 64, 32, 32), GraphicsUnit.Pixel);
                foreach (var rock in objectPreviewRocks)
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(p.X * 32 + rock.Position.X), LogicalToDeviceUnits(p.Y * 32 + rock.Position.Y),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(288, 416, 32, 32), GraphicsUnit.Pixel);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.PoppieFire or ObjectAnimationPreview.Kind.PoppieFire3 or
                    ObjectAnimationPreview.Kind.PoppieBubble or ObjectAnimationPreview.Kind.PoppieHurricane)
            {
                DrawAttackPreview(g, p, false);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.PoppieStraight)
            {
                for (int i = 0; i < objectPreviewGroupCount; i++)
                {
                    if (objectPreviewGroupDirection[i] == 0) continue;
                    int y = i == 1 ? -40 : i == 2 ? 38 : 0;
                    GraphicsState state = g.Save();
                    TranslateTransform(g, p.X * 32 + objectPreviewGroupX[i] + 16, p.Y * 32 + y + 16);
                    if (objectPreviewGroupDirection[i] > 0) g.ScaleTransform(-1, 1);
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(objectPreviewFrame is 2 or 3 or 6 or 7 ? 256 : 224, 448, 32, 32),
                        GraphicsUnit.Pixel);
                    g.Restore(state);
                }
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind == ObjectAnimationPreview.Kind.FallingCircle)
            {
                using SolidBrush brush = new(Color.FromArgb(176, Global.cpd.project.Config.Mizunohadou));
                g.FillEllipse(brush, LogicalToDeviceUnits(p.X * 32 - 80),
                    LogicalToDeviceUnits(p.Y * 32 + 16 + objectPreviewY - 80),
                    LogicalToDeviceUnits(160), LogicalToDeviceUnits(160));
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && p == objectPreviewPoint &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Seesaw or ObjectAnimationPreview.Kind.Swing or ObjectAnimationPreview.Kind.SwingBar or ObjectAnimationPreview.Kind.SwingingT or ObjectAnimationPreview.Kind.SwitchT or ObjectAnimationPreview.Kind.Rope)
            {
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.WorldDoor &&
                p == objectPreviewPoint)
            {
                var location = new Point(LogicalToDeviceUnits(p.X * 32), LogicalToDeviceUnits(p.Y * 32));
                var size = LogicalToDeviceUnits(new Size(32, 32));
                g.DrawImage(DrawChipOrig, new Rectangle(location, size), new Rectangle(64, 704, 32, 32), GraphicsUnit.Pixel);
                if (objectPreviewTicks < 27 && objectPreviewTicks / 3 % 2 == 1)
                {
                    location.Y -= LogicalToDeviceUnits(7);
                    g.DrawImage(DrawChipOrig, new Rectangle(location, size),
                        new Rectangle(cschip.pattern, new Size(32, 32)), GraphicsUnit.Pixel);
                }
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.WorldStageClear &&
                p == objectPreviewPoint)
            {
                var location = new Point(LogicalToDeviceUnits(p.X * 32), LogicalToDeviceUnits(p.Y * 32));
                var size = LogicalToDeviceUnits(new Size(32, 32));
                g.DrawImage(DrawChipOrig, new Rectangle(location, size), new Rectangle(224, 704, 32, 32), GraphicsUnit.Pixel);
                if (objectPreviewTicks is >= 4 and <= 24 && (objectPreviewTicks - 1) / 3 % 2 == 1)
                    g.DrawImage(DrawChipOrig, new Rectangle(location, size),
                        new Rectangle(cschip.pattern, new Size(32, 32)), GraphicsUnit.Pixel);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.WorldPlayer &&
                p == objectPreviewPoint)
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, p.X * 32 + 16, p.Y * 32 + 16 - (objectPreviewFrame >= 4 ? 6 : 0));
                bool flip = !(p.X > Global.cpd.runtime.Definitions.MapSize.x / 2 ||
                    Global.state.ChipRegister.TryGetValue("view_move_type", out string previewMoveType) && int.Parse(previewMoveType) == 2);
                if (flip) g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16),
                        LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(cschip.pattern, new Size(32, 32)), GraphicsUnit.Pixel);
                g.Restore(state);
                return;
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.BreakingBlock &&
                p == objectPreviewPoint && objectPreviewTicks >= 8)
            {
                GraphicsState debrisState = g.Save();
                TranslateTransform(g, p.X * 32 + objectPreviewX, p.Y * 32 + objectPreviewY);
                g.DrawImage(DrawChipOrig, new Rectangle(0, 0, LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(192, 416, 32, 32), GraphicsUnit.Pixel);
                g.Restore(debrisState);
                debrisState = g.Save();
                TranslateTransform(g, p.X * 32 - objectPreviewX + 32, p.Y * 32 + objectPreviewY);
                g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig, new Rectangle(0, 0, LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(192, 416, 32, 32), GraphicsUnit.Pixel);
                g.Restore(debrisState);
                return;
            }
            GraphicsState transState;
            Size chipsize = Global.cpd.runtime.Definitions.ChipSize;
            Rectangle rectangle = new(new Point(LogicalToDeviceUnits(p.X * chipsize.Width), LogicalToDeviceUnits(p.Y * chipsize.Height)), LogicalToDeviceUnits(chipsize));
            if (Global.config.draw.ExtendDraw && cschip.xdraw != default && cschip.xdbackgrnd)
            { // 拡張画像　背面
                ChipRenderer.DrawExtendChip(g, rectangle, cschip, chipsize, foreground && !Global.state.MapEditMode, chara == "4");
            }
            bool athletic = foreground && ChipRenderer.IsAthleticChip(cschip.name);
            bool cacheable = !cschip.previewHidden && !athletic && cschip.repeat == 0 && cschip.repeat_x == 0 && cschip.repeat_y == 0;
            bool flipped = cacheable && foreground && chara == Global.cpd.Mapchip[1].character &&
                !(Global.state.MapEditMode && x > Global.cpd.runtime.Definitions.MapSize.x / 2 ||
                  Global.state.ChipRegister.TryGetValue("view_move_type", out string moveType) && int.Parse(moveType) == 2);
            float? waterLevel = cacheable && foreground && chara == "4" && ChipRenderer.ShouldApplyWaterTransparency(out float level) ? level : null;
            bool cached = cacheable &&
                LogicalToDeviceUnits(chipsize.Width / 2) * 2 == rectangle.Width &&
                LogicalToDeviceUnits(chipsize.Height / 2) * 2 == rectangle.Height &&
                chipBitmapCache.Draw(g, foreground ? DrawChipOrig : DrawLayerOrig[layerIndex],
                    new Rectangle(cschip.pattern, chipsize), rectangle, foreground ? cschip.rotate : 0, flipped, waterLevel);
            if (!cached && foreground && !cschip.previewHidden)
            { // 標準パターン画像
                transState = g.Save();
                TranslateTransform(g, p.X * chipsize.Width, p.Y * chipsize.Height);
                if (athletic)
                {
                    if (ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.FireBar &&
                        p == objectPreviewPoint)
                        DrawFireBarPreview(g, cschip, chipsize);
                    else
                        AthleticView.list[cschip.name].Max(this, cschip, g, chipsize, this, p.Y);
                }

                else
                {
                    var rect = new Rectangle(new Point(-LogicalToDeviceUnits(chipsize.Width / 2), -LogicalToDeviceUnits(chipsize.Height / 2)), rectangle.Size);
                    TranslateTransform(g, chipsize.Width / 2, chipsize.Height / 2);
                    if (chara == Global.cpd.Mapchip[1].character)
                    {
                        g.ScaleTransform(-1, 1); // 基本主人公は逆向き
                        if (Global.state.MapEditMode && x > Global.cpd.runtime.Definitions.MapSize.x / 2 ||
                            Global.state.ChipRegister.ContainsKey("view_move_type") && int.Parse(Global.state.ChipRegister["view_move_type"]) == 2)
                        {
                            g.ScaleTransform(-1, 1);// 特殊条件下では元の向き
                        }
                    }
                    g.RotateTransform(cschip.rotate);
                    if (cschip.repeat != default)
                    {
                        for (int j = 0; j < cschip.repeat; j++)
                        {
                            g.DrawImage(DrawChipOrig,
                                new Rectangle(new Point(LogicalToDeviceUnits(-chipsize.Width / 2 + j * chipsize.Width * Math.Sign(cschip.rotate)), -LogicalToDeviceUnits(chipsize.Height / 2)), rectangle.Size),
                                new Rectangle(cschip.pattern, chipsize), GraphicsUnit.Pixel);
                        }
                    }
                    else if (cschip.repeat_x != default)
                    {
                        for (int j = 0; j < cschip.repeat_x; j++)
                        {
                            g.DrawImage(DrawChipOrig,
                                new Rectangle(new Point(LogicalToDeviceUnits(-chipsize.Width / 2 + j * chipsize.Width), -LogicalToDeviceUnits(chipsize.Height / 2)), rectangle.Size),
                                new Rectangle(cschip.pattern, chipsize), GraphicsUnit.Pixel);
                        }
                    }
                    else if (cschip.repeat_y != default)
                    {
                        for (int j = 0; j < cschip.repeat_y; j++)
                        {
                            if (j > 0 && foreground && !Global.state.MapEditMode &&
                                cschip.name == "スイッチ式ハシゴ" &&
                                IsSwitchLadderBlockingCell(new Point(p.X, p.Y + j)))
                                break;

                            g.DrawImage(DrawChipOrig,
                                new Rectangle(new Point(-LogicalToDeviceUnits(chipsize.Width / 2), LogicalToDeviceUnits(-chipsize.Height / 2 + j * chipsize.Height)), rectangle.Size),
                                new Rectangle(cschip.pattern, chipsize), GraphicsUnit.Pixel);
                        }
                    }
                    else if (ChipRenderer.ShouldApplyWaterTransparency(out float water_clear_level) && chara == "4")
                    {// 水の半透明処理
                        ChipRenderer.ApplyWaterTransparency(g, DrawChipOrig, rect, cschip.pattern, chipsize, water_clear_level);
                    }
                    else g.DrawImage(DrawChipOrig, rect, new Rectangle(cschip.pattern, chipsize), GraphicsUnit.Pixel);
                }
                g.Restore(transState);
            }
            else if (!cached && !foreground)
            { // 背景レイヤー画像
                g.DrawImage(DrawLayerOrig[layerIndex], rectangle, new Rectangle(cschip.pattern, chipsize), GraphicsUnit.Pixel);
            }
            if (Global.config.draw.ExtendDraw && cschip.xdraw != default && !cschip.xdbackgrnd)
            { // 拡張画像　前面
                ChipRenderer.DrawExtendChip(g, rectangle, cschip, chipsize, foreground && !Global.state.MapEditMode, chara == "4");
            }
        }

        private bool IsSwitchLadderBlockingCell(Point cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= CurrentStageSize.x || cell.Y >= CurrentStageSize.y)
                return false;

            bool use3rdMapData = Global.state.Use3rdMapDataCurrently;
            string mapCharacter = Global.cpd.EditingMap.GetCell(cell.Y, cell.X, use3rdMapData,
                use3rdMapData ? 1 : CurrentStageSize.bytesize);
            if (use3rdMapData)
            {
                if (mapCharacter == Global.cpd.Mapchip[0].code) return false;
                if (!DrawItemCodeRef.TryGetValue(mapCharacter, out ChipsData mapChip)) return false;
                mapCharacter = mapChip.character;
            }
            else if (CurrentStageSize.bytesize == 2 &&
                int.TryParse(mapCharacter, System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out int characterCode))
            {
                mapCharacter = ChipDataClass.CodeToChar(characterCode);
            }

            if (!use3rdMapData && mapCharacter == Global.cpd.Mapchip[0].character)
            {
                return false;
            }

            if (string.IsNullOrEmpty(mapCharacter) || mapCharacter.Length != 1) return false;
            char character = mapCharacter[0];
            if (character is >= 'k' and <= 't' &&
                Global.state.ChipRegister.TryGetValue("tokugi", out string ability) && (ability is "14" or "15"))
                return false;
            return character is >= '1' and <= '3'
                or >= '5' and <= '9'
                or >= 'a' and <= 'i'
                or '[' or ']' or '<' or '>' or >= 'j' and <= 't' or 'y' or 'z';
        }

        // 画面への重ね描きを速くするため、レイヤー画像は乗算済みアルファで持つ。
        private const PixelFormat LayerPixelFormat = PixelFormat.Format32bppPArgb;

        public void UpdateForegroundBuffer()
        {
            bool clear = ForeLayerBmp != null;
            if (ForeLayerBmp == null)
            {
                if (Global.state.MapEditMode)
                {
                    ForeLayerBmp = new Bitmap(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.MapSize.x * Global.cpd.runtime.Definitions.ChipSize.Width), LogicalToDeviceUnits(Global.cpd.runtime.Definitions.MapSize.y * Global.cpd.runtime.Definitions.ChipSize.Height), LayerPixelFormat);
                }
                else
                {
                    ForeLayerBmp = new Bitmap(LogicalToDeviceUnits(CurrentStageSize.x * Global.cpd.runtime.Definitions.ChipSize.Width), CurrentStageSize.y * LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height), LayerPixelFormat);
                }
            }
            using (Graphics graphics = Graphics.FromImage(ForeLayerBmp))
            {
                if (clear)
                {
                    graphics.Clear(Color.Transparent);
                }
                MakeDrawBuffer(graphics, true, wideCells: ResetWideChipCells(ForeLayerBmp));
            }
            RememberDrawnSource(ForeLayerBmp, true, 0);
            bufpos = -1;
        }

        public void UpdateBackgroundBuffer(int layerIndex = -1)
        {
            if (!CurrentProjectData.UseLayer)
            {
                return;
            }

            if (layerIndex == -1)
            {
                for (int i = Global.cpd.LayerCount - 1; i >= 0; i--)
                {
                    UpdateSingleLayerBuffer(i);
                }
            }
            else
            {
                UpdateSingleLayerBuffer(layerIndex);
            }

            bufpos = -1;
        }

        private void UpdateSingleLayerBuffer(int layerIndex)
        {
            bool clear = BackLayerBmp[layerIndex] != null;

            if (BackLayerBmp[layerIndex] == null)
            {
                BackLayerBmp[layerIndex] = new Bitmap(LogicalToDeviceUnits(CurrentLayerSize.x * Global.cpd.runtime.Definitions.ChipSize.Width),
                    CurrentLayerSize.y * LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height), LayerPixelFormat);
            }

            using (Graphics graphics = Graphics.FromImage(BackLayerBmp[layerIndex]))
            {
                if (clear)
                {
                    graphics.Clear(Color.Transparent);
                }
                MakeDrawBuffer(graphics, false, layerIndex, wideCells: ResetWideChipCells(BackLayerBmp[layerIndex]));
            }
            RememberDrawnSource(BackLayerBmp[layerIndex], false, layerIndex);
        }

        private HashSet<Point> ResetWideChipCells(Bitmap bitmap)
        {
            HashSet<Point> cells = wideChipCells.GetValue(bitmap, _ => []);
            cells.Clear();
            return cells;
        }

        // 走査するセルを行優先順（描画の重なり順）で返す。
        private static IEnumerable<Point> GetScanCells(Size grid, Rectangle? region, HashSet<Point> wideCells)
        {
            Rectangle bounds = new(Point.Empty, grid);
            if (region is not Rectangle area || wideCells == null)
            {
                return EnumerateCells(bounds);
            }
            area.Intersect(bounds);
            // wideCellsは走査中に更新するので、先に列挙を確定させる。
            return EnumerateCells(area)
                .Concat(wideCells.Where(cell => bounds.Contains(cell) && !area.Contains(cell)))
                .OrderBy(cell => cell.Y).ThenBy(cell => cell.X)
                .ToArray();
        }

        private static IEnumerable<Point> EnumerateCells(Rectangle area)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                {
                    yield return new Point(x, y);
                }
            }
        }

        // region指定時は範囲内と、範囲外でセルからはみ出るチップ（wideCells）だけを描く（呼び出し側でクリップすること）。
        private void MakeDrawBuffer(Graphics g, bool foreground, int layerIndex = 0, Rectangle? region = null, HashSet<Point> wideCells = null)
        {
            Dictionary<string, ChipData> resolved = new(StringComparer.Ordinal);
            ChipData Resolve(string text, ChipsData data)
            {
                if (!resolved.TryGetValue(text, out ChipData chip))
                {
                    chip = ResolveChipData(data);
                    if (foreground && !Global.state.MapEditMode && SupportsSwitchPreview)
                        chip = ChipRenderer.GetSwitchPreview(chip, data, switchPreviewOn);
                    resolved[text] = chip;
                }
                return chip;
            }
            bool CanSkip(ChipData chip, int x, int y)
            {
                bool wide = chip.size != default || chip.view_size != default || chip.xdraw != default
                    || HasUnknownDrawBounds(chip);
                if (wide)
                {
                    wideCells?.Add(new Point(x, y));
                }
                return !wide && region is Rectangle area && !area.Contains(x, y);
            }
            bool ErasedBlock4(string text, Point cell) =>
                foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.QuestionBlock && objectPreviewVariant == 43 &&
                objectPreviewTicks >= 4 &&
                Math.Abs(cell.X - objectPreviewPoint.X) <= 10 && Math.Abs(cell.Y - objectPreviewPoint.Y) <= 10 &&
                PreviewIsBlock4(text);
            bool ReplacedMapTile(Point cell) =>
                foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.QuestionBlock && objectPreviewTicks >= 4 &&
                objectPreviewMapEffects.ContainsKey(cell) && PreviewMapValue(cell) != 0;

            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            void viewSecondHaikei(int type)
            {
                if (Global.state.ChipRegister.TryGetValue("second_gazou_scroll", out string second_gazou_scroll) && int.Parse(second_gazou_scroll) == 8 &&
                Global.state.ChipRegister.TryGetValue("second_gazou_priority", out string second_gazou_priority) && int.Parse(second_gazou_priority) == type)
                {
                    int second_gazou_scroll_x = default, second_gazou_scroll_y = default;
                    if (Global.state.ChipRegister.TryGetValue("second_gazou_scroll_x", out string second_gazou_scroll_x_value)) second_gazou_scroll_x = int.Parse(second_gazou_scroll_x_value);
                    if (Global.state.ChipRegister.TryGetValue("second_gazou_scroll_y", out string second_gazou_scroll_y_value)) second_gazou_scroll_y = int.Parse(second_gazou_scroll_y_value);

                    Image SecondHaikeiOrig = DrawSecondHaikeiOrig;
                    if (Global.state.EdittingStage == 1) SecondHaikeiOrig = DrawSecondHaikei2Orig;
                    else if (Global.state.EdittingStage == 2) SecondHaikeiOrig = DrawSecondHaikei3Orig;
                    else if (Global.state.EdittingStage == 3) SecondHaikeiOrig = DrawSecondHaikei4Orig;
                    if (SecondHaikeiOrig != null) g.DrawImage(SecondHaikeiOrig, new Rectangle(new Point(LogicalToDeviceUnits(second_gazou_scroll_x), LogicalToDeviceUnits(second_gazou_scroll_y)), LogicalToDeviceUnits(SecondHaikeiOrig.Size)));
                }
            }
            if (!Global.state.MapEditMode)
            {
                // セカンド背景画像固定表示
                viewSecondHaikei(1);
                // 背景画像固定表示
                if (Global.state.ChipRegister.TryGetValue("gazou_scroll", out string gazou_scroll) && int.Parse(gazou_scroll) == 11)
                {
                    int gazou_scroll_x = default, gazou_scroll_y = default;
                    if (Global.state.ChipRegister.TryGetValue("gazou_scroll_x", out string gazou_scroll_x_value)) gazou_scroll_x = int.Parse(gazou_scroll_x_value);
                    if (Global.state.ChipRegister.TryGetValue("gazou_scroll_y", out string gazou_scroll_y_value)) gazou_scroll_y = int.Parse(gazou_scroll_y_value);

                    Image HaikeiOrig = DrawHaikeiOrig;
                    if (Global.state.EdittingStage == 1) HaikeiOrig = DrawHaikei2Orig;
                    else if (Global.state.EdittingStage == 2) HaikeiOrig = DrawHaikei3Orig;
                    else if (Global.state.EdittingStage == 3) HaikeiOrig = DrawHaikei4Orig;
                    if (HaikeiOrig != null) g.DrawImage(HaikeiOrig, new Rectangle(new Point(LogicalToDeviceUnits(gazou_scroll_x), LogicalToDeviceUnits(gazou_scroll_y)), LogicalToDeviceUnits(HaikeiOrig.Size)));
                }
            }
            else if (DrawChizuOrig != null)
            {
                g.DrawImage(DrawChizuOrig, new Rectangle(new Point(LogicalToDeviceUnits(-16), LogicalToDeviceUnits(-24)), LogicalToDeviceUnits(DrawChizuOrig.Size)));
            }

            ChipsData chipsData;
            ChipData c;
            List<KeepDrawData> list = [];
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Size chipsize = Global.cpd.runtime.Definitions.ChipSize;
            Runtime.DefinedData.StageSizeData MapSize = Global.cpd.project.Runtime.Definitions.MapSize;
            Runtime.DefinedData.StageSizeData StageSize = CurrentStageSize;
            Runtime.DefinedData.LayerSizeData LayerSize = CurrentLayerSize;

            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.QuestionBlock && objectPreviewTicks >= 4)
            {
                foreach (var effect in objectPreviewMapEffects)
                {
                    if (effect.Value == 0) continue;
                    if (region is Rectangle area && !area.Contains(effect.Key)) continue;
                    int pattern = effect.Value switch
                    {
                        9 => 90 + (objectPreviewFrame + 1) / 2 % 4,
                        10 => 30,
                        _ => effect.Value
                    };
                    g.DrawImage(DrawChipOrig,
                        new Rectangle(LogicalToDeviceUnits(effect.Key.X * 32), LogicalToDeviceUnits(effect.Key.Y * 32),
                            LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                        new Rectangle(pattern % 10 * 32, pattern / 10 * 32, 32, 32), GraphicsUnit.Pixel);
                }
            }

            if (Global.state.Use3rdMapDataCurrently)
            {
                foreach (Point cell in GetScanCells(new Size(StageSize.x, StageSize.y), region, wideCells))
                {
                    int num = cell.Y;
                    int num2 = cell.X;
                    string text;
                    if (foreground)
                    {
                        text = Global.cpd.EditingMap.GetCell(num, num2, true, 1);
                    }
                    else
                    {
                        text = Global.cpd.EditingLayers[layerIndex].GetCell(num, num2, true, 1);
                    }
                    if (!ErasedBlock4(text, cell) && !ReplacedMapTile(cell) &&
                        (!Global.config.draw.SkipFirstChip
                            || (
                                (!foreground || !text.Equals(Global.cpd.Mapchip[0].code))
                                && (foreground || !text.Equals(Global.cpd.Layerchip[0].code))
                                )
                        ) && (
                            (foreground && DrawItemCodeRef.ContainsKey(text))
                            || (!foreground && DrawLayerCodeRef.ContainsKey(text))
                        )
                    )
                    {
                        if (foreground)
                        {
                            chipsData = DrawItemCodeRef[text];
                        }
                        else
                        {
                            chipsData = DrawLayerCodeRef[text];
                        }
                        c = ApplyObjectPreview(Resolve(text, chipsData), cell, foreground);
                        if (CanSkip(c, num2, num))
                        {
                        }
                        else if (c.size != default) // 標準サイズより大きい
                        {
                            DrawExtendSizeMap(c, g, cell, foreground, chipsData.character, layerIndex);
                        }
                        else
                        { // 標準サイズの画像はリストに追加後、↓で描画
                            list.Add(new KeepDrawData(c, cell, chipsData.character, chipsData.idColor));
                        }
                    }
                }
            }
            else
            {
                Size grid = Global.state.MapEditMode ? new Size(MapSize.x, MapSize.y) : new Size(StageSize.x, StageSize.y);
                foreach (Point cell in GetScanCells(grid, region, wideCells))
                {
                    int num = cell.Y;
                    int num2 = cell.X;
                    string text;
                    if (foreground)
                    {
                        if (Global.state.MapEditMode)
                        {
                            text = Global.cpd.EditingMap.GetCell(num, num2, false, MapSize.bytesize);
                        }
                        else
                        {
                            text = Global.cpd.EditingMap.GetCell(num, num2, false, StageSize.bytesize);
                        }
                    }
                    else
                    {
                        text = Global.cpd.EditingLayer.GetCell(num, num2, false, LayerSize.bytesize);
                    }
                    if (!ErasedBlock4(text, cell) && !ReplacedMapTile(cell) &&
                        (!Global.config.draw.SkipFirstChip
                            || (
                                (!foreground || !text.Equals(Global.cpd.Mapchip[0].character))
                                && (foreground || !text.Equals(Global.cpd.Layerchip[0].character))
                                )
                        ) && (
                            (foreground && DrawItemRef.ContainsKey(text))
                            || (!foreground && DrawLayerRef.ContainsKey(text))
                        )
                    )
                    {
                        if (Global.state.MapEditMode) chipsData = DrawWorldRef[text];
                        else if (foreground)
                        {
                            chipsData = DrawItemRef[text];
                        }
                        else
                        {
                            chipsData = DrawLayerRef[text];
                        }
                        c = ApplyObjectPreview(Resolve(text, chipsData), cell, foreground);
                        if (CanSkip(c, num2, num))
                        {
                        }
                        else if (c.size != default) // 標準サイズより大きい
                        {
                            DrawExtendSizeMap(c, g, cell, foreground, chipsData.character, layerIndex);
                        }
                        else
                        { // 標準サイズの画像はリストに追加後、↓で描画
                            list.Add(new KeepDrawData(c, cell, chipsData.character));
                        }
                    }
                }
            }
            foreach (KeepDrawData keepDrawData in list)
            {
                ChipData cschip = keepDrawData.cd;
                DrawNormalSizeMap(cschip, g, keepDrawData.pos, foreground, keepDrawData.chara, keepDrawData.pos.X, layerIndex);
                if (keepDrawData.idColor != null)
                {
                    ChipRenderer.DrawIdColorMark(g, new Point(LogicalToDeviceUnits(keepDrawData.pos.X * chipsize.Width), LogicalToDeviceUnits(keepDrawData.pos.Y * chipsize.Height)), keepDrawData.idColor, this);
                }
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.Yachamo &&
                objectPreviewBeamAge > 14)
            {
                using Brush brush = new SolidBrush(Color.FromArgb(192, Global.cpd.project.Config.Grenade1));
                g.FillRectangle(brush,
                    LogicalToDeviceUnits(objectPreviewPoint.X * 32 + Math.Min(objectPreviewBeamTip, objectPreviewBeamEnd)),
                    LogicalToDeviceUnits(objectPreviewPoint.Y * 32 + 9),
                    LogicalToDeviceUnits(Math.Abs(objectPreviewBeamTip - objectPreviewBeamEnd) + 1),
                    LogicalToDeviceUnits(14));
                GraphicsState state = g.Save();
                TranslateTransform(g, objectPreviewPoint.X * 32 + objectPreviewX + 16,
                    objectPreviewPoint.Y * 32 + objectPreviewY + 16);
                if (objectPreviewVelocity > 0) g.ScaleTransform(-1, 1);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(-LogicalToDeviceUnits(16), -LogicalToDeviceUnits(16), LogicalToDeviceUnits(32), LogicalToDeviceUnits(32)),
                    new Rectangle(256, 480, 32, 32), GraphicsUnit.Pixel);
                g.Restore(state);
            }
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.FallingKey &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData fallingKey))
            {
                ChipData chip = ResolveChipData(fallingKey);
                g.DrawImage(DrawChipOrig,
                    new Rectangle(LogicalToDeviceUnits(objectPreviewPoint.X * chipsize.Width + objectPreviewX),
                        LogicalToDeviceUnits(objectPreviewPoint.Y * chipsize.Height + objectPreviewY),
                        LogicalToDeviceUnits(chipsize.Width), LogicalToDeviceUnits(chipsize.Height)),
                    new Rectangle(chip.pattern, chipsize), GraphicsUnit.Pixel);
            }
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Turtle or ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi)
                DrawWalkingEnemyPreview(g, objectPreviewPoint);
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Mariri or ObjectAnimationPreview.Kind.Pikachie)
                DrawJumpingEnemyPreview(g, objectPreviewPoint);
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Chikorin or
                    >= ObjectAnimationPreview.Kind.BossGrounderTurtle and <= ObjectAnimationPreview.Kind.BossGrounderMariri)
                DrawThrownEnemyPreview(g, objectPreviewPoint);
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss)
                DrawOriginalBossShots(g);
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.QuestionBlock &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData questionChips))
                DrawQuestionBlockPreview(g, ObjectAnimationPreview.GetQuestionContent(questionChips, ResolveChipData(questionChips)));
            if (foreground && ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.FireWall)
                DrawFireWallPreview(g);
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.FallingPlatform &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData fallingPlatformChips))
            {
                ChipData chip = ApplyObjectPreview(ResolveChipData(fallingPlatformChips), objectPreviewPoint, true);
                DrawExtendSizeMap(chip, g, objectPreviewPoint, true, fallingPlatformChips.character, layerIndex, true);
            }
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun && objectPreviewVariant is 54 or 55 &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData horizontalDossunsun))
            {
                ChipData chip = ApplyObjectPreview(ResolveChipData(horizontalDossunsun), objectPreviewPoint, true);
                DrawExtendSizeMap(chip, g, objectPreviewPoint, true, horizontalDossunsun.character, layerIndex, true);
            }
            if (foreground && ObjectPreviewIsCurrent &&
                objectPreviewKind is ObjectAnimationPreview.Kind.Seesaw or ObjectAnimationPreview.Kind.Swing or
                    ObjectAnimationPreview.Kind.SwingBar or ObjectAnimationPreview.Kind.SwingingT or
                    ObjectAnimationPreview.Kind.SwitchT or ObjectAnimationPreview.Kind.Rope &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData previewChips))
            {
                GraphicsState state = g.Save();
                TranslateTransform(g, objectPreviewPoint.X * 32, objectPreviewPoint.Y * 32);
                DrawSwingingPreview(g, ResolveChipData(previewChips));
                g.Restore(state);
            }
            if (!Global.state.MapEditMode)
            {
                // オリジナルボスを座標で設置する場合に描画
                if (Global.state.ChipRegister.TryGetValue("oriboss_v", out string oriboss_v) && int.Parse(oriboss_v) == 2 && foreground)
                {
                    int oriboss_x = default, oriboss_y = default;
                    if (Global.state.ChipRegister.TryGetValue("oriboss_x", out string oriboss_x_value)) oriboss_x = int.Parse(oriboss_x_value);
                    if (Global.state.ChipRegister.TryGetValue("oriboss_y", out string oriboss_y_value)) oriboss_y = int.Parse(oriboss_y_value);
                    if (ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss)
                        DrawOriginalBossPreview(g);
                    else if (DrawOribossOrig != null) g.DrawImage(DrawOribossOrig, new Rectangle(new Point(LogicalToDeviceUnits(oriboss_x * chipsize.Width), LogicalToDeviceUnits(oriboss_y * chipsize.Height)), LogicalToDeviceUnits(DrawOribossOrig.Size)));
                    if (Global.state.ChipRegister.TryGetValue("oriboss_ugoki", out string oriboss_ugoki) && Global.config.draw.ExtendDraw)
                    {
                        Point p = ChipRenderer.GetOribossExtensionPoint(int.Parse(oriboss_ugoki));
                        g.DrawImage(DrawExOrig, LogicalToDeviceUnits(oriboss_x * chipsize.Width), LogicalToDeviceUnits(oriboss_y * chipsize.Height), new Rectangle(p, chipsize), GraphicsUnit.Pixel);
                    }
                }
                // セカンド前景画像固定表示
                viewSecondHaikei(2);
            }
            list.Clear();
        }

        public void TransparentStageClip(Bitmap b, Rectangle stagearea)
        {
            Size chipSize = Global.cpd.runtime.Definitions.ChipSize;
            TransparentClip(b, new Rectangle(stagearea.X * chipSize.Width, stagearea.Y * chipSize.Height, stagearea.Width * chipSize.Width, stagearea.Height * chipSize.Height));
        }

        public unsafe void TransparentClip(Bitmap b, Rectangle area)
        {
            try
            {
                BitmapData bitmapData = b.LockBits(area, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte* ptr = (byte*)(void*)bitmapData.Scan0;
                for (int i = 0; i < area.Height; i++)
                {
                    for (int j = 0; j < area.Width; j++)
                    {
                        ptr[j * 4 + 3 + i * bitmapData.Stride] = 0;
                    }
                }
                b.UnlockBits(bitmapData);
            }
            catch
            {
                StageSourceToDrawBuffer();
            }
        }

        public unsafe void HalfTransparentBitmap(Bitmap b)
        {
            byte b2 = 125;
            byte b3 = 0;
            BitmapData bitmapData = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte* ptr = (byte*)(void*)bitmapData.Scan0;
            for (int i = 0; i < b.Height; i++)
            {
                int num = i * bitmapData.Stride;
                for (int j = 0; j < b.Width; j++)
                {
                    if (ptr[j * 4 + 3 + num] != b3)
                    {
                        ptr[j * 4 + 3 + num] = b2;
                    }
                }
            }
            b.UnlockBits(bitmapData);
        }

        // 全ピクセルの不透明度を半分にする（読み込み時間に響くため直接書き換える）
        public static unsafe void HalfTransparentBitmap2(Bitmap b)
        {
            // 乗算済みアルファなので、色もアルファと一緒に半分にする。
            BitmapData bitmapData = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            nint scan0 = bitmapData.Scan0;
            int stride = bitmapData.Stride, width = bitmapData.Width;
            Parallel.For(0, bitmapData.Height, y =>
            {
                uint* pixel = (uint*)((byte*)scan0 + (long)y * stride);
                for (uint* end = pixel + width; pixel < end; pixel++)
                {
                    // 4チャンネルそれぞれを(値+1)/2にする。
                    *pixel -= (*pixel >> 1) & 0x7F7F7F7Fu;
                }
            });
            b.UnlockBits(bitmapData);
        }

        public void CreateDrawItemReference()
        {
            DrawItemRef.Clear();
            foreach (ChipsData value in Global.cpd.Mapchip)
            {
                DrawItemRef.Add(value.character, value);
            }
            DrawWorldRef.Clear();
            foreach (ChipsData value2 in Global.cpd.Worldchip)
            {
                DrawWorldRef.Add(value2.character, value2);
            }
            if (CurrentProjectData.UseLayer)
            {
                DrawLayerRef.Clear();
                foreach (ChipsData value3 in Global.cpd.Layerchip)
                {
                    DrawLayerRef.Add(value3.character, value3);
                }
            }
            if (Global.cpd.project.Use3rdMapData)
            {
                CreateDrawItemCodeReference();
            }
        }
        public void CreateDrawItemCodeReference()
        {
            DrawItemCodeRef.Clear();
            foreach (ChipsData value in Global.cpd.Mapchip)
            {
                DrawItemCodeRef.Add(value.code, value);
            }
            foreach (ChipsData value in Global.cpd.VarietyChip)
            {
                DrawItemCodeRef.Add(value.code, value);
            }
            if (Global.cpd.CustomPartsChip != null)
            {
                foreach (ChipsData value in Global.cpd.CustomPartsChip)
                {
                    DrawItemCodeRef.Add(value.code, value);
                }
            }
            if (CurrentProjectData.UseLayer)
            {
                DrawLayerCodeRef.Clear();
                foreach (ChipsData value3 in Global.cpd.Layerchip)
                {
                    DrawLayerCodeRef.Add(value3.code, value3);
                }
            }
        }

        // 画像準備
        public void PrepareImages()
        {
            DisposeImageResources();
            string filename = Path.Combine(Global.cpd.where, Global.cpd.project.Config.PatternImage);
            if (!File.Exists(filename))
            {
                filename = Path.Combine(Global.cpd.where, DEFAULT_PATTERN_IMAGE);
                Global.cpd.project.Config.PatternImage = DEFAULT_PATTERN_IMAGE;
            }

            // パターン画像の読み込みと処理
            DrawChipOrig = LoadImageFromFile(filename);
            // DrawMask = CreateMaskFromImage(DrawChipOrig);
            LayerObject CurrentStageData = Global.state.EdittingStage switch
            {
                0 => Global.cpd.project.StageData,
                1 => Global.cpd.project.StageData2,
                2 => Global.cpd.project.StageData3,
                3 => Global.cpd.project.StageData4,
                _ => Global.cpd.project.StageData
            };
            var patternValue = CurrentStageData.Source;
            if (!string.IsNullOrEmpty(patternValue))
            {
                filename = Path.Combine(Global.cpd.where, patternValue);
                if (File.Exists(filename))
                {
                    DisposeAndSetNull(ref DrawChipOrig);
                    DrawChipOrig = LoadImageFromFile(filename);
                }
            }

            if (Global.cpd.runtime.Definitions.LayerSize.bytesize != 0)
            {
                // レイヤー画像の読み込みと処理
                filename = Path.Combine(Global.cpd.where, Global.cpd.project.Config.LayerImage);
                if (!File.Exists(filename))
                {
                    filename = Path.Combine(Global.cpd.where, DEFAULT_LAYER_IMAGE);
                    Global.cpd.project.Config.LayerImage = DEFAULT_LAYER_IMAGE;
                }
                DrawLayerOrig = new List<Image>(Global.cpd.LayerCount);
                DrawLayerOrigDefault = LoadImageFromFile(filename);
                // DrawLayerMask = CreateMaskFromImage(DrawLayerOrig[0]);
                List<LayerObject> CurrentLayerData = Global.state.EdittingStage switch
                {
                    0 => Global.cpd.project.LayerData,
                    1 => Global.cpd.project.LayerData2,
                    2 => Global.cpd.project.LayerData3,
                    3 => Global.cpd.project.LayerData4,
                    _ => Global.cpd.project.LayerData
                };
                for (int i = 0; i < Global.cpd.LayerCount; i++)
                {
                    DrawLayerOrig.Add(DrawLayerOrigDefault);  // レイヤー画像が設定されていない場合はデフォルトのレイヤー画像を使用
                    var layerValue = CurrentLayerData[i].Source;
                    if (!string.IsNullOrEmpty(layerValue))
                    {
                        filename = Path.Combine(Global.cpd.where, layerValue);
                        if (File.Exists(filename))
                        {
                            DrawLayerOrig[i] = LoadImageFromFile(filename);
                        }
                    }
                }
            }

            // オリジナルボス画像の読み込み（設定されている場合）
            if (Global.cpd.project.Config.OribossImage != null)
            {
                filename = Path.Combine(Global.cpd.where, Global.cpd.project.Config.OribossImage);
                try
                {
                    DrawOribossOrig = LoadImageFromFile(filename);
                    // DrawOribossMask = CreateMaskFromImage(DrawOribossOrig);
                }
                catch
                {
                    DrawOribossOrig = null;
                }
            }

            // 拡張チップ画像の読み込みと処理
            filename = Path.Combine(Global.cpd.where, Global.cpd.runtime.Definitions.ChipExtender);
            DrawExOrig = LoadImageFromFile(filename);
            DrawPatternExtensions = ChipRenderer.CreatePatternExtensions(DrawChipOrig, DrawExOrig, Global.cpd.runtime.Definitions.ChipSize);
            DrawExMask = CreateMaskFromImage(DrawExOrig);
            using (Bitmap drawExMask = DrawExMask)
            {
                DrawExMask = DrawEx.MakeMask(drawExMask);
            }
            DrawHaikeiOrig = setImage(Global.cpd.project.Config.HaikeiImage);// ステージ1背景画像
            DrawHaikei2Orig = setImage(Global.cpd.project.Config.HaikeiImage2);// ステージ2背景画像
            DrawHaikei3Orig = setImage(Global.cpd.project.Config.HaikeiImage3);// ステージ3背景画像
            DrawHaikei4Orig = setImage(Global.cpd.project.Config.HaikeiImage4);// ステージ4背景画像
            DrawSecondHaikeiOrig = setImage(Global.cpd.project.Config.SecondHaikeiImage);// ステージ1背景画像
            DrawSecondHaikei2Orig = setImage(Global.cpd.project.Config.SecondHaikeiImage2);// ステージ1背景画像
            DrawSecondHaikei3Orig = setImage(Global.cpd.project.Config.SecondHaikeiImage3);// ステージ1背景画像
            DrawSecondHaikei4Orig = setImage(Global.cpd.project.Config.SecondHaikeiImage4);// ステージ1背景画像
            DrawChizuOrig = setImage(Global.cpd.project.Config.ChizuImage);// 地図画面の背景
        }

        private static Image setImage(string source)
        {
            if (source != null)
            {
                var filename = Path.Combine(Global.cpd.where, source);
                try
                {
                    return LoadImageFromFile(filename);
                }
                catch
                {
                    return null;
                }
            }
            else { return null; }
        }

        // ヘルパーメソッドの定義（クラス内に追加）
        private static Image LoadImageFromFile(string filePath)
        {
            if (string.Equals(Path.GetExtension(filePath), ".webp", StringComparison.OrdinalIgnoreCase))
            {
                WebpImage webpImage = WebpDecoder.Decode(File.ReadAllBytes(filePath));
                Bitmap bitmap = new(webpImage.Width, webpImage.Height, PixelFormat.Format32bppArgb);
                try
                {
                    BitmapData bitmapData = bitmap.LockBits(
                        new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                        ImageLockMode.WriteOnly,
                        PixelFormat.Format32bppArgb);
                    try
                    {
                        byte[] rgba = webpImage.Rgba;
                        byte[] bgraRow = new byte[checked(webpImage.Width * 4)];
                        for (int y = 0; y < webpImage.Height; y++)
                        {
                            int rowOffset = checked(y * bgraRow.Length);
                            for (int x = 0; x < webpImage.Width; x++)
                            {
                                int pixelOffset = x * 4;
                                bgraRow[pixelOffset] = rgba[rowOffset + pixelOffset + 2];
                                bgraRow[pixelOffset + 1] = rgba[rowOffset + pixelOffset + 1];
                                bgraRow[pixelOffset + 2] = rgba[rowOffset + pixelOffset];
                                bgraRow[pixelOffset + 3] = rgba[rowOffset + pixelOffset + 3];
                            }
                            Marshal.Copy(bgraRow, 0, IntPtr.Add(bitmapData.Scan0, y * bitmapData.Stride), bgraRow.Length);
                        }
                    }
                    finally
                    {
                        bitmap.UnlockBits(bitmapData);
                    }

                    return bitmap;
                }
                catch
                {
                    bitmap.Dispose();
                    throw;
                }
            }

            using var stream = File.OpenRead(filePath);
            using var sourceImage = Image.FromStream(stream, false, false);
            return new Bitmap(sourceImage);
        }

        private static Bitmap CreateMaskFromImage(Image sourceImage)
        {
            var mask = new Bitmap(sourceImage.Width, sourceImage.Height);
            ColorMap[] remapTable =
            [
                new()
            ];

            using (ImageAttributes imageAttributes = new())
            {
                imageAttributes.SetRemapTable(remapTable);
                using Graphics graphics = Graphics.FromImage(mask);
                graphics.FillRectangle(Brushes.White, new Rectangle(0, 0, mask.Width, mask.Height));
                graphics.DrawImage(sourceImage, new Rectangle(0, 0, mask.Width, mask.Height), 0, 0, mask.Width, mask.Height, GraphicsUnit.Pixel, imageAttributes);
            }

            return mask;
        }

        private void DisposeImageResources()
        {
            chipBitmapCache.Clear();
            DisposeAndSetNull(ref DrawChipOrig);
            // DisposeAndSetNull(ref DrawMask);
            DisposeAndSetNull(ref DrawLayerOrig);
            // DisposeAndSetNull(ref DrawLayerMask);
            DisposeAndSetNull(ref DrawOribossOrig);
            // DisposeAndSetNull(ref DrawOribossMask);
            DisposeAndSetNull(ref DrawExOrig);
            DisposeAndSetNull(ref DrawPatternExtensions);
            DisposeAndSetNull(ref DrawExMask);
            DisposeAndSetNull(ref DrawHaikeiOrig);
            DisposeAndSetNull(ref DrawHaikei2Orig);
            DisposeAndSetNull(ref DrawHaikei3Orig);
            DisposeAndSetNull(ref DrawHaikei4Orig);
            DisposeAndSetNull(ref DrawSecondHaikeiOrig);
            DisposeAndSetNull(ref DrawSecondHaikei2Orig);
            DisposeAndSetNull(ref DrawSecondHaikei3Orig);
            DisposeAndSetNull(ref DrawSecondHaikei4Orig);
            DisposeAndSetNull(ref DrawChizuOrig);
        }

        private static void DisposeAndSetNull<T>(ref T disposable) where T : class, IDisposable
        {
            disposable?.Dispose();
            disposable = null;
        }

        private static void DisposeAndSetNull<T>(ref List<T> disposableList) where T : class, IDisposable
        {
            if (disposableList != null)
            {
                foreach (var item in disposableList)
                {
                    item?.Dispose();
                }
                disposableList.Clear();
                disposableList = null;
            }
        }

        protected unsafe override void OnPaint(PaintEventArgs e)
        {
            if (ForeLayerBmp == null)
            {
                return;
            }
            int num = (Width < (int)(ForeLayerBmp.Width * Global.config.draw.ZoomIndex)) ? Width : ((int)(ForeLayerBmp.Width * Global.config.draw.ZoomIndex));
            int num2 = (Height < (int)(ForeLayerBmp.Height * Global.config.draw.ZoomIndex)) ? Height : ((int)(ForeLayerBmp.Height * Global.config.draw.ZoomIndex));
            if (Global.config.draw.UseBufferingDraw && BufferingDraw && (bufpos != BufferCurrent || zi != Global.config.draw.ZoomIndex || DULayer != Global.state.DrawUnactiveLayer || TULayer != Global.state.TransparentUnactiveLayer || FLayer != Global.state.EditingForeground || EditMap != Global.state.EdittingStage))
            {
                bufpos = BufferCurrent;
                DULayer = Global.state.DrawUnactiveLayer;
                TULayer = Global.state.TransparentUnactiveLayer;
                FLayer = Global.state.EditingForeground;
                zi = Global.config.draw.ZoomIndex;
                EditMap = Global.state.EdittingStage;
                Size bufferSize = new((int)(ForeLayerBmp.Width * zi), (int)(ForeLayerBmp.Height * zi));
                if (ForegroundBuffer.Size != bufferSize || Global.state.StageSizeChanged)
                {
                    ForegroundBuffer.Dispose();
                    ForegroundBuffer = new Bitmap(bufferSize.Width, bufferSize.Height, PixelFormat.Format24bppRgb);
                    Global.state.StageSizeChanged = false;
                }
                // ここでは合成せず、全体を未合成にしておく。
                staleBufferRegion.MakeEmpty();
                staleBufferRegion.Union(new Rectangle(Point.Empty, bufferSize));
            }
            if (Global.config.draw.UseBufferingDraw && BufferingDraw)
            {
                Rectangle visible = Rectangle.Intersect(new Rectangle(Global.state.MapPoint, new Size(num, num2)),
                    new Rectangle(Point.Empty, ForegroundBuffer.Size));
                ComposeBuffer(visible);
                if (Global.config.draw.UseBufferingMemoryDraw)
                {
                    if (visible.Height > 0)
                    {
                        IntPtr hdc = e.Graphics.GetHdc();
                        BitmapData bitmapData = new();
                        ForegroundBuffer.LockBits(new Rectangle(0, 0, ForegroundBuffer.Width, ForegroundBuffer.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb, bitmapData);
                        Native.GDI32.BITMAPINFOHEADER bitmapinfoheader = default;
                        bitmapinfoheader.biSize = (uint)sizeof(Native.GDI32.BITMAPINFOHEADER);
                        bitmapinfoheader.biWidth = bitmapData.Width;
                        bitmapinfoheader.biHeight = -visible.Height; // 負の値は上から下の並び
                        bitmapinfoheader.biPlanes = 1;
                        bitmapinfoheader.biBitCount = 24;
                        IntPtr firstVisibleRow = bitmapData.Scan0 + visible.Y * bitmapData.Stride;
                        Native.GDI32.StretchDIBits(hdc, 0, 0, num, visible.Height, Global.state.MapPoint.X, 0, num, visible.Height, firstVisibleRow, (IntPtr)(void*)&bitmapinfoheader, 0U, 13369376U);
                        ForegroundBuffer.UnlockBits(bitmapData);
                        e.Graphics.ReleaseHdc(hdc);
                    }
                }
                else
                {
                    e.Graphics.DrawImage(ForegroundBuffer, new Rectangle(0, 0, num, num2), new Rectangle(Global.state.MapPoint, new Size(num, num2)), GraphicsUnit.Pixel);
                }
            }
            else
            {
                using (Brush brush2 = new SolidBrush(Global.state.Background))
                {
                    e.Graphics.FillRectangle(brush2, new Rectangle(0, 0, num, num2));
                }
                SetGraphicsInterpolationMode(e.Graphics);
                double num3 = 1.0 / Global.config.draw.ZoomIndex;
                DrawLayersToGraphics(e.Graphics, num, num2, num3);
            }
            if (DrawMode != DirectDrawMode.None)
            {
                Rectangle drawRectangle = DrawRectangle;
                drawRectangle.X *= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex);
                drawRectangle.Y *= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex);
                drawRectangle.Width *= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex);
                drawRectangle.Height *= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex);
                drawRectangle.X -= Global.state.MapPoint.X;
                drawRectangle.Y -= Global.state.MapPoint.Y;
                using Brush brush3 = new SolidBrush(Color.FromArgb(Global.config.draw.AlphaBlending ? 160 : 255, DrawEx.GetForegroundColor(Global.state.Background)));
                if (DrawMode == DirectDrawMode.Rectangle)
                {
                    e.Graphics.FillRectangle(brush3, drawRectangle);
                }
                else
                {
                    using Pen pen = new(brush3, (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex) / 4);
                    drawRectangle.X += (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex) / 2;
                    drawRectangle.Y += (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex) / 2;
                    drawRectangle.Width -= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex);
                    drawRectangle.Height -= (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex);
                    if (DrawMode == DirectDrawMode.RevLine)
                    {
                        e.Graphics.DrawLine(pen, new Point(drawRectangle.X, drawRectangle.Bottom), new Point(drawRectangle.Right, drawRectangle.Top));
                    }
                    else
                    {
                        e.Graphics.DrawLine(pen, drawRectangle.Location, new Point(drawRectangle.Right, drawRectangle.Bottom));
                    }
                }
            }
            if (Global.config.draw.DrawGrid)
            { // グリッドを表示

                // 横方向のグリッド
                int num4 = (int)(Global.state.MapPointTranslated.X % LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex);
                // 縦方向のグリッド
                int num5 = (int)(Global.state.MapPointTranslated.Y % LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex);

                DrawEx.DrawGridEx(e.Graphics, new Rectangle(0, (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex) - num5, num, num2), new Size(Global.definition.GridInterval, (int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * Global.config.draw.ZoomIndex)), Global.state.Background);

                DrawEx.DrawGridEx(e.Graphics, new Rectangle((int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex) - num4, 0, num, num2), new Size((int)(LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * Global.config.draw.ZoomIndex), Global.definition.GridInterval), Global.state.Background);
            }
            DrawPlaytestTrace(e.Graphics);
            DrawMessageOverlay(e.Graphics);
        }

        private void DrawPlaytestTrace(Graphics graphics)
        {
            if (!ShowPlaytestTrace || Global.state.MapEditMode) return;
            float scaleX = LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Width) * (float)Global.config.draw.ZoomIndex / 32f;
            float scaleY = LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize.Height) * (float)Global.config.draw.ZoomIndex / 32f;
            float lineWidth = Math.Max(2, LogicalToDeviceUnits(2));
            using Pen outerLine = new(Color.White, lineWidth + LogicalToDeviceUnits(2));
            using Pen line = new(Color.DeepSkyBlue, lineWidth);
            using GraphicsPath path = new();
            using Brush death = new SolidBrush(Color.Red);
            using Brush stuck = new SolidBrush(Color.Orange);
            PointF? previous = null;
            foreach (var entry in PlaytestTrace.Entries)
            {
                if (entry.Stage != Global.state.EdittingStage + 1) continue;
                PointF point = new(entry.Point.X * scaleX - Global.state.MapPoint.X, entry.Point.Y * scaleY - Global.state.MapPoint.Y);
                if (entry.Kind == "start")
                {
                    path.StartFigure();
                    previous = point;
                }
                else if (entry.Kind == "point")
                {
                    if (previous.HasValue) path.AddLine(previous.Value, point);
                    previous = point;
                }
                else if (entry.Kind == "death")
                {
                    previous = null;
                    path.StartFigure();
                }
            }
            if (path.PointCount > 0)
            {
                graphics.DrawPath(outerLine, path);
                graphics.DrawPath(line, path);
            }
            foreach (var entry in PlaytestTrace.Entries)
            {
                if (entry.Stage != Global.state.EdittingStage + 1 || entry.Kind is not ("death" or "stuck")) continue;
                PointF point = new(entry.Point.X * scaleX - Global.state.MapPoint.X, entry.Point.Y * scaleY - Global.state.MapPoint.Y);
                float radius = LogicalToDeviceUnits(5);
                float border = LogicalToDeviceUnits(1);
                graphics.FillEllipse(Brushes.White, point.X - radius - border, point.Y - radius - border, 2 * (radius + border), 2 * (radius + border));
                graphics.FillEllipse(entry.Kind == "death" ? death : stuck, point.X - radius, point.Y - radius, radius * 2, radius * 2);
            }
        }

        private static void SetGraphicsInterpolationMode(Graphics graphics)
        {
            if (Global.config.draw.StageInterpolation)
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            }
            else
            {
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            }
        }

        // 指定範囲のうち未合成の部分だけを合成する。
        private void ComposeBuffer(Rectangle visible)
        {
            if (visible.Width <= 0 || visible.Height <= 0 || !staleBufferRegion.IsVisible(visible))
            {
                return;
            }
            using (Graphics graphics = Graphics.FromImage(ForegroundBuffer))
            {
                graphics.Clip = staleBufferRegion;
                graphics.IntersectClip(visible);
                using (Brush brush = new SolidBrush(Global.state.Background))
                {
                    graphics.FillRectangle(brush, visible);
                }
                SetGraphicsInterpolationMode(graphics);
                DrawLayersToBuffer(graphics);
            }
            staleBufferRegion.Exclude(visible);
        }

        private void DrawLayersToBuffer(Graphics graphics)
        {
            DrawLayers(graphics,
                destRect => new Rectangle(new Point(0, 0), ForegroundBuffer.Size),
                (bitmap, destRect) => new Rectangle(0, 0, bitmap.Width, bitmap.Height));
        }

        private void DrawLayersToGraphics(Graphics graphics, int num, int num2, double scale)
        {
            DrawLayers(graphics,
                destRect => new Rectangle(0, 0, num, num2),
                (bitmap, destRect) => new Rectangle(Global.state.MapPointTranslated, new Size((int)(num * scale), (int)(num2 * scale))));
        }

        private void DrawLayers(Graphics graphics,
            Func<Bitmap, Rectangle> getDestRect,
            Func<Bitmap, Rectangle, Rectangle> getSrcRect)
        {
            if (CurrentProjectData.UseLayer && (!Global.state.EditingForeground || Global.state.DrawUnactiveLayer))
            {
                if (Global.state.EdittingLayerIndex == -1 || Global.state.DrawUnactiveLayer)
                {
                    if (Global.cpd.LayerCount <= Global.cpd.MainOrder)
                    {
                        DrawImageLayer(graphics, ForeLayerBmp, getDestRect, getSrcRect);
                    }
                    for (int i = Global.cpd.LayerCount - 1; i >= 0; i--)
                    {
                        DrawImageLayer(graphics, BackLayerBmp[i], getDestRect, getSrcRect);
                        if (i == Global.cpd.MainOrder)
                        {
                            DrawImageLayer(graphics, ForeLayerBmp, getDestRect, getSrcRect);
                        }
                    }
                }
                else
                {
                    DrawImageLayer(graphics, BackLayerBmp[Global.state.EdittingLayerIndex], getDestRect, getSrcRect);
                }
            }
            if (!CurrentProjectData.UseLayer || Global.state.EditingForeground)
            {
                DrawImageLayer(graphics, ForeLayerBmp, getDestRect, getSrcRect);
            }
        }

        private static void DrawImageLayer(Graphics graphics, Bitmap bitmap,
            Func<Bitmap, Rectangle> getDestRect,
            Func<Bitmap, Rectangle, Rectangle> getSrcRect)
        {
            var destRect = getDestRect(bitmap);
            var srcRect = getSrcRect(bitmap, destRect);
            graphics.DrawImage(bitmap, destRect, srcRect, GraphicsUnit.Pixel);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
        }

        void IDisposable.Dispose()
        {
            penPaintTimer?.Stop();
            penPaintTimer?.Dispose();
            DisposeImageResources();
            ForegroundBuffer.Dispose();
            staleBufferRegion.Dispose();
            DisposeAndSetNull(ref ForeLayerBmp);
            for (int i = 0; i < BackLayerBmp.Count; i++)
            {
                BackLayerBmp[i]?.Dispose();
                BackLayerBmp[i] = null;
            }
            GC.SuppressFinalize(this);
        }

    }
}
