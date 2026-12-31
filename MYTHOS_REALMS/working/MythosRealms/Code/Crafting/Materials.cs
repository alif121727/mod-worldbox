using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>A crafting material: tier, display material id, sprite fallbacks and cost per item.</summary>
    public sealed class MaterialDef
    {
        public string Id;
        public string Name;
        /// <summary>1: wood/stone/copper  2: iron/steel  3: silver/gold  4: mythril/adamantine/arcanite</summary>
        public int Tier;
        /// <summary>WorldBox material id used for the "(Iron)" suffix and vanilla behaviour (metallic sounds etc.).</summary>
        public string VanillaMaterial;
        /// <summary>Materials whose vanilla sprites can stand in for this one, best first.</summary>
        public string[] SpriteFallbacks;
        /// <summary>Goods consumed for one weapon. Armor costs 1.5x.</summary>
        public List<KeyValuePair<string, int>> Cost = new List<KeyValuePair<string, int>>();
        /// <summary>Extra rarity "quality" this material adds when rolled.</summary>
        public float QualityBonus;
        public bool Metallic;

        public MaterialDef C(string pGood, int pAmount)
        {
            Cost.Add(new KeyValuePair<string, int>(pGood, pAmount));
            return this;
        }
    }

    public static class Materials
    {
        public const string Wood = "wood", Stone = "stone", Copper = "copper", Bronze = "bronze", Iron = "iron",
            Steel = "steel", Silver = "silver", Gold = "gold", Mythril = "mythril", Adamantine = "adamantine",
            Arcane = "arcane", Leather = "leather", Cloth = "cloth";

        private static readonly Dictionary<string, MaterialDef> _byId = new Dictionary<string, MaterialDef>();
        private static readonly List<MaterialDef> _all = new List<MaterialDef>();
        public static IList<MaterialDef> All { get { return _all; } }

        /// <summary>Metals in ascending order, used when choosing what a smith can afford.</summary>
        public static readonly string[] MeleeLadder = { Wood, Stone, Copper, Bronze, Iron, Steel, Silver, Gold, Mythril, Adamantine, Arcane };
        public static readonly string[] BowLadder = { Wood, Copper, Bronze, Iron, Steel, Silver, Gold, Mythril, Adamantine, Arcane };

        static Materials()
        {
            M(Wood, "Wood", 1, "wood", 0f, false, Wood).C(Goods.Wood, 3);
            M(Stone, "Stone", 1, "stone", 0.05f, false, Stone, Wood).C(Goods.Stone, 3).C(Goods.Wood, 1);
            M(Copper, "Copper", 1, "copper", 0.1f, true, Copper, Bronze, Iron).C(Goods.Copper, 2).C(Goods.Wood, 1);
            M(Bronze, "Bronze", 1, "bronze", 0.15f, true, Bronze, Copper, Iron).C(Goods.Copper, 3).C(Goods.Wood, 1);
            M(Iron, "Iron", 2, "iron", 0.25f, true, Iron, Steel).C(Goods.Iron, 2).C(Goods.Wood, 1);
            M(Steel, "Steel", 2, "steel", 0.4f, true, Steel, Iron).C(Goods.Steel, 2).C(Goods.Wood, 1);
            M(Silver, "Silver", 3, "silver", 0.55f, true, Silver, Steel).C(Goods.Silver, 2).C(Goods.Iron, 1);
            M(Gold, "Gold", 3, "gold", 0.6f, true, Silver, Steel).C(Goods.Gold, 4).C(Goods.Iron, 1);
            M(Mythril, "Mithril", 4, "mythril", 0.85f, true, Mythril, Silver).C(Goods.Mythril, 2).C(Goods.Steel, 1);
            M(Adamantine, "Adamantite", 4, "adamantine", 1.0f, true, Adamantine, Mythril).C(Goods.Adamantine, 2).C(Goods.Steel, 1);
            M(Arcane, "Arcanite", 4, "arcane", 1.3f, true, Adamantine, Mythril).C(Goods.Arcanite, 1).C(Goods.Mythril, 1);
            M(Leather, "Leather", 1, "leather", 0.05f, false, Leather).C(Goods.Leather, 2);
            M(Cloth, "Cloth", 1, "cloth", 0.05f, false, Leather).C(Goods.Cloth, 2);
        }

        private static MaterialDef M(string pId, string pName, int pTier, string pVanilla, float pQuality, bool pMetal, params string[] pFallbacks)
        {
            MaterialDef def = new MaterialDef
            {
                Id = pId, Name = pName, Tier = pTier, VanillaMaterial = pVanilla, QualityBonus = pQuality,
                Metallic = pMetal, SpriteFallbacks = pFallbacks
            };
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        public static MaterialDef Get(string pId)
        {
            MaterialDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }
    }
}
