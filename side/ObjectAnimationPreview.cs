using System;
using System.Drawing;

namespace MasaoPlus
{
    internal static class ObjectAnimationPreview
    {
        internal enum Kind
        {
            None, Candle, WaterPlant, Coin, QuestionBlock, FaceStar, Goal, PoppieUpDown, PoppieStraight, PoppieFire, PoppieFire3, PoppieBubble, PoppieHurricane, Turtle, ChasingTurtle, Pikachie, ChasingPikachie, Chikorin, Hinorarashi, Mariri, Yachamo, Mizutaro, Airms, Taiking, Kuragesso, BossGrounderEruption, BossGrounderTurtle, BossGrounderHinorarashi, BossGrounderMariri, BossGrounderCannon, BossKaioleWave, BossKaioleStraightWave, BossKaioleBubble, BossKaioleWhirlpool, BossKaioleRapid, BossKaioleHurricane, BossKaioleRotate, BossSenkuuzaGrenade, BossSenkuuzaMeteor, BossSenkuuzaBarrier, BossSenkuuzaFastBarrier, BossSenkuuzaJumpBarrier, BossSenkuuzaRotate, BossSenkuuzaFastRotate, BossSenkuuzaJumpRotate, OriginalBoss, VerticalPlatform, HorizontalPlatform, DoublePlatform,
            CounterclockwisePlatform, ClockwisePlatform, FireBar, ArtificialSun, FireRing, MovingSemicircle, FireWall, Volcano, InverseVolcano, FallingPlatform, FallingKey, Springboard, Seaweed, BreakingBlock, Door, KeyDoor, WorldDoor, WorldStageClear, WorldPlayer, Dossunsun, RotatingDossunsun, Seesaw, Swing, SwingBar, SwingingT, SwitchT, Rope, FallingCircle, BouncingCircle, RideableKaiole,
            SwitchStatic, SwitchBarrier, SwitchUp, SwitchDown, SwitchRight,
            SwitchLeft, SwitchLongUp, SwitchLongRight
        }

        internal static Kind GetWorldKind(string character) => character switch
        {
            "A" => Kind.WorldPlayer,
            "a" or "b" or "c" => Kind.WorldStageClear,
            "e" or "f" or "g" or "h" => Kind.WorldDoor,
            _ => Kind.None
        };

        internal static int GetAthleticNumber(ChipsData chips, ChipData chip)
        {
            if (!string.IsNullOrEmpty(chips.basecode)) return -1;
            if (chips.relation is "Dossunsun" or "Fire1" or "Fire2" or "VMovFloor" or
                "HMovFloor" or "DMovFloor" or "dokan1" or "dokan2" or "dokan3" or
                "dokan4" or "coin1" or "coin3")
                return int.TryParse(chip.value, out int value) ? value : -1;
            return int.TryParse(chips.code, out int code) && code >= 1000 && code < 5000
                ? code - 1000 : -1;
        }

        internal enum QuestionContent
        {
            None, Coin, ThreeCoins, Fireball, Barrier, Time, Jet, Helmet, Tail, Drill, Grenade, OneUp, Continue, EraseBlock4, MapEffect, Springboard, DestructionCannon
        }

        internal static QuestionContent GetQuestionContent(ChipsData chips, ChipData chip)
        {
            if (!string.IsNullOrEmpty(chips.basecode)) return QuestionContent.None;
            int athletic = GetAthleticNumber(chips, chip);
            if (athletic == 43) return QuestionContent.EraseBlock4;
            if (athletic is 22 or 23 or 24 or >= 34 and <= 37 or >= 39 and <= 42) return QuestionContent.MapEffect;
            if (athletic == 38) return QuestionContent.Springboard;
            if (athletic == 182) return QuestionContent.Continue;
            if (athletic is >= 91 and <= 94) return QuestionContent.DestructionCannon;
            if (athletic is 87 or 88 or 89) return QuestionContent.Fireball;
            if (athletic == 95) return QuestionContent.Grenade;
            string character = chips.character;
            if (string.IsNullOrEmpty(character) && int.TryParse(chips.code, out int code) && code is >= 0 and < 256)
                character = ChipDataClass.CodeToChar(code);
            if (character is "k" or "l" && athletic >= 2)
                return QuestionContent.None;
            return character switch
            {
                "k" => QuestionContent.Coin,
                "l" => QuestionContent.ThreeCoins,
                "m" => QuestionContent.Fireball,
                "n" => QuestionContent.Barrier,
                "o" => QuestionContent.Time,
                "p" => QuestionContent.Jet,
                "q" => QuestionContent.Helmet,
                "r" => QuestionContent.Tail,
                "s" => QuestionContent.Drill,
                "t" => QuestionContent.Grenade,
                "y" => QuestionContent.OneUp,
                _ => QuestionContent.None
            };
        }

