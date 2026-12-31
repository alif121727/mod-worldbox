using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class FarmDef
    {
        public string Id;
        public string Name;
        public string Purpose;
        /// <summary>Good produced (see <see cref="Goods"/>).</summary>
        public string Output;
        /// <summary>Units of output per farmer per harvest.</summary>
        public float Yield;
        /// <summary>Biome ids where this farm does well (empty = anywhere).</summary>
        public HashSet<string> Biomes = new HashSet<string>();
        /// <summary>Region types where this farm does well.</summary>
        public Specialization[] Regions;
        public bool Magical;
    }

    /// <summary>
    /// Thirteen farm types. A city picks its farms from the land around it (2 slots for a village,
    /// up to 5 for large cities). Farmers working in vanilla fields produce the specialised crops:
    /// wheat feeds the city directly, cotton/flax go to tailors, herbs to healers and alchemists,
    /// grapes become wine (cider), fruit becomes jam, magical herbs feed the mage guild and academy.
    /// </summary>
    public static class FarmLibrary
    {
        private static readonly List<FarmDef> _all = new List<FarmDef>();
        private static readonly Dictionary<string, FarmDef> _byId = new Dictionary<string, FarmDef>();
        public static IList<FarmDef> All { get { return _all; } }

        static FarmLibrary()
        {
            F("wheat", "Wheat Farm", "Bread for the city.", Goods.Wheat, 1.2f, new[] { Specialization.Plains }, "biome_grass", "biome_savanna", "biome_clover");
            F("corn", "Corn Farm", "Hearty grain, milled into bread.", Goods.Corn, 1.3f, new[] { Specialization.Plains, Specialization.Desert }, "biome_savanna", "biome_grass");
            F("potato", "Potato Farm", "Grows in poor and cold soil.", Goods.Vegetables, 1.4f, new[] { Specialization.Mountain }, "biome_permafrost", "biome_hill", "biome_rocklands");
            F("carrot", "Carrot Farm", "Root vegetables for stews and pies.", Goods.Vegetables, 1.1f, new[] { Specialization.Plains }, "biome_grass", "biome_birch");
            F("rice", "Rice Paddy", "Flooded fields; with fish it makes sushi.", Goods.Rice, 1.4f, new[] { Specialization.Coastal }, "biome_swamp", "biome_jungle");
            F("vegetables", "Vegetable Garden", "Greens and herbs for the kitchen.", Goods.Vegetables, 1.0f, null);
            F("orchard", "Fruit Orchard", "Apples, pears and plums; made into jam.", Goods.Fruit, 0.9f, new[] { Specialization.Forest }, "biome_maple", "biome_birch", "biome_jungle", "biome_flower");
            F("vineyard", "Vineyard", "Grapes pressed into wine (cider). Valuable for trade.", Goods.Grapes, 0.8f, new[] { Specialization.Mountain, Specialization.Plains }, "biome_hill", "biome_savanna");
            F("herb", "Herb Garden", "Medicinal herbs for healers and alchemists.", Goods.Herbs, 0.8f, new[] { Specialization.Forest, Specialization.Magical }, "biome_flower", "biome_jungle", "biome_enchanted");
            F("mushroom", "Mushroom Cellar", "Dark, damp and productive.", Goods.Mushrooms, 1.0f, new[] { Specialization.Magical }, "biome_mushroom", "biome_swamp", "biome_corrupted");
            F("cotton", "Cotton Field", "Fibre for cloth and robes.", Goods.Cotton, 0.9f, new[] { Specialization.Desert, Specialization.Plains }, "biome_savanna", "biome_desert", "biome_sand");
            F("flax", "Flax Field", "Linen for clothing and sails.", Goods.Flax, 0.9f, new[] { Specialization.Coastal, Specialization.Plains }, "biome_grass", "biome_swamp");
            FarmDef magic = F("mana_herb", "Magical Herb Garden", "Glowing herbs that only grow on ley lines.", Goods.ManaHerb, 0.25f, new[] { Specialization.Magical },
                "biome_enchanted", "biome_crystal", "biome_celestial", "biome_singularity", "biome_paradox");
            magic.Magical = true;
        }

        private static FarmDef F(string pId, string pName, string pPurpose, string pOutput, float pYield, Specialization[] pRegions, params string[] pBiomes)
        {
            FarmDef def = new FarmDef { Id = pId, Name = pName, Purpose = pPurpose, Output = pOutput, Yield = pYield, Regions = pRegions };
            foreach (string biome in pBiomes) def.Biomes.Add(biome);
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        public static FarmDef Get(string pId)
        {
            FarmDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }
    }
}
