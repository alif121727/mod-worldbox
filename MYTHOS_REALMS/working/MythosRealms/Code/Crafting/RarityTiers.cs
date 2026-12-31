using System;

namespace MedievalFantasy
{
    /// <summary>
    /// Six-step equipment rarity layered on top of WorldBox's four-step <see cref="Rarity"/> enum.
    /// The tier is stored on the item's save data ("mfe_rar"); a Harmony postfix on Item.calculateValues
    /// scales the item's stats and value and maps the tier to the closest vanilla quality colour.
    /// Items made by vanilla smiths have no tier and are untouched.
    /// </summary>
    public static class RarityTiers
    {
        public const int Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4, Mythic = 5;
        public const string Key = "mfe_rar";

        public static readonly string[] Names = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" };
        public static readonly string[] Colors = { "#D0D0D0", "#7CD86A", "#5AA9F0", "#B46CF0", "#F0A030", "#FF4A6A" };
        /// <summary>Total stat multiplier for each tier.</summary>
        public static readonly float[] StatMultiplier = { 1f, 1.15f, 1.35f, 1.65f, 2.1f, 2.8f };
        /// <summary>Base weights before skill, guild, material and luck modifiers.</summary>
        private static readonly float[] BaseWeights = { 600f, 260f, 100f, 32f, 7f, 1f };

        public static Rarity ToVanilla(int pTier)
        {
            switch (pTier)
            {
                case Rare: return Rarity.R1_Rare;
                case Epic: return Rarity.R2_Epic;
                case Legendary:
                case Mythic: return Rarity.R3_Legendary;
                default: return Rarity.R0_Normal;
            }
        }

        public static int Of(Item pItem)
        {
            if (pItem == null || pItem.data == null) return -1;
            int tier;
            pItem.data.get(Key, out tier, -1);
            return tier;
        }

        /// <summary>
        /// Roll a rarity. pQuality (0..~3) bundles smith skill, guild level and material tier;
        /// higher quality shifts weight toward the rare end. The Rarity Luck setting multiplies that shift.
        /// pMaxTier caps the result (e.g. village smiths can't make Mythic items).
        /// </summary>
        public static int Roll(float pQuality, int pMaxTier = Mythic)
        {
            float luck = MfeConfig.RarityLuck;
            // The shift is capped: past a master smith's best work a higher skill no longer makes Mythic items common
            // (at the cap: ~7% Mythic, ~16% Legendary, ~24% Epic for a top-quality roll).
            float shift = Math.Min(2f, Math.Max(0f, pQuality) * luck);
            float total = 0f;
            float[] weights = new float[BaseWeights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                if (i > pMaxTier) { weights[i] = 0f; continue; }
                // Each tier above common gains (1+shift)^i; common shrinks as quality rises.
                float w = BaseWeights[i] * (float)Math.Pow(1f + shift, i);
                if (i == Common) w /= 1f + shift;
                weights[i] = w;
                total += w;
            }
            float roll = Mfe.Rand() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return i;
            }
            return Common;
        }

        private static readonly string[] LegendaryPrefix = { "Dragon", "Storm", "Dawn", "Sun", "Night", "Wolf", "Iron King's", "Phoenix", "Titan", "Frost" };
        private static readonly string[] MythicNames =
        {
            "God Slayer", "Worldsunder", "Dawnpiercer", "Ashen Requiem", "Heartwood Eternal", "Starfall",
            "Crown of Storms", "Aegis of the First King", "Last Light", "Sovereign's Oath"
        };

        /// <summary>Unique names for legendary/mythic items, e.g. "Dragon Sword", "God Slayer".</summary>
        public static string UniqueName(int pTier, string pBaseName)
        {
            if (pTier == Mythic) return Mfe.Pick(MythicNames);
            if (pTier == Legendary) return Mfe.Pick(LegendaryPrefix) + " " + pBaseName;
            return null;
        }
    }
}
