using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class GuildDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Icon { get { return "MedievalFantasy/Icons/Guilds/" + Id; } }
        public string Tooltip;
        public string Lore;
        /// <summary>Minimum city tier to found the guild.</summary>
        public int MinTier;
        /// <summary>Base founding chance per check (before the Guild Frequency setting and land affinity).</summary>
        public float FoundChance;
        /// <summary>Hidden guilds are never announced and don't appear in the Chronicle's public lists.</summary>
        public bool Hidden;
        /// <summary>Professions whose members count toward the guild's growth.</summary>
        public string[] MemberProfessions;
        /// <summary>Fantasy building order that houses this guild (may be null).</summary>
        public string Building;
        /// <summary>Upkeep good taken each growth tick (gold by default).</summary>
        public string UpkeepGood = Goods.Gold;
        public int Upkeep = 1;
        /// <summary>Region type that makes this guild appear more often and grow faster.</summary>
        public Specialization Affinity = Specialization.None;
    }

    /// <summary>The ten guild types and their level names.</summary>
    public static class GuildLibrary
    {
        public const string Adventurer = "adventurer", Warrior = "warrior", Mage = "mage", Hunter = "hunter",
            Merchant = "merchant", Blacksmith = "blacksmith", Alchemist = "alchemist", Thieves = "thieves",
            Academy = "academy", Priest = "priest";

        public const int MaxLevel = 4;
        public static readonly string[] LevelNames = { "-", "Small Guild", "Established Guild", "Advanced Guild", "Grand Guild" };
        /// <summary>Experience needed to go from level N to N+1 (index = current level).</summary>
        public static readonly float[] XpToNext = { 0f, 100f, 280f, 700f, float.MaxValue };

        private static readonly List<GuildDef> _all = new List<GuildDef>();
        private static readonly Dictionary<string, GuildDef> _byId = new Dictionary<string, GuildDef>();

        public static IList<GuildDef> All { get { return _all; } }

        static GuildLibrary()
        {
            G(Adventurer, "Adventurer Guild", "An organization where adventurers gather to accept dangerous contracts, train their skills, and seek fortune across the kingdom.",
                "Registers adventurers, posts quests and puts bounties on monsters that threaten the city (paid from its coffer).", "Every legend starts as a name in the guild ledger.",
                CityTiers.Village, 0.25f, FantasyBuildings.AdventurerGuild, ProfessionLibrary.Adventurer);   // any village, and soon (was Town, 0.06)
            G(Warrior, "Warrior Guild", "A brotherhood of fighters that drills soldiers into warriors, knights and paladins.",
                "Drills the city's soldiers, guards and knights. Unlocks the Knight Academy and Arena.", "Steel sharpens steel.",
                CityTiers.Village, 0.07f, FantasyBuildings.WarriorGuild,
                ProfessionLibrary.Soldier, ProfessionLibrary.Warrior, ProfessionLibrary.Guard, ProfessionLibrary.Knight, ProfessionLibrary.Paladin, ProfessionLibrary.RoyalGuard)
                .Affinity = Specialization.Plains;
            G(Mage, "Mage Guild", "A circle of spellcasters that teaches the schools of magic. Higher levels produce stronger mages.",
                "Teaches magic; fills the city's casters with power when the city is attacked. Unlocks the Enchanter Tower and the Magic Academy.", "Knowledge is power; power is dangerous; the guild keeps both on a short leash.",
                CityTiers.Town, 0.035f, FantasyBuildings.MageTower, ProfessionLibrary.Mage, ProfessionLibrary.Wizard)
                .Affinity = Specialization.Magical;
            G(Hunter, "Hunter Guild", "Hunters, archers and rangers who keep the wilds in check and supply bows and leather.",
                "Produces leather. Its rangers and hunters ride out against beasts prowling near the city.", "The forest feeds those who respect it.",
                CityTiers.Village, 0.06f, FantasyBuildings.HunterLodge, ProfessionLibrary.Hunter, ProfessionLibrary.Archer, ProfessionLibrary.Ranger)
                .Affinity = Specialization.Forest;
            G(Merchant, "Merchant Guild", "The city's traders: markets, warehouses and caravans. Boosts income and trade.",
                "More gold, more caravans, better prices.", "A bargain is a battle won without blood.",
                CityTiers.Town, 0.05f, FantasyBuildings.MerchantGuild, ProfessionLibrary.Merchant, ProfessionLibrary.Trader)
                .Affinity = Specialization.Desert;
            GuildDef smith = G(Blacksmith, "Blacksmith Guild", "Smelters and forges. Unlocks better metals and finer craftsmanship.",
                "Better metals and higher item quality; mends the gear of the city's heroes. Produces weapons and armor using metal and fuel.", "Every legendary blade was once glowing on a guild anvil.",
                CityTiers.Village, 0.06f, FantasyBuildings.Forge, ProfessionLibrary.Blacksmith, ProfessionLibrary.Armorer, ProfessionLibrary.Miner);
            smith.Affinity = Specialization.Mountain;
            smith.UpkeepGood = Goods.Coal;
            G(Alchemist, "Alchemist Guild", "Brewers of potions and elixirs from herbs and rare reagents.",
                "Brews healing and mana potions; badly wounded heroes drink them.", "Mix, stir, pray.",
                CityTiers.Town, 0.04f, FantasyBuildings.AlchemistLab, ProfessionLibrary.Alchemist, ProfessionLibrary.Herbalist)
                .Affinity = Specialization.Magical;
            GuildDef thieves = G(Thieves, "Thieves Guild", "A secret society that steals from rival cities. Rarely discovered.",
                "Robs neighbouring cities. Hidden until exposed.", "What is yours is ours. What is ours stays ours.",
                CityTiers.City, 0.012f, FantasyBuildings.ThievesDen, ProfessionLibrary.Assassin);
            thieves.Hidden = true;
            thieves.Upkeep = 0;
            GuildDef academy = G(Academy, "Magic Academy", "The pinnacle of arcane study. Needs a strong Mage Guild and rare materials.",
                "Trains wizards and archmages; the city's caster heroes take lessons.", "Seven years of study for one perfect spell.",
                CityTiers.LargeCity, 0.03f, FantasyBuildings.MagicAcademy, ProfessionLibrary.Wizard, ProfessionLibrary.Mage);
            academy.Affinity = Specialization.Magical;
            academy.UpkeepGood = Goods.ManaHerb;
            G(Priest, "Temple Order", "The priesthood of the realm: priests, healers and holy paladins serving from the Grand Temple.",
                "Tends the wounded of the city, blesses warriors and strengthens holy magic.", "Light the brazier, and the darkness will remember its place.",
                CityTiers.City, 0.04f, FantasyBuildings.GrandTemple, ProfessionLibrary.Priest, ProfessionLibrary.Healer, ProfessionLibrary.Paladin);
        }

        private static GuildDef G(string pId, string pName, string pDesc, string pTooltip, string pLore, int pMinTier, float pChance, string pBuilding, params string[] pMembers)
        {
            GuildDef def = new GuildDef
            {
                Id = pId, Name = pName, Description = pDesc, Tooltip = pTooltip, Lore = pLore, MinTier = pMinTier,
                FoundChance = pChance, Building = pBuilding, MemberProfessions = pMembers
            };
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        public static GuildDef Get(string pId)
        {
            GuildDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }
    }
}
