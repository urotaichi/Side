using System;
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
            if (relation == "" || relation == null || !Global.state.ChipRegister.TryGetValue(relation, out string value))
            {
                return Chips[0];
            }
            if (relation == "WaterVisible" && value == "1" &&
                Global.state.ChipRegister.TryGetValue("InvisLayer", out string layerMode) &&
                layerMode == "true")
            {
                // bool21: true は layer_mode=1（背景レイヤー未使用）。
                value = "2";
            }
            int num = 0;
            foreach (ChipData chipData in Chips)
            {
                if (chipData.value == value)
                {
                    return Chips[num];
                }
                num++;
            }
            return Chips[0];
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

        [XmlElement("chip")]
        public ChipData[] Chips;

        [XmlElement("properties")]
        public CustomPartsProperties Properties;

        [XmlAttribute("id-color")]
        public string idColor;
    }
}
