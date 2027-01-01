using System;
using NeoModLoader.General;

namespace DivineGodMod
{
    /// <summary>Writes attribute and scaling text into the existing power tooltip locale keys.</summary>
    public static class DivineAttributeUI
    {
        public static void Register()
        {
            int count = 0;
            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                try
                {
                    string powerName = "Summon " + deity.DisplayName;
                    string key = powerName.Underscore() + "_description";
                    LM.AddToCurrentLocale(key, Tooltip(deity));
                    count++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Attribute tooltip skipped for " + deity.DeityId + ": " + e.Message);
                }
            }
            Main.LogInfo("Attribute tooltips registered: " + count);
        }

        public static string Tooltip(DeityDef deity)
        {
            DivineAttributeData.Baseline baseline = DivineAttributeData.ForGodRank(deity.GodRank);
            string primary = DivineAttributeData.PrimaryElement(deity);
            string secondary = DivineAttributeData.SecondaryElement(deity, primary);
            float rank = RankFactor(deity.GodRank);
            float damage = 100f * (1f + baseline.Primary / 100f) * rank * (1f + baseline.Int / 100f);
            string line = deity.DisplayName + " - " + deity.Mythos + "\n"
                + "STR " + (int)baseline.Str + " | AGI " + (int)baseline.Agi + " | VIT " + (int)baseline.Vit
                + " | INT " + (int)baseline.Int + " | WIS " + (int)baseline.Wis + " | CHA " + (int)baseline.Cha + "\n";
            if (deity.Elements != null && deity.Elements.Count > 0)
            {
                foreach (System.Collections.Generic.KeyValuePair<string, float> pair in deity.Elements)
                {
                    line += Capital(pair.Key) + " " + (int)pair.Value + " | ";
                }
                line = line.TrimEnd(' ', '|') + "\n";
            }
            else
            {
                line += Capital(primary) + " " + (int)baseline.Primary
                    + (string.IsNullOrEmpty(secondary) ? "" : " | " + Capital(secondary) + " " + (int)baseline.Secondary) + "\n";
            }
            return line + "Skill lightning strike example: base 100 -> " + damage.ToString("F0")
                + " damage (element x rank x INT)";
        }

        private static float RankFactor(string rankId)
        {
            switch (rankId)
            {
                case "father_of_gods": return 3f;
                case "outer_god": return 4f;
                case "primordial": return 2.5f;
                case "sovereign": return 2f;
                case "major": return 1.6f;
                case "strong": return 1.3f;
                case "lesser": return 1.1f;
                default: return 1f;
            }
        }

        private static string Capital(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "Divine";
            }
            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }
    }
}
