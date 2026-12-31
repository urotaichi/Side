using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MasaoPlus
{
    public partial class GUIDesigner
    {
        private void ObjectPreviewTimer_Tick(object sender, EventArgs e)
        {
            if (!Global.config.draw.ObjectPreview)
            {
                StopHoverPreview();
                return;
            }
            if (!ObjectPreviewIsCurrent || !Global.state.EditingForeground ||
                StageText.IsOverflow(objectPreviewPoint) ||
                StageText.GetStageChar(objectPreviewPoint) != objectPreviewCell)
            {
                StopObjectPreview();
                return;
            }
            bool coordinateBoss = objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss &&
                TryGetCoordinateBossAnchor(out Point bossAnchor) && bossAnchor == objectPreviewPoint;
            if (!objectPreviewMap && !coordinateBoss && (!TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData chips) ||
                GetObjectPreviewKind(chips, ResolveChipData(chips)) != objectPreviewKind ||
                ObjectAnimationPreview.GetAthleticNumber(chips, ResolveChipData(chips)) != objectPreviewVariant ||
                (objectPreviewKind is ObjectAnimationPreview.Kind.Pikachie or ObjectAnimationPreview.Kind.Chikorin or ObjectAnimationPreview.Kind.Mariri or ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Mizutaro or ObjectAnimationPreview.Kind.Airms or ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso &&
                 GetObjectPreviewEnemyVariant(chips, ResolveChipData(chips)) != objectPreviewEnemyVariant) ||
                (objectPreviewKind == ObjectAnimationPreview.Kind.FireBar &&
                 ObjectAnimationPreview.GetFireBarVariant(chips, ResolveChipData(chips)) != objectPreviewFireBarVariant)))
            {
                StopObjectPreview();
                return;
            }
            if (objectPreviewCustom && TryResolvePenChipByStageChar(objectPreviewCell, out ChipsData customChips) &&
                !PreviewCustomPropertiesEqual(objectPreviewCustomProperties, GetPreviewCustomProperties(customChips)))
            {
                StartObjectPreviewAt(objectPreviewPoint);
                return;
            }
            objectPreviewRestrictedMovement = Global.state.ChipRegister.TryGetValue("tokugi", out string ability) &&
                ability is "10" or "12" or "13";
            if (objectPreviewKind is ObjectAnimationPreview.Kind.Pikachie or ObjectAnimationPreview.Kind.Chikorin or ObjectAnimationPreview.Kind.Mariri or ObjectAnimationPreview.Kind.Yachamo or ObjectAnimationPreview.Kind.Mizutaro or ObjectAnimationPreview.Kind.Airms or ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso or ObjectAnimationPreview.Kind.QuestionBlock &&
                ability != objectPreviewAbility)
            {
                StartObjectPreviewAt(objectPreviewPoint);
                return;
            }
            objectPreviewFrame = (objectPreviewFrame + 1) % 8;
            if (objectPreviewTicks < int.MaxValue) objectPreviewTicks++;
            foreach (var surface in objectPreviewCurvedSlopes)
            {
                if (!objectPreviewCurveMotion.TryGetValue(surface.Origin, out var motion)) continue;
                AdvanceBouncingCircle(surface.Origin, surface.Number, ref motion.Offset, ref motion.Velocity);
                objectPreviewCurveMotion[surface.Origin] = motion;
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.QuestionBlock &&
                objectPreviewVariant is >= 91 and <= 94 && objectPreviewTicks > 4)
                AdvanceDestructionCannonPreview();
            if (objectPreviewKind == ObjectAnimationPreview.Kind.OriginalBoss)
            {
                try
                {
                    originalBossFrame = originalBossSimulation.Step();
                    AdvanceOriginalBossShots(originalBossFrame.shots);
                }
                catch (Exception ex) when (ex is Jint.JintException or TimeoutException or System.Text.Json.JsonException)
                {
                    System.Diagnostics.Trace.TraceError("Original boss preview failed: {0}", ex);
                    StopHoverPreview();
                    MessageBox.Show(this, ex.Message, "オリジナルボスのプレビュー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.FireWall)
                AdvanceFireWallPreview();
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.RotatingDossunsun)
                objectPreviewAngle = (objectPreviewAngle + objectPreviewVelocity + 360) % 360;
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.ArtificialSun or ObjectAnimationPreview.Kind.FireRing)
                objectPreviewAngle = (objectPreviewAngle + objectPreviewVelocity + 360) % 360;
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.MovingSemicircle)
            {
                objectPreviewY += objectPreviewVelocity;
                if (objectPreviewVariant != 137)
                {
                    if (objectPreviewY <= -160) { objectPreviewY = -160; objectPreviewVelocity = 4; }
                    else if (objectPreviewY >= 0) { objectPreviewY = 0; objectPreviewVelocity = -4; }
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Chikorin)
                AdvanceChikorinPreview();
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.ChasingPikachie)
                AdvanceChasingPikachiePreview();
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Yachamo)
                AdvanceYachamoPreview();
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Mariri)
                AdvanceMaririPreview(ability);
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Pikachie)
                AdvancePikachiePreview();
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Airms)
                AdvanceAirmsPreview(ability);
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.Mizutaro or ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso)
                AdvanceAquaticEnemyPreview(ability);
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.Volcano or ObjectAnimationPreview.Kind.InverseVolcano)
            {
                bool inverse = objectPreviewKind == ObjectAnimationPreview.Kind.InverseVolcano;
                for (int i = objectPreviewRocks.Count - 1; i >= 0; i--)
                {
                    var rock = objectPreviewRocks[i];
                    Point velocity = rock.Velocity;
                    if (velocity.Y >= 5 && Math.Abs(velocity.X) > 2) velocity.X -= Math.Sign(velocity.X);
                    velocity.Y = inverse ? Math.Max(velocity.Y - 2, -12) : Math.Min(velocity.Y + 2, 12);
                    Point position = new(rock.Position.X + velocity.X, rock.Position.Y + Math.Max(velocity.Y, -16));
                    if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640)
                        objectPreviewRocks.RemoveAt(i);
                    else objectPreviewRocks[i] = (position, velocity);
                }
                int count = objectPreviewSwitchState;
                if (count < 52)
                {
                    count++;
                    if (count % 4 == 0)
                    {
                        int vx = inverse ? Random.Shared.Next(-12, 15) : Random.Shared.Next(-10, 10);
                        objectPreviewRocks.Add((new Point(vx, inverse ? 8 : -16), new Point(vx, inverse ? 28 : -30)));
                    }
                }
                else if (count < 63)
                {
                    count++;
                    if (count % 7 == 0)
                    {
                        int vx = inverse ? Random.Shared.Next(-12, 15) : Random.Shared.Next(-10, 10);
                        objectPreviewRocks.Add((new Point(vx, inverse ? 8 : -16), new Point(vx, inverse ? 28 : -30)));
                    }
                }
                else if (count < 140) count++;
                else count = objectPreviewVolcanoInitialCounter;
                objectPreviewSwitchState = count;
            }
            else if (objectPreviewKind is >= ObjectAnimationPreview.Kind.BossSenkuuzaBarrier and <= ObjectAnimationPreview.Kind.BossSenkuuzaJumpRotate)
            {
                bool fast = objectPreviewKind is ObjectAnimationPreview.Kind.BossSenkuuzaFastBarrier or ObjectAnimationPreview.Kind.BossSenkuuzaFastRotate;
                bool jump = objectPreviewKind is ObjectAnimationPreview.Kind.BossSenkuuzaJumpBarrier or ObjectAnimationPreview.Kind.BossSenkuuzaJumpRotate;
                bool rotate = objectPreviewKind >= ObjectAnimationPreview.Kind.BossSenkuuzaRotate;
                if (objectPreviewSwitchState is >= 5 and <= 25 or 30)
                    objectPreviewAngle += rotate ? (objectPreviewSwitchState == 30 ? 15 : -15) * (fast ? 2 : 1) : 2;
                if (objectPreviewSwitchState < 25) objectPreviewSwitchState++;
                else if (objectPreviewSwitchState is 25 or 30)
                {
                    bool outbound = objectPreviewSwitchState == 25;
                    objectPreviewX += jump ? (outbound ? -3 : 4) : outbound ? (fast ? -18 : -12) : fast ? 18 : 8;
                    if (jump)
                    {
                        objectPreviewVelocity = Math.Min(objectPreviewVelocity + 2, 24);
                        objectPreviewY += objectPreviewVelocity;
                        if (objectPreviewY >= 0)
                        {
                            objectPreviewY = 0;
                            objectPreviewVelocity = -24;
                            if (outbound && objectPreviewX <= -320 || !outbound && objectPreviewX >= 128)
                                objectPreviewSwitchState = outbound ? 30 : 40;
                        }
                    }
                    else if (outbound && objectPreviewX <= -320 || !outbound && objectPreviewX >= 128)
                    {
                        objectPreviewX = outbound ? -320 : 128;
                        objectPreviewSwitchState = outbound ? 30 : 40;
                    }
                }
                else
                {
                    objectPreviewX -= 2;
                    if (objectPreviewX <= 0) { objectPreviewX = 0; objectPreviewSwitchState = 0; }
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.FireBar)
                ObjectAnimationPreview.AdvanceFireBar(objectPreviewFireBarVariant, ref objectPreviewAngle,
                    ref objectPreviewVelocity, ref objectPreviewSwitchState, objectPreviewSwitchTarget);
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.FallingPlatform)
            {
                int delay = objectPreviewVariant == 3 ? 31 : 4;
                if (objectPreviewTicks > delay && objectPreviewSwitchState == 0 &&
                    objectPreviewY < Global.state.GetCSSize.y * 32)
                {
                    objectPreviewVelocity = Math.Min(objectPreviewVelocity + 1, 16);
                    objectPreviewY += objectPreviewVelocity;
                    int collisionY = objectPreviewPoint.Y * 32 + objectPreviewY + 13;
                    if (PreviewSolidAt(objectPreviewPoint.X * 32 + 32, collisionY))
                    {
                        objectPreviewY = collisionY / 32 * 32 - 14 - objectPreviewPoint.Y * 32;
                        objectPreviewSwitchState = 1;
                    }
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Seaweed)
            {
                if (objectPreviewSwitchState == 0)
                {
                    objectPreviewY += 5;
                    if (objectPreviewY >= 300) { objectPreviewY = 300; objectPreviewSwitchState = 1; objectPreviewVelocity = 0; }
                }
                else if (objectPreviewSwitchState == 2)
                {
                    objectPreviewY -= 5;
                    if (objectPreviewY <= 100) { objectPreviewY = 100; objectPreviewSwitchState = 3; objectPreviewVelocity = 0; }
                }
                else if (++objectPreviewVelocity >= 12)
                    objectPreviewSwitchState = objectPreviewSwitchState == 1 ? 2 : 0;
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun &&
                objectPreviewVariant is 11 or 53 or 54 or 55)
            {
                int left = objectPreviewPoint.X * 32 - 32;
                int top = objectPreviewPoint.Y * 32;
                if (objectPreviewVariant is 54 or 55)
                    AdvanceHorizontalDossunsun();
                else if (objectPreviewVariant == 11)
                {
                    int direction = Math.Sign(objectPreviewSecondVelocity);
                    objectPreviewX += direction * 3;
                    int x = left + objectPreviewX + (direction < 0 ? -1 : 96);
                    int y = top + objectPreviewY;
                    if (PreviewWallAt(x, y) || PreviewWallAt(x, y + 31) || PreviewWallAt(x, y + 63))
                    {
                        objectPreviewX = (direction < 0 ? x / 32 * 32 + 32 : x / 32 * 32 - 96) - left;
                        objectPreviewSecondVelocity *= -1;
                    }
                    else if (left + objectPreviewX <= 0 ||
                        left + objectPreviewX + 96 >= Global.state.GetCSSize.x * 32)
                    {
                        objectPreviewX = Math.Clamp(left + objectPreviewX, 0,
                            Math.Max(0, Global.state.GetCSSize.x * 32 - 96)) - left;
                        objectPreviewSecondVelocity *= -1;
                    }
                }
                if (objectPreviewVariant is 11 or 53)
                {
                    int delta;
                    if (objectPreviewVariant == 11)
                    {
                        objectPreviewVelocity = Math.Min(objectPreviewVelocity + 5, 100);
                        delta = (int)Math.Floor(objectPreviewVelocity / 10d);
                    }
                    else delta = Math.Sign(objectPreviewSecondVelocity) * 4;
                    objectPreviewY += delta;
                    int x = left + objectPreviewX;
                    int y = top + objectPreviewY + (delta < 0 ? 0 : 63);
                    if (delta != 0 && (PreviewWallAt(x, y) || PreviewWallAt(x + 31, y) ||
                        PreviewWallAt(x + 63, y) || PreviewWallAt(x + 95, y)))
                    {
                        objectPreviewY = (delta < 0 ? y / 32 * 32 + 32 : y / 32 * 32 - 64) - top;
                        if (objectPreviewVariant == 11) objectPreviewVelocity = delta < 0 ? 0 : -100;
                        else objectPreviewSecondVelocity *= -1;
                    }
                    else if (objectPreviewVariant == 53 &&
                        (top + objectPreviewY <= 0 || top + objectPreviewY + 64 >= Global.state.GetCSSize.y * 32))
                    {
                        objectPreviewY = Math.Clamp(top + objectPreviewY, 0,
                            Math.Max(0, Global.state.GetCSSize.y * 32 - 64)) - top;
                        objectPreviewSecondVelocity *= -1;
                    }
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.FallingKey)
            {
                if (objectPreviewTicks > 1)
                {
                    int x = objectPreviewPoint.X * 32 + 15;
                    int y = objectPreviewPoint.Y * 32 + objectPreviewY + 4;
                    if ((y + 31) % 32 <= 4 && PreviewMapValueAt(x, y + 31) >= 20)
                        y = (y + 31) / 32 * 32 - 32;
                    if (y < Global.state.GetCSSize.y * 32 + 32)
                        objectPreviewY = y - objectPreviewPoint.Y * 32;
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun && objectPreviewVariant is 146 or 147)
            {
                if ((objectPreviewVariant == 147 || objectPreviewTicks > 11) && objectPreviewSwitchState == 0)
                {
                    int x = objectPreviewPoint.X * 32 - 32;
                    int top = objectPreviewPoint.Y * 32;
                    int edge = top + objectPreviewY + 68;
                    if (PreviewMapValueAt(x, edge) >= 18 || PreviewMapValueAt(x + 31, edge) >= 18 ||
                        PreviewMapValueAt(x + 63, edge) >= 18 || PreviewMapValueAt(x + 95, edge) >= 18)
                    {
                        objectPreviewY = edge / 32 * 32 - 64 - top;
                        objectPreviewSwitchState = 1;
                    }
                    else if (top + objectPreviewY < Global.state.GetCSSize.y * 32)
                        objectPreviewY += 4;
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun && objectPreviewVariant == 150)
            {
                objectPreviewVelocity = Math.Min(objectPreviewVelocity + 5, 100);
                objectPreviewY += (int)Math.Floor(objectPreviewVelocity / 10d);
                int x = objectPreviewPoint.X * 32 - 32;
                int top = objectPreviewPoint.Y * 32;
                int edge = top + objectPreviewY + 63;
                if (objectPreviewVelocity >= 10 &&
                    (PreviewMapValueAt(x, edge) >= 20 || PreviewMapValueAt(x + 31, edge) >= 20 ||
                     PreviewMapValueAt(x + 63, edge) >= 20 || PreviewMapValueAt(x + 95, edge) >= 20))
                {
                    objectPreviewY = edge / 32 * 32 - 64 - top;
                    objectPreviewVelocity = -100;
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Dossunsun)
            {
                int delay = objectPreviewVariant is 8 or 9 or 10 or 15 or 16 or 17 ? 11 :
                    objectPreviewVariant == 12 ? 4 : objectPreviewVariant is 13 or 14 ? 1 : 8;
                if (objectPreviewSwitchState == 0 && objectPreviewTicks >= delay)
                    objectPreviewSwitchState = 1;
                else if (objectPreviewSwitchState == 1)
                {
                    if (objectPreviewVariant is 9 or 10 or 16)
                    {
                        int direction = objectPreviewVariant == 9 ? -1 : objectPreviewVariant == 10 ? 1 :
                            Math.Sign(objectPreviewSecondVelocity);
                        objectPreviewX = Math.Clamp(objectPreviewX + direction * 12, -160, 160);
                        int x = objectPreviewPoint.X * 32 - 32 + objectPreviewX + (direction < 0 ? -1 : 96);
                        int y = objectPreviewPoint.Y * 32;
                        if (PreviewWallAt(x, y) || PreviewWallAt(x, y + 31) || PreviewWallAt(x, y + 63))
                        {
                            objectPreviewX = (direction < 0 ? x / 32 * 32 + 32 : x / 32 * 32 - 96) -
                                (objectPreviewPoint.X * 32 - 32);
                            objectPreviewSwitchState = 2;
                        }
                        else if (Math.Abs(objectPreviewX) == 160) objectPreviewSwitchState = 2;
                    }
                    else
                    {
                        int direction = objectPreviewVariant is 8 or 13 ? -1 : objectPreviewVariant == 15
                            ? Math.Sign(objectPreviewSecondVelocity) : 1;
                        int speed = objectPreviewVariant == 12 ? 8 : objectPreviewVariant is 13 or 14 ? 4 : 12;
                        objectPreviewY += direction * speed;
                        int x = objectPreviewPoint.X * 32 - 32;
                        int y = objectPreviewPoint.Y * 32 + objectPreviewY + (direction < 0 ? -1 : 63);
                        if (PreviewWallAt(x, y) || PreviewWallAt(x + 31, y) ||
                            PreviewWallAt(x + 63, y) || PreviewWallAt(x + 95, y))
                        {
                            objectPreviewY = (direction < 0 ? y / 32 * 32 + 32 : y / 32 * 32 - 64) -
                                objectPreviewPoint.Y * 32;
                            objectPreviewSwitchState = 2;
                        }
                        else if (objectPreviewVariant is not (12 or 13 or 14 or 17) && Math.Abs(objectPreviewY) >= 128)
                        {
                            objectPreviewY = direction * 128;
                            objectPreviewSwitchState = 2;
                        }
                        else if (objectPreviewVariant is 12 or 14 or 17 && y >= Global.state.GetCSSize.y * 32)
                            objectPreviewSwitchState = 2;
                        else if (objectPreviewVariant == 13 && objectPreviewPoint.Y * 32 + objectPreviewY <= 0)
                        {
                            objectPreviewY = -objectPreviewPoint.Y * 32;
                            objectPreviewSwitchState = 2;
                        }
                    }
                }
                else if (objectPreviewSwitchState == 2 && objectPreviewVariant is not (12 or 13 or 14))
                {
                    if (objectPreviewVariant is 9 or 10 or 16)
                    {
                        objectPreviewX -= Math.Sign(objectPreviewX) * Math.Min(Math.Abs(objectPreviewX), 3);
                        if (objectPreviewX == 0)
                        {
                            if (objectPreviewVariant == 16) objectPreviewSecondVelocity *= -1;
                            objectPreviewSwitchState = 1;
                        }
                    }
                    else
                    {
                        objectPreviewY -= Math.Sign(objectPreviewY) * Math.Min(Math.Abs(objectPreviewY), 3);
                        if (objectPreviewY == 0)
                        {
                            if (objectPreviewVariant == 15) objectPreviewSecondVelocity *= -1;
                            objectPreviewSwitchState = 1;
                        }
                    }
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.Seesaw)
            {
                objectPreviewAngle += objectPreviewVelocity;
                if (objectPreviewAngle >= 56) { objectPreviewAngle = 56; objectPreviewVelocity = -2; }
                else if (objectPreviewAngle <= -56) { objectPreviewAngle = -56; objectPreviewVelocity = 2; }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.FallingCircle)
            {
                if (objectPreviewVariant == 138)
                    objectPreviewY = Math.Min(objectPreviewY + 2, Global.state.GetCSSize.y * 32 + 160);
                else if (objectPreviewSwitchState == 0)
                {
                    objectPreviewY += 3;
                    if (objectPreviewY >= 96) objectPreviewSwitchState = 1;
                }
                else
                {
                    objectPreviewY = Math.Max(0, objectPreviewY - 3);
                    if (objectPreviewY == 0) objectPreviewSwitchState = 0;
                }
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.BouncingCircle)
                AdvanceBouncingCircle(new Point(objectPreviewPoint.X * 32, objectPreviewPoint.Y * 32),
                    objectPreviewVariant, ref objectPreviewY, ref objectPreviewVelocity);
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.RideableKaiole && objectPreviewSwitchState == 0)
            {
                objectPreviewX += objectPreviewVariant == 62 ? 4 : 2;
                int collisionX = objectPreviewPoint.X * 32 + objectPreviewX + 79;
                int y = objectPreviewPoint.Y * 32;
                if (PreviewSolidAt(collisionX, y) || PreviewSolidAt(collisionX, y + 32))
                {
                    objectPreviewX = collisionX / 32 * 32 - 80 - objectPreviewPoint.X * 32;
                    objectPreviewSwitchState = 1;
                }
                else if (collisionX >= Global.state.GetCSSize.x * 32)
                    objectPreviewSwitchState = 1;
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.PoppieStraight)
            {
                for (int i = 0; i < objectPreviewGroupCount; i++)
                {
                    int direction = objectPreviewGroupDirection[i];
                    if (direction == 0) continue;
                    int speed = objectPreviewCustom ? objectPreviewCustomProperties.speed : 3;
                    int x = objectPreviewPoint.X * 32 + objectPreviewGroupX[i] + direction * speed;
                    int y = objectPreviewPoint.Y * 32 + (i == 1 ? -40 : i == 2 ? 38 : 0) + 31;
                    int wall = x + (direction < 0 ? -16 : 47);
                    if (direction < 0 && x < 16)
                    {
                        if (x <= -29) objectPreviewGroupDirection[i] = 0;
                    }
                    else if (PreviewMapValueAt(wall, y) >= 15)
                    {
                        x = wall / 32 * 32 + (direction < 0 ? 48 : -48);
                        objectPreviewGroupDirection[i] = -direction;
                    }
                    objectPreviewGroupX[i] = x - objectPreviewPoint.X * 32;
                }
            }
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.PoppieFire or ObjectAnimationPreview.Kind.PoppieFire3 or
                ObjectAnimationPreview.Kind.PoppieBubble or ObjectAnimationPreview.Kind.PoppieHurricane or
                ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor or
                >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon or
                ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave or
                ObjectAnimationPreview.Kind.BossKaioleBubble or ObjectAnimationPreview.Kind.BossKaioleWhirlpool or
                ObjectAnimationPreview.Kind.BossKaioleRapid or ObjectAnimationPreview.Kind.BossKaioleHurricane or
                ObjectAnimationPreview.Kind.BossKaioleRotate)
            {
                bool boss = objectPreviewKind is ObjectAnimationPreview.Kind.BossSenkuuzaGrenade or ObjectAnimationPreview.Kind.BossSenkuuzaMeteor or
                    >= ObjectAnimationPreview.Kind.BossGrounderEruption and <= ObjectAnimationPreview.Kind.BossGrounderCannon or
                    ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave or
                    ObjectAnimationPreview.Kind.BossKaioleBubble or ObjectAnimationPreview.Kind.BossKaioleWhirlpool or
                    ObjectAnimationPreview.Kind.BossKaioleRapid or ObjectAnimationPreview.Kind.BossKaioleHurricane or
                    ObjectAnimationPreview.Kind.BossKaioleRotate;
                for (int i = objectPreviewSparks.Count - 1; i >= 0; i--)
                {
                    Point spark = objectPreviewSparks[i];
                    int x = spark.X + objectPreviewVelocity * 12;
                    int absoluteX = objectPreviewPoint.X * 32 + x;
                    int y = objectPreviewPoint.Y * 32 + spark.Y + 15;
                    if (absoluteX <= -32 || absoluteX >= Global.state.GetCSSize.x * 32 ||
                        PreviewSolidAt(absoluteX + 8, y) || PreviewSolidAt(absoluteX + 23, y))
                        objectPreviewSparks.RemoveAt(i);
                    else
                        objectPreviewSparks[i] = new Point(x, spark.Y);
                }
                for (int i = objectPreviewBubbles.Count - 1; i >= 0; i--)
                {
                    var bubble = objectPreviewBubbles[i];
                    Point position = new(bubble.Position.X + bubble.Velocity.X, bubble.Position.Y + bubble.Velocity.Y);
                    int x = objectPreviewPoint.X * 32 + position.X;
                    int y = objectPreviewPoint.Y * 32 + position.Y;
                    if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640 ||
                        x <= -32 || x >= Global.state.GetCSSize.x * 32 ||
                        y <= -64 || y >= Global.state.GetCSSize.y * 32 + 64 ||
                        (!boss && PreviewSolidAt(x + 15, y + 15)))
                        objectPreviewBubbles.RemoveAt(i);
                    else
                        objectPreviewBubbles[i] = (position, bubble.Velocity);
                }
                for (int i = objectPreviewHurricanes.Count - 1; i >= 0; i--)
                {
                    var hurricane = objectPreviewHurricanes[i];
                    int age = hurricane.Age + 1;
                    bool whirlpool = objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleWhirlpool;
                    if (whirlpool ? age > 124 : age * 4 > (boss ? 576 : 204))
                        objectPreviewHurricanes.RemoveAt(i);
                    else objectPreviewHurricanes[i] = (age, hurricane.Angle +
                        (whirlpool ? 5 : age * 4 < 192 ? 3 : age * 4 < 288 ? 2 : 1), hurricane.Offset);
                }
                for (int i = objectPreviewWaves.Count - 1; i >= 0; i--)
                {
                    var wave = objectPreviewWaves[i];
                    bool straight = objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleStraightWave;
                    int maximum = straight ? 64 : 48;
                    int radius = wave.Radius;
                    Point position = wave.Position;
                    Point velocity = wave.Velocity;
                    if (radius < maximum)
                    {
                        radius = Math.Min(radius + 4, maximum);
                        if (!straight && radius == maximum)
                        {
                            int dx = objectPreviewPlayerX - (objectPreviewPoint.X * 32 + position.X);
                            int dy = objectPreviewPlayerY - (objectPreviewPoint.Y * 32 + position.Y);
                            int distance = (int)Math.Sqrt((double)dx * dx + (double)dy * dy);
                            velocity = distance < 32 ? new Point(-14, 0)
                                : new Point((int)(14.0 * dx / distance), (int)(14.0 * dy / distance));
                        }
                    }
                    else position.Offset(velocity);
                    if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640)
                        objectPreviewWaves.RemoveAt(i);
                    else objectPreviewWaves[i] = (position, velocity, radius);
                }
                for (int i = objectPreviewExplosions.Count - 1; i >= 0; i--)
                {
                    var blast = objectPreviewExplosions[i];
                    if (blast.Age >= 10) objectPreviewExplosions.RemoveAt(i);
                    else objectPreviewExplosions[i] = (blast.Position, blast.Age + 1);
                }
                for (int i = objectPreviewRocks.Count - 1; i >= 0; i--)
                {
                    var rock = objectPreviewRocks[i];
                    Point velocity = rock.Velocity;
                    if (objectPreviewKind is ObjectAnimationPreview.Kind.BossGrounderEruption or ObjectAnimationPreview.Kind.BossSenkuuzaGrenade)
                    {
                        if (velocity.Y >= 5 && Math.Abs(velocity.X) > 2)
                            velocity.X -= Math.Sign(velocity.X);
                        velocity.Y = objectPreviewKind == ObjectAnimationPreview.Kind.BossSenkuuzaGrenade
                            ? Math.Min(velocity.Y + 4, 28) : Math.Min(velocity.Y + 2, 12);
                    }
                    Point position = new(rock.Position.X + velocity.X,
                        rock.Position.Y + (objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderEruption ? Math.Max(velocity.Y, -16) : velocity.Y));
                    bool hitGround = objectPreviewKind == ObjectAnimationPreview.Kind.BossSenkuuzaGrenade &&
                        PreviewSolidAt(objectPreviewPoint.X * 32 + position.X + 15, objectPreviewPoint.Y * 32 + position.Y + 31);
                    if (hitGround)
                    {
                        int floorY = objectPreviewPoint.Y * 32 + position.Y + 31;
                        objectPreviewExplosions.Add((new Point(position.X, floorY / 32 * 32 - 16 - objectPreviewPoint.Y * 32), 1));
                    }
                    if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640 || hitGround)
                        objectPreviewRocks.RemoveAt(i);
                    else objectPreviewRocks[i] = (position, velocity);
                }
                AdvancePreviewThrownEnemies(
                    objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderMariri,
                    objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderHinorarashi);
                if (boss)
                {
                    if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleRotate)
                    {
                        objectPreviewSwitchState--;
                        objectPreviewAngle += objectPreviewSwitchState <= 100 ? 10 :
                            objectPreviewSwitchState <= 200 ? -5 : objectPreviewSwitchState <= 300 ? 2 : -2;
                        int? degree = objectPreviewSwitchState <= 0 ? 0 :
                            objectPreviewSwitchState <= 100 ? objectPreviewAngle switch
                            {
                                40 => 40, 70 => 70, 90 => 100, _ => null
                            } : objectPreviewSwitchState <= 200
                                ? objectPreviewAngle is 80 or 60 or 30 or 0 or -40 or -70 or -100 ? objectPreviewAngle : null
                                : objectPreviewSwitchState <= 300
                                ? objectPreviewAngle is -60 or -30 or 0 or 30 or 60 or 90 ? objectPreviewAngle : null
                                : objectPreviewAngle is 60 or 30 or 0 or -30 or -60 or -90 ? objectPreviewAngle : null;
                        if (degree.HasValue)
                        {
                            double radians = (((degree.Value + 180) % 360 + 360) % 360) * 3.14 / 180;
                            int vx = (int)Math.Floor(Math.Cos(radians) * 12);
                            int vy = (int)Math.Floor(Math.Sin(radians) * 8);
                            objectPreviewBubbles.Add((new Point(vx * 3, -16 + vy * 3), new Point(vx, vy)));
                        }
                        if (objectPreviewSwitchState <= 0) { objectPreviewAngle = 0; objectPreviewSwitchState = 100; }
                        else if (objectPreviewSwitchState <= 100 && objectPreviewAngle >= 90)
                        { objectPreviewAngle = 90; objectPreviewSwitchState = 200; }
                        else if (objectPreviewSwitchState <= 200 && objectPreviewAngle <= -100)
                        { objectPreviewAngle = -100; objectPreviewSwitchState = 300; }
                        else if (objectPreviewSwitchState <= 300 && objectPreviewAngle >= 90)
                        { objectPreviewAngle = 90; objectPreviewSwitchState = 400; }
                        else if (objectPreviewSwitchState > 300 && objectPreviewAngle <= -90)
                        { objectPreviewAngle = -90; objectPreviewSwitchState = 300; }
                    }
                    else
                        objectPreviewSwitchState++;
                    if (objectPreviewKind == ObjectAnimationPreview.Kind.BossSenkuuzaGrenade)
                    {
                        int count = objectPreviewSwitchState;
                        int vx = count switch { 1 => -5, 15 => -10, 29 => -15, 65 => -20, 80 => -5, 105 => -15, 147 => -10, _ => 0 };
                        if (vx != 0) objectPreviewRocks.Add((new Point(0, -16), new Point(vx, -32)));
                        if (count >= 237) objectPreviewSwitchState = 0;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossSenkuuzaMeteor)
                    {
                        int count = objectPreviewSwitchState;
                        if (count is 1 or 20 or 40 or 60 or 80 or 100 or 120 or 140 or
                            15 or 35 or 55 or 75 or 95 or 115 or 135 or 155)
                        {
                            int vy = count is 1 or 20 or 40 or 60 or 80 or 100 or 120 or 140 ? 9 : 11;
                            int x = -112 - count * 13 % 280;
                            objectPreviewRocks.Add((new Point(x - 8, -222 + vy * 2), new Point(-4, vy)));
                            if (count <= 55)
                                objectPreviewRocks.Add((new Point(32 - count * 7 % 80 - 8, -222 + vy * 2), new Point(-4, vy)));
                        }
                        if (count >= 250) objectPreviewSwitchState = 55;
                    }
                    else if (objectPreviewKind is >= ObjectAnimationPreview.Kind.BossGrounderTurtle and <= ObjectAnimationPreview.Kind.BossGrounderMariri)
                    {
                        int count = objectPreviewSwitchState;
                        int? vx = objectPreviewKind switch
                        {
                            ObjectAnimationPreview.Kind.BossGrounderTurtle => count switch
                            {
                                1 or 21 or 91 or 111 or 180 => -2, 5 or 95 or 170 => -4,
                                7 or 97 => -6, 9 or 99 => -8, _ => null
                            },
                            ObjectAnimationPreview.Kind.BossGrounderHinorarashi =>
                                count is 5 or 20 or 35 or 50 or 65 or 80 or 95 or 110 ? -3 : null,
                            _ => count switch
                            {
                                1 or 81 => -5, 15 or 95 or 165 => -3, 29 or 109 => -2, _ => null
                            }
                        };
                        if (vx.HasValue)
                            objectPreviewThrownEnemies.Add((new Point(0, -16),
                                new Point(vx.Value, objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderHinorarashi ? -22 : -28), false, 0, false));
                        if (count > 250) objectPreviewSwitchState = 250;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderCannon)
                    {
                        int count = objectPreviewSwitchState;
                        int degree = count switch
                        {
                            1 => 100, 8 => 80, 16 => 60, 24 => 40, 32 => 20, 40 => 0, 48 => 10,
                            64 => 30, 72 => 50, 80 => 70, 88 => 60, 96 => 40, 104 => 20, 112 => 0, _ => -1
                        };
                        if (degree >= 0)
                        {
                            double radians = (degree + 180) * 3.14 / 180;
                            Point velocity = new((int)Math.Floor(Math.Cos(radians) * 12), (int)Math.Floor(Math.Sin(radians) * 10));
                            objectPreviewRocks.Add((new Point(velocity.X * 2, velocity.Y * 2), velocity));
                        }
                        if (count >= 200) objectPreviewSwitchState = 0;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossGrounderEruption)
                    {
                        int count = objectPreviewSwitchState;
                        if (count is 3 or 14 or 20 or 130)
                        {
                            int vx = count == 3 ? 4 : count == 14 ? 6 : count == 20 ? 3 : 7;
                            int vy = count == 3 ? -18 : count == 14 ? -20 : count == 20 ? -24 : -30;
                            objectPreviewRocks.Add((new Point(-vx, -16), new Point(-vx, vy)));
                            objectPreviewRocks.Add((new Point(vx, -16), new Point(vx, vy)));
                        }
                        else if (count >= 28 && count <= 98 && count % 7 == 0)
                        {
                            int vx = (count / 7 * 7 % 20) - 15;
                            objectPreviewRocks.Add((new Point(vx, -16), new Point(vx, -30)));
                        }
                        if (count >= 150) objectPreviewSwitchState = 98;
                    }
                    else if (objectPreviewKind is ObjectAnimationPreview.Kind.BossKaioleWave or ObjectAnimationPreview.Kind.BossKaioleStraightWave)
                    {
                        int count = objectPreviewSwitchState;
                        bool straight = objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleStraightWave;
                        if (straight ? count is 5 or 45 or 85 : count is 5 or 35 or 65 or 110 or 185)
                            objectPreviewWaves.Add((new Point(0, -16), straight ? new Point(-14, 0) : Point.Empty, 4));
                        if (straight && count > 165) objectPreviewSwitchState = 4;
                        else if (!straight && count > 185) objectPreviewSwitchState = 110;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleBubble)
                    {
                        int count = objectPreviewSwitchState;
                        if (count is 10 or 35 or 60 or 85 or 110 or 135 or 215 or 295 or 375)
                        {
                            int offset = count is 35 or 110 or 295 ? 15 : count is 60 or 135 or 375 ? 30 : 0;
                            for (int angle = 0; angle < 360; angle += 45)
                            {
                                double radians = (angle + offset) * 3.14 / 180;
                                objectPreviewBubbles.Add((new Point(0, -24),
                                    new Point((int)Math.Floor(Math.Cos(radians) * 8),
                                        -(int)Math.Floor(Math.Sin(radians) * 8))));
                            }
                        }
                        if (count > 445) objectPreviewSwitchState = 0;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleWhirlpool)
                    {
                        int count = objectPreviewSwitchState;
                        if (count is 5 or 45 or 85 or 125)
                            objectPreviewHurricanes.Add((0, 0, count == 45 ? 30 : count == 85 ? 60 : 0));
                        if (count > 250) objectPreviewSwitchState = 0;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleRapid)
                    {
                        int count = objectPreviewSwitchState;
                        int degree = count switch
                        {
                            1 => 100, 8 => 80, 16 => 60, 24 => 40, 32 => 15, 56 => 0,
                            72 => 15, 80 => 40, 88 => 60, 96 => 80, _ => -1
                        };
                        if (degree >= 0)
                        {
                            int first = degree + 180;
                            int second = (360 - first) % 360;
                            for (int i = 0; i < (first == second ? 1 : 2); i++)
                            {
                                double radians = (i == 0 ? first : second) * 3.14 / 180;
                                objectPreviewBubbles.Add((new Point(0, -16),
                                    new Point((int)Math.Floor(Math.Cos(radians) * 12),
                                        (int)Math.Floor(Math.Sin(radians) * 10))));
                            }
                        }
                        if (count >= 200) objectPreviewSwitchState = 0;
                    }
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.BossKaioleHurricane)
                    {
                        int count = objectPreviewSwitchState;
                        if (count is 5 or 45 or 85)
                            objectPreviewHurricanes.Add((0, 0, count == 5 ? 10 : count == 45 ? 30 : 50));
                        if (count > 270) objectPreviewSwitchState = 0;
                    }
                }
                else if (objectPreviewKind == ObjectAnimationPreview.Kind.PoppieFire3)
                {
                    if (objectPreviewSwitchState == 0)
                    {
                        objectPreviewY -= 2;
                        if (objectPreviewY <= -64)
                            objectPreviewSwitchState = PoppiePlayerInRange(320, 256, 160) ? 1 : 2;
                    }
                    else
                    {
                        if (objectPreviewSwitchState == 1 && objectPreviewY is -64 or -32)
                            objectPreviewSparks.Add(new Point(objectPreviewVelocity * 12, objectPreviewY));
                        objectPreviewY += 2;
                        if (objectPreviewY >= 0)
                        {
                            objectPreviewY = 0;
                            if (objectPreviewSwitchState == 1)
                                objectPreviewSparks.Add(new Point(objectPreviewVelocity * 12, 0));
                            objectPreviewSwitchState = 0;
                        }
                    }
                }
                else if (objectPreviewSwitchState == 0)
                {
                    if (PoppiePlayerInRange(objectPreviewKind == ObjectAnimationPreview.Kind.PoppieHurricane ? 228 : 288, 192, 128))
                        objectPreviewSwitchState = 1;
                }
                else if (objectPreviewSwitchState == 1)
                {
                    if (objectPreviewKind == ObjectAnimationPreview.Kind.PoppieFire)
                        objectPreviewSparks.Add(new Point(objectPreviewVelocity * 12, 0));
                    else if (objectPreviewKind == ObjectAnimationPreview.Kind.PoppieBubble)
                    {
                        int direction = objectPreviewVelocity;
                        objectPreviewBubbles.Add((Point.Empty, new Point(direction * 9, 0)));
                        objectPreviewBubbles.Add((Point.Empty, new Point(direction < 0 ? -8 : 7, -5)));
                        objectPreviewBubbles.Add((Point.Empty, new Point(direction < 0 ? -8 : 7, 4)));
                    }
                    else objectPreviewHurricanes.Add((0, 0, 0));
                    objectPreviewSwitchState = 2;
                }
                else if (++objectPreviewSwitchState > (objectPreviewCustom
                    ? objectPreviewCustomProperties.interval
                    : objectPreviewKind == ObjectAnimationPreview.Kind.PoppieHurricane ? 80 : 40))
                    objectPreviewSwitchState = 0;
            }
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.Turtle or ObjectAnimationPreview.Kind.ChasingTurtle or ObjectAnimationPreview.Kind.Hinorarashi)
            {
                bool turnsAtEdge = objectPreviewCell is "B" or "66" or "5100" || objectPreviewBaseCode == "5100" ||
                    objectPreviewKind == ObjectAnimationPreview.Kind.Hinorarashi;
                bool chasing = objectPreviewKind == ObjectAnimationPreview.Kind.ChasingTurtle;
                if (objectPreviewKind == ObjectAnimationPreview.Kind.Hinorarashi)
                {
                    if (ability != "14")
                    {
                        objectPreviewShocks.Clear();
                        objectPreviewShockCounter = 0;
                    }
                    else
                    {
                        AdvancePreviewShocks();
                        if (objectPreviewGroupDirection[0] != 0 && ++objectPreviewShockCounter > 24)
                        {
                            objectPreviewShockCounter = 0;
                            int x = objectPreviewPoint.X * 32 + objectPreviewGroupX[0];
                            int y = objectPreviewPoint.Y * 32 + objectPreviewGroupY[0];
                            if (objectPreviewPlayerY < y + 8) AddPreviewAimedShock(x, y);
                        }
                    }
                }
                for (int i = 0; i < objectPreviewGroupCount; i++)
                {
                    int direction = objectPreviewGroupDirection[i];
                    if (direction == 0) continue;
                    int x = objectPreviewPoint.X * 32 + objectPreviewGroupX[i];
                    int y = objectPreviewPoint.Y * 32 + objectPreviewGroupY[i];
                    if (objectPreviewGroupCurve[i] >= 0)
                    {
                        var curve = objectPreviewCurvedSlopes[objectPreviewGroupCurve[i]];
                        int curveSpeed = objectPreviewCustom ? objectPreviewCustomProperties.walk_speed :
                            objectPreviewKind == ObjectAnimationPreview.Kind.Hinorarashi ? 4 : 3;
                        x += direction * curveSpeed;
                        bool circle = curve.Number is 123 or 124 or 138 or 139 or 171 or 172;
                        int radius = curve.Number is 138 or 139 ? 80 : curve.Number is 123 or 171 ? 96 :
                            curve.Number == 172 ? 128 : 144;
                        int center = curve.Origin.X + (curve.Number is 123 or 171 or 172 ? 16 : 0);
                        int minimum = circle ? center - radius * 80 / 100 - 15 : curve.Origin.X - 7;
                        int maximum = circle ? center + radius * 80 / 100 - 15 :
                            curve.Number is 125 or 126 or >= 133 and <= 137 ? curve.Origin.X + 216 : curve.Origin.X + 233;
                        if (x <= minimum || x >= maximum)
                        {
                            x = Math.Clamp(x, minimum, maximum);
                            objectPreviewGroupDirection[i] = -direction;
                        }
                        y = PreviewCurvedSurfaceY(curve, x + 15).Value;
                        objectPreviewGroupX[i] = x - objectPreviewPoint.X * 32;
                        objectPreviewGroupY[i] = y - objectPreviewPoint.Y * 32;
                        continue;
                    }
                    int slope = PreviewSlopeAt(x + 15, y + 31);
                    if (objectPreviewGroupFalling[i] ||
                        turnsAtEdge && (slope == 0
                            ? !PreviewWalkingGroundAt(x + 15, y + 32)
                            : PreviewSlopeY(x + 15, y + 31, slope) > y))
                    {
                        y += objectPreviewCustom && objectPreviewBaseCode == "5110"
                            ? objectPreviewCustomProperties.fall_speed : chasing ? 4 : 5;
                        if (PreviewSolidAt(x + 15, y + 32))
                        {
                            y = (y + 32) / 32 * 32 - 32;
                            objectPreviewGroupFalling[i] = false;
                            if (chasing)
                                objectPreviewGroupDirection[i] = x < objectPreviewPlayerX ? 1 : -1;
                        }
                        else if (PreviewSlopeAt(x + 15, y + 31) is int landingSlope && landingSlope != 0 &&
                            PreviewSlopeY(x + 15, y + 31, landingSlope) <= y)
                        {
                            y = PreviewSlopeY(x + 15, y + 31, landingSlope);
                            objectPreviewGroupFalling[i] = false;
                            if (chasing)
                                objectPreviewGroupDirection[i] = x < objectPreviewPlayerX ? 1 : -1;
                        }
                        else
                        {
                            objectPreviewGroupFalling[i] = true;
                            if (turnsAtEdge)
                                for (int curveIndex = 0; curveIndex < objectPreviewCurvedSlopes.Count; curveIndex++)
                                {
                                    var curve = objectPreviewCurvedSlopes[curveIndex];
                                    int? curveY = PreviewCurvedSurfaceY(curve, x + 15);
                                    if (!curveY.HasValue || curveY < 0 ||
                                        (curve.Number is 125 or 126 or >= 133 and <= 137
                                            ? curveY - 192 > y || curveY + 223 < y
                                            : curveY > y || curveY + 31 < y)) continue;
                                    y = curveY.Value;
                                    objectPreviewGroupFalling[i] = false;
                                    objectPreviewGroupCurve[i] = curveIndex;
                                    objectPreviewGroupDirection[i] = -1;
                                    break;
                                }
                        }
                        if (y >= Global.state.GetCSSize.y * 32)
                            objectPreviewGroupDirection[i] = 0;
                    }
                    else
                    {
                        int speed = objectPreviewCustom ? objectPreviewCustomProperties.walk_speed :
                            chasing || objectPreviewKind == ObjectAnimationPreview.Kind.Hinorarashi ? 4 : 3;
                        int previousCenter = x + 15;
                        int nextCenter = previousCenter + direction * speed;
                        if ((previousCenter >> 5) != (nextCenter >> 5))
                        {
                            if (direction < 0 && slope == 18 || direction > 0 && slope == 19)
                                y = ((y + 31) >> 5) * 32;
                            else if (direction < 0 && slope == 19 || direction > 0 && slope == 18)
                                y = ((y + 31) >> 5) * 32 - 32;
                            if (PreviewSlopeAt(nextCenter, y + 32) == (direction < 0 ? 18 : 19))
                                y++;
                        }
                        x += direction * speed;
                        int newSlope = PreviewSlopeAt(x + 15, y + 31);
                        if (newSlope != 0) y = PreviewSlopeY(x + 15, y + 31, newSlope);
                        int edge = x + (direction < 0 ? 0 : 31);
                        if (turnsAtEdge && (edge < 0 || edge >= Global.state.GetCSSize.x * 32))
                        {
                            x = direction < 0 ? 0 : (Global.state.GetCSSize.x - 1) * 32;
                            objectPreviewGroupDirection[i] = -direction;
                        }
                        else if ((turnsAtEdge || chasing || direction > 0 || x >= 32) &&
                            PreviewWalkingWallAt(edge, y, direction))
                        {
                            x = direction < 0 ? edge / 32 * 32 + 32 : edge / 32 * 32 - 32;
                            objectPreviewGroupDirection[i] = -direction;
                        }
                        else if (turnsAtEdge && slope != 0 &&
                            (previousCenter >> 5) != ((x + 15) >> 5) &&
                            !PreviewWalkingGroundAt(x + 15, y + 32) &&
                            (direction < 0 && slope == 18 || direction > 0 && slope == 19 ||
                                !PreviewWallAt(x + 15, y + 31)))
                        {
                            x = direction < 0 ? (x >> 5) * 32 + 17 : ((x + 15) >> 5) * 32 - 16;
                            if (direction < 0 && slope == 19 || direction > 0 && slope == 18) y++;
                            objectPreviewGroupDirection[i] = -direction;
                        }
                        else if (turnsAtEdge && slope == 0 && !PreviewWalkingGroundAt(edge, y + 32) &&
                            !PreviewWalkingGroundAt(edge, y + 31))
                        {
                            x = direction < 0 ? edge / 32 * 32 + 32 : edge / 32 * 32 - 32;
                            objectPreviewGroupDirection[i] = -direction;
                        }
                        else if (!turnsAtEdge && slope == 0 &&
                            !PreviewWalkingGroundAt(x + (direction < 0 ? 31 : 0), y + 32) &&
                            newSlope == 0 && PreviewSlopeAt(x + (direction < 0 ? 31 : 0), y + 31) == 0)
                        {
                            x = (x + (direction < 0 ? 31 : 0)) / 32 * 32;
                            objectPreviewGroupFalling[i] = true;
                        }
                        else if (chasing && Math.Abs(y - objectPreviewPlayerY) < 32 &&
                            (direction < 0 && x < objectPreviewPlayerX || direction > 0 && x > objectPreviewPlayerX))
                            objectPreviewGroupDirection[i] = -direction;
                        if (!turnsAtEdge && x <= 3 && direction < 0) objectPreviewGroupDirection[i] = 0;
                    }
                    objectPreviewGroupX[i] = x - objectPreviewPoint.X * 32;
                    objectPreviewGroupY[i] = y - objectPreviewPoint.Y * 32;
                }
            }
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.Swing or ObjectAnimationPreview.Kind.SwingBar or ObjectAnimationPreview.Kind.SwingingT or ObjectAnimationPreview.Kind.Rope)
            {
                bool longRope = objectPreviewVariant is >= 151 and <= 154 or >= 167 and <= 170;
                int center = objectPreviewKind == ObjectAnimationPreview.Kind.SwingBar
                    ? objectPreviewVariant == 30 ? 180 : 360
                    : objectPreviewKind == ObjectAnimationPreview.Kind.SwingingT ? 270
                    : objectPreviewVariant is >= 167 and <= 170 ? 270 : 90;
                int limit = objectPreviewKind == ObjectAnimationPreview.Kind.SwingingT ? 22 :
                    objectPreviewKind is ObjectAnimationPreview.Kind.Swing or ObjectAnimationPreview.Kind.SwingBar ? 20 :
                    !longRope ? 26 : objectPreviewVariant is 167 or 168 ? 30 :
                    objectPreviewVariant is 169 or 170 ? 60 : 66;
                int maximumVelocity = objectPreviewKind == ObjectAnimationPreview.Kind.Swing ? 40 :
                    objectPreviewKind == ObjectAnimationPreview.Kind.SwingBar ? 28 : longRope ? 22 : 30;
                AdvanceSwing(ref objectPreviewAngle, ref objectPreviewVelocity, center, limit, maximumVelocity);
                if (objectPreviewVariant is 29 or 59 or 61)
                    AdvanceSwing(ref objectPreviewSecondX, ref objectPreviewSecondVelocity, center, limit, maximumVelocity);
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.SwitchT)
            {
                var (off, on) = ObjectAnimationPreview.GetSwitchTAngles(objectPreviewVariant);
                int target = objectPreviewSwitchTarget ? on : off;
                int speed = objectPreviewVariant is 239 or 240 ? 2 : 1;
                objectPreviewAngle += Math.Sign(target - objectPreviewAngle) *
                    Math.Min(speed, Math.Abs(target - objectPreviewAngle));
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.BreakingBlock && objectPreviewTicks > 8 &&
                objectPreviewY < Global.state.GetCSSize.y * 32)
            {
                if (objectPreviewVelocity >= 5 && objectPreviewSecondVelocity > 2)
                    objectPreviewSecondVelocity--;
                objectPreviewX += objectPreviewSecondVelocity;
                objectPreviewVelocity = Math.Min(objectPreviewVelocity + 4, 30);
                objectPreviewY += objectPreviewVelocity;
            }
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.PoppieUpDown)
                AdvancePlatform(ref objectPreviewY, ref objectPreviewVelocity, -52, -12,
                    objectPreviewCustom ? objectPreviewCustomProperties.speed : 4,
                    objectPreviewCustom ? objectPreviewCustomProperties.accel : 1);
            else if (objectPreviewKind == ObjectAnimationPreview.Kind.VerticalPlatform)
                AdvancePlatform(ref objectPreviewY, ref objectPreviewVelocity, -212, 2, 5);
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.HorizontalPlatform or ObjectAnimationPreview.Kind.DoublePlatform)
            {
                AdvancePlatform(ref objectPreviewX, ref objectPreviewVelocity,
                    objectPreviewRestrictedMovement ? 4 : 0, objectPreviewRestrictedMovement ? 202 : 208, 3);
                if (objectPreviewKind == ObjectAnimationPreview.Kind.DoublePlatform)
                    AdvancePlatform(ref objectPreviewSecondX, ref objectPreviewSecondVelocity,
                        objectPreviewRestrictedMovement ? 326 : 320, objectPreviewRestrictedMovement ? 524 : 528, 3);
            }
            else if (objectPreviewKind is ObjectAnimationPreview.Kind.CounterclockwisePlatform or ObjectAnimationPreview.Kind.ClockwisePlatform)
            {
                objectPreviewAngle = (objectPreviewAngle +
                    (objectPreviewKind == ObjectAnimationPreview.Kind.CounterclockwisePlatform ? 2 : 358)) % 360;
                double angle = objectPreviewAngle * 3.14 / 180;
                bool truncate = Global.cpd.project.Config.Configurations.Any(parameter =>
                    parameter.Name?.Trim('\'', '"') == "bc-use-rounddown" &&
                    string.Equals(parameter.Value, "true", StringComparison.OrdinalIgnoreCase));
                objectPreviewX = 136 + (int)(truncate ? Math.Truncate(Math.Cos(angle) * 126) : Math.Floor(Math.Cos(angle) * 126));
                objectPreviewY = 9 + (int)(truncate ? Math.Truncate(Math.Sin(angle) * -126) : Math.Floor(Math.Sin(angle) * -126));
            }
            else if (ObjectAnimationPreview.IsSwitchPlatform(objectPreviewKind))
            {
                Point delta = ObjectAnimationPreview.GetSwitchPlatformDelta(objectPreviewKind);
                int speed = objectPreviewKind is ObjectAnimationPreview.Kind.SwitchLongUp or
                    ObjectAnimationPreview.Kind.SwitchLongRight ? 2 : 4;
                if (objectPreviewSwitchState == 0 && objectPreviewSwitchTarget)
                    objectPreviewSwitchState = 1;
                else if (objectPreviewSwitchState == 1)
                {
                    objectPreviewX += Math.Sign(delta.X) * speed;
                    objectPreviewY += Math.Sign(delta.Y) * speed;
                    if (objectPreviewX == 8 + delta.X && objectPreviewY == 8 + delta.Y)
                        objectPreviewSwitchState = 2;
                }
                else if (objectPreviewSwitchState == 2 && !objectPreviewSwitchTarget)
                    objectPreviewSwitchState = 3;
                else if (objectPreviewSwitchState == 3)
                {
                    objectPreviewX -= Math.Sign(delta.X) * speed;
                    objectPreviewY -= Math.Sign(delta.Y) * speed;
                    if (objectPreviewX == 8 && objectPreviewY == 8)
                        objectPreviewSwitchState = 0;
                }
            }
            if (!objectPreviewBatch)
            {
                AddDirtyStageRect(objectPreviewBounds);
                FlushDirtyRegion();
            }
        }

        private bool PoppiePlayerInRange(int left, int right, int vertical)
        {
            int dx = objectPreviewPlayerX - objectPreviewPoint.X * 32;
            int dy = objectPreviewPlayerY - (objectPreviewPoint.Y * 32 + objectPreviewY);
            return dx >= -left && dx <= right && Math.Abs(dx) >= 64 && Math.Abs(dy) <= vertical;
        }

        private void SetPreviewPlayerPosition(Point point)
        {
            objectPreviewPlayerX = Math.Max(0, point.X * 32 - 128);
            objectPreviewPlayerY = point.Y * 32;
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
        }

        private void SetPreviewPlayerForEnemy(ObjectAnimationPreview.Kind kind, Point point)
        {
            int x = point.X * 32, y = point.Y * 32;
            int dx = objectPreviewPlayerX - x, dy = objectPreviewPlayerY - y;
            int variant = objectPreviewEnemyVariant;
            bool needsPlayer = kind switch
            {
                ObjectAnimationPreview.Kind.Chikorin when variant == 8 =>
                    dx is < -352 or > -72 || Math.Abs(dy) >= 32,
                ObjectAnimationPreview.Kind.Chikorin when variant == 9 =>
                    dx is < 72 or > 352 || Math.Abs(dy) >= 32,
                ObjectAnimationPreview.Kind.Chikorin when variant == 7 =>
                    dx is < -288 or > 192 || Math.Abs(dx) < 88 || dy > 128,
                ObjectAnimationPreview.Kind.Chikorin when variant is 1 or 6 => Math.Abs(dx) > 256,
                ObjectAnimationPreview.Kind.Pikachie => Math.Abs(dx) > 240,
                ObjectAnimationPreview.Kind.Mariri when variant == 5 =>
                    Math.Abs(dx) is < 48 or > 144 || Math.Abs(dy) > 10,
                ObjectAnimationPreview.Kind.Airms when variant is 3 or 4 =>
                    Math.Abs(dx) > 256 || dy < 16,
                ObjectAnimationPreview.Kind.Airms when variant == 5 => dy < 16,
                ObjectAnimationPreview.Kind.ChasingPikachie => Math.Abs(dx) < 32 && Math.Abs(dy) < 32,
                ObjectAnimationPreview.Kind.Taiking or ObjectAnimationPreview.Kind.Kuragesso when variant == 3 =>
                    Math.Abs(dx) < 32 && Math.Abs(dy) < 32,
                _ => false
            };
            if (!needsPlayer) return;
            int direction = kind == ObjectAnimationPreview.Kind.Chikorin && variant == 8 ? -1 :
                kind == ObjectAnimationPreview.Kind.Chikorin && variant == 9 ? 1 :
                dx > 8 || point.X < 2 ? 1 : -1;
            objectPreviewPlayerX = x + direction * 128;
            objectPreviewPlayerY = y + (kind == ObjectAnimationPreview.Kind.Airms ? 32 : 0);
        }

        private void AdvanceDestructionCannonPreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            if (objectPreviewSwitchState == 0)
            {
                objectPreviewX += objectPreviewVariant == 91 ? 16 : objectPreviewVariant == 92 ? -16 : 0;
                objectPreviewY += objectPreviewVariant == 93 ? -16 : objectPreviewVariant == 94 ? 18 : 0;
                int x = originX + objectPreviewX + 15, y = originY + objectPreviewY + 15;
                if (x < 0 || y < 0 || x >= Global.state.GetCSSize.x * 32 || y >= Global.state.GetCSSize.y * 32)
                {
                    objectPreviewSwitchState = 11;
                    return;
                }
                Point cell = new(x / 32, y / 32);
                int value = PreviewMapValue(cell);
                if (value >= 18 || value == 15 && objectPreviewVariant != 93)
                {
                    objectPreviewX = cell.X * 32 - originX;
                    objectPreviewY = cell.Y * 32 - originY;
                    objectPreviewSwitchState = 1;
                }
                return;
            }
            if (objectPreviewSwitchState >= 11) return;
            if (++objectPreviewSwitchState == 10)
            {
                Point center = new((originX + objectPreviewX) / 32, (originY + objectPreviewY) / 32);
                for (int y = center.Y - 1; y <= center.Y + 1; y++)
                    for (int x = center.X - 1; x <= center.X + 1; x++)
                    {
                        Point cell = new(x, y);
                        if (!StageText.IsOverflow(cell) && PreviewMapValue(cell) == 20)
                            objectPreviewMapEffects[cell] = 0;
                    }
            }
        }

        private void AdvancePreviewShocks()
        {
            for (int i = objectPreviewShocks.Count - 1; i >= 0; i--)
            {
                var shock = objectPreviewShocks[i];
                PointF position = new(shock.Position.X + shock.Velocity.X, shock.Position.Y + shock.Velocity.Y);
                if (position.X < -32 || position.Y < -32 ||
                    position.X >= Global.state.GetCSSize.x * 32 || position.Y >= Global.state.GetCSSize.y * 32 ||
                    PreviewSolidAt((int)position.X + 15, (int)position.Y + 15))
                    objectPreviewShocks.RemoveAt(i);
                else objectPreviewShocks[i] = (position, shock.Velocity);
            }
        }

        private void AddPreviewAimedShock(int x, int y, bool fast = false)
        {
            int dx = objectPreviewPlayerX - x, dy = objectPreviewPlayerY - y;
            int distance = (int)Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (distance < (fast ? 48 : 32)) return;
            PointF velocity = fast
                ? new PointF((int)(14f * dx / distance), (int)(14f * dy / distance))
                : new PointF(10f * dx / distance, 10f * dy / distance);
            PointF position = new(x + (int)(velocity.X * 16 / 14), y + (int)(velocity.Y * 16 / 14));
            if (!PreviewSolidAt((int)position.X + 15, (int)position.Y + 15))
                objectPreviewShocks.Add((position, velocity));
        }

        private void AdvancePreviewThrownEnemies(bool mariri, bool hinorarashi)
        {
            for (int i = objectPreviewThrownEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = objectPreviewThrownEnemies[i];
                if (AdvancePreviewThrownEnemy(ref enemy, mariri, hinorarashi))
                    objectPreviewThrownEnemies[i] = enemy;
                else
                    objectPreviewThrownEnemies.RemoveAt(i);
            }
        }

        private bool AdvancePreviewThrownEnemy(
            ref (Point Position, Point Velocity, bool Landed, int Wait, bool Falling) enemy, bool mariri, bool hinorarashi)
        {
            Point position = enemy.Position, velocity = enemy.Velocity;
            int x = objectPreviewPoint.X * 32 + position.X, y = objectPreviewPoint.Y * 32 + position.Y;
            bool landed = enemy.Landed;
            int wait = enemy.Wait;
            bool falling = enemy.Falling;
            if (!mariri && falling)
            {
                y += 5;
                if (hinorarashi ? PreviewMapValueAt(x + 15, y + 32) >= 20 : PreviewSolidAt(x + 15, y + 32))
                {
                    y = (y + 32) / 32 * 32 - 32;
                    landed = true;
                    falling = false;
                }
                int slope = PreviewSlopeAt(x + 15, y + 31);
                if (slope != 0 && PreviewSlopeY(x + 15, y + 31, slope) < y)
                {
                    y = PreviewSlopeY(x + 15, y + 31, slope);
                    landed = true;
                    falling = false;
                }
            }
            else if (landed && mariri)
            {
                if (++wait >= 10)
                {
                    landed = false;
                    velocity.Y = -17;
                    wait = 0;
                    falling = true;
                }
                int slope = PreviewSlopeAt(x + 15, y + 32);
                if (velocity.X < 0 && slope != 0)
                    y = PreviewSlopeY(x + 15, y + 32, slope);
            }
            else if (mariri && falling)
            {
                velocity.Y = Math.Min(velocity.Y + (wait == 0 ? 1 : 2), 17);
                wait = 1 - wait;
                x += velocity.X;
                int previousY = y;
                y += velocity.Y;
                if (velocity.Y < 0 && PreviewGroundAt(x + 15, y + 6))
                {
                    y = ((y + 6) >> 5) * 32 + 26;
                    velocity.Y = 0;
                }
                int slope = PreviewSlopeAt(x + 15, y + 31);
                if (PreviewSolidAt(x + 15, y + 31) ||
                    PreviewWallAt(x + 15, y + 31) && slope == 0)
                {
                    y = ((y + 31) >> 5) * 32 - 32;
                    landed = true;
                }
                else if (TryPreviewSlopeLanding(x + 15, y, previousY, out int slopeY))
                {
                    y = slopeY;
                    landed = true;
                }
                foreach (var curve in objectPreviewCurvedSlopes)
                {
                    int? curveY = PreviewCurvedSurfaceY(curve, x + 15);
                    if (!curveY.HasValue || curveY < 0 || curveY > y || curveY + 31 < y) continue;
                    y = curveY.Value;
                    landed = true;
                    break;
                }
                int edge = x + (velocity.X < 0 ? 0 : 31);
                if (slope == 0 && (PreviewSolidAt(edge, y + 31) || PreviewSolidAt(edge, y + 8)))
                {
                    x = velocity.X < 0 ? (edge >> 5) * 32 + 32 : (edge >> 5) * 32 - 32;
                    velocity.X = -velocity.X;
                }
                if (landed) { falling = false; wait = 0; }
            }
            else if (landed)
            {
                int direction = Math.Sign(velocity.X);
                int speed = hinorarashi ? 4 : 3;
                int slope = PreviewSlopeAt(x + 15, y + 31);
                int previousCenter = x + 15, nextCenter = previousCenter + direction * speed;
                if ((previousCenter >> 5) != (nextCenter >> 5))
                {
                    if (direction < 0 && slope == 18 || direction > 0 && slope == 19)
                        y = ((y + 31) >> 5) * 32;
                    else if (direction < 0 && slope == 19 || direction > 0 && slope == 18)
                        y = ((y + 31) >> 5) * 32 - 32;
                    if (PreviewSlopeAt(nextCenter, y + 32) == (direction < 0 ? 18 : 19)) y++;
                }
                x += direction * speed;
                int newSlope = PreviewSlopeAt(x + 15, y + 31);
                if (newSlope != 0) y = PreviewSlopeY(x + 15, y + 31, newSlope);
                int edge = x + (direction < 0 ? 0 : 31);
                if (PreviewWalkingWallAt(edge, y, direction))
                {
                    x = direction < 0 ? (edge >> 5) * 32 + 32 : (edge >> 5) * 32 - 32;
                    velocity.X = -velocity.X;
                }
                if (slope != 0 && (previousCenter >> 5) != ((x + 15) >> 5) &&
                    !PreviewWalkingGroundAt(x + 15, y + 32) &&
                    (direction < 0 && slope == 18 || direction > 0 && slope == 19))
                    y = ((y + 15) >> 5) * 32;
                else if (slope == 0 && !PreviewWalkingGroundAt(x + (direction < 0 ? 31 : 0), y + 32) &&
                    newSlope == 0 && PreviewSlopeAt(x + (direction < 0 ? 31 : 0), y + 31) != (direction < 0 ? 18 : 19))
                {
                    x = ((x + (direction < 0 ? 31 : 0)) >> 5) * 32;
                    landed = false;
                    falling = true;
                }
            }
            else
            {
                int edge = x + (velocity.X < 0 ? 0 : 31);
                bool hitWall = hinorarashi
                    ? PreviewMapValueAt(edge, y) >= 15 || PreviewMapValueAt(edge, y + 31) >= 15
                    : PreviewWallAt(edge, y) || PreviewWallAt(edge, y + 31);
                if (velocity.X != 0 && hitWall)
                {
                    wait = Math.Sign(velocity.X);
                    x = velocity.X < 0 ? (edge >> 5) * 32 + 32 : (edge >> 5) * 32 - 32;
                    velocity.X = 0;
                }
                x += velocity.X;
                velocity.Y = Math.Min(velocity.Y + 2, 18);
                y += velocity.Y;
                bool hitGround = hinorarashi
                    ? PreviewMapValueAt(x, y + 31) >= 10 || PreviewMapValueAt(x + 31, y + 31) >= 10
                    : PreviewWallAt(x, y + 31) || PreviewWallAt(x + 31, y + 31);
                if (hitGround)
                {
                    y = ((y + 31) >> 5) * 32 - 32;
                    landed = true;
                    int direction = velocity.X == 0 ? (wait > 0 ? 1 : -1) : Math.Sign(velocity.X);
                    velocity.X = direction * (mariri ? 5 : hinorarashi ? 4 : 3);
                    velocity.Y = 0;
                    wait = 0;
                }
            }
            position = new Point(x - objectPreviewPoint.X * 32, y - objectPreviewPoint.Y * 32);
            enemy = (position, velocity, landed, wait, falling);
            return !(x < -32 || x >= Global.state.GetCSSize.x * 32 || y >= Global.state.GetCSSize.y * 32 + 32 ||
                !mariri && landed && x <= 3 && velocity.X < 0);
        }

        private void CollectPreviewCurvedSlopes()
        {
            objectPreviewCurvedSlopes.Clear();
            for (int y = 0; y < Global.state.GetCSSize.y; y++)
                for (int x = 0; x < Global.state.GetCSSize.x; x++)
                {
                    string cell = StageText.GetStageChar(new Point(x, y));
                    if (!TryResolvePenChipByStageChar(cell, out ChipsData chips)) continue;
                    int number = ObjectAnimationPreview.GetAthleticNumber(chips, ResolveChipData(chips));
                    if (number is >= 119 and <= 126 or >= 133 and <= 139 or 171 or 172)
                    {
                        objectPreviewCurvedSlopes.Add((new Point(x * 32, y * 32), number));
                        if (number is 171 or 172)
                            objectPreviewCurveMotion.Add(new Point(x * 32, y * 32), (0, 0));
                    }
                }
        }

        private void AdvanceBouncingCircle(Point origin, int number, ref int offset, ref int velocity)
        {
            int radius = number == 171 ? 96 : 128;
            velocity = Math.Min(velocity + 4, 64);
            offset += velocity < -60 ? -6 : velocity / 10;
            int bottom = origin.Y + 16 + offset + radius + 1;
            if (PreviewMapValueAt(origin.X + 16, bottom) >= 20)
            {
                offset = bottom / 32 * 32 - radius - 1 - origin.Y - 16;
                velocity = -92;
            }
            if (origin.Y + 16 + offset - radius >= Global.state.GetCSSize.y * 32)
                offset = Global.state.GetCSSize.y * 32 + radius + 64 - origin.Y - 16;
        }

        private void AdvanceChasingPikachiePreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            bool CanMove(int direction, int x, int y)
            {
                int probeX = x + (direction == 0 ? -1 : direction == 1 ? 32 : 15);
                int probeY = y + (direction == 2 ? -1 : direction == 3 ? 32 : 15);
                return probeX >= 0 && probeY >= 0 && probeX < Global.state.GetCSSize.x * 32 &&
                    probeY < Global.state.GetCSSize.y * 32 && !PreviewSolidAt(probeX, probeY);
            }
            int x = originX + objectPreviewX, y = originY + objectPreviewY;
            int direction = objectPreviewSwitchState;
            int speed = objectPreviewCustom ? objectPreviewCustomProperties.speed : 4;
            if (CanMove(direction, x, y))
            {
                if (direction == 0) { objectPreviewX -= speed; objectPreviewVelocity = -1; }
                else if (direction == 1) { objectPreviewX += speed; objectPreviewVelocity = 1; }
                else if (direction == 2) objectPreviewY -= speed;
                else objectPreviewY += speed;
                x = originX + objectPreviewX;
                y = originY + objectPreviewY;
            }
            if ((direction < 2 ? x : y) % 32 != 0) return;
            bool left = CanMove(0, x, y), right = CanMove(1, x, y);
            bool up = CanMove(2, x, y), down = CanMove(3, x, y);
            if (direction < 2)
            {
                if (direction == 0 && x - 32 >= objectPreviewPlayerX && left ||
                    direction == 1 && x + 32 <= objectPreviewPlayerX && right)
                    return;
                if (y - 32 >= objectPreviewPlayerY && up) direction = 2;
                else if (y + 32 <= objectPreviewPlayerY && down) direction = 3;
                else if (direction == 0 && left || direction == 1 && right) return;
                else if (up) direction = 2;
                else if (down) direction = 3;
                else if (direction == 0 && right) direction = 1;
                else if (left) direction = 0;
            }
            else
            {
                if (x - 32 >= objectPreviewPlayerX && left) direction = 0;
                else if (x + 32 <= objectPreviewPlayerX && right) direction = 1;
                else if (direction == 2 && up || direction == 3 && down) return;
                else if (direction == 2 && down) direction = 3;
                else if (up) direction = 2;
                else if (left) direction = 0;
                else if (right) direction = 1;
            }
            objectPreviewSwitchState = direction;
        }

        private void AdvanceChikorinPreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            AdvancePreviewBlasts();
            AdvancePreviewDirectShots();
            AdvancePreviewThrownEnemies(objectPreviewEnemyVariant is 4 or 5, objectPreviewEnemyVariant is 2 or 3);
            AdvancePreviewBeam();
            int variant = objectPreviewEnemyVariant;
            int dx = objectPreviewPlayerX - originX, dy = objectPreviewPlayerY - originY;
            objectPreviewVelocity = variant is 2 or 3 or 4 or 5 or 8 ? -1 :
                variant == 9 ? 1 : dx > 8 ? 1 : -1;
            if (variant is 2 or 3 or 4 or 5)
            {
                if (objectPreviewSwitchState == 0) objectPreviewSwitchState = 100;
                else if (objectPreviewSwitchState is >= 100 and < 200)
                {
                    if (++objectPreviewSwitchState == 101)
                    {
                        objectPreviewThrownEnemies.Add((Point.Empty,
                            new Point(-3, variant is 2 or 3 ? -22 : -28), false, 0, false));
                        objectPreviewShockCounter++;
                        if (variant is 2 or 4 && objectPreviewShockCounter >= 8) objectPreviewSwitchState = 500;
                    }
                    else if (objectPreviewSwitchState >= 100 + (objectPreviewCustom ? objectPreviewCustomProperties.interval : 40))
                        objectPreviewSwitchState = 100;
                }
                return;
            }
            if (variant >= 8)
            {
                if (objectPreviewSwitchState == 0 && Math.Abs(dy) < 32 &&
                    (variant == 8 ? dx is >= -352 and <= -72 : dx is >= 72 and <= 352))
                {
                    objectPreviewBeamAge = 1;
                    objectPreviewSwitchState = 300;
                }
                else if (objectPreviewSwitchState > 0 && ++objectPreviewSwitchState >
                    300 + (objectPreviewCustom ? objectPreviewCustomProperties.interval : 120))
                    objectPreviewSwitchState = 0;
                return;
            }
            if (variant == 7)
            {
                if (objectPreviewSwitchState == 0)
                {
                    if (dx is >= -288 and <= 192 && Math.Abs(dx) >= 88 && dy <= 128)
                        objectPreviewSwitchState = dx <= 8 ? 100 : 200;
                }
                else if (objectPreviewSwitchState is >= 100 and < 300)
                {
                    int count = ++objectPreviewSwitchState;
                    int step = count % 100;
                    double[] angles = count < 200
                        ? [4.7100000381469727, 3.9249999523162842, 3.1400001049041748, 3.6633334159851074, 4.1866669654846191]
                        : [4.7100000381469727, 5.4950003623962402, 0, 5.7566671371459961, 5.2333335876464844];
                    int index = step switch { 1 => 0, 5 => 1, 9 => 2, 13 => 3, 21 => 4, _ => -1 };
                    if (index >= 0)
                    {
                        double angle = angles[index];
                        objectPreviewDirectShots.Add((Point.Empty,
                            new Point((int)Math.Floor(Math.Cos(angle) * 10), (int)Math.Floor(Math.Sin(angle) * 10)), 7));
                        if (index == 4) objectPreviewSwitchState = 300;
                    }
                }
                else if (++objectPreviewSwitchState > 350) objectPreviewSwitchState = 0;
                return;
            }
            if (objectPreviewSwitchState == 0)
            {
                if (Math.Abs(dx) <= 256) objectPreviewSwitchState = 1;
            }
            else
            {
                int count = ++objectPreviewSwitchState;
                bool attack = objectPreviewCustom
                    ? objectPreviewCustomProperties.attack_timing?.Any(timing => timing.AttackFrame == count) == true
                    : count is 2 or 10 or 18 or 26;
                if (attack)
                {
                    int vx = objectPreviewVelocity * 6;
                    objectPreviewDirectShots.Add((new Point(vx, -22), new Point(vx, -22), variant == 6 ? 9 : 8));
                }
                else if (count > (objectPreviewCustom ? objectPreviewCustomProperties.period : 86)) objectPreviewSwitchState = 0;
            }
        }

        private void AdvancePreviewBeam()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            if (objectPreviewBeamAge > 0)
            {
                objectPreviewBeamAge++;
                if (objectPreviewBeamAge == 15)
                {
                    objectPreviewBeamTip = objectPreviewVelocity < 0 ? -16 : 48;
                    objectPreviewBeamEnd = objectPreviewVelocity < 0 ? 8 : 24;
                }
                else if (objectPreviewBeamAge > 15)
                {
                    int next = objectPreviewBeamTip + objectPreviewVelocity * 18;
                    int absolute = Math.Clamp(originX + next, 0, Global.state.GetCSSize.x * 32 - 1);
                    if (PreviewMapValueAt(absolute, originY + 15) >= 20)
                        absolute = objectPreviewVelocity < 0 ? (absolute / 32 + 1) * 32 : absolute / 32 * 32 - 1;
                    objectPreviewBeamTip = absolute - originX;
                    if (objectPreviewBeamAge > 47)
                    {
                        objectPreviewBeamEnd += objectPreviewVelocity * 18;
                        if (objectPreviewVelocity < 0
                            ? objectPreviewBeamEnd <= objectPreviewBeamTip + 16
                            : objectPreviewBeamEnd >= objectPreviewBeamTip - 16)
                            objectPreviewBeamAge = 0;
                    }
                }
            }
        }

        private void AdvanceYachamoPreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            AdvancePreviewBlasts();
            AdvancePreviewBombs();
            AdvancePreviewDirectShots();
            AdvancePreviewBeam();
            int variant = objectPreviewEnemyVariant;
            int dx = objectPreviewPlayerX - originX, dy = objectPreviewPlayerY - originY;
            objectPreviewVelocity = variant == 8 ? -1 : variant == 9 ? 1 : dx > 8 ? 1 : -1;
            if (variant == 2) return;
            if (variant >= 8)
            {
                if (objectPreviewSwitchState == 0 &&
                    (variant == 8 ? dx is >= -352 and <= -72 && Math.Abs(dy) < 64 :
                        dx is >= 72 and <= 352 && Math.Abs(dy) < 32))
                {
                    objectPreviewBeamAge = 1;
                    objectPreviewSwitchState = 300;
                }
                else if (objectPreviewSwitchState > 0 && ++objectPreviewSwitchState >
                    300 + (objectPreviewCustom ? objectPreviewCustomProperties.interval : 80))
                    objectPreviewSwitchState = 0;
                return;
            }
            if (objectPreviewSwitchState == 0)
            {
                bool rapid = variant is 6 or 7;
                if (dx >= (rapid ? -320 : -256) && dx <= 192 &&
                    Math.Abs(dx) >= (rapid ? 64 : 96) && (!rapid || Math.Abs(dy) <= 128))
                    objectPreviewSwitchState = variant == 7 ? 100 : 1;
                return;
            }
            if (variant == 6 && objectPreviewSwitchState == 1)
            {
                FireYachamoPreview();
                objectPreviewSwitchState = 300;
            }
            else if (variant == 7 && objectPreviewSwitchState is >= 100 and < 200)
            {
                objectPreviewSwitchState++;
                if (Math.Abs(dx) >= 48 && objectPreviewSwitchState is 101 or 109 or 117)
                    FireYachamoPreview();
                if (objectPreviewSwitchState >= 125) objectPreviewSwitchState = 300;
            }
            else if (variant is 6 or 7)
            {
                if (++objectPreviewSwitchState > 300 + (objectPreviewCustom ? objectPreviewCustomProperties.interval : 35))
                    objectPreviewSwitchState = 0;
            }
            else
            {
                objectPreviewSwitchState++;
                if (objectPreviewSwitchState == 2 &&
                    (variant == 1 || Math.Abs(dx) > 32 || originY <= objectPreviewPlayerY))
                    FireYachamoPreview();
                if (objectPreviewSwitchState > (objectPreviewCustom ? objectPreviewCustomProperties.interval :
                    variant is 3 or 4 ? 52 : 40)) objectPreviewSwitchState = 0;
            }
        }

        private void FireYachamoPreview()
        {
            int direction = objectPreviewVelocity;
            switch (objectPreviewEnemyVariant)
            {
                case 3:
                    objectPreviewBombs.Add((Point.Empty, new Point(direction * 10, -32), true));
                    break;
                case 4:
                    foreach (double angle in direction < 0
                        ? new[] { 3.1400001049041748, 3.6633334159851074, 4.1866669654846191 }
                        : new[] { 0d, 5.7566671371459961, 5.2333335876464844 })
                        objectPreviewDirectShots.Add((Point.Empty,
                            new Point((int)Math.Floor(Math.Cos(angle) * 9), (int)Math.Floor(Math.Sin(angle) * 9)), 7));
                    break;
                case 5:
                    objectPreviewDirectShots.Add((Point.Empty, new Point(direction * 12, 0), 5));
                    break;
                default:
                    objectPreviewDirectShots.Add((new Point(direction * 12, 0), new Point(direction * 12, 0), 6));
                    break;
            }
        }

        private void AdvanceMaririPreview(string ability)
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            if (objectPreviewEnemyVariant <= 3)
            {
                if (objectPreviewSwitchState == 0)
                {
                    int slopeX = originX + objectPreviewX + 15;
                    int slopeY = originY + objectPreviewY + 32;
                    int slope = PreviewSlopeAt(slopeX, slopeY);
                    if (slope != 0 && (objectPreviewEnemyVariant == 2 || objectPreviewVelocity < 0))
                        objectPreviewY = PreviewSlopeY(slopeX, slopeY, slope) - originY;
                    if (objectPreviewEnemyVariant == 2)
                        objectPreviewVelocity = objectPreviewPlayerX > originX + objectPreviewX + 8 && ability != "14" ? 1 : -1;
                    if (objectPreviewEnemyVariant == 3 && objectPreviewShockCounter == 20)
                        objectPreviewVelocity = -objectPreviewVelocity;
                    if (++objectPreviewShockCounter > 25)
                    {
                        objectPreviewSwitchState = 1;
                        objectPreviewAngle = objectPreviewCustom ? objectPreviewCustomProperties.jump_vy :
                            objectPreviewEnemyVariant == 2 ? -22 : -17;
                        objectPreviewShockCounter = 0;
                    }
                    return;
                }
                objectPreviewAngle = Math.Min(objectPreviewAngle + (++objectPreviewShockCounter % 2 == 1 ? 1 : 2), 17);
                int nextX = objectPreviewX + (objectPreviewEnemyVariant == 2 ? 0 :
                    objectPreviewVelocity * (objectPreviewCustom ? objectPreviewCustomProperties.speed : 5));
                int nextY = objectPreviewY + objectPreviewAngle;
                int x = originX + nextX, y = originY + nextY;
                if (objectPreviewEnemyVariant != 2 && PreviewSlopeAt(x + 15, y + 31) == 0 &&
                    (PreviewMapValueAt(x + (objectPreviewVelocity < 0 ? 0 : 31), y + 8) >= 20 ||
                     PreviewMapValueAt(x + (objectPreviewVelocity < 0 ? 0 : 31), y + 31) >= 20))
                {
                    nextX = objectPreviewX;
                    objectPreviewVelocity = -objectPreviewVelocity;
                    x = originX + nextX;
                }
                if (objectPreviewAngle < 0 && PreviewGroundAt(x + 15, y + 6))
                {
                    nextY = (y + 6) / 32 * 32 + 32 - 6 - originY;
                    objectPreviewAngle = 0;
                    y = originY + nextY;
                }
                if (objectPreviewAngle >= 0 && PreviewSolidAt(x + 15, y + 31))
                {
                    nextY = (y + 31) / 32 * 32 - 32 - originY;
                    objectPreviewSwitchState = 0;
                    objectPreviewShockCounter = 15;
                }
                else if (objectPreviewAngle >= 0 &&
                    TryPreviewSlopeLanding(x + 15, y, originY + objectPreviewY, out int slopeLandingY))
                {
                    nextY = slopeLandingY - originY;
                    objectPreviewSwitchState = 0;
                    objectPreviewShockCounter = 15;
                }
                else if (objectPreviewAngle >= 0 && TryPreviewSurfaceLanding(x + 15, y, 0, 31, out int surfaceY))
                {
                    nextY = surfaceY - originY;
                    objectPreviewSwitchState = 0;
                    objectPreviewShockCounter = 15;
                }
                else if (y >= Global.state.GetCSSize.y * 32 || x < -32 || x >= Global.state.GetCSSize.x * 32)
                {
                    nextX = 0;
                    nextY = 0;
                    objectPreviewVelocity = -1;
                    objectPreviewSwitchState = 0;
                    objectPreviewShockCounter = 0;
                }
                objectPreviewX = nextX;
                objectPreviewY = nextY;
                return;
            }
            if (objectPreviewEnemyVariant == 4)
            {
                int interval = objectPreviewCustom ? objectPreviewCustomProperties.interval : 20;
                int distance = objectPreviewCustom ? objectPreviewCustomProperties.distance : 128;
                int speed = objectPreviewCustom ? objectPreviewCustomProperties.speed : 8;
                if (objectPreviewSwitchState < interval)
                {
                    objectPreviewSwitchState++;
                    objectPreviewVelocity = objectPreviewSwitchState < interval / 2 ? 1 : -1;
                    objectPreviewAngle = 0;
                }
                else if (objectPreviewSwitchState == interval)
                {
                    objectPreviewVelocity = -1;
                    objectPreviewAngle = 1;
                    objectPreviewX = Math.Max(-distance, objectPreviewX - speed);
                    if (objectPreviewX == -distance) objectPreviewSwitchState = interval + 10;
                }
                else if (objectPreviewSwitchState < interval * 2 + 10)
                {
                    objectPreviewVelocity = objectPreviewSwitchState < interval * 2 ? -1 : 1;
                    objectPreviewSwitchState++;
                    objectPreviewAngle = 0;
                }
                else
                {
                    objectPreviewVelocity = 1;
                    objectPreviewAngle = 1;
                    objectPreviewX = Math.Min(0, objectPreviewX + speed);
                    if (objectPreviewX == 0) objectPreviewSwitchState = 0;
                }
                return;
            }
            if (objectPreviewSwitchState < 10)
            {
                objectPreviewSwitchState++;
                objectPreviewVelocity = objectPreviewPlayerX > originX + 8 ? 1 : -1;
                objectPreviewAngle = 0;
            }
            else if (objectPreviewSwitchState == 10)
            {
                int dx = objectPreviewPlayerX - originX;
                if (Math.Abs(dx) is >= 48 and <= 144 && Math.Abs(objectPreviewPlayerY - originY) <= 10)
                    objectPreviewSwitchState = dx < 0 ? 100 : 200;
            }
            else
            {
                objectPreviewAngle = 1;
                objectPreviewVelocity = objectPreviewSwitchState is 100 or 250 ? -1 : 1;
                objectPreviewX += objectPreviewVelocity * (objectPreviewSwitchState is 100 or 200 ?
                    objectPreviewCustom ? objectPreviewCustomProperties.attack_speed : 10 :
                    objectPreviewCustom ? objectPreviewCustomProperties.return_speed : 4);
                if (objectPreviewSwitchState == 100 && objectPreviewX <= -160) objectPreviewSwitchState = 150;
                else if (objectPreviewSwitchState == 200 && objectPreviewX >= 160) objectPreviewSwitchState = 250;
                else if (objectPreviewSwitchState == 150 && objectPreviewX >= 0 ||
                    objectPreviewSwitchState == 250 && objectPreviewX <= 0)
                {
                    objectPreviewX = 0;
                    objectPreviewSwitchState = 0;
                }
            }
        }

        private void AdvancePreviewBlasts()
        {
            for (int i = objectPreviewBombBlasts.Count - 1; i >= 0; i--)
            {
                var blast = objectPreviewBombBlasts[i];
                if (blast.Age >= (blast.Grenade ? 10 : 9)) objectPreviewBombBlasts.RemoveAt(i);
                else objectPreviewBombBlasts[i] = (blast.Position, blast.Age + 1, blast.Grenade);
            }
        }

        private void AdvancePreviewDirectShots()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            for (int i = objectPreviewDirectShots.Count - 1; i >= 0; i--)
            {
                var shot = objectPreviewDirectShots[i];
                Point velocity = shot.Velocity;
                if (shot.Type is 8 or 9) velocity.Y = Math.Min(velocity.Y + 2, 12);
                Point position = new(shot.Position.X + velocity.X,
                    shot.Position.Y + (shot.Type is 8 or 9 ? Math.Max(velocity.Y, -18) : velocity.Y));
                int x = originX + position.X, y = originY + position.Y;
                bool hit = shot.Type switch
                {
                    5 => PreviewMapValueAt(x, y + 15) >= 20 || PreviewMapValueAt(x + 31, y + 15) >= 20,
                    6 => PreviewMapValueAt(x + 8, y + 15) >= 20 || PreviewMapValueAt(x + 23, y + 15) >= 20,
                    8 => false,
                    9 => PreviewMapValueAt(x + 15, y + 12) >= 20 || PreviewMapValueAt(x + 15, y + 20) >= 20,
                    _ => PreviewMapValueAt(x + 15, y + 15) >= 20
                };
                if (hit && shot.Type == 5) objectPreviewBombBlasts.Add((position, 1, true));
                if (x < -32 || y < (shot.Type is 8 or 9 ? -200 : -32) || x >= Global.state.GetCSSize.x * 32 ||
                    y >= Global.state.GetCSSize.y * 32 || hit)
                    objectPreviewDirectShots.RemoveAt(i);
                else objectPreviewDirectShots[i] = (position, velocity, shot.Type);
            }
        }

        private void AdvancePikachiePreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            AdvancePreviewBlasts();
            AdvancePreviewDirectShots();
            AdvancePreviewShocks();
            if (objectPreviewEnemyVariant == 1)
                objectPreviewShocks.RemoveAll(shock => PreviewWaterAt((int)shock.Position.X + 15, (int)shock.Position.Y + 15));
            int absoluteX = originX + objectPreviewX;
            objectPreviewVelocity = objectPreviewPlayerX > absoluteX + 8 ? 1 : -1;
            if (objectPreviewSwitchState == 0)
            {
                if (objectPreviewShockCounter > 0) objectPreviewShockCounter--;
                else if (Math.Abs(objectPreviewPlayerX - absoluteX) <=
                    (objectPreviewCustom ? objectPreviewCustomProperties.search_range : 240))
                {
                    objectPreviewAngle = objectPreviewCustom ? objectPreviewCustomProperties.jump_vy : -14;
                    objectPreviewSwitchState = 1;
                }
                return;
            }
            objectPreviewAngle = Math.Min(objectPreviewAngle + 1, 14);
            objectPreviewY += objectPreviewAngle;
            int absoluteY = originY + objectPreviewY;
            if (objectPreviewAngle >= 0 && (PreviewSolidAt(absoluteX + 15, absoluteY + 31) ||
                PreviewSlopeAt(absoluteX + 15, absoluteY + 31) != 0))
            {
                objectPreviewY = (absoluteY + 31) / 32 * 32 - 32 - originY;
                objectPreviewSwitchState = 0;
                objectPreviewShockCounter = objectPreviewCustom ? objectPreviewCustomProperties.interval : 30;
            }
            else if (objectPreviewAngle >= 0 &&
                TryPreviewSurfaceLanding(absoluteX + 15, absoluteY, 0, 31, out int surfaceY))
            {
                objectPreviewY = surfaceY - originY;
                objectPreviewSwitchState = 0;
                objectPreviewShockCounter = objectPreviewCustom ? objectPreviewCustomProperties.interval : 30;
            }
            else if (absoluteY >= Global.state.GetCSSize.y * 32)
            {
                objectPreviewY = 0;
                objectPreviewSwitchState = 0;
                objectPreviewShockCounter = objectPreviewCustom ? objectPreviewCustomProperties.interval : 30;
            }
            if (objectPreviewAngle != 0 ||
                Math.Abs(objectPreviewPlayerX - absoluteX) <= 32 && absoluteY > objectPreviewPlayerY)
                return;
            if (objectPreviewEnemyVariant <= 2)
            {
                if (objectPreviewEnemyVariant == 2 || !PreviewWaterAt(absoluteX + 15, absoluteY + 15))
                    AddPreviewAimedShock(absoluteX, absoluteY, true);
                return;
            }
            int direction = objectPreviewVelocity;
            int shotY = (int)Math.Floor(absoluteY / 32d) * 32 - originY;
            Point start = new(objectPreviewX, shotY);
            if (objectPreviewEnemyVariant == 3)
                objectPreviewDirectShots.Add((new Point(start.X + direction * 16, start.Y), new Point(direction * 10, 0), 3));
            else if (objectPreviewEnemyVariant == 4)
                foreach (double angle in direction < 0
                    ? new[] { 3.1400001049041748, 3.6633334159851074, 2.6166667938232422 }
                    : new[] { 0d, 5.7566671371459961, 0.52333337068557739 })
                    objectPreviewDirectShots.Add((start,
                        new Point((int)Math.Floor(Math.Cos(angle) * 9), (int)Math.Floor(Math.Sin(angle) * 9)), 4));
            else
                objectPreviewDirectShots.Add((start, new Point(direction * 12, 0), 5));
        }

        private bool PreviewWaterAt(int x, int y)
        {
            if (x < 0 || y < 0) return false;
            Point cell = new(x / 32, y / 32);
            if (StageText.IsOverflow(cell)) return false;
            string value = StageText.GetStageChar(cell);
            return value == "4";
        }

        private void AdvancePreviewBombs()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            for (int i = objectPreviewBombs.Count - 1; i >= 0; i--)
            {
                var bomb = objectPreviewBombs[i];
                Point velocity = bomb.Velocity;
                Point position;
                if (bomb.Grenade)
                {
                    if (velocity.Y >= 5 && Math.Abs(velocity.X) > 2) velocity.X -= Math.Sign(velocity.X);
                    velocity.Y = Math.Min(28, velocity.Y + 4);
                    position = new Point(bomb.Position.X + velocity.X, bomb.Position.Y + velocity.Y);
                }
                else
                {
                    velocity.X += velocity.X > 0 ? -2 : velocity.X < 0 ? 2 : 0;
                    velocity.Y = Math.Min(200, velocity.Y + 8);
                    position = new Point(bomb.Position.X + velocity.X / 10, bomb.Position.Y + velocity.Y / 10);
                }
                int x = originX + position.X, y = originY + position.Y;
                int collisionY = y + (bomb.Grenade ? 31 : 15);
                if (PreviewMapValueAt(x + 15, collisionY) >= 20)
                {
                    position.Y = collisionY / 32 * 32 - 16 - originY;
                    objectPreviewBombBlasts.Add((position, 1, bomb.Grenade));
                    objectPreviewBombs.RemoveAt(i);
                }
                else if (TryPreviewSurfaceLanding(x + 15, y, 8, 39, out int surfaceY))
                {
                    position.Y = surfaceY + 16 - originY;
                    objectPreviewBombBlasts.Add((position, 1, bomb.Grenade));
                    objectPreviewBombs.RemoveAt(i);
                }
                else if (x < -32 || x >= Global.state.GetCSSize.x * 32 ||
                    y >= Global.state.GetCSSize.y * 32)
                    objectPreviewBombs.RemoveAt(i);
                else objectPreviewBombs[i] = (position, velocity, bomb.Grenade);
            }
        }

        private void AdvanceAirmsPreview(string ability)
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            AdvancePreviewBlasts();
            AdvancePreviewBombs();
            if (objectPreviewEnemyVariant is 3 or 4)
            {
                int x = originX + objectPreviewX;
                objectPreviewVelocity = objectPreviewPlayerX > x + 8 && ability != "14" ? 1 : -1;
                if (objectPreviewSwitchState == 0)
                {
                    if (Math.Abs(objectPreviewPlayerX - x) <= 256 && objectPreviewPlayerY >= originY + 16)
                        objectPreviewSwitchState = 1;
                }
                else if (objectPreviewSwitchState == 1)
                {
                    bool grenade = objectPreviewEnemyVariant == 4;
                    objectPreviewBombs.Add((new Point(objectPreviewX, objectPreviewY + (grenade ? 0 : 19)), Point.Empty, grenade));
                    objectPreviewSwitchState = 2;
                }
                else if (++objectPreviewSwitchState > (objectPreviewCustom ? objectPreviewCustomProperties.interval : 30))
                    objectPreviewSwitchState = 0;
                return;
            }

            if (objectPreviewEnemyVariant == 5)
            {
                if (objectPreviewAngle == 0) objectPreviewAngle = 20;
                if (objectPreviewAngle < 20)
                {
                    objectPreviewVelocity = objectPreviewAngle < 10 ? 1 : -1;
                    objectPreviewAngle++;
                }
                else if (objectPreviewAngle == 20)
                {
                    objectPreviewVelocity = -1;
                    objectPreviewX -= objectPreviewCustom ? objectPreviewCustomProperties.speed : 4;
                    if (objectPreviewX is -4 or -68 or -132 && objectPreviewPlayerY >= originY + 16)
                        objectPreviewBombs.Add((new Point(objectPreviewX + 2, objectPreviewY), new Point(-40, 0), false));
                    if (objectPreviewX <= -160) objectPreviewAngle = 30;
                }
                else if (objectPreviewAngle < 50)
                {
                    objectPreviewVelocity = objectPreviewAngle < 40 ? -1 : 1;
                    objectPreviewAngle++;
                }
                else
                {
                    objectPreviewVelocity = 1;
                    objectPreviewX += objectPreviewCustom ? objectPreviewCustomProperties.speed : 4;
                    if (objectPreviewX is -28 or -92 && objectPreviewPlayerY >= originY + 16)
                        objectPreviewBombs.Add((new Point(objectPreviewX - 2, objectPreviewY), new Point(40, 0), false));
                    if (objectPreviewX >= 0) objectPreviewAngle = 1;
                }
                return;
            }

            if (objectPreviewVelocity == 0) return;
            int speed = objectPreviewCustom ? objectPreviewCustomProperties.speed : 4;
            objectPreviewX += objectPreviewVelocity * speed;
            if (++objectPreviewSwitchState == 1)
                objectPreviewBombs.Add((new Point(objectPreviewX, objectPreviewY + 19),
                    new Point(objectPreviewVelocity * 40, 0), false));
            else if (objectPreviewSwitchState > (objectPreviewCustom ? objectPreviewCustomProperties.interval : 26))
                objectPreviewSwitchState = 0;
            int wallX = originX + objectPreviewX + (objectPreviewEnemyVariant == 2
                ? (objectPreviewVelocity < 0 ? -16 : 47) : 0);
            if (PreviewWallAt(wallX, originY + objectPreviewY + 31))
            {
                if (objectPreviewEnemyVariant == 1) objectPreviewVelocity = 0;
                else
                {
                    objectPreviewX -= objectPreviewVelocity * speed;
                    objectPreviewVelocity = -objectPreviewVelocity;
                    objectPreviewSwitchState = 16;
                }
            }
            else if (originX + objectPreviewX < 4 || objectPreviewX > 640)
            {
                if (objectPreviewEnemyVariant == 1) objectPreviewVelocity = 0;
                else objectPreviewVelocity = -objectPreviewVelocity;
            }
        }

        private void AdvanceAquaticEnemyPreview(string ability)
        {
            for (int i = objectPreviewBubbles.Count - 1; i >= 0; i--)
            {
                var bubble = objectPreviewBubbles[i];
                Point position = new(bubble.Position.X + bubble.Velocity.X, bubble.Position.Y + bubble.Velocity.Y);
                int x = objectPreviewPoint.X * 32 + position.X, y = objectPreviewPoint.Y * 32 + position.Y;
                int value = PreviewMapValueAt(x + 15, y + 15);
                bool waterBubble = objectPreviewKind == ObjectAnimationPreview.Kind.Kuragesso &&
                    objectPreviewEnemyVariant == 1 && (ability != "14" && ability != "15" || objectPreviewExplicitEnemy);
                if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640 || value >= 20 ||
                    waterBubble && value <= 3)
                    objectPreviewBubbles.RemoveAt(i);
                else objectPreviewBubbles[i] = (position, bubble.Velocity);
            }
            AdvancePreviewShocks();

            if (objectPreviewKind == ObjectAnimationPreview.Kind.Mizutaro)
            {
                if (ability != "14" || objectPreviewExplicitEnemy)
                {
                    AdvanceMizutaroPreview();
                    return;
                }
                if (objectPreviewSwitchState == 0)
                {
                    objectPreviewX -= 4;
                    if (objectPreviewX <= 0) objectPreviewSwitchState = 2;
                }
                else if (objectPreviewSwitchState <= 20)
                {
                    objectPreviewSwitchState++;
                    if (objectPreviewSwitchState == 8)
                        foreach (double angle in new[] { 3.1400001049041748, 2.7038888931274414, 2.2677779197692871, 3.5761110782623291, 4.0122222900390625 })
                            objectPreviewBubbles.Add((new Point(objectPreviewX, objectPreviewY),
                                new Point((int)Math.Floor(Math.Cos(angle) * 12), -(int)Math.Floor(Math.Sin(angle) * 12))));
                }
                else
                {
                    objectPreviewVelocity = 1;
                    objectPreviewX += 6;
                    if (objectPreviewX >= 320)
                    {
                        objectPreviewX = 32;
                        objectPreviewVelocity = -1;
                        objectPreviewSwitchState = 0;
                    }
                }
                return;
            }

            if (objectPreviewEnemyVariant is >= 2 and <= 5)
            {
                if (objectPreviewEnemyVariant is 4 or 5)
                {
                    int speed = objectPreviewCustom ? objectPreviewCustomProperties.speed : 5;
                    int radius = objectPreviewCustom ? objectPreviewCustomProperties.radius : 64;
                    objectPreviewAngle = ((objectPreviewAngle + (objectPreviewEnemyVariant == 4 ? -speed : speed)) % 360 + 360) % 360;
                    double radians = objectPreviewAngle * 3.14 / 180;
                    objectPreviewX = -64 + (int)Math.Floor(Math.Cos(radians) * radius);
                    objectPreviewY = (int)Math.Floor(Math.Sin(radians) * radius);
                    objectPreviewVelocity = objectPreviewEnemyVariant == 4
                        ? objectPreviewAngle < 180 ? 1 : -1 : objectPreviewAngle < 180 ? -1 : 1;
                }
                else if (objectPreviewEnemyVariant == 3)
                {
                    int dx = objectPreviewPlayerX - (objectPreviewPoint.X * 32 + objectPreviewX);
                    int dy = objectPreviewPlayerY - (objectPreviewPoint.Y * 32 + objectPreviewY);
                    objectPreviewVelocity = dx > 0 ? 1 : -1;
                    int speedX = objectPreviewCustom ? objectPreviewCustomProperties.speed_x : 3;
                    int speedY = objectPreviewCustom ? objectPreviewCustomProperties.speed_y : 2;
                    int nextX = objectPreviewX + (Math.Abs(dx) <= speedX ? dx : dx > 0 ? speedX : -speedX);
                    int nextY = objectPreviewY + (Math.Abs(dy) <= speedY ? dy : dy > 0 ? speedY : -speedY);
                    int baseX = objectPreviewPoint.X * 32, baseY = objectPreviewPoint.Y * 32;
                    if (!PreviewWallAt(baseX + nextX + (dx > 0 ? 31 : 0), baseY + objectPreviewY + 15))
                        objectPreviewX = nextX;
                    if (!PreviewWallAt(baseX + objectPreviewX + 15, baseY + nextY + (dy > 0 ? 31 : 0)))
                        objectPreviewY = nextY;
                }
                else
                {
                    bool jump = objectPreviewKind == ObjectAnimationPreview.Kind.Taiking;
                    objectPreviewVelocity = objectPreviewPlayerX > objectPreviewPoint.X * 32 + objectPreviewX + 8 && ability != "14" ? 1 : -1;
                    if (objectPreviewSwitchState == 0)
                    {
                        objectPreviewAngle = objectPreviewCustom
                            ? jump ? objectPreviewCustomProperties.jump_vy : objectPreviewCustomProperties.init_vy
                            : jump ? -26 : 2;
                        objectPreviewSwitchState = 1;
                    }
                    else if (objectPreviewSwitchState == 1)
                    {
                        objectPreviewAngle = Math.Min(objectPreviewAngle + (jump ? 2 : 1), jump ? 18 : 16);
                        int nextY = objectPreviewY + Math.Max(objectPreviewAngle, -22);
                        int x = objectPreviewPoint.X * 32 + objectPreviewX + 15;
                        int y = objectPreviewPoint.Y * 32 + nextY;
                        if (objectPreviewAngle < 0 && PreviewSolidAt(x, y))
                        {
                            objectPreviewAngle = 0;
                            nextY = (y / 32 + 1) * 32 - objectPreviewPoint.Y * 32;
                        }
                        if (objectPreviewAngle >= 0 && PreviewSolidAt(x, y + 31))
                        {
                            nextY = (y + 31) / 32 * 32 - 32 - objectPreviewPoint.Y * 32;
                            objectPreviewSwitchState = 2;
                            objectPreviewShockCounter = 0;
                        }
                        if (y >= Global.state.GetCSSize.y * 32)
                        {
                            nextY = 0;
                            objectPreviewSwitchState = 0;
                        }
                        objectPreviewY = nextY;
                    }
                    else if (++objectPreviewShockCounter >
                        (objectPreviewCustom && jump ? objectPreviewCustomProperties.interval : 10))
                        objectPreviewSwitchState = 0;
                }
                return;
            }

            bool special = !objectPreviewExplicitEnemy && ability is "14" or "15";
            if (objectPreviewKind == ObjectAnimationPreview.Kind.Taiking)
            {
                if (!special)
                {
                    int direction = objectPreviewVelocity;
                    objectPreviewX += direction * (objectPreviewCustom ? objectPreviewCustomProperties.speed : 3);
                    if (objectPreviewX <= -240 || objectPreviewX >= 16) objectPreviewVelocity = -direction;
                    int x = objectPreviewPoint.X * 32 + objectPreviewX;
                    int y = objectPreviewPoint.Y * 32 + objectPreviewY;
                    int edge = x + (direction < 0 ? -16 : 47);
                    bool wall = SupportsLegacyObjectPreview
                        ? PreviewSolidAt(edge, y) || PreviewSolidAt(edge, y + 31)
                        : PreviewWallAt(edge, y) || PreviewWallAt(edge, y + 31);
                    if (wall)
                    {
                        objectPreviewX = edge / 32 * 32 + (direction < 0 ? 48 : -48) - objectPreviewPoint.X * 32;
                        objectPreviewVelocity = -direction;
                    }
                }
                else if (ability == "14")
                {
                    objectPreviewX -= 3;
                    if (objectPreviewX <= -128) objectPreviewX = 128;
                }
            }
            if (objectPreviewKind == ObjectAnimationPreview.Kind.Taiking && !special) return;

            long interval = objectPreviewKind == ObjectAnimationPreview.Kind.Taiking ? 31 :
                special ? 51 : objectPreviewCustom ? Math.Max(2L, (long)objectPreviewCustomProperties.interval + 1) : 78;
            if (objectPreviewShockCounter++ % interval != 0) return;
            int originX = objectPreviewPoint.X * 32 + objectPreviewX;
            int originY = objectPreviewPoint.Y * 32 + objectPreviewY;
            if (special && (objectPreviewKind == ObjectAnimationPreview.Kind.Taiking || ability == "14"))
            {
                if (objectPreviewKind == ObjectAnimationPreview.Kind.Taiking ||
                    (!PreviewSolidAt(originX + 15, originY + 32) || objectPreviewPlayerY <= originY + 8) &&
                    (!PreviewSolidAt(originX + 15, originY - 1) || objectPreviewPlayerY >= originY - 8))
                    AddPreviewAimedShock(originX, originY);
            }
            else if (special && ability == "15")
                for (int angle = 0; angle <= 315; angle += 45)
                {
                    double radians = angle * 3.14 / 180;
                    objectPreviewBubbles.Add((new Point(objectPreviewX, objectPreviewY),
                        new Point((int)Math.Floor(Math.Cos(radians) * 12), -(int)Math.Floor(Math.Sin(radians) * 12))));
                }
            else
                foreach (Point velocity in new[] { new Point(-3, -3), new Point(3, -3), new Point(-3, 3), new Point(3, 3),
                    new Point(-4, 0), new Point(4, 0), new Point(0, -4), new Point(0, 4) })
                    objectPreviewBubbles.Add((new Point(objectPreviewX, objectPreviewY), velocity));
        }

        private void AdvanceMizutaroPreview()
        {
            for (int i = objectPreviewWaterShots.Count - 1; i >= 0; i--)
            {
                var water = objectPreviewWaterShots[i];
                Point velocity = new(water.Velocity.X, Math.Min(water.Velocity.Y + 25, 180));
                Point position = new(water.Position.X + velocity.X / 10, water.Position.Y + velocity.Y / 10);
                int x = objectPreviewPoint.X * 32 + position.X, y = objectPreviewPoint.Y * 32 + position.Y;
                if (Math.Abs(position.X) > 640 || Math.Abs(position.Y) > 640 || PreviewSolidAt(x + 15, y + 15))
                    objectPreviewWaterShots.RemoveAt(i);
                else objectPreviewWaterShots[i] = (position, velocity);
            }
            for (int i = objectPreviewWaterHurricanes.Count - 1; i >= 0; i--)
            {
                var hurricane = objectPreviewWaterHurricanes[i];
                int age = hurricane.Age + 1;
                if (age * 4 > 204) objectPreviewWaterHurricanes.RemoveAt(i);
                else objectPreviewWaterHurricanes[i] = (hurricane.Center, age,
                    hurricane.Angle + (age * 4 < 192 ? 3 : 2));
            }
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            if (objectPreviewSwitchState == 0)
            {
                objectPreviewVelocity = objectPreviewPlayerX > originX + objectPreviewX + 8 ? 1 : -1;
                if (objectPreviewShockCounter < 0) objectPreviewShockCounter++;
                else if (Math.Abs(objectPreviewPlayerX - originX - objectPreviewX) <= 240)
                    objectPreviewSwitchState = 1;
            }
            else if (objectPreviewSwitchState < 100)
            {
                objectPreviewVelocity = objectPreviewPlayerX > originX + objectPreviewX + 8 ? 1 : -1;
                objectPreviewSwitchState++;
                if (objectPreviewSwitchState == 2)
                {
                    FireMizutaroPreview();
                    if (objectPreviewEnemyVariant is 3 or 4) objectPreviewSwitchState = 12;
                }
                if (objectPreviewSwitchState > 20) objectPreviewSwitchState = 100;
            }
            else if (objectPreviewSwitchState == 100)
            {
                objectPreviewVelocity = 1;
                objectPreviewX = Math.Min(objectPreviewX + (objectPreviewCustom ? objectPreviewCustomProperties.walk_speed : 3), 96);
                int edge = originX + objectPreviewX + 31;
                bool floor = PreviewMizutaroHasFloorAt(edge, originY + objectPreviewY + 32);
                if (!floor)
                    objectPreviewX = edge / 32 * 32 - 32 - originX;
                if (objectPreviewX == 96 || !floor)
                {
                    objectPreviewSwitchState = 101;
                    objectPreviewShockCounter = 0;
                }
            }
            else if (objectPreviewSwitchState == 101)
            {
                objectPreviewVelocity = objectPreviewPlayerX > objectPreviewPoint.X * 32 + objectPreviewX + 8 ? 1 : -1;
                if (++objectPreviewShockCounter == 5) FireMizutaroPreview();
                if (objectPreviewShockCounter > (objectPreviewEnemyVariant == 5 ? 40 : 25))
                    objectPreviewSwitchState = 102;
            }
            else
            {
                objectPreviewVelocity = -1;
                objectPreviewX = Math.Max(objectPreviewX - (objectPreviewCustom ? objectPreviewCustomProperties.walk_speed : 3), 0);
                int edge = originX + objectPreviewX;
                bool floor = PreviewMizutaroHasFloorAt(edge, originY + objectPreviewY + 32);
                if (!floor)
                    objectPreviewX = (edge / 32 + 1) * 32 - originX;
                if (objectPreviewX == 0 || !floor)
                {
                    objectPreviewSwitchState = 0;
                    objectPreviewShockCounter = -20;
                }
            }
        }

        private void FireMizutaroPreview()
        {
            int x = objectPreviewPoint.X * 32 + objectPreviewX, y = objectPreviewPoint.Y * 32 + objectPreviewY;
            int direction = objectPreviewPlayerX > x + 8 ? 1 : -1;
            objectPreviewVelocity = direction;
            Point position = new(objectPreviewX, objectPreviewY);
            switch (objectPreviewEnemyVariant)
            {
                case 1:
                    objectPreviewWaterShots.Add((position, new Point(direction * 80, -225)));
                    break;
                case 2:
                    double[] angles = direction < 0
                        ? [3.1400001049041748, 3.6633334159851074, 4.1866669654846191]
                        : [0, 5.7566671371459961, 5.2333335876464844];
                    foreach (double angle in angles)
                        objectPreviewBubbles.Add((position,
                            new Point((int)Math.Floor(Math.Cos(angle) * 9), (int)Math.Floor(Math.Sin(angle) * 9))));
                    break;
                case 3:
                    AddPreviewAimedShock(x, y, true);
                    break;
                case 4:
                    objectPreviewBubbles.Add((new Point(position.X + direction * 16, position.Y), new Point(direction * 10, 0)));
                    break;
                case 5:
                    objectPreviewWaterHurricanes.Add((position, 0, 0));
                    break;
            }
        }

        private void AdvanceHorizontalDossunsun()
        {
            int originX = objectPreviewPoint.X * 32 - 32;
            int originY = objectPreviewPoint.Y * 32;
            int x = originX + objectPreviewX;
            int y = originY + objectPreviewY;
            int direction = Math.Sign(objectPreviewSecondVelocity);
            int center = x + 47;
            int slope = PreviewDossunsunSlopeAt(center, y + 63);
            if (slope != 0)
            {
                bool ascending = direction < 0 ? slope == 19 : slope == 18;
                if ((center >> 5) != ((center + direction * 4) >> 5))
                    y = ((y + 63) >> 5) * 32 - (ascending ? 64 : 32);
                x += direction * 4;
                int nextSlope = PreviewDossunsunSlopeAt(x + 47, y + 63);
                if (nextSlope != 0)
                    y = PreviewSlopeY(x + 47, y + 63, nextSlope) - 32;
                if (!ascending && PreviewDossunsunSlopeAt(x + 47, y + 64) == slope)
                    y = PreviewSlopeY(x + 47, y + 64, slope) - 32;
            }
            else
            {
                x += direction * 4;
                int entrySlope = direction < 0 ? 18 : 19;
                if (PreviewDossunsunSlopeAt(x + 47, y + 64) == entrySlope)
                    y = PreviewSlopeY(x + 47, y + 64, entrySlope) - 32;
                int edge = x + (direction < 0 ? -1 : 96);
                int risingSlope = direction < 0 ? 19 : 18;
                bool overlapsSlope = PreviewDossunsunSlopeAt(x + (direction < 0 ? 16 : 80), y + 63) == risingSlope ||
                    PreviewDossunsunSlopeAt(x + (direction < 0 ? 32 : 64), y + 63) == risingSlope;
                bool outside = edge < 0 || edge >= Global.state.GetCSSize.x * 32;
                if (outside || PreviewMapBlockedAt(edge, y, false) ||
                    !overlapsSlope && (PreviewMapBlockedAt(edge, y + 31, false) || PreviewMapBlockedAt(edge, y + 63, false)))
                {
                    x = direction < 0 ? ((edge >> 5) + 1) * 32 : (edge >> 5) * 32 - 96;
                    objectPreviewSecondVelocity *= -1;
                }
            }
            objectPreviewX = x - originX;
            objectPreviewY = y - originY;
        }

        private int PreviewDossunsunSlopeAt(int x, int y)
        {
            return PreviewSlopeAt(x, y);
        }

        private void AdvanceFireWallPreview()
        {
            int originX = objectPreviewPoint.X * 32, originY = objectPreviewPoint.Y * 32;
            if (objectPreviewVariant is 51 or 52)
            {
                bool vertical = objectPreviewVariant == 51;
                int x = originX + objectPreviewX, y = originY + objectPreviewY;
                if (vertical)
                {
                    y += objectPreviewVelocity;
                    int edge = y + (objectPreviewVelocity > 0 ? 96 : 0);
                    bool hit = PreviewMapBlockedAt(x, edge, true) || PreviewMapBlockedAt(x + 31, edge, true) ||
                        PreviewMapBlockedAt(x + 63, edge, true);
                    if (objectPreviewVelocity < 0 && (y <= 0 || hit))
                    {
                        y = hit ? (edge / 32 + 1) * 32 : 0;
                        objectPreviewVelocity = 8;
                    }
                    else if (objectPreviewVelocity > 0 && (y + 96 >= Global.state.GetCSSize.y * 32 || hit))
                    {
                        y = hit ? edge / 32 * 32 - 96 : Global.state.GetCSSize.y * 32 - 96;
                        objectPreviewVelocity = -8;
                    }
                    objectPreviewY = y - originY;
                }
                else
                {
                    x += objectPreviewVelocity;
                    int edge = x + (objectPreviewVelocity > 0 ? 96 : -1);
                    bool hit = PreviewMapBlockedAt(edge, y, true) || PreviewMapBlockedAt(edge, y + 31, true) ||
                        PreviewMapBlockedAt(edge, y + 63, true);
                    if (objectPreviewVelocity < 0 && (x <= 0 || hit))
                    {
                        x = hit ? (edge / 32 + 1) * 32 : 0;
                        objectPreviewVelocity = 8;
                    }
                    else if (objectPreviewVelocity > 0 && (x + 96 >= Global.state.GetCSSize.x * 32 || hit))
                    {
                        x = hit ? edge / 32 * 32 - 96 : Global.state.GetCSSize.x * 32 - 96;
                        objectPreviewVelocity = -8;
                    }
                    objectPreviewX = x - originX;
                }
                return;
            }
            if (objectPreviewVelocity < 32)
            {
                objectPreviewVelocity++;
                return;
            }
            bool fast = objectPreviewVariant >= 63;
            if (objectPreviewVelocity == 32)
            {
                int length = Math.Min(192, objectPreviewX + (fast ? 24 : 16));
                int direction = fast ? objectPreviewVariant - 63 : objectPreviewVariant - 47;
                int edge = direction switch
                {
                    0 => originY + 32 - length - 1,
                    1 => originY + length + 1,
                    2 => originX + 32 - length - 1,
                    _ => originX + length + 1
                };
                bool hit = direction switch
                {
                    0 => PreviewMapBlockedAt(originX, edge, true) || PreviewMapBlockedAt(originX + 32, edge, true),
                    1 => PreviewMapBlockedAt(originX, edge, false) || PreviewMapBlockedAt(originX + 32, edge, false),
                    2 => edge < 0 || PreviewMapBlockedAt(edge, originY, false) || PreviewMapBlockedAt(edge, originY + 32, false),
                    _ => edge >= Global.state.GetCSSize.x * 32 || PreviewMapBlockedAt(edge, originY, false) ||
                        PreviewMapBlockedAt(edge, originY + 32, false)
                };
                if (hit)
                {
                    length = direction switch
                    {
                        0 => originY + 32 - (edge / 32 + 1) * 32,
                        1 => edge / 32 * 32 - originY,
                        2 => edge < 0 ? originX + 32 : originX + 32 - (edge / 32 + 1) * 32,
                        _ => edge / 32 * 32 - originX
                    };
                }
                objectPreviewX = Math.Max(0, length);
                if (hit || objectPreviewX >= 192) objectPreviewVelocity = 100;
            }
            else if (objectPreviewVelocity < 126)
                objectPreviewVelocity++;
            else
            {
                objectPreviewX = Math.Max(0, objectPreviewX - (fast ? 20 : 16));
                if (objectPreviewX == 0) objectPreviewVelocity = fast ? 28 : 0;
            }
        }

    }
}
