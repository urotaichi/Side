using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace MasaoPlus
{
    [XmlType("ChipDefinition")]
    [Serializable]
    public class ChipDataClass
    {
        public static ChipDataClass ParseXML(string file)
        {
            ChipDataClass result;
            try
            {
                XmlSerializer xmlSerializer = new(typeof(ChipDataClass));
                using FileStream fileStream = new(file, FileMode.Open);
                ChipDataClass chipDataClass = (ChipDataClass)xmlSerializer.Deserialize(fileStream);
                chipDataClass.EnableLegacyModeItems();
                result = chipDataClass;
            }
            catch (Exception ex)
            {
                MessageBox.Show(CoreText.Format("Core012", Environment.NewLine, ex.Message), CoreText.Get("Core017"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                result = null;
            }
            return result;
        }

        private void EnableLegacyModeItems()
        {
            // 既存プロジェクト内の標準チップ定義には mode-item 属性がない。
            int coin1 = Array.FindIndex(Mapchip, chip => chip.character == "k" && chip.relation == "coin1");
            int coin3 = Array.FindIndex(Mapchip, chip => chip.character == "l" && chip.relation == "coin3");
            if (coin1 < 0 || coin3 < 0 ||
                Mapchip[coin1].Chips == null || Mapchip[coin1].Chips.Length == 0 ||
                Mapchip[coin3].Chips == null || Mapchip[coin3].Chips.Length == 0 ||
                Mapchip[coin1].Chips[0].pattern != new Point(0, 288) ||
                Mapchip[coin1].Chips[0].xdraw != new Point(160, 0) ||
                Mapchip[coin3].Chips[0].pattern != new Point(0, 288) ||
                Mapchip[coin3].Chips[0].xdraw != new Point(192, 0))
            {
                return;
            }

            for (int i = 0; i < Mapchip.Length; i++)
            {
                ChipsData chip = Mapchip[i];
                if (i == coin1 || i == coin3)
                {
                    chip.modeItem = true;
                }
                else if (chip.Chips != null && chip.Chips.Length > 0 && chip.character != null &&
                         chip.character.Length == 1)
                {
                    char character = chip.character[0];
                    Point expected = character >= 'm' && character <= 't'
                        ? new Point((character - 'm' + 2) * 32, 128)
                        : character == 'y' ? new Point(288, 160) : Point.Empty;
                    if (expected != Point.Empty && chip.Chips[0].pattern == expected &&
                        chip.Chips[0].xdraw == new Point(160, 0) && chip.Chips[0].xdbackgrnd)
                    {
                        chip.modeItem = true;
                    }
                }
                Mapchip[i] = chip;
            }
        }

        public static string CharToCode(string character)
        {
            if (character.Length == 2)
            {
                if (character.Equals("..")) return "0";
                else return int.Parse(character, System.Globalization.NumberStyles.HexNumber).ToString();
            }
            else
            {
                if (character.Equals(".")) return "0";
                else return ((int)character.ToCharArray(0, 1)[0]).ToString();
            }
        }

        public static string CodeToChar(int code, int length = 1)
        {
            if (length == 2)
            {
                if (code == 0) return "..";
                else return code.ToString("x2");
            }
            else
            {
                if (code == 0) return ".";
                else return ((char)code).ToString();
            }
        }

        public ChipsData[] Mapchip = [];

        public ChipsData[] Layerchip = [];

        public ChipsData[] WorldChip = [];

        public ChipsData[] VarietyChip = [];
    }
}
