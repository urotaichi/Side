using System;
using System.Drawing;
using System.Xml.Serialization;

namespace MasaoPlus
{
    [XmlType("chips")]
    [Serializable]
    public struct ChipsData
    {
        public readonly ChipData GetCSChip()
        {
            if (Chips == null)
            {
                return default;
            }
            ChipData selected = Chips[0];
            if (relation == "" || relation == null || !Global.state.ChipRegister.TryGetValue(relation, out string value))
            {
                return GetModeItemChip(selected);
            }
            if (relation == "WaterVisible" && value == "1" &&
                Global.state.ChipRegister.TryGetValue("InvisLayer", out string layerMode) &&
                layerMode == "true")
            {
                // bool21: true は layer_mode=1（背景レイヤー未使用）。
                value = "2";
            }
            foreach (ChipData chipData in Chips)
            {
                if (chipData.value == value)
                {
                    selected = chipData;
                    break;
                }
            }
            return GetModeItemChip(selected);
        }

        private readonly ChipData GetModeItemChip(ChipData chip)
        {
            if (!Global.state.ChipRegister.TryGetValue("tokugi", out string mode) ||
                (mode != "14" && mode != "15"))
            {
                return chip;
            }

            if (character is "W" or "X" && chip.value == "1" &&
                chip.xdraw == new Point(224, 0) && chip.xdbackgrnd)
            {
                chip.xdraw = default;
                chip.xdbackgrnd = false;
            }

            if (!modeItem) return chip;

            if (relation == "coin1" || relation == "coin3")
            {
                if (chip.value != "1" ||
                    (Global.state.ChipRegister.TryGetValue(relation, out string setting) &&
                     int.TryParse(setting, out int type) && type >= 2))
                {
                    return chip;
                }
                if (mode == "14")
                {
                    chip.pattern = relation == "coin1" ? new Point(288, 320) : new Point(224, 320);
                }
            }
            chip.xdraw = default;
            chip.xdbackgrnd = false;
            return chip;
        }

        // カスタムパーツの説明はベースパーツからの日本語コピー。描画判定に使うため保存値は変えず、表示時に翻訳する。
        public readonly string DisplayDescription
        {
            get
            {
                ChipData chip = GetCSChip();
                string code = basecode;
                if (code != null)
                {
                    ChipData baseChip = Array.Find(Global.cpd.VarietyChip, x => x.code == code).GetCSChip();
                    if (chip.description == baseChip.description)
                    {
                        return baseChip.DisplayDescription;
                    }
                    if (chip.description == $"{baseChip.name} {baseChip.description}")
                    {
                        return $"{baseChip.DisplayName} {baseChip.DisplayDescription}";
                    }
                }
                return chip.DisplayDescription;
            }
        }

        [XmlAttribute("char")]
        public string character;

        [XmlAttribute("code")]
        public string code;

        [XmlAttribute("basecode")]
        public string basecode;

        [XmlAttribute("color")]
        public string color;

        [XmlAttribute("rel")]
        public string relation;

        [XmlAttribute("mode-item")]
        public bool modeItem;

        [XmlElement("chip")]
        public ChipData[] Chips;

        [XmlElement("properties")]
        public CustomPartsProperties Properties;

        [XmlAttribute("id-color")]
        public string idColor;
    }
}