        internal static Kind GetKind(ChipsData chips, ChipData chip)
        {
            if (!string.IsNullOrEmpty(chips.basecode))
            {
                if (!int.TryParse(chips.basecode, out int baseCode) || baseCode is < 5000 or >= 10000)
                    return Kind.None;
                chips.code = chips.basecode;
                chips.basecode = null;
                chips.character = null;
                chips.relation = null;
            }
            if (GetQuestionContent(chips, chip) != QuestionContent.None) return Kind.QuestionBlock;
            if (chips.code is "5100" or "5110") return Kind.Turtle;
            if (chips.code == "6200") return Kind.ChasingTurtle;
            if (chips.code == "5400") return Kind.Hinorarashi;
            if (chips.code == "5500") return Kind.PoppieUpDown;
            if (chips.code is "5200" or "5201" or "5202" or "5203") return Kind.Pikachie;
            if (chips.code == "6400") return Kind.ChasingPikachie;
            if (chips.code is "5300" or "5301" or "5310" or "5311" or "5312" or "5313" or "5320" or "5330" or "5335") return Kind.Chikorin;
            if (chips.code is "5600" or "5601" or "5602" or "5660" or "5670") return Kind.Mariri;
            if (chips.code is "5700" or "5701" or "5702" or "5703" or "5704" or "5710" or "5711" or "5720" or "5725") return Kind.Yachamo;
            if (chips.code is "5800" or "5801" or "5802" or "5803" or "5804") return Kind.Mizutaro;
            if (chips.code is "5900" or "5950" or "5920" or "5921" or "5930") return Kind.Airms;
            if (chips.code is "6000" or "6050" or "6060" or "6070" or "6080") return Kind.Taiking;
            if (chips.code is "6100" or "6150" or "6160" or "6170" or "6180") return Kind.Kuragesso;
            string character = chips.character;
            if (string.IsNullOrEmpty(character) && int.TryParse(chips.code, out int code) && code >= 0 && code < 256)
                character = ChipDataClass.CodeToChar(code);
            if (character == "Y") return Kind.WaterPlant;
            if (character == "7") return Kind.Candle;
            if (character == "8") return Kind.FaceStar;
            if (character == "9") return Kind.Coin;
            if (character is "B" or "C" or "D") return Kind.Turtle;
            if (character == "{") return Kind.ChasingTurtle;
            if (character == "E") return Kind.Pikachie;
            if (character == "}") return Kind.ChasingPikachie;
            if (character == "F") return Kind.Chikorin;
            if (character == "G") return Kind.Hinorarashi;
            if (character == "O") return Kind.Mariri;
            if (character == "P") return Kind.Yachamo;
            if (character == "Q") return Kind.Mizutaro;
            if (character == "R") return Kind.Airms;
            if (character == "W" && (chip.value is "1" or "2" or "3" or "4" or "5" ||
                string.IsNullOrEmpty(chips.relation) && string.IsNullOrEmpty(chip.value))) return Kind.Taiking;
            if (character == "X" && (chip.value is "1" or "2" or "3" or "4" or "5" ||
                string.IsNullOrEmpty(chips.relation) && string.IsNullOrEmpty(chip.value))) return Kind.Kuragesso;
            if (character == "S" && chip.value == "1") return Kind.BossGrounderEruption;
            if (character == "S" && chip.value == "2") return Kind.BossGrounderTurtle;
            if (character == "S" && chip.value == "3") return Kind.BossGrounderHinorarashi;
            if (character == "S" && chip.value == "4") return Kind.BossGrounderMariri;
            if (character == "S" && chip.value == "5") return Kind.BossGrounderCannon;
            if (character == "T" && chip.value == "1") return Kind.BossKaioleWave;
            if (character == "T" && chip.value == "8") return Kind.BossKaioleStraightWave;
            if (character == "T" && chip.value == "2") return Kind.BossKaioleBubble;
            if (character == "T" && chip.value == "3") return Kind.BossKaioleWhirlpool;
            if (character == "T" && chip.value == "4") return Kind.BossKaioleRapid;
            if (character == "T" && chip.value == "5") return Kind.BossKaioleHurricane;
            if (character == "T" && chip.value == "6") return Kind.BossKaioleRotate;
            if (character == "Z")
                return chip.value switch
                {
                    "1" => Kind.BossSenkuuzaGrenade,
                    "2" => Kind.BossSenkuuzaBarrier,
                    "3" => Kind.BossSenkuuzaFastBarrier,
                    "4" => Kind.BossSenkuuzaJumpBarrier,
                    "5" => Kind.BossSenkuuzaMeteor,
                    "6" => Kind.BossSenkuuzaRotate,
                    "7" => Kind.BossSenkuuzaFastRotate,
                    "8" => Kind.BossSenkuuzaJumpRotate,
                    _ => Kind.None
                };
            if (character == "H") return Kind.PoppieUpDown;
            if (character == "I" && chip.value == "2" || chips.code == "5520")
                return Kind.PoppieFire;
            if (character == "I" && chip.value == "3" || chips.code == "5530")
                return Kind.PoppieFire3;
            if (character == "I" && chip.value == "4" || chips.code == "5540")
                return Kind.PoppieBubble;
            if (character == "I" && chip.value == "5" || chips.code == "5550")
                return Kind.PoppieHurricane;
            if (character == "J" || character == "I" && (chip.value == "1" ||
                (string.IsNullOrEmpty(chips.relation) && string.IsNullOrEmpty(chip.value))) ||
                chips.code is "5510" or "5515")
                return Kind.PoppieStraight;
            if (character == "N" && (chip.value == "1" ||
                (string.IsNullOrEmpty(chips.relation) && string.IsNullOrEmpty(chip.value))))
                return Kind.Dossunsun;
            if (GetFireBarVariant(chips, chip) != 0) return Kind.FireBar;
            if (chip.value == "1")
            {
                if (character == "K" && chips.relation == "VMovFloor") return Kind.VerticalPlatform;
                if (character == "L" && chips.relation == "HMovFloor") return Kind.HorizontalPlatform;
                if (character == "M" && chips.relation == "DMovFloor") return Kind.DoublePlatform;
            }
            return GetAthleticNumber(chips, chip) switch
            {
                4 => Kind.CounterclockwisePlatform,
                5 => Kind.ClockwisePlatform,
                6 => Kind.RideableKaiole,
                >= 47 and <= 52 or >= 63 and <= 66 => Kind.FireWall,
                56 => Kind.Volcano,
                57 => Kind.InverseVolcano,
                2 or 3 => Kind.FallingPlatform,
                >= 8 and <= 17 or 53 or 54 or 55 or 146 or 147 or 150 => Kind.Dossunsun,
                249 or 250 => Kind.FallingKey,
                7 or 76 or 77 or 78 => Kind.Springboard,
                >= 96 and <= 99 => Kind.RotatingDossunsun,
                >= 127 and <= 130 => Kind.ArtificialSun,
                131 or 132 or >= 142 and <= 145 => Kind.FireRing,
                >= 133 and <= 137 => Kind.MovingSemicircle,
                >= 25 and <= 27 => Kind.Seesaw,
                28 or 29 => Kind.Swing,
                30 or 31 => Kind.SwingBar,
                58 or 59 => Kind.SwingingT,
                >= 237 and <= 244 => Kind.SwitchT,
                60 or 61 or >= 151 and <= 154 or >= 167 and <= 170 => Kind.Rope,
                138 or 139 => Kind.FallingCircle,
                171 or 172 => Kind.BouncingCircle,
                84 or 85 or 86 => Kind.Seaweed,
                >= 67 and <= 70 => Kind.Door,
                247 or 248 or 251 or 252 => Kind.KeyDoor,
                253 => Kind.BreakingBlock,
                157 or 158 => Kind.Goal,
                >= 191 and <= 200 or 211 or 212 or 217 or 218 or 235 or 236 or 256 or 257 => Kind.SwitchStatic,
                >= 201 and <= 204 => Kind.SwitchBarrier,
                205 => Kind.SwitchUp,
                206 => Kind.SwitchDown,
                207 => Kind.SwitchRight,
                208 => Kind.SwitchLeft,
                209 => Kind.SwitchLongUp,
                210 => Kind.SwitchLongRight,
                1007 => Kind.Candle,
                1008 => Kind.FaceStar,
                1009 => Kind.Coin,
                _ => Kind.None
            };
        }

