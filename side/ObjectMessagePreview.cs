using System;

namespace MasaoPlus
{
    internal static class ObjectMessagePreview
    {
        internal static int GetWorldMessageKind(string character) => character switch
        {
            "B" => 10,
            "C" => 11,
            "D" => 5,
            "E" => 12,
            _ => 0
        };

        internal static int GetMessageKind(ChipsData chips, ChipData chip)
        {
            if (!string.IsNullOrEmpty(chips.basecode)) return 0;
            string character = chips.character;
            if (string.IsNullOrEmpty(character) && int.TryParse(chips.code, out int code) && code >= 0 && code < 256)
                character = ChipDataClass.CodeToChar(code);

            int message = character switch
            {
                "+" => 1,
                "-" => 2,
                "*" => 3,
                "/" => 4,
                _ => 0
            };
            if (message != 0) return message;

            int athletic = ObjectAnimationPreview.GetAthleticNumber(chips, chip);
            if (athletic == 44) return 5;
            if (athletic == 262) return 6;
            if (athletic is 45 or 46) return athletic - 38;
            if (athletic == 90) return 9;
            if (athletic is 254 or 255) return athletic - 241;
            return 0;
        }

        internal static bool CanPreview(ConfigParam[] parameters, int kind)
        {
            if (parameters == null || kind < 1 || kind > 14) return false;
            string[] names = kind == 5
                ? ["shop_name", "serifu5", "shop_serifu1", "shop_serifu2", "shop_serifu3",
                    "shop_serifu4", "shop_serifu5", "shop_serifu6"]
                : kind == 10 ? ["mes1_name", "serifu1", "serifu2"]
                : kind == 11 ? ["mes2_name", "serifu3", "serifu4"]
                : kind == 12 ? ["setumei_name", "serifu9", "serifu10", "serifu11", "serifu12",
                    "setumei_menu1", "setumei_menu2", "setumei_menu3", "setumei_menu4"]
                : kind is 13 or 14
                ? [$"serifu_key{kind - 12}_on_name", $"serifu_key{kind - 12}_on",
                    $"serifu_key{kind - 12}_on-4", $"serifu_key{kind - 12}_on-5",
                    $"serifu_key{kind - 12}_on-6", $"serifu_key{kind - 12}_on-7",
                    $"serifu_key{kind - 12}_on-8"]
                : kind == 6
                ? ["serifu_grenade_shop_name", "serifu_grenade_shop", "serifu_grenade_shop-4",
                    "serifu_grenade_shop-5", "serifu_grenade_shop-6"]
                : kind == 7
                ? ["mes1_name", "serifu1", "serifu2", "shop_serifu1", "shop_serifu5",
                    "shop_item_name3", "shop_item_name4"]
                : kind == 8
                ? ["mes2_name", "serifu3", "serifu4", "shop_serifu1", "shop_serifu5",
                    "shop_item_name1", "shop_item_name2"]
                : kind == 9
                ? ["fs_name", "serifu7", "fs_serifu1", "fs_serifu2",
                    "fs_item_name1", "fs_item_name2", "fs_item_name3"]
                : [$"hitokoto{kind}_name", $"hitokoto{kind}"];
            for (int i = 0; i < names.Length; i++)
            {
                int index = Array.FindIndex(parameters, parameter => parameter.Name == names[i]);
                if (index < 0 || parameters[index].Value == null) return false;
            }
            return true;
        }
    }
}
