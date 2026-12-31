using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class DungeonDef
    {
        public string Id;
        public string Name;
        public string Boss;
        public string[] Minions;
        public string[] BossNames;
        /// <summary>Biomes / tile types where this dungeon appears.</summary>
        public HashSet<string> Biomes = new HashSet<string>();
        public bool Mountains;
        /// <summary>Relative spawn weight (dragon caves are very rare).</summary>
        public float Weight = 1f;
        public int MinLevel = 1;
        /// <summary>Building placed as a visible landmark (vanilla id or this mod's marker).</summary>
        public string Landmark;
        /// <summary>Rare goods given to the victor's city.</summary>
        public string[] Treasure;
        public string Effect; // preferred fantasy weapon effect for treasure
        /// <summary>A dungeon from fantasy fiction or myth (setting "Legendary dungeons").</summary>
        public bool Fiction;
    }

    /// <summary>
    /// Eight dungeon types built from vanilla creatures. WorldBox has no goblins, so goblin caves are
    /// held by bandit gangs; spider caves by sand spiders; the rest use the game's skeletons, ghosts,
    /// orcs, demons, necromancers and dragons.
    /// </summary>
    public static class DungeonLibrary
    {
        public const string MarkerBuilding = "mfe_lair_marker";
        public const string LairPrefix = "mfe_lair_";

        public static string LairArt(DungeonDef pDef)
        {
            string camel = string.Empty;
            foreach (string part in pDef.Id.Split('_')) camel += char.ToUpperInvariant(part[0]) + part.Substring(1);
            return "MedievalFantasy/Buildings/Dungeons/" + camel;
        }

        private static readonly List<DungeonDef> _all = new List<DungeonDef>();
        public static IList<DungeonDef> All { get { return _all; } }

        static DungeonLibrary()
        {
            D("goblin_cave", "Goblin Cave", "bandit", new[] { "bandit" }, new[] { "Gruk the Cutthroat", "Snagtooth", "Old One-Eye" }, true, 1.4f, 1, new[] { Goods.Gold, Goods.Ore }, null,
                "biome_hill", "biome_rocklands", "biome_grass", "biome_maple");
            D("spider_cave", "Spider Cave", "sand_spider", new[] { "sand_spider" }, new[] { "The Brood Mother", "Silkfang", "Widow Queen" }, false, 1.2f, 1, new[] { Goods.Cloth, Goods.Herbs }, WeaponEffects.Drain,
                "biome_jungle", "biome_swamp", "biome_desert", "biome_sand", "biome_savanna");
            D("ancient_ruins", "Ancient Ruins", "ghost", new[] { "skeleton", "ghost" }, new[] { "The Forgotten King", "Warden of Dust", "Pale Herald" }, false, 1f, 2, new[] { Goods.Gems, Goods.Gold, Goods.Silver }, WeaponEffects.Arcane,
                "biome_desert", "biome_sand", "biome_savanna", "biome_grass");
            D("orc_fortress", "Orc Fortress", "orc", new[] { "orc" }, new[] { "Warlord Bragg", "Skullsplitter", "Iron Tusk" }, true, 0.8f, 3, new[] { Goods.Steel, Goods.Iron }, WeaponEffects.Crush,
                "biome_savanna", "biome_hill", "biome_rocklands");
            D("abandoned_castle", "Abandoned Castle", "skeleton", new[] { "skeleton", "zombie" }, new[] { "The Bone Baron", "Sir Hollow", "Lord Ashgrave" }, false, 1f, 2, new[] { Goods.Steel, Goods.Gold }, WeaponEffects.Holy,
                "biome_grass", "biome_birch", "biome_maple", "biome_clover");
            D("necromancer_tower", "Necromancer Tower", "necromancer", new[] { "skeleton", "zombie", "ghost" }, new[] { "Morvain the Pale", "Xal'thun", "The Grey Lich" }, false, 0.6f, 3, new[] { Goods.Arcanite, Goods.ManaHerb }, WeaponEffects.Arcane,
                "biome_swamp", "biome_corrupted", "biome_enchanted", "biome_mushroom");
            DungeonDef demon = D("demon_dungeon", "Demon Dungeon", "demon", new[] { "demon" }, new[] { "Azgorath", "The Ember Duke", "Vhal the Burning" }, false, 0.35f, 4, new[] { Goods.Adamantine, Goods.Gems }, WeaponEffects.Burn,
                "biome_infernal", "biome_corrupted", "biome_wasteland");
            D("dragon_cave", "Dragon Cave", "dragon", new[] { "fire_skull" }, new[] { "Vermithrax the Old", "Cinderwing", "Ashmaw" }, true, 0.12f, 5, new[] { Goods.Adamantine, Goods.Gold, Goods.Mythril }, WeaponEffects.Burn,
                "biome_rocklands", "biome_hill", "biome_permafrost");

            // ---- dungeons from other fiction and myth -----------------------------------------------------
            int firstFiction = _all.Count;
            D("deep_hold", "Fallen Dwarf Hold", "demon", new[] { "bandit" }, new[] { "The Shadow of the Deep", "Flame of the Abyss", "Durgoth the Unwoken" }, true, 0.3f, 4,
                new[] { Goods.Mythril, Goods.Gold, Goods.Gems }, WeaponEffects.Burn,
                "biome_rocklands", "biome_hill", "biome_permafrost");
            D("troll_bridge", "Troll Bridge", "bear", new[] { "orc" }, new[] { "Old Mossback", "Grumblestone", "King Under the Bridge" }, false, 1f, 2,
                new[] { Goods.Gold, Goods.Stone, Goods.Silver }, WeaponEffects.Crush,
                "biome_hill", "biome_birch", "biome_maple", "biome_swamp", "biome_grass");
            D("witch_hut", "Witch's Hut", "evil_mage", new[] { "evil_mage" }, new[] { "Granny Bonebrew", "Mother Thornwick", "The Bog Crone" }, false, 0.8f, 2,
                new[] { Goods.HealingPotion, Goods.ManaPotion, Goods.ManaHerb }, WeaponEffects.Drain,
                "biome_swamp", "biome_mushroom", "biome_enchanted", "biome_corrupted");
            D("sunken_temple", "Sunken Temple", "crocodile", new[] { "bandit" }, new[] { "The Dreamer Below", "Leviathrax", "Old Tide" }, false, 0.5f, 3,
                new[] { Goods.Gems, Goods.Moonstone, Goods.Gold }, WeaponEffects.Shock,
                "biome_swamp", "biome_jungle", "biome_sand");
            D("frost_barrow", "Frost Barrow", "skeleton", new[] { "skeleton" }, new[] { "Jarl Hrimgrim", "Ymvald the Frozen", "The Winter King" }, true, 0.6f, 3,
                new[] { Goods.Silver, Goods.Steel, Goods.Gems }, WeaponEffects.Freeze,
                "biome_permafrost", "biome_rocklands");
            D("labyrinth", "Labyrinth", "demon", new[] { "bandit" }, new[] { "Asterion", "The Bull of the Maze", "Horned Keeper" }, false, 0.6f, 3,
                new[] { Goods.Gold, Goods.Copper, Goods.Gems }, WeaponEffects.Crush,
                "biome_savanna", "biome_desert", "biome_sand", "biome_grass");
            for (int i = firstFiction; i < _all.Count; i++) _all[i].Fiction = true;
        }

        private static DungeonDef D(string pId, string pName, string pBoss, string[] pMinions, string[] pNames, bool pMountains, float pWeight, int pMinLevel,
            string[] pTreasure, string pEffect, params string[] pBiomes)
        {
            DungeonDef def = new DungeonDef
            {
                Id = pId, Name = pName, Boss = pBoss, Minions = pMinions, BossNames = pNames, Mountains = pMountains, Weight = pWeight,
                MinLevel = pMinLevel, Treasure = pTreasure, Effect = pEffect, Landmark = LairPrefix + pId
            };
            foreach (string biome in pBiomes) def.Biomes.Add(biome);
            _all.Add(def);
            return def;
        }

        public static DungeonDef Get(string pId)
        {
            foreach (DungeonDef def in _all) if (def.Id == pId) return def;
            return null;
        }
    }
}