        internal static int GetEnemyVariant(ChipsData chips, ChipData chip) =>
            (string.IsNullOrEmpty(chips.basecode) ? chips.code : chips.basecode) switch
        {
            "5600" or "5800" or "5900" or "6000" or "6100" => 1,
            "5601" or "5801" or "5950" or "6050" or "6150" => 2,
            "5602" or "5802" or "5920" or "6060" or "6160" => 3,
            "5660" or "5803" or "5921" or "6070" or "6170" => 4,
            "5670" or "5804" or "5930" or "6080" or "6180" => 5,
            "5201" => 3,
            "5202" => 4,
            "5203" => 5,
            "5700" => 1,
            "5701" => 2,
            "5702" => 3,
            "5703" => 4,
            "5704" => 5,
            "5710" => 6,
            "5711" => 7,
            "5720" => 8,
            "5725" => 9,
            "5300" => 1,
            "5310" => 2,
            "5311" => 3,
            "5312" => 4,
            "5313" => 5,
            "5301" => 6,
            "5320" => 7,
            "5330" => 8,
            "5335" => 9,
            _ => int.TryParse(chip.value, out int variant) ? variant : 1
        };

        internal static int GetFireBarVariant(ChipsData chips, ChipData chip)
        {
            if (!string.IsNullOrEmpty(chips.basecode)) return 0;
            string character = chips.character;
            if (string.IsNullOrEmpty(character) && int.TryParse(chips.code, out int code) && code >= 0 && code < 256)
                character = ChipDataClass.CodeToChar(code);
            if (character is "U" or "V" && (chip.value == "1" ||
                (string.IsNullOrEmpty(chips.relation) && string.IsNullOrEmpty(chip.value))))
                return character == "U" ? 35 : 36;
            int number = GetAthleticNumber(chips, chip);
            return number switch
            {
                1 when chip.name == "ファイヤーバー" && string.IsNullOrEmpty(chips.relation) => 35,
                18 or 19 or 20 or 32 or 33 or >= 219 and <= 234 => number,
                _ => 0
            };
        }

