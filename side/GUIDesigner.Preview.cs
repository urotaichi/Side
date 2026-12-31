using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MasaoPlus
{
    public partial class GUIDesigner
    {
        private bool switchPreviewOn;
        private readonly System.Windows.Forms.Timer objectPreviewTimer;
        private long objectPreviewLastTimestamp;
        private double objectPreviewElapsedMilliseconds;
        private bool objectPreviewBatch;
        private readonly System.Windows.Forms.Timer hoverPreviewTimer;
        private Cursor hoverPreviousCursor;
        private Point hoverClientPoint;
        private Point hoverAnchor;
        private string hoverCell;
        private Project hoverProject;
        private int hoverStage;
        private bool hoverMap;
        private int hoverMessageKind;
        private ObjectAnimationPreview.Kind hoverAnimationKind;
        private int hoverFireBarVariant;
        private long hoverActivated;
        private int hoverPage;
        private ObjectMessageOverlay messageOverlay;
        private ObjectAnimationPreview.Kind objectPreviewKind;
        private Project objectPreviewProject;
        private Point objectPreviewPoint;
        private int objectPreviewStage;
        private bool objectPreviewMap;
        private string objectPreviewCell;
        private int objectPreviewFrame;
        private Rectangle objectPreviewBounds;
        private int objectPreviewX;
        private int objectPreviewY;
        private int objectPreviewVelocity;
        private int objectPreviewSecondX;
        private int objectPreviewSecondVelocity;
        private bool objectPreviewRestrictedMovement;
        private bool objectPreviewSuppressed;
        private int objectPreviewAngle;
        private int objectPreviewSwitchState;
        private int objectPreviewFireBarVariant;
        private int objectPreviewVariant;
        private bool objectPreviewSwitchTarget;
        private bool objectPreviewSwitchInitial;
        private int objectPreviewTicks;
        private readonly Dictionary<Point, int> objectPreviewMapEffects = [];
        private int objectPreviewPlayerX;
        private int objectPreviewPlayerY;
        private string objectPreviewBaseCode;
        private bool objectPreviewCustom;
        private CustomPartsProperties objectPreviewCustomProperties;
        private readonly int[] objectPreviewGroupX = new int[3];
        private readonly int[] objectPreviewGroupDirection = new int[3];
        private readonly int[] objectPreviewGroupY = new int[3];
        private readonly bool[] objectPreviewGroupFalling = new bool[3];
        private readonly int[] objectPreviewGroupCurve = new int[3];
        private readonly List<(Point Origin, int Number)> objectPreviewCurvedSlopes = [];
        private readonly Dictionary<Point, (int Offset, int Velocity)> objectPreviewCurveMotion = [];
        private readonly List<Point> objectPreviewSparks = [];
        private readonly List<(Point Position, Point Velocity)> objectPreviewBubbles = [];
        private readonly List<(int Age, int Angle, int Offset)> objectPreviewHurricanes = [];
        private readonly List<(Point Position, Point Velocity, int Radius)> objectPreviewWaves = [];
        private readonly List<(Point Position, Point Velocity)> objectPreviewRocks = [];
        private readonly List<(PointF Position, PointF Velocity)> objectPreviewShocks = [];
        private readonly List<(Point Position, Point Velocity)> objectPreviewWaterShots = [];
        private readonly List<(Point Center, int Age, int Angle)> objectPreviewWaterHurricanes = [];
        private readonly List<(Point Position, Point Velocity, bool Grenade)> objectPreviewBombs = [];
        private readonly List<(Point Position, int Age, bool Grenade)> objectPreviewBombBlasts = [];
        private readonly List<(Point Position, Point Velocity, int Type)> objectPreviewDirectShots = [];
        private int objectPreviewBeamAge;
        private int objectPreviewBeamTip;
        private int objectPreviewBeamEnd;
        private int objectPreviewShockCounter;
        private int objectPreviewVolcanoInitialCounter;
        private string objectPreviewAbility;
        private int objectPreviewEnemyVariant;
        private bool objectPreviewExplicitEnemy;
        private readonly List<(Point Position, int Age)> objectPreviewExplosions = [];
        private readonly List<(Point Position, Point Velocity, bool Landed, int Wait, bool Falling)> objectPreviewThrownEnemies = [];
        private int objectPreviewGroupCount;
        private OriginalBossSimulation originalBossSimulation;
        private OriginalBossSimulation.Frame originalBossFrame;
        private readonly Dictionary<string, Image> originalBossImages = new(StringComparer.Ordinal);
        private readonly List<OriginalBossShot> originalBossShots = [];
        private sealed class OriginalBossShot
        {
            public int Code, Age, Method, Angle, Wait, BeamTip, BeamEnd;
            public float X, Y, VelocityX, VelocityY;
            public bool Blast, Landed, Falling;
        }
        public event EventHandler SwitchPreviewChanged;
        public bool SwitchPreviewOn => switchPreviewOn;
        public bool SupportsSwitchPreview =>
            string.Equals(Path.GetFileName(Global.cpd?.runtime?.Definitions?.Package), "CanvasMasao.js", StringComparison.OrdinalIgnoreCase);

        private bool SupportsLegacyObjectPreview =>
            string.Equals(Path.GetFileName(Global.cpd?.runtime?.Definitions?.Package), "CanvasMasao_v28.js", StringComparison.OrdinalIgnoreCase);

        private ObjectAnimationPreview.Kind GetObjectPreviewKind(ChipsData chips, ChipData chip)
        {
            var kind = ObjectAnimationPreview.GetKind(chips, chip);
            if (SupportsSwitchPreview && string.IsNullOrEmpty(chips.basecode) &&
                (chips.character == "Z" || chips.code == "90") &&
                Global.state.ChipRegister.TryGetValue("oriboss_v", out string oribossView) && oribossView == "3")
                return ObjectAnimationPreview.Kind.OriginalBoss;
            return SupportsSwitchPreview || (SupportsLegacyObjectPreview &&
                kind is ObjectAnimationPreview.Kind.WaterPlant or ObjectAnimationPreview.Kind.Candle or
                    ObjectAnimationPreview.Kind.Coin or ObjectAnimationPreview.Kind.QuestionBlock or ObjectAnimationPreview.Kind.FaceStar or
                    ObjectAnimationPreview.Kind.FireBar or ObjectAnimationPreview.Kind.ArtificialSun or ObjectAnimationPreview.Kind.FireRing or
                    ObjectAnimationPreview.Kind.MovingSemicircle or ObjectAnimationPreview.Kind.FallingPlatform or
                    ObjectAnimationPreview.Kind.Springboard or ObjectAnimationPreview.Kind.Dossunsun or
                    ObjectAnimationPreview.Kind.WorldDoor or ObjectAnimationPreview.Kind.VerticalPlatform or
                    ObjectAnimationPreview.Kind.HorizontalPlatform or ObjectAnimationPreview.Kind.DoublePlatform or
                    ObjectAnimationPreview.Kind.CounterclockwisePlatform or ObjectAnimationPreview.Kind.ClockwisePlatform or
                    ObjectAnimationPreview.Kind.RideableKaiole or ObjectAnimationPreview.Kind.Turtle or
                    ObjectAnimationPreview.Kind.PoppieUpDown or ObjectAnimationPreview.Kind.PoppieStraight or
                    ObjectAnimationPreview.Kind.Pikachie or ObjectAnimationPreview.Kind.Chikorin or
                    ObjectAnimationPreview.Kind.Hinorarashi or ObjectAnimationPreview.Kind.Mariri or
                    ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Mizutaro or
                    ObjectAnimationPreview.Kind.Airms or ObjectAnimationPreview.Kind.Taiking or
                    ObjectAnimationPreview.Kind.Kuragesso or
                    >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderMariri or
                    ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleBubble or
                    >= ObjectAnimationPreview.Kind.BossSenkuuzaGrenade and <= ObjectAnimationPreview.Kind.BossSenkuuzaJumpBarrier)
                ? kind : ObjectAnimationPreview.Kind.None;
        }

        private int GetObjectPreviewEnemyVariant(ChipsData chips, ChipData chip)
        {
            if (SupportsLegacyObjectPreview && chips.character is "E" or "P" or "R")
                return chip.value == "true" ? 1 : 2;
            return ObjectAnimationPreview.GetEnemyVariant(chips, chip);
        }

        private static CustomPartsProperties GetPreviewCustomProperties(ChipsData chips)
        {
            if (Global.cpd.CustomPartsChip != null)
                foreach (ChipsData custom in Global.cpd.CustomPartsChip)
                    if (custom.code == chips.code) return custom.Properties;
            return chips.Properties;
        }

        private static bool PreviewCustomPropertiesEqual(CustomPartsProperties left, CustomPartsProperties right)
        {
            var leftTiming = left.attack_timing;
            var rightTiming = right.attack_timing;
            left.attack_timing = null;
            right.attack_timing = null;
            return left.Equals(right) &&
                (leftTiming == null ? rightTiming == null : rightTiming != null && leftTiming.SequenceEqual(rightTiming));
        }

        public void SetSwitchPreview(bool value)
        {
            if (switchPreviewOn == value) return;
            switchPreviewOn = value;
            SwitchPreviewChanged?.Invoke(this, EventArgs.Empty);
            if (Global.cpd?.project == null) return;
            ClearChipResolveCache();
            UpdateForegroundBuffer();
            if (CurrentProjectData.UseLayer && !Global.state.EditingForeground && Global.state.TransparentUnactiveLayer)
                HalfTransparentBitmap2(ForeLayerBmp);
            Refresh();
        }

        private bool TryGetCoordinateBossAnchor(out Point anchor)
        {
            anchor = default;
            if (!SupportsSwitchPreview || Global.state.MapEditMode || DrawOribossOrig == null ||
                !Global.state.ChipRegister.TryGetValue("oriboss_v", out string version) || version != "2" ||
                !Global.state.ChipRegister.TryGetValue("oriboss_x", out string x) || !int.TryParse(x, out int xValue) ||
                !Global.state.ChipRegister.TryGetValue("oriboss_y", out string y) || !int.TryParse(y, out int yValue))
                return false;
            anchor = new Point(xValue, yValue);
            return !StageText.IsOverflow(anchor);
        }

        private bool TryGetHoverTarget(Point client, out Point anchor, out string cell, out int messageKind,
            out ObjectAnimationPreview.Kind animationKind)
        {
            anchor = default;
            cell = null;
            messageKind = 0;
            animationKind = ObjectAnimationPreview.Kind.None;
            if (!Global.config.draw.ObjectPreview || Global.cpd?.project == null || Global.cpd.runtime?.Definitions == null ||
                (!SupportsSwitchPreview && !SupportsLegacyObjectPreview) || !Global.state.EditingForeground ||
                !ClientRectangle.Contains(client) || MousePressed || CursorContextMenu.Visible ||
                CopyPaste == CopyPasteTool.Paste)
                return false;

            Size chipSize = LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize);
            double zoom = Global.config.draw.ZoomIndex;
            if (chipSize.Width <= 0 || chipSize.Height <= 0 || zoom <= 0) return false;
            Point point = new((int)((client.X + Global.state.MapPoint.X) / (chipSize.Width * zoom)),
                (int)((client.Y + Global.state.MapPoint.Y) / (chipSize.Height * zoom)));
            if (StageText.IsOverflow(point)) return false;
            if (ObjectPreviewIsCurrent && objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss &&
                originalBossFrame?.draw is OriginalBossSimulation.Drawing drawing &&
                originalBossImages.TryGetValue(drawing.image, out Image movingImage))
            {
                double pixelX = (client.X + Global.state.MapPoint.X) / (zoom * DeviceDpi / 96.0);
                double pixelY = (client.Y + Global.state.MapPoint.Y) / (zoom * DeviceDpi / 96.0);
                if (pixelX >= drawing.x - 32 && pixelX < drawing.x - 32 + movingImage.Width * drawing.scaleX &&
                    pixelY >= drawing.y - 320 && pixelY < drawing.y - 320 + movingImage.Height * drawing.scaleY)
                {
                    anchor = objectPreviewPoint;
                    cell = objectPreviewCell;
                    animationKind = ObjectAnimationPreview.Kind.OriginalBoss;
                    return true;
                }
            }
            if (TryGetCoordinateBossAnchor(out Point bossAnchor))
            {
                Size logicalChip = Global.cpd.runtime.Definitions.ChipSize;
                Rectangle bossBounds = new(bossAnchor.X, bossAnchor.Y,
                    (DrawOribossOrig.Width + logicalChip.Width - 1) / logicalChip.Width,
                    (DrawOribossOrig.Height + logicalChip.Height - 1) / logicalChip.Height);
                if (bossBounds.Contains(point))
                {
                    anchor = bossAnchor;
                    cell = StageText.GetStageChar(anchor);
                    animationKind = ObjectAnimationPreview.Kind.OriginalBoss;
                    return true;
                }
            }
            if (Global.state.MapEditMode)
            {
                anchor = point;
                cell = StageText.GetStageChar(point);
                messageKind = ObjectMessagePreview.GetWorldMessageKind(cell);
                animationKind = ObjectAnimationPreview.GetWorldKind(cell);
                if (animationKind != ObjectAnimationPreview.Kind.None)
                {
                    return true;
                }
            }
            else
            {
                if (!TryGetPreviewChip(point, out anchor, out ChipsData chips)) return false;
                cell = StageText.GetStageChar(anchor);
                ChipData chip = ResolveChipData(chips);
                messageKind = ObjectMessagePreview.GetMessageKind(chips, chip);
                animationKind = GetObjectPreviewKind(chips, chip);
                if (animationKind != ObjectAnimationPreview.Kind.None) return true;
            }
            return ObjectMessagePreview.CanPreview(Global.cpd.project.Config.Configurations, messageKind);
        }

        private void UpdateHoverPreview(Point client, MouseButtons buttons)
        {
            hoverClientPoint = client;
            if (buttons != MouseButtons.None ||
                !TryGetHoverTarget(client, out Point anchor, out string cell, out int messageKind,
                    out ObjectAnimationPreview.Kind animationKind))
            {
                StopHoverPreview();
                return;
            }
            int fireBarVariant = 0;
            if (animationKind == ObjectAnimationPreview.Kind.FireBar &&
                TryResolvePenChipByStageChar(cell, out ChipsData hoverChips))
                fireBarVariant = ObjectAnimationPreview.GetFireBarVariant(hoverChips, ResolveChipData(hoverChips));
            if (ReferenceEquals(hoverProject, Global.cpd.project) && hoverAnchor == anchor &&
                hoverCell == cell && hoverStage == Global.state.EdittingStage &&
                hoverMap == Global.state.MapEditMode && hoverMessageKind == messageKind &&
                hoverAnimationKind == animationKind && hoverFireBarVariant == fireBarVariant)
                return;

            StopHoverPreview();
            hoverProject = Global.cpd.project;
            hoverAnchor = anchor;
            hoverCell = cell;
            hoverStage = Global.state.EdittingStage;
            hoverMap = Global.state.MapEditMode;
            hoverMessageKind = messageKind;
            hoverAnimationKind = animationKind;
            hoverFireBarVariant = fireBarVariant;
            hoverPreviousCursor = Cursor;
            Cursor = Cursors.Hand;
            hoverActivated = Environment.TickCount64;
            if (ObjectMessagePreview.CanPreview(hoverProject.Config.Configurations, hoverMessageKind))
                messageOverlay = new ObjectMessageOverlay(hoverProject.Config.Configurations,
                    hoverMessageKind, SupportsLegacyObjectPreview, hoverMap);
            else
                StartObjectPreviewAt(hoverAnchor);
            Invalidate();
            hoverPreviewTimer.Start();
        }

        private void HoverPreviewTimer_Tick(object sender, EventArgs e)
        {
            Project previousProject = hoverProject;
            Point previousAnchor = hoverAnchor;
            long previousActivation = hoverActivated;
            UpdateHoverPreview(hoverClientPoint, MouseButtons.None);
            if (hoverProject == null || !ReferenceEquals(hoverProject, previousProject) ||
                hoverAnchor != previousAnchor || hoverActivated != previousActivation)
                return;

            long now = Environment.TickCount64;
            if (messageOverlay != null)
            {
                int interval = GetObjectPreviewInterval();
                int hoverInterval = Math.Clamp(interval / 2, 10, 50);
                if (hoverPreviewTimer.Interval != hoverInterval)
                    hoverPreviewTimer.Interval = hoverInterval;
                int page = (int)((now - hoverActivated) / 2000 % messageOverlay.PageCount);
                bool arrowVisible = ObjectMessageOverlay.IsArrowVisible(now - hoverActivated, interval);
                if (page != hoverPage || arrowVisible != messageOverlay.ArrowVisible)
                {
                    hoverPage = page;
                    messageOverlay.ArrowVisible = arrowVisible;
                    Invalidate();
                }
            }
        }

        private void StopHoverPreview()
        {
            hoverPreviewTimer?.Stop();
            if (hoverPreviewTimer != null) hoverPreviewTimer.Interval = 100;
            if (hoverPreviousCursor != null)
            {
                Cursor = hoverPreviousCursor;
                hoverPreviousCursor = null;
            }
            if (objectPreviewKind != ObjectAnimationPreview.Kind.None)
                StopObjectPreview();
            bool redrawMessage = messageOverlay != null;
            messageOverlay = null;
            hoverProject = null;
            hoverCell = null;
            hoverActivated = 0;
            hoverPage = 0;
            if (redrawMessage) Invalidate();
        }

        internal void ApplyPreviewSetting()
        {
            if (!Global.config.draw.ObjectPreview) StopHoverPreview();
        }

        private void DrawMessageOverlay(Graphics graphics)
        {
            if (messageOverlay == null || !ReferenceEquals(hoverProject, Global.cpd.project) ||
                hoverStage != Global.state.EdittingStage || hoverMap != Global.state.MapEditMode ||
                !Global.state.EditingForeground)
                return;
            Size size = messageOverlay.GetSize(hoverPage);
            float scale = (float)(Global.config.draw.ZoomIndex * DeviceDpi / 96.0);
            scale = Math.Min(scale, Math.Min(ClientSize.Width / (float)size.Width, ClientSize.Height / (float)size.Height));
            if (scale <= 0) return;
            Size chipSize = LogicalToDeviceUnits(Global.cpd.runtime.Definitions.ChipSize);
            float anchorX = (float)(hoverAnchor.X * chipSize.Width * Global.config.draw.ZoomIndex) - Global.state.MapPoint.X;
            float anchorY = (float)(hoverAnchor.Y * chipSize.Height * Global.config.draw.ZoomIndex) - Global.state.MapPoint.Y;
            float width = size.Width * scale, height = size.Height * scale;
            float x = Math.Clamp(anchorX + (float)(chipSize.Width * Global.config.draw.ZoomIndex) / 2 - width / 2, 0, Math.Max(0, ClientSize.Width - width));
            float y = anchorY - height - 4;
            if (y < 0) y = anchorY + (float)(chipSize.Height * Global.config.draw.ZoomIndex) + 4;
            y = Math.Clamp(y, 0, Math.Max(0, ClientSize.Height - height));
            messageOverlay.Draw(graphics, new PointF(x, y), scale, hoverPage, DrawChipOrig);
        }

        private bool ObjectPreviewIsCurrent =>
            objectPreviewKind != ObjectAnimationPreview.Kind.None &&
            !objectPreviewSuppressed &&
            ReferenceEquals(objectPreviewProject, Global.cpd.project) &&
            objectPreviewMap == Global.state.MapEditMode && objectPreviewStage == Global.state.EdittingStage;

        private bool ObjectPreviewUsesOffset =>
            objectPreviewKind is ObjectAnimationPreview.Kind.PoppieUpDown or ObjectAnimationPreview.Kind.VerticalPlatform or
                ObjectAnimationPreview.Kind.HorizontalPlatform or ObjectAnimationPreview.Kind.DoublePlatform or
                ObjectAnimationPreview.Kind.CounterclockwisePlatform or ObjectAnimationPreview.Kind.ClockwisePlatform or
                ObjectAnimationPreview.Kind.FallingPlatform or ObjectAnimationPreview.Kind.FallingKey or ObjectAnimationPreview.Kind.Dossunsun or
                ObjectAnimationPreview.Kind.RideableKaiole ||
            ObjectAnimationPreview.IsSwitchPlatform(objectPreviewKind);

        private ChipData ApplyObjectPreview(ChipData chip, Point point, bool foreground)
        {
            if (!foreground || !ObjectPreviewIsCurrent || point != objectPreviewPoint) return chip;
            chip = ObjectAnimationPreview.GetFrame(chip, objectPreviewKind, objectPreviewFrame, objectPreviewVariant);
            if (objectPreviewKind is ObjectAnimationPreview.Kind.SwitchStatic or ObjectAnimationPreview.Kind.SwitchBarrier &&
                TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData switchChips))
            {
                bool selected = objectPreviewTicks < 12 ? objectPreviewSwitchInitial : objectPreviewSwitchTarget;
                chip = ChipRenderer.GetSwitchPreview(ResolveChipData(switchChips), switchChips, selected);
                chip.xdraw = default;
                if (objectPreviewKind == ObjectAnimationPreview.Kind.SwitchBarrier && !chip.previewHidden)
                    chip.pattern = new Point(objectPreviewFrame % 2 == 0 ? 0 : 32, 384);
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.Door)
            {
                chip.xdraw = default;
                chip.previewHidden = objectPreviewTicks >= 13 || objectPreviewTicks % 4 is 1 or 2;
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.KeyDoor)
            {
                chip.xdraw = default;
                chip.previewHidden = objectPreviewTicks >= 8 || objectPreviewTicks % 4 is 0 or 1;
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.BreakingBlock)
                chip.xdraw = default;
            if (objectPreviewKind == ObjectAnimationPreview.Kind.FireBar)
                chip.xdraw = default;
            if (objectPreviewKind == ObjectAnimationPreview.Kind.RotatingDossunsun)
            {
                chip.rotate = objectPreviewAngle;
                chip.xdraw = default;
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.FaceStar)
            {
                var parameters = Global.cpd.project.Config.Configurations;
                string stageCount = parameters.FirstOrDefault(p => p.Name == "stage_max").Value;
                int maxStage = int.TryParse(stageCount, out int count) ? Math.Clamp(count, 1, 4) : 1;
                if (parameters.Any(p => p.Name == "stage_select" && p.Value == "2")) maxStage = 4;
                bool millennium = maxStage >= 2 && Global.state.EdittingStage + 1 >= maxStage;
                bool layered = SupportsSwitchPreview &&
                    (parameters.Any(p => p.Name == "layer_mode" && p.Value == "false") ||
                     parameters.Any(p => p.Name == "mcs_haikei_visible" && p.Value == "true"));
                chip = ObjectAnimationPreview.GetFaceStarFrame(chip, objectPreviewFrame, millennium, layered);
            }
            if (ObjectPreviewUsesOffset)
            {
                chip.previewOffset = new Point(objectPreviewX, objectPreviewY);
                chip.xdraw = default;
            }
            return chip;
        }

        private bool TryGetPreviewChip(Point clicked, out Point anchor, out ChipsData result)
        {
            bool IsPreviewable(Point point, out ChipsData data)
            {
                data = default;
                if (StageText.IsOverflow(point) ||
                    !TryResolvePenChipByStageChar(StageText.GetStageChar(point), out data) ||
                    data.Chips == null || data.Chips.Length == 0) return false;
                ChipData chip = ResolveChipData(data);
                return GetObjectPreviewKind(data, chip) != ObjectAnimationPreview.Kind.None ||
                    ObjectMessagePreview.GetMessageKind(data, chip) != 0;
            }

            anchor = clicked;
            if (IsPreviewable(clicked, out result)) return true;
            if (ForeLayerBmp == null || !wideChipCells.TryGetValue(ForeLayerBmp, out HashSet<Point> cells))
                return false;
            foreach (Point point in cells.OrderByDescending(p => p.Y).ThenByDescending(p => p.X))
            {
                if (point == clicked || !IsPreviewable(point, out ChipsData candidate)) continue;
                Rectangle bounds = GetPenChipStageRect(point, candidate);
                ChipData chip = ResolveChipData(candidate);
                Point offset = ObjectPreviewIsCurrent && ObjectPreviewUsesOffset && point == objectPreviewPoint
                    ? new Point(objectPreviewX, objectPreviewY)
                    : ChipRenderer.GetSwitchPreview(chip, candidate, switchPreviewOn).previewOffset;
                Size chipSize = Global.cpd.runtime.Definitions.ChipSize;
                Rectangle movedBounds = Rectangle.FromLTRB(
                    bounds.Left + (int)Math.Floor(offset.X / (double)chipSize.Width),
                    bounds.Top + (int)Math.Floor(offset.Y / (double)chipSize.Height),
                    bounds.Right + (int)Math.Ceiling(offset.X / (double)chipSize.Width),
                    bounds.Bottom + (int)Math.Ceiling(offset.Y / (double)chipSize.Height));
                if (!bounds.Contains(clicked) && !movedBounds.Contains(clicked)) continue;
                anchor = point;
                result = candidate;
                return true;
            }
            return false;
        }

        private void StartObjectPreview() => StartObjectPreviewAt(MouseStartPoint);

        private void StartObjectPreviewAt(Point point)
        {
            StopObjectPreview();
            if (!Global.config.draw.ObjectPreview || !Global.state.EditingForeground || StageText.IsOverflow(point))
                return;
            string cell = StageText.GetStageChar(point);
            bool coordinateBoss = TryGetCoordinateBossAnchor(out Point bossAnchor) && bossAnchor == point;
            ChipsData chips = default;
            ChipData chip = default;
            if (!coordinateBoss && Global.state.MapEditMode)
            {
                if (ObjectAnimationPreview.GetWorldKind(cell) == ObjectAnimationPreview.Kind.None ||
                    !DrawWorldRef.TryGetValue(cell, out chips)) return;
            }
            else if (!coordinateBoss && !TryResolvePenChipByStageChar(cell, out chips)) return;
            if (!coordinateBoss) chip = ResolveChipData(chips);
            var kind = coordinateBoss ? ObjectAnimationPreview.Kind.OriginalBoss :
                Global.state.MapEditMode ? ObjectAnimationPreview.GetWorldKind(cell) : GetObjectPreviewKind(chips, chip);
            if (kind == ObjectAnimationPreview.Kind.None) return;
            objectPreviewProject = Global.cpd.project;
            objectPreviewStage = Global.state.EdittingStage;
            objectPreviewMap = Global.state.MapEditMode;
            objectPreviewPoint = point;
            objectPreviewCell = cell;
            objectPreviewBounds = coordinateBoss ? new Rectangle(point, new Size(1, 1)) :
                objectPreviewMap ? new Rectangle(point.X, point.Y - 1, 1, 2) :
                GetPenChipStageRect(objectPreviewPoint, chips);
            objectPreviewFrame = 0;
            objectPreviewTicks = 0;
            objectPreviewSwitchInitial = switchPreviewOn;
            objectPreviewSwitchTarget = !switchPreviewOn;
            objectPreviewKind = kind;
            objectPreviewVariant = coordinateBoss ? -1 : ObjectAnimationPreview.GetAthleticNumber(chips, chip);
            objectPreviewMapEffects.Clear();
            objectPreviewAbility = Global.state.ChipRegister.TryGetValue("tokugi", out string previewAbility) ? previewAbility : null;
            objectPreviewEnemyVariant = coordinateBoss ? -1 : GetObjectPreviewEnemyVariant(chips, chip);
            objectPreviewBaseCode = string.IsNullOrEmpty(chips.basecode) ? chips.code : chips.basecode;
            objectPreviewCustom = !string.IsNullOrEmpty(chips.basecode);
            objectPreviewCustomProperties = objectPreviewCustom ? GetPreviewCustomProperties(chips) : default;
            if (objectPreviewCustomProperties.attack_timing != null)
                objectPreviewCustomProperties.attack_timing = [.. objectPreviewCustomProperties.attack_timing];
            objectPreviewExplicitEnemy = int.TryParse(objectPreviewBaseCode, out int previewCode) && previewCode >= 5000 && previewCode < 10000;
            objectPreviewCurvedSlopes.Clear();
            objectPreviewCurveMotion.Clear();
            if (kind is ObjectAnimationPreview.Kind.OriginalBoss or ObjectAnimationPreview.Kind.BossGrounderMariri or
                ObjectAnimationPreview.Kind.Mariri or ObjectAnimationPreview.Kind.Pikachie or
                ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Airms ||
                kind == ObjectAnimationPreview.Kind.Chikorin && objectPreviewEnemyVariant is 4 or 5 ||
                kind == ObjectAnimationPreview.Kind.Hinorarashi ||
                kind == ObjectAnimationPreview.Kind.Turtle && (cell is "B" or "66" or "5100" || objectPreviewBaseCode == "5100"))
                CollectPreviewCurvedSlopes();
            if (kind == ObjectAnimationPreview.Kind.OriginalBoss)
            {
                objectPreviewBounds = new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y);
                SetPreviewPlayerPosition(point);
                if (!StartOriginalBossSimulation(point))
                {
                    StopObjectPreview();
                    return;
                }
            }
            if (kind == ObjectAnimationPreview.Kind.FireBar)
            {
                objectPreviewFireBarVariant = ObjectAnimationPreview.GetFireBarVariant(chips, chip);
                objectPreviewAngle = ObjectAnimationPreview.FireBarInitialAngle(objectPreviewFireBarVariant);
                objectPreviewVelocity = ObjectAnimationPreview.FireBarVelocity(objectPreviewFireBarVariant);
                objectPreviewSwitchState = switchPreviewOn && objectPreviewFireBarVariant is >= 219 and <= 234 ? 2 : 0;
                if (objectPreviewSwitchState == 2)
                    objectPreviewAngle = ObjectAnimationPreview.FireBarSwitchTarget(objectPreviewFireBarVariant);
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 7, point.Y - 7, 15, 15));
            }
            if (kind == ObjectAnimationPreview.Kind.FireWall)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewVelocity = objectPreviewVariant is 51 or 52 ? -8 : 18;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    objectPreviewVariant == 51
                        ? new Rectangle(point.X, 0, 2, Global.state.GetCSSize.y)
                        : objectPreviewVariant == 52
                            ? new Rectangle(0, point.Y, Global.state.GetCSSize.x, 2)
                            : new Rectangle(point.X - 7, point.Y - 7, 15, 15));
            }
            if (kind == ObjectAnimationPreview.Kind.QuestionBlock && objectPreviewVariant == 43)
            {
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds, new Rectangle(point.X - 10, point.Y - 10, 21, 21));
                for (int y = Math.Max(0, point.Y - 10); y <= Math.Min(Global.state.GetCSSize.y - 1, point.Y + 10); y++)
                    for (int x = Math.Max(0, point.X - 10); x <= Math.Min(Global.state.GetCSSize.x - 1, point.X + 10); x++)
                    {
                        Point block = new(x, y);
                        string value = StageText.GetStageChar(block);
                        if (PreviewIsBlock4(value) &&
                            TryResolvePenChipByStageChar(value, out ChipsData blockChips))
                            objectPreviewBounds = Rectangle.Union(objectPreviewBounds, GetPenChipStageRect(block, blockChips));
                    }
            }
            if (kind == ObjectAnimationPreview.Kind.QuestionBlock &&
                objectPreviewVariant is 22 or 23 or 24 or >= 34 and <= 37 or >= 39 and <= 42)
                InitializeQuestionMapEffects(point);
            if (kind == ObjectAnimationPreview.Kind.QuestionBlock && objectPreviewVariant is >= 91 and <= 94)
            {
                objectPreviewX = objectPreviewVariant == 91 ? 16 : objectPreviewVariant == 92 ? -16 : 0;
                objectPreviewY = objectPreviewVariant == 93 ? -16 : objectPreviewVariant == 94 ? 24 : 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y);
            }
            objectPreviewRestrictedMovement = Global.state.ChipRegister.TryGetValue("tokugi", out string ability) &&
                ability is "10" or "12" or "13";
            if (kind is ObjectAnimationPreview.Kind.Pikachie or ObjectAnimationPreview.Kind.ChasingPikachie or ObjectAnimationPreview.Kind.Chikorin or ObjectAnimationPreview.Kind.Mariri or ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Mizutaro or ObjectAnimationPreview.Kind.Airms or ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso)
            {
                objectPreviewBubbles.Clear();
                objectPreviewShocks.Clear();
                objectPreviewWaterShots.Clear();
                objectPreviewWaterHurricanes.Clear();
                objectPreviewBombs.Clear();
                objectPreviewBombBlasts.Clear();
                objectPreviewDirectShots.Clear();
                objectPreviewThrownEnemies.Clear();
                objectPreviewBeamAge = 0;
                objectPreviewBeamTip = 0;
                objectPreviewBeamEnd = 0;
                objectPreviewSwitchState = kind == ObjectAnimationPreview.Kind.ChasingPikachie ? 3 :
                    kind == ObjectAnimationPreview.Kind.Mariri && objectPreviewEnemyVariant == 4 ?
                        objectPreviewCustom ? objectPreviewCustomProperties.interval >> 1 : 10 : 0;
                objectPreviewShockCounter = kind == ObjectAnimationPreview.Kind.Mariri && objectPreviewEnemyVariant == 2 ? 15 : 0;
                objectPreviewX = kind == ObjectAnimationPreview.Kind.Mizutaro && !objectPreviewExplicitEnemy && objectPreviewAbility == "14" ? 32 :
                    kind == ObjectAnimationPreview.Kind.Taiking && objectPreviewEnemyVariant == 1 &&
                        (objectPreviewExplicitEnemy || objectPreviewAbility is not ("14" or "15")) ? 16 : 0;
                objectPreviewY = kind == ObjectAnimationPreview.Kind.Taiking && objectPreviewEnemyVariant == 1 &&
                        (objectPreviewExplicitEnemy || objectPreviewAbility is not ("14" or "15")) ? -16 : 0;
                objectPreviewVelocity = -1;
                objectPreviewAngle = 0;
                SetPreviewPlayerPosition(point);
                SetPreviewPlayerForEnemy(kind, point);
                if (kind is ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Mizutaro)
                {
                    int originX = point.X * 32;
                    int direction = kind == ObjectAnimationPreview.Kind.Yachamo && objectPreviewEnemyVariant == 8 ? -1 :
                        kind == ObjectAnimationPreview.Kind.Yachamo && objectPreviewEnemyVariant == 9 ? 1 :
                        originX < 128 ? 1 :
                        originX + 128 >= Global.state.GetCSSize.x * 32 ? -1 :
                        objectPreviewPlayerX > originX + 8 ? 1 : -1;
                    objectPreviewPlayerX = originX + direction * 128;
                    objectPreviewPlayerY = point.Y * 32;
                    objectPreviewVelocity = direction;
                }
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y));
            }
            else if (kind is ObjectAnimationPreview.Kind.Volcano or ObjectAnimationPreview.Kind.InverseVolcano)
            {
                objectPreviewRocks.Clear();
                string scrollName = Global.state.EdittingStage switch
                {
                    1 => "scroll_mode_s", 2 => "scroll_mode_t", 3 => "scroll_mode_f", _ => "scroll_mode"
                };
                string scrollMode = Global.cpd.project.Config.Configurations
                    .FirstOrDefault(parameter => parameter.Name == scrollName).Value;
                objectPreviewVolcanoInitialCounter = kind == ObjectAnimationPreview.Kind.InverseVolcano && scrollMode is not ("2" or "3") ? 31 : 19;
                objectPreviewSwitchState = objectPreviewVolcanoInitialCounter;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds, new Rectangle(point.X - 20, point.Y - 20, 41, 41));
            }
            else if (kind is >= ObjectAnimationPreview.Kind.BossSenkuuzaBarrier and <= ObjectAnimationPreview.Kind.BossSenkuuzaJumpRotate)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewVelocity = -24;
                objectPreviewAngle = 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds, new Rectangle(point.X - 13, point.Y - 7, 21, 15));
            }
            else if (kind == ObjectAnimationPreview.Kind.PoppieUpDown)
            {
                objectPreviewX = 0;
                objectPreviewY = -12;
                objectPreviewVelocity = -4;
                objectPreviewPlayerX = 0;
                for (int y = 0; y < Global.state.GetCSSize.y; y++)
                    for (int x = 0; x < Global.state.GetCSSize.x; x++)
                    {
                        string stageCell = StageText.GetStageChar(new Point(x, y));
                        if (TryResolvePenChipByStageChar(stageCell, out ChipsData candidate) &&
                            (candidate.character == "A" || candidate.code == "65"))
                            objectPreviewPlayerX = x * 32;
                    }
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, point.Y - 3, 2, 5));
            }
            else if (kind == ObjectAnimationPreview.Kind.PoppieStraight)
            {
                objectPreviewGroupCount = chips.character == "J" || chips.code == "74" ? 3 : 1;
                objectPreviewGroupX[0] = 0;
                objectPreviewGroupX[1] = 80;
                objectPreviewGroupX[2] = 140;
                for (int i = 0; i < objectPreviewGroupCount; i++)
                    objectPreviewGroupDirection[i] = objectPreviewBaseCode == "5515" ? 1 : -1;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(0, point.Y - 2, Global.state.GetCSSize.x, 5));
            }
            else if (kind is ObjectAnimationPreview.Kind.PoppieFire or ObjectAnimationPreview.Kind.PoppieFire3 or
                ObjectAnimationPreview.Kind.PoppieBubble or ObjectAnimationPreview.Kind.PoppieHurricane or
                ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor or
                >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon or
                ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave or
                ObjectAnimationPreview.Kind.BossKaioleBubble or ObjectAnimationPreview.Kind.BossKaioleWhirlpool or
                ObjectAnimationPreview.Kind.BossKaioleRapid or ObjectAnimationPreview.Kind.BossKaioleHurricane or
                ObjectAnimationPreview.Kind.BossKaioleRotate)
            {
                objectPreviewSparks.Clear();
                objectPreviewBubbles.Clear();
                objectPreviewHurricanes.Clear();
                objectPreviewWaves.Clear();
                objectPreviewRocks.Clear();
                objectPreviewExplosions.Clear();
                objectPreviewThrownEnemies.Clear();
                objectPreviewY = 0;
                objectPreviewAngle = 0;
                objectPreviewSwitchState = 0;
                objectPreviewPlayerX = Math.Max(0, point.X * 32 - 128);
                objectPreviewPlayerY = point.Y * 32 - 16;
                if (kind is ObjectAnimationPreview.Kind.PoppieFire or ObjectAnimationPreview.Kind.PoppieFire3 or
                    ObjectAnimationPreview.Kind.PoppieBubble or ObjectAnimationPreview.Kind.PoppieHurricane)
                {
                    SetPreviewPlayerPosition(point);
                    objectPreviewY = kind == ObjectAnimationPreview.Kind.PoppieFire3 ? -64 : 0;
                    if (!PoppiePlayerInRange(kind == ObjectAnimationPreview.Kind.PoppieFire3 ? 320 :
                            kind == ObjectAnimationPreview.Kind.PoppieHurricane ? 228 : 288,
                        kind == ObjectAnimationPreview.Kind.PoppieFire3 ? 256 : 192,
                        kind == ObjectAnimationPreview.Kind.PoppieFire3 ? 160 : 128))
                    {
                        int direction = objectPreviewPlayerX > point.X * 32 + 8 || point.X < 2 ? 1 : -1;
                        objectPreviewPlayerX = point.X * 32 + direction * 128;
                        objectPreviewPlayerY = point.Y * 32 + objectPreviewY;
                    }
                    objectPreviewY = 0;
                    objectPreviewVelocity = objectPreviewPlayerX > point.X * 32 + 8 ? 1 : -1;
                }
                else if (kind == ObjectAnimationPreview.Kind.BossKaioleWave)
                    for (int y = 0; y < Global.state.GetCSSize.y; y++)
                        for (int x = 0; x < Global.state.GetCSSize.x; x++)
                        {
                            string stageCell = StageText.GetStageChar(new Point(x, y));
                            if (TryResolvePenChipByStageChar(stageCell, out ChipsData candidate) &&
                                (candidate.character == "A" || candidate.code == "65"))
                            {
                                objectPreviewPlayerX = x * 32;
                                objectPreviewPlayerY = y * 32;
                            }
                        }
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    kind is ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor or
                        >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon or
                        ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave or
                        ObjectAnimationPreview.Kind.BossKaioleBubble or ObjectAnimationPreview.Kind.BossKaioleWhirlpool or
                        ObjectAnimationPreview.Kind.BossKaioleRapid or ObjectAnimationPreview.Kind.BossKaioleHurricane or
                        ObjectAnimationPreview.Kind.BossKaioleRotate
                        ? new Rectangle(point.X - 20, point.Y - 20, 41, 41)
                        : kind == ObjectAnimationPreview.Kind.PoppieBubble
                        ? new Rectangle(point.X - 20, point.Y - 14, 22, 29)
                        : kind == ObjectAnimationPreview.Kind.PoppieHurricane
                        ? new Rectangle(point.X - 7, point.Y - 7, 15, 15)
                        : new Rectangle(0, point.Y - (kind == ObjectAnimationPreview.Kind.PoppieFire3 ? 2 : 0),
                            Global.state.GetCSSize.x, kind == ObjectAnimationPreview.Kind.PoppieFire3 ? 3 : 1));
                if (kind is >= ObjectAnimationPreview.Kind.BossGrounderTurtle and <= ObjectAnimationPreview.Kind.BossGrounderMariri)
                    objectPreviewBounds = new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y);
            }
            else if (kind is ObjectAnimationPreview.Kind.Turtle or ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi)
            {
                objectPreviewGroupCount = chips.character == "D" || chips.code == "68" ? 3 : 1;
                objectPreviewShocks.Clear();
                objectPreviewShockCounter = 0;
                if (kind is ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi)
                    SetPreviewPlayerPosition(point);
                for (int i = 0; i < objectPreviewGroupCount; i++)
                {
                    objectPreviewGroupX[i] = i * 75;
                    objectPreviewGroupY[i] = 0;
                    objectPreviewGroupDirection[i] = -1;
                    objectPreviewGroupFalling[i] = kind == ObjectAnimationPreview.Kind.ChasingTurtle;
                    objectPreviewGroupCurve[i] = -1;
                }
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y));
            }
            else if (kind == ObjectAnimationPreview.Kind.VerticalPlatform)
            {
                objectPreviewX = 8;
                objectPreviewY = -212;
                objectPreviewVelocity = 5;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(objectPreviewPoint.X, objectPreviewPoint.Y - 7, 4, 9));
            }
            else if (kind is ObjectAnimationPreview.Kind.HorizontalPlatform or ObjectAnimationPreview.Kind.DoublePlatform)
            {
                objectPreviewX = 208;
                objectPreviewY = 9;
                objectPreviewVelocity = -3;
                objectPreviewSecondX = 320;
                objectPreviewSecondVelocity = 3;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(objectPreviewPoint.X, objectPreviewPoint.Y, kind == ObjectAnimationPreview.Kind.DoublePlatform ? 20 : 10, 2));
            }
            else if (kind is ObjectAnimationPreview.Kind.CounterclockwisePlatform or ObjectAnimationPreview.Kind.ClockwisePlatform)
            {
                objectPreviewAngle = 0;
                objectPreviewX = 8;
                objectPreviewY = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(objectPreviewPoint.X, objectPreviewPoint.Y - 4, 12, 9));
            }
            else if (ObjectAnimationPreview.IsSwitchPlatform(kind))
            {
                Point delta = ObjectAnimationPreview.GetSwitchPlatformDelta(kind);
                objectPreviewX = 8 + (switchPreviewOn ? delta.X : 0);
                objectPreviewY = 8 + (switchPreviewOn ? delta.Y : 0);
                objectPreviewSwitchState = switchPreviewOn ? 2 : 0;
                Rectangle end = objectPreviewBounds;
                end.Offset(delta.X / 32, delta.Y / 32);
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds, end);
            }
            else if (kind == ObjectAnimationPreview.Kind.FallingPlatform)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewVelocity = 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, point.Y - 1, 4, Math.Max(1, Global.state.GetCSSize.y - point.Y + 1)));
            }
            else if (kind == ObjectAnimationPreview.Kind.RideableKaiole)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, point.Y, Math.Max(2, Global.state.GetCSSize.x - point.X), 2));
            }
            else if (kind == ObjectAnimationPreview.Kind.Dossunsun)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewSwitchState = 0;
                objectPreviewVelocity = 0;
                objectPreviewSecondVelocity = objectPreviewVariant == 55 ? 3 : -3;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    objectPreviewVariant is 11 or 12 or 13 or 14 or 17 or 53 or 54 or 55 or 146 or 147 or 150
                        ? new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y)
                        : new Rectangle(point.X - 7, point.Y - 5, 15, 12));
            }
            else if (kind == ObjectAnimationPreview.Kind.FallingKey)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, point.Y, 1, Global.state.GetCSSize.y - point.Y));
            }
            else if (kind == ObjectAnimationPreview.Kind.RotatingDossunsun)
            {
                objectPreviewAngle = 0;
                objectPreviewVelocity = objectPreviewVariant switch { 96 => -3, 97 => 3, 98 => -2, _ => 2 };
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 5, point.Y - 5, 11, 11));
            }
            else if (kind == ObjectAnimationPreview.Kind.ArtificialSun)
            {
                objectPreviewAngle = 0;
                objectPreviewVelocity = objectPreviewVariant is 127 or 129 ? -2 : 2;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 6, point.Y - 6, 13, 13));
            }
            else if (kind == ObjectAnimationPreview.Kind.FireRing)
            {
                objectPreviewAngle = 0;
                objectPreviewVelocity = objectPreviewVariant switch
                {
                    131 or 142 => -2, 132 or 143 => 2, 144 => -4, _ => 4
                };
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 1, point.Y - 1, 12, 12));
            }
            else if (kind == ObjectAnimationPreview.Kind.MovingSemicircle)
            {
                objectPreviewY = objectPreviewVariant is 134 or 136 ? -160 : 0;
                objectPreviewVelocity = objectPreviewVariant == 137 ? 0 : objectPreviewVariant is 134 or 136 ? 4 : -4;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, 0, 8, Global.state.GetCSSize.y));
            }
            else if (kind == ObjectAnimationPreview.Kind.FallingCircle)
            {
                objectPreviewY = 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 3, point.Y - 3, 7, Math.Max(7, Global.state.GetCSSize.y - point.Y + 3)));
            }
            else if (kind == ObjectAnimationPreview.Kind.BouncingCircle)
            {
                objectPreviewY = 0;
                objectPreviewVelocity = 0;
                objectPreviewBounds = new Rectangle(0, 0, Global.state.GetCSSize.x, Global.state.GetCSSize.y);
            }
            else if (kind is ObjectAnimationPreview.Kind.Seesaw or ObjectAnimationPreview.Kind.Swing or ObjectAnimationPreview.Kind.SwingBar or ObjectAnimationPreview.Kind.SwingingT or ObjectAnimationPreview.Kind.Rope)
            {
                objectPreviewAngle = kind == ObjectAnimationPreview.Kind.Seesaw
                    ? objectPreviewVariant == 26 ? -56 : objectPreviewVariant == 27 ? 56 : 0
                    : kind == ObjectAnimationPreview.Kind.SwingBar ? objectPreviewVariant == 30 ? 180 : 360
                    : kind == ObjectAnimationPreview.Kind.SwingingT ? 270
                    : objectPreviewVariant is >= 167 and <= 170 ? 270 : objectPreviewVariant == 154 ? 168 : 90;
                objectPreviewVelocity = kind == ObjectAnimationPreview.Kind.Seesaw
                    ? objectPreviewAngle == 56 ? -2 : 2
                    : kind == ObjectAnimationPreview.Kind.SwingBar ? objectPreviewVariant == 30 ? -26 : 26
                    : kind == ObjectAnimationPreview.Kind.SwingingT ? -30
                    : objectPreviewVariant == 154 ? 0
                    : objectPreviewVariant is 152 or 168 or 170 ? -22
                    : objectPreviewVariant is >= 151 and <= 154 or >= 167 and <= 170 ? 22 : 30;
                objectPreviewSecondX = kind == ObjectAnimationPreview.Kind.SwingingT ? 270 : 90;
                objectPreviewSecondVelocity = kind == ObjectAnimationPreview.Kind.SwingingT ? 30 : -30;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 8, point.Y - 8,
                        objectPreviewVariant is 29 or 59 ? 30 : objectPreviewVariant == 61 ? 27 : 17, 17));
            }
            else if (kind == ObjectAnimationPreview.Kind.Seaweed)
            {
                objectPreviewY = 100;
                objectPreviewVelocity = 0;
                objectPreviewSwitchState = 0;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 3, point.Y - 4, 8, 10));
            }
            else if (kind == ObjectAnimationPreview.Kind.SwitchT)
            {
                var (off, on) = ObjectAnimationPreview.GetSwitchTAngles(objectPreviewVariant);
                objectPreviewAngle = switchPreviewOn ? on : off;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 8, point.Y - 8, 17, 17));
            }
            else if (kind == ObjectAnimationPreview.Kind.BreakingBlock)
            {
                objectPreviewX = 0;
                objectPreviewY = 0;
                objectPreviewVelocity = -24;
                objectPreviewSecondVelocity = 12;
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X - 10, 0, 21, Global.state.GetCSSize.y));
            }
            else if (kind == ObjectAnimationPreview.Kind.QuestionBlock)
                objectPreviewBounds = Rectangle.Union(objectPreviewBounds,
                    new Rectangle(point.X, point.Y - 7, 1, 8));
            objectPreviewElapsedMilliseconds = 0;
            objectPreviewLastTimestamp = Stopwatch.GetTimestamp();
            objectPreviewTimer.Start();
            AddDirtyStageRect(objectPreviewBounds);
            FlushDirtyRegion();
        }

        private int GetObjectPreviewInterval()
        {
            string speed = Global.cpd.project.Config.Configurations
                .FirstOrDefault(parameter => parameter.Name == "game_speed").Value;
            return int.TryParse(speed, out int value)
                ? Math.Clamp(value, 10, 300) : 70;
        }

        private void ObjectPreviewTimer_Elapsed(object sender, EventArgs e)
        {
            if (!Global.config.draw.ObjectPreview || !ObjectPreviewIsCurrent)
            {
                ObjectPreviewTimer_Tick(sender, e);
                return;
            }
            long now = Stopwatch.GetTimestamp();
            double elapsed = (now - objectPreviewLastTimestamp) * 1000.0 / Stopwatch.Frequency;
            objectPreviewLastTimestamp = now;
            int interval = GetObjectPreviewInterval();
            objectPreviewElapsedMilliseconds = elapsed >= 500
                ? interval : objectPreviewElapsedMilliseconds + elapsed;

            int steps = 0;
            objectPreviewBatch = true;
            try
            {
                while (objectPreviewElapsedMilliseconds >= interval && steps < 5)
                {
                    objectPreviewElapsedMilliseconds -= interval;
                    steps++;
                    ObjectPreviewTimer_Tick(sender, e);
                    if (objectPreviewLastTimestamp != now || !ObjectPreviewIsCurrent) return;
                }
            }
            finally
            {
                objectPreviewBatch = false;
            }
            if (steps > 0)
            {
                AddDirtyStageRect(objectPreviewBounds);
                FlushDirtyRegion();
            }
        }

    }
}