        internal static int FireBarInitialAngle(int variant) => variant switch
        {
            35 => -3, 36 => 3, 18 or 19 => -2, 20 => 2, 32 => 162, 33 => 378,
            219 or 220 or 231 or 232 => 270, 221 or 223 or 228 or 230 => 180,
            222 or 227 => 360, 224 or 229 => 0, >= 225 and <= 226 or 233 or 234 => 90,
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };

        internal static int FireBarVelocity(int variant) => variant switch
        {
            35 => -3, 36 => 3, 18 or 19 => -2, 20 or 32 => 2, 33 => -2,
            >= 219 and <= 234 => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };

        internal static int FireBarSwitchTarget(int variant) => variant switch
        {
            219 or 225 or 227 or 229 => 180,
            220 or 228 => 360,
            221 or 222 or 233 => 270,
            223 or 224 or 231 => 90,
            226 or 230 => 0,
            232 => 450,
            234 => -90,
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };

        internal static void AdvanceFireBar(int variant, ref int angle, ref int velocity, ref int switchState, bool switchOn)
        {
            if (variant is >= 219 and <= 234)
            {
                int start = FireBarInitialAngle(variant);
                int target = FireBarSwitchTarget(variant);
                if (switchState == 0 && switchOn) switchState = 1;
                else if (switchState == 1)
                {
                    angle += Math.Sign(target - start) * 2;
                    if (angle == target) switchState = 2;
                }
                else if (switchState == 2 && !switchOn) switchState = 3;
                else if (switchState == 3)
                {
                    angle -= Math.Sign(target - start) * 2;
                    if (angle == start) switchState = 0;
                }
            }
            else if (variant is 32 or 33)
            {
                angle += velocity;
                int minimum = variant == 32 ? 110 : 290;
                int maximum = variant == 32 ? 250 : 430;
                if (angle <= minimum) { angle = minimum; velocity = 2; }
                else if (angle >= maximum) { angle = maximum; velocity = -2; }
            }
            else angle = (angle + velocity + 360) % 360;
        }

        internal static bool IsSwitchPlatform(Kind kind) =>
            kind is >= Kind.SwitchUp and <= Kind.SwitchLongRight;

        internal static (int Off, int On) GetSwitchTAngles(int variant) => variant switch
        {
            237 or 239 => (322, 218),
            238 or 240 => (218, 322),
            241 => (218, 270),
            242 => (270, 218),
            243 => (322, 270),
            244 => (270, 322),
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };

        internal static Point GetSwitchPlatformDelta(Kind kind) => kind switch
        {
            Kind.SwitchUp => new Point(0, -128),
            Kind.SwitchDown => new Point(0, 128),
            Kind.SwitchRight => new Point(128, 0),
            Kind.SwitchLeft => new Point(-128, 0),
            Kind.SwitchLongUp => new Point(0, -192),
            Kind.SwitchLongRight => new Point(192, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static ChipData GetFrame(ChipData chip, Kind kind, int frame, int variant)
        {
            frame %= 8;
            switch (kind)
            {
                case Kind.WaterPlant:
                    chip.pattern = new Point(frame >= 4 ? 256 : 192, 224);
                    break;
                case Kind.Candle:
                    chip.pattern = new Point(frame is 1 or 2 or 5 or 6 ? 224 : 192, 288);
                    break;
                case Kind.Coin:
                    chip.pattern = new Point(((frame + 1) / 2 % 4) * 32, 288);
                    chip.xdraw = default;
                    break;
                case Kind.Goal:
                    chip.previewHidden = frame < 3;
                    chip.xdraw = default;
                    break;
                case Kind.PoppieUpDown:
                    chip.pattern = new Point(frame is 2 or 3 or 6 or 7 ? 256 : 224, 448);
                    chip.size = new Size(32, 32);
                    chip.xdraw = default;
                    break;
                case Kind.Springboard:
                    if (variant is 77 or 78)
                    {
                        chip.pattern = new Point(frame < 5 ? 64 : 96, 96);
                        chip.rotate = variant == 77 ? -90 : 90;
                        chip.xdraw = default;
                        break;
                    }
                    int spring = frame switch { 0 or 7 => 0, 1 or 2 or 5 or 6 => 1, _ => 2 };
                    chip.pattern = new Point(64 + spring * 32, 96);
                    chip.xdraw = default;
                    break;
                case Kind.Seaweed:
                    chip.pattern = new Point(frame >= 4 ? 256 : 192, 224);
                    chip.xdraw = default;
                    break;
            }
            return chip;
        }

        internal static ChipData GetFaceStarFrame(ChipData chip, int frame, bool millennium, bool layered)
        {
            int animation = ((frame % 8) + 1) / 2 % 4;
            bool alternate = layered ? animation >= 2 : animation == 0;
            chip.pattern = new Point((millennium ? 256 : 128) + (alternate ? 32 : 0), 288);
            chip.xdraw = default;
            return chip;
        }
    }
}
