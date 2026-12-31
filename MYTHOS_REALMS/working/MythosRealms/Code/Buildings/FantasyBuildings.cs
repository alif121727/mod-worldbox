using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;
using UnityEngine;

namespace MedievalFantasy
{
    public enum BuildingCategory { Guild, Town, Military, Defense, Farm, Castle, Royal, Annex, Mine }

    /// <summary>A fantasy building type with its own art, text and city rules.</summary>
    public sealed class FantasyBuildingDef
    {
        public string Key;
        public string Name;
        public string Description;
        public string Tooltip;
        public string Lore;
        public BuildingCategory Category;
        /// <summary>Resource folder of this building's sprites (GameResources/...).</summary>
        public string Art;
        /// <summary>Vanilla buildings whose behaviour (sounds, flags, kingdom colours, attack) is copied, best first.</summary>
        public string[] Templates;
        public int MinTier;
        public string Guild;
        public int GuildLevel;
        /// <summary>Per-city limit at Building Frequency 100%.</summary>
        public int Limit = 1;
        /// <summary>Limit grows with tier: Limit + tier / LimitPerTier.</summary>
        public int LimitPerTier;
        public int MinPopulation;
        public ConstructionCost Cost;
        /// <summary>Keep housing from a house template (inns and taverns house citizens and travellers).</summary>
        public bool KeepHousing;
        /// <summary>Tower that shoots arrows (or TowerProjectile) at enemies.</summary>
        public bool Tower;
        public string TowerProjectile;
        /// <summary>Built along the city border (walls, gatehouses).</summary>
        public bool Borders;
        /// <summary>Kingdom castle tier required (city walls appear once a kingdom fortifies).</summary>
        public int MinCastleTier;
        /// <summary>Farm id from <see cref="FarmLibrary"/> this farmstead boosts.</summary>
        public string Farm;
        /// <summary>Only cities of this species build it (e.g. the Blood Knight Order's Blood Farm).</summary>
        public string RaceOnly;
        /// <summary>Never built by cities on their own; spawn menu only.</summary>
        public bool ManualOnly;
        public float HealthMultiplier = 1f;
        /// <summary>Guild compound annex (<see cref="CompoundLibrary"/>): raised next to its guild's hall by
        /// <see cref="GuildHallSystem"/>, never through vanilla build orders.</summary>
        public AnnexDef Annex;

        public string Id { get { return "mfe_" + Key; } }
        public string OrderId { get { return "order_mfe_" + Key; } }
        public string Type { get { return "type_mfe_" + Key; } }
        public string Icon { get { return "MedievalFantasy/Icons/Buildings/" + Key; } }
        /// <summary>Every city building comes in racial versions (elven, dwarven, orc, Blood Order); castles have
        /// their own style line and race-only buildings (the Blood Farm) a single design.</summary>
        public bool HasRaceStyles { get { return Category != BuildingCategory.Castle && Category != BuildingCategory.Royal && Category != BuildingCategory.Mine && RaceOnly == null; } }
        public string StyleId(string pStyle) { return pStyle == null || pStyle == "human" ? Id : Id + "_" + pStyle; }
        /// <summary>Guild halls and kingdom mines have upgrade levels 1-3.</summary>
        public bool HasLevels { get { return Category == BuildingCategory.Guild || Category == BuildingCategory.Mine; } }
        /// <summary>Asset id of a style at an upgrade level (level 1 is the plain id).</summary>
        public string LevelId(string pStyle, int pLevel) { return StyleId(pStyle) + (pLevel > 1 ? "_l" + pLevel : string.Empty); }
        public string StyleIcon(string pStyle) { return pStyle == null || pStyle == "human" ? Icon : Icon + "_" + pStyle; }
    }

    /// <summary>
    /// The medieval-fantasy buildings: guild halls, town buildings, city defences and farmsteads.
    ///
    /// Each building has its own art (GameResources/MedievalFantasy/Buildings/...): a main sprite (animated for smoke,
    /// fire, flags and magic), ruins, construction scaffolding and a minimap icon, in the vanilla palette and with the
    /// kingdom-colour mask so roofs and banners take each kingdom's colours.
    ///
    /// Registration: one BuildingAsset per building, cloned from a fitting vanilla building for its behaviour, with
    /// sprite_path pointing at the custom art and a footprint sized from that art. The build order
    /// "order_mfe_&lt;key&gt;" maps to it in every architecture and is appended to every city build-order list.
    /// A Harmony prefix on CityBehBuild.canUseBuildAsset gates the orders by city tier, guild level, population,
    /// castle tier and the Building Frequency setting, so vanilla city growth is not crowded out.
    /// </summary>
    public static class FantasyBuildings
    {
        public const string AdventurerGuild = "adventurer_guild", WarriorGuild = "warrior_guild", MageTower = "mage_tower",
            Mine = "mine", Forge = "forge", HunterLodge = "hunter_lodge", MerchantGuild = "merchant_guild", AlchemistLab = "alchemist_lab",
            ThievesDen = "thieves_den", MagicAcademy = "magic_academy", GrandTemple = "grand_temple",
            KnightAcademy = "knight_academy", ArcheryRange = "archery_range", Armory = "armory", MilitaryCamp = "military_camp",
            Smelter = "smelter", Workshop = "workshop", TailorShop = "tailor_shop", EnchanterTower = "enchanter_tower",
            Warehouse = "warehouse", Inn = "inn", Tavern = "tavern", Arena = "arena", FestivalGround = "festival_ground",
            Temple = "shrine", MarketSquare = "market_square", BloodFarm = "blood_farm", ChapterHouse = "chapter_house", WarTent = "war_tent",
            GuardTower = "guard_tower", WallTower = "wall_tower", PalisadeTower = "palisade_tower", Gatehouse = "gatehouse";

        private const string Art = "MedievalFantasy/Buildings/";

        private static readonly List<FantasyBuildingDef> _defs = new List<FantasyBuildingDef>();
        private static readonly Dictionary<string, FantasyBuildingDef> _byKey = new Dictionary<string, FantasyBuildingDef>();
        private static readonly Dictionary<string, FantasyBuildingDef> _byOrder = new Dictionary<string, FantasyBuildingDef>();
        private static readonly Dictionary<string, FantasyBuildingDef> _byAsset = new Dictionary<string, FantasyBuildingDef>();
        private static bool _registered;
        private static int _assets, _customArt;

        /// <summary>Racial architecture styles with their own guild/farm art; any other race uses the human design.</summary>
        public static readonly string[] RaceStyles = { "elven", "dwarven", "orc", "darkknight" };
        public static readonly Dictionary<string, string> RaceStyleNames = new Dictionary<string, string>
        {
            { "human", "Human" }, { "elven", "Elven" }, { "dwarven", "Dwarven" }, { "orc", "Orcish" },
            { "darkknight", "Blood Order" }
        };

        /// <summary>Guild halls are upgraded from level 1 to 3 (<see cref="GuildHallSystem"/>); each level has its own art and size.</summary>
        public const int MaxHallLevel = 3;
        public static readonly string[] HallLevelNames = { "", "Level 1", "Level 2", "Level 3" };
        public static readonly string[] MineLevelNames = { "", "Mine Shaft", "Mine", "Deep Mine" };

        /// <summary>The name of a level: "Level 2" for halls, "Deep Mine" for mines.</summary>
        public static string LevelName(FantasyBuildingDef pDef, int pLevel)
        {
            int l = Math.Max(1, Math.Min(MaxHallLevel, pLevel));
            return pDef != null && pDef.Category == BuildingCategory.Mine ? MineLevelNames[l] : HallLevelNames[l];
        }

        /// <summary>Upgrade level of a building asset (1 for anything that has no levels).</summary>
        public static int LevelOf(string pAssetId)
        {
            if (string.IsNullOrEmpty(pAssetId)) return 1;
            if (pAssetId.EndsWith("_l3")) return 3;
            if (pAssetId.EndsWith("_l2")) return 2;
            return 1;
        }

        /// <summary>Guild halls and their compound annexes cost half the usual price (v2.4.2).</summary>
        public const float GuildCostFactor = 0.5f;

        private static ConstructionCost Scale(ConstructionCost pCost, float pFactor)
        {
            return new ConstructionCost((int)Math.Round(pCost.wood * pFactor), (int)Math.Round(pCost.stone * pFactor),
                (int)Math.Round(pCost.common_metals * pFactor), (int)Math.Round(pCost.gold * pFactor));
        }

        /// <summary>"elven", "dwarven", "orc" or "human" for a city or architecture (from the race).</summary>
        public static string RaceStyle(string pArchitectureOrRace)
        {
            string raw = (pArchitectureOrRace ?? string.Empty).ToLowerInvariant();
            if (raw.Contains("dark_knight")) return "darkknight";
            if (raw.Contains("vampire")) return "darkknight";
            string style = CastleLibrary.StyleFor(pArchitectureOrRace);
            return Array.IndexOf(RaceStyles, style) >= 0 ? style : "human";
        }

        /// <summary>The asset a building should use in this city (the version of its race when one exists).</summary>
        public static string AssetFor(FantasyBuildingDef pDef, City pCity, int pLevel = 1)
        {
            if (pDef == null) return null;
            int level = pDef.HasLevels ? Math.Max(1, Math.Min(MaxHallLevel, pLevel)) : 1;
            string plain = pDef.LevelId("human", level);
            if (!pDef.HasRaceStyles || pCity == null || KnightOrderSystem.IsOrderCity(pCity)) return plain;   // order bases: plain id, then the order's own art
            string id = pDef.LevelId(RaceStyle(ArchitectureOf(pCity)), level);
            return AssetManager.buildings.get(id) != null ? id : plain;
        }

        public static string ArchitectureOf(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return "human";
            ActorAsset species = pCity.getActorAsset();
            return species != null && species.architecture_asset != null ? species.architecture_asset.id : pCity.getSpecies();
        }

        public static IList<FantasyBuildingDef> All { get { return _defs; } }
        public static int AssetCount { get { return _assets; } }

        static FantasyBuildings()
        {
            // ---- guild halls -----------------------------------------------------------------------------
            D(AdventurerGuild, BuildingCategory.Guild, "Adventurer Guild Hall", "Guilds/AdventurerGuild", CityTiers.Village, GuildLibrary.Adventurer, 1,
                new ConstructionCost(25, 15, 2, 10), "An organization where adventurers gather to accept dangerous contracts, train their skills, and seek fortune across the kingdom.",
                "Hires heroes of every class for the city's gold and posts quests. Heroes rest and heal here.",
                "Every great hero's tale begins with a notice pinned to this board.", "barracks_human", "hall_human_0");
            D(WarriorGuild, BuildingCategory.Guild, "Warrior Guild", "Guilds/WarriorGuild", CityTiers.Village, GuildLibrary.Warrior, 1,
                new ConstructionCost(20, 20, 3, 5), "A stone drill hall with a training yard where soldiers are forged into warriors and knights.",
                "Hires warriors and berserkers (knights at guild level 2). Heroes rest and heal here.",
                "The clash of practice swords is heard from dawn until dusk.", "barracks_human");
            D(MageTower, BuildingCategory.Guild, "Mage Guild Tower", "Guilds/MageTower", CityTiers.Town, GuildLibrary.Mage, 1,
                new ConstructionCost(10, 30, 5, 25), "A slender tower of the Mage Guild, crowned by a floating mana crystal. Its spire hurls fire at invaders.",
                "Hires mages. Defends the city with fireballs.",
                "The crystal above the spire has not touched the tower in three hundred years.", "watch_tower_human").Tower = true;
            _byKey[MageTower].TowerProjectile = "fireball";
            D(Forge, BuildingCategory.Guild, "Blacksmith Guild Forge", "Guilds/Forge", CityTiers.Village, GuildLibrary.Blacksmith, 1,
                new ConstructionCost(10, 20, 4, 5), "A great forge of stone and iron with a towering chimney. Produces weapons and armor using metal and fuel.",
                "Heroes buy weapon and armor upgrades here with their gold. Raises equipment quality.",
                "The forge fire has burned without pause since the city's founding.", "barracks_human", "hall_human_0");
            D(HunterLodge, BuildingCategory.Guild, "Hunter's Lodge", "Guilds/HunterLodge", CityTiers.Village, GuildLibrary.Hunter, 1,
                new ConstructionCost(18, 4, 0, 3), "A forest lodge of logs and thatch decorated with antlers, bows and drying hides.",
                "Hires rangers and archers. Produces leather.",
                "Hunters swap tall tales here by the fire, each one bigger than the last.", "barracks_human", "house_human_3");
            D(MerchantGuild, BuildingCategory.Guild, "Merchant Guildhall", "Guilds/MerchantGuild", CityTiers.Town, GuildLibrary.Merchant, 1,
                new ConstructionCost(20, 20, 2, 25), "A grand trading hall with market stalls, warehouses and merchant banners. The counting-house of the city.",
                "Boosts gold income and caravan trade.",
                "Fortunes are made and lost here before the morning bell.", "market_human", "barracks_human");
            D(AlchemistLab, BuildingCategory.Guild, "Alchemist Laboratory", "Guilds/AlchemistLab", CityTiers.Town, GuildLibrary.Alchemist, 1,
                new ConstructionCost(10, 15, 3, 15), "A domed laboratory full of bottles, cauldrons and strange plants. Green fumes rise from its chimney.",
                "Brews potions. Heroes buy Healing Potions here.",
                "Neighbours have stopped asking about the noises.", "library_human", "barracks_human");
            D(ThievesDen, BuildingCategory.Guild, "Thieves' Den", "Guilds/ThievesDen", CityTiers.City, GuildLibrary.Thieves, 1,
                new ConstructionCost(8, 2, 0, 10), "A small, dark shack with a hidden trapdoor into the cellars. Nobody admits to knowing who owns it.",
                "Secret base of the Thieves Guild. Hires assassins.",
                "If you can find the door, you were invited.", "tent_human", "house_human_0");
            D(MagicAcademy, BuildingCategory.Guild, "Magic Academy", "Guilds/MagicAcademy", CityTiers.LargeCity, GuildLibrary.Academy, 1,
                new ConstructionCost(30, 50, 10, 60), "A vast academy of white stone with twin crystal spires, a great library and lecture halls of high magic.",
                "Hires wizards and mages. Needs a strong Mage Guild.",
                "Its library holds a copy of every spell ever written, and several that should never have been.", "temple_human", "barracks_human");
            _byKey[MagicAcademy].HealthMultiplier = 2f;
            D(GrandTemple, BuildingCategory.Guild, "Grand Temple", "Guilds/GrandTemple", CityTiers.City, GuildLibrary.Priest, 1,
                new ConstructionCost(20, 40, 4, 40), "A white marble temple with a golden dome, statues and holy braziers. Seat of the Priest Order.",
                "Hires priests and healers (paladins at guild level 2). Holy magic grows stronger.",
                "Pilgrims walk for months to see the dawn light strike its golden dome.", "temple_human", "barracks_human");
            _byKey[GrandTemple].HealthMultiplier = 1.5f;

            // ---- guild compound annexes (CompoundLibrary): racial styles, no levels, raised next to the hall ----
            foreach (AnnexDef annex in CompoundLibrary.All)
            {
                GuildDef guild = GuildLibrary.Get(annex.Guild);
                FantasyBuildingDef def = D(annex.Key, BuildingCategory.Annex, annex.Name, "Annexes/" + Camel(annex.Key),
                    guild != null ? guild.MinTier : CityTiers.Village, annex.Guild, annex.GuildLevel, annex.Cost, annex.Description,
                    annex.Effect + " Annex of the " + (guild != null ? guild.Name : "guild") + " compound: raised next to the guild's hall once the guild is "
                    + GuildLibrary.LevelNames[annex.GuildLevel] + "; works while the hall stands.",
                    annex.Lore, annex.Templates);
                def.Annex = annex;
                def.Tower = annex.Tower;
                def.TowerProjectile = annex.Projectile;
                def.HealthMultiplier = annex.HealthMultiplier;
            }

            // ---- town --------------------------------------------------------------------------------------
            D(KnightAcademy, BuildingCategory.Military, "Knight Academy", "Town/KnightAcademy", CityTiers.City, GuildLibrary.Warrior, 2,
                new ConstructionCost(30, 30, 6, 20), "Where squires become knights: stone halls, twin towers and a jousting list.",
                "Hires knights (paladins at guild level 2).", "No squire forgets their first fall from a horse.", "barracks_human");
            D(ArcheryRange, BuildingCategory.Military, "Archery Range", "Town/ArcheryRange", CityTiers.Village, GuildLibrary.Hunter, 1,
                new ConstructionCost(10, 0, 0, 2), "Straw butts and painted targets where bowmen practise.",
                "Hires archers.", "Hit the gold three times and the guild pays for your ale.", "training_dummy", "tent_human");
            D(Armory, BuildingCategory.Military, "Armory", "Town/Armory", CityTiers.City, GuildLibrary.Blacksmith, 2,
                new ConstructionCost(15, 20, 6, 10), "A stout storehouse of weapons and shields for the garrison.",
                "Heroes buy gear here. Smiths make more gear for the army.", "Each blade is oiled, counted and counted again.", "barracks_human");
            D(MilitaryCamp, BuildingCategory.Military, "Military Camp", "Town/MilitaryCamp", CityTiers.City, GuildLibrary.Warrior, 1,
                new ConstructionCost(20, 5, 2, 5), "Tents and palisades for the standing army.",
                "Soldiers and warriors nearby drill (experience) and have their wounds tended. Staffs the city with soldiers.", "Soldiers grumble about the food in every camp in every kingdom.", "tent_human", "barracks_human");
            D(ChapterHouse, BuildingCategory.Military, "Chapter House", "Town/ChapterHouse", CityTiers.Town, null, 0,
                new ConstructionCost(20, 30, 4, 20), "The hall of a knight order: a chapel and a feasting hall around a tower that flies the order's banner.",
                "Built by kingdoms with a knight order. The order takes six more knights for each Chapter House, and its knights rest and heal here.",
                "Every knight's name is carved in the chapel wall the day they swear the oath.", "barracks_human");
            D(WarTent, BuildingCategory.Military, "War Tent", "Town/WarTent", CityTiers.Village, null, 0,
                new ConstructionCost(6, 0, 0, 2), "A tall striped pavilion in the colours of a knight order, with spears and a shield at the flap.",
                "Knight orders only: their bases house their knights in war tents instead of houses.",
                "A knight sleeps in armour, a sword within reach.", "house_human_2", "house_human_1").KeepHousing = true;
            _byKey[WarTent].Limit = 12;
            D(Smelter, BuildingCategory.Town, "Smelter", "Town/Smelter", CityTiers.Town, GuildLibrary.Blacksmith, 2,
                new ConstructionCost(5, 25, 6, 5), "A blast furnace that turns ore and coal into copper, iron and steel ingots.",
                "Smelts more metal each season.", "Molten iron runs like a river of light through its channels.", "barracks_human", "hall_human_0");
            D(Workshop, BuildingCategory.Town, "Workshop", "Town/Workshop", CityTiers.Village, null, 0,
                new ConstructionCost(20, 10, 1, 5), "Carpenters and masons at work with saws, chisels and stacks of timber.",
                "Speeds up construction in the city.", "Everything in the city was measured twice here.", "house_human_3", "barracks_human");
            D(TailorShop, BuildingCategory.Town, "Tailor's Shop", "Town/TailorShop", CityTiers.Town, null, 0,
                new ConstructionCost(15, 5, 0, 5), "A timber-framed shop of looms, cloth bolts and drying lines.",
                "Weaves cloth, robes and leather armor.", "The finest robes of the Mage Guild were stitched on these benches.", "house_human_3");
            D(EnchanterTower, BuildingCategory.Town, "Enchanter Tower", "Town/EnchanterTower", CityTiers.City, GuildLibrary.Mage, 3,
                new ConstructionCost(10, 30, 8, 40), "A dark tower covered in glowing runes, where forged weapons are imbued with arcane power. Freezes invaders.",
                "Raises the chance of epic and legendary items.", "Runes on its walls rearrange themselves when no one is looking.", "watch_tower_human").Tower = true;
            _byKey[EnchanterTower].TowerProjectile = "freeze_orb";
            D(Warehouse, BuildingCategory.Town, "Warehouse", "Town/Warehouse", CityTiers.Town, null, 0,
                new ConstructionCost(25, 10, 0, 5), "A long timber storehouse with a loading hoist for goods and trade wares.",
                "Supports trade and storage.", "Merchants say a full warehouse is the most beautiful sight in the world.", "barracks_human");
            _byKey[Warehouse].LimitPerTier = 2;
            D(Inn, BuildingCategory.Town, "Inn", "Town/Inn", CityTiers.Town, null, 0,
                new ConstructionCost(25, 10, 0, 10), "A three-storey inn with stables, warm beds and a lantern by the door.",
                "Houses citizens and travellers. Raises gold and morale.", "Every adventuring party in the realm has met in an inn.", "house_human_5", "house_human_4").KeepHousing = true;
            D(Tavern, BuildingCategory.Town, "Tavern", "Town/Tavern", CityTiers.Village, null, 0,
                new ConstructionCost(15, 5, 0, 5), "A cosy log tavern with a smoking chimney, ale barrels and a table outside.",
                "Houses citizens. Heroes spend their gold carousing here.", "Ale, songs and rumours of treasure.", "house_human_3", "house_human_2").KeepHousing = true;
            D(Arena, BuildingCategory.Town, "Arena", "Town/Arena", CityTiers.City, GuildLibrary.Warrior, 2,
                new ConstructionCost(30, 40, 4, 30), "An oval stone arena for tournaments, duels and roaring crowds.",
                "Hosts duels: two of the city's fighters fight for a gold purse and experience. Five wins make an Arena Champion.", "Champions of the arena are cheered louder than kings.", "barracks_human");
            D(FestivalGround, BuildingCategory.Town, "Festival Ground", "Town/FestivalGround", CityTiers.Village, null, 0,
                new ConstructionCost(10, 0, 0, 10), "A maypole with ribbons, bonfires and a food stall for seasonal feasts.",
                "Every few years the city holds a festival here: people dance around the maypole and the whole city is happier.", "The harvest festival lasts three days, the hangovers four.", "bonfire");
            D(Temple, BuildingCategory.Town, "Wayside Shrine", "Town/Shrine", CityTiers.Village, null, 0,
                new ConstructionCost(5, 15, 0, 5), "A small holy place with a golden idol and an ever-burning brazier.",
                "Blesses people nearby: heals a little, cures coughs and fevers, calms the mood.", "Travellers leave a coin here for a safe road.", "statue");
            D(MarketSquare, BuildingCategory.Town, "Market Square", "Town/MarketSquare", CityTiers.Village, null, 0,
                new ConstructionCost(15, 15, 0, 10), "Striped market stalls around a stone fountain, busy with buyers and sellers.",
                "Boosts merchant income.", "Fresh bread, fresh fish and the freshest gossip.", "market_human", "barracks_human");

            D(BloodFarm, BuildingCategory.Town, "Blood Farm", "Town/BloodFarm", CityTiers.Village, null, 0,
                new ConstructionCost(10, 6, 0, 2), "Rows of crimson bloodvine around a stone blood vat. The vampire knights of the Blood Knight Order drink what it yields.",
                "Blood Knight Order only. Feeds the city's vampire knights and mends their wounds.", "The vines are watered with what the knights do not finish.",
                "windmill_human_0", "house_human_1").RaceOnly = RaceLibrary.DarkKnight;
            _byKey[BloodFarm].Limit = 1;
            _byKey[BloodFarm].LimitPerTier = 2;

            // ---- kingdom mines (three tiers, MineSystem) -----------------------------------------------------
            D(Mine, BuildingCategory.Mine, "Kingdom Mine", "Town/Mine", CityTiers.Village, null, 0,
                new ConstructionCost(20, 10, 0, 10), "A mine dug into a rocky hill. It grows from a timber Mine Shaft into a Mine with a headframe, and at last into a Deep Mine with a stone tower, a smelting chimney and two tunnels.",
                "Digs stone, coal and ore every year, and strikes gold, silver, gems and (from a Deep Mine) mythril and adamantite. Upgraded as the city grows: Mine at town size, Deep Mine at city size.",
                "Miners say the mountain gives back a little of everything it takes.", "barracks_human", "hall_human_0");
            // one mine per city (it grows Shaft -> Mine -> Deep Mine in place), a second from Large City up: MineSystem.LimitFor
            _byKey[Mine].MinPopulation = 4;
            _byKey[Mine].HealthMultiplier = 1.5f;

            // ---- city defences -----------------------------------------------------------------------------
            D(GuardTower, BuildingCategory.Defense, "Guard Tower", "Defense/GuardTower", CityTiers.Town, null, 0,
                new ConstructionCost(10, 20, 2, 5), "A manned stone tower with torches and a flag. Archers shoot at enemies.",
                "Defends the city with arrows.", "The night watch can see campfires a day's march away.", "watch_tower_human").Tower = true;
            _byKey[GuardTower].LimitPerTier = 1;
            D(PalisadeTower, BuildingCategory.Defense, "Palisade Watchtower", "Defense/PalisadeTower", CityTiers.Village, null, 0,
                new ConstructionCost(14, 0, 0, 0), "A wooden watch platform behind a sharpened palisade. The first defence of a young kingdom.",
                "Wooden border defence. Shoots arrows.", "Built in a day, defended for a generation.", "watch_tower_human").Tower = true;
            _byKey[PalisadeTower].Borders = true;
            _byKey[PalisadeTower].MinCastleTier = 1;
            _byKey[PalisadeTower].LimitPerTier = 1;
            D(WallTower, BuildingCategory.Defense, "City Wall Tower", "Defense/WallTower", CityTiers.City, null, 0,
                new ConstructionCost(5, 30, 3, 5), "A crenellated stone tower joined to the city wall. A ring of them fortifies a city.",
                "Stone border defence. Shoots arrows.", "Masons mark each wall stone with the name of the king who paid for it.", "watch_tower_human").Tower = true;
            _byKey[WallTower].Borders = true;
            _byKey[WallTower].MinCastleTier = 2;
            _byKey[WallTower].Limit = 2;
            _byKey[WallTower].LimitPerTier = 1;
            _byKey[WallTower].HealthMultiplier = 2f;
            D(Gatehouse, BuildingCategory.Defense, "Gatehouse", "Defense/Gatehouse", CityTiers.City, null, 0,
                new ConstructionCost(10, 40, 5, 10), "A fortified gate between two towers, guarding the main road into the city.",
                "Fortified city gate. Shoots arrows.", "The gate is shut at sunset, and opened for no one but the king.", "watch_tower_human").Tower = true;
            _byKey[Gatehouse].Borders = true;
            _byKey[Gatehouse].MinCastleTier = 2;
            _byKey[Gatehouse].HealthMultiplier = 3f;

            // ---- farmsteads (one per farm type) ------------------------------------------------------------
            foreach (FarmDef farm in FarmLibrary.All)
            {
                FantasyBuildingDef def = D("farm_" + farm.Id, BuildingCategory.Farm, farm.Name, "Farms/Farm" + Camel(farm.Id),
                    farm.Magical ? CityTiers.Town : CityTiers.Village, null, 0, new ConstructionCost(8, 2, 0, 0),
                    farm.Purpose + " Like a windmill, farmers plough fields around it, plant its crop and harvest it when ripe.",
                    "Farm: fields within 9 tiles grow " + Goods.NameOf(farm.Output).ToLower() + ".",
                    null, "windmill_human_0", "house_human_1");
                def.Farm = farm.Id;
                def.MinPopulation = 8;
            }
        }

        private static string Camel(string pKey)
        {
            string result = string.Empty;
            foreach (string part in pKey.Split('_'))
                if (part.Length > 0) result += char.ToUpperInvariant(part[0]) + part.Substring(1);
            return result;
        }

        private static FantasyBuildingDef D(string pKey, BuildingCategory pCategory, string pName, string pArt, int pTier, string pGuild, int pGuildLevel,
            ConstructionCost pCost, string pDesc, string pTooltip, string pLore, params string[] pTemplates)
        {
            FantasyBuildingDef def = new FantasyBuildingDef
            {
                Key = pKey, Category = pCategory, Name = pName, Art = Art + pArt, MinTier = pTier, Guild = pGuild, GuildLevel = pGuildLevel,
                Cost = pCost, Description = pDesc, Tooltip = pTooltip, Lore = pLore, Templates = pTemplates
            };
            _defs.Add(def);
            _byKey[pKey] = def;
            _byOrder[def.OrderId] = def;
            _byAsset[def.Id] = def;
            return def;
        }

        public static FantasyBuildingDef Get(string pKey)
        {
            FantasyBuildingDef def;
            return pKey != null && _byKey.TryGetValue(pKey, out def) ? def : null;
        }

        public static FantasyBuildingDef OfAsset(string pAssetId)
        {
            FantasyBuildingDef def;
            return pAssetId != null && _byAsset.TryGetValue(pAssetId, out def) ? def : null;
        }

        /// <summary>How many finished buildings of this fantasy type the city has.</summary>
        public static int Count(City pCity, string pKey)
        {
            if (!MfeConfig.Buildings || !Mfe.IsAlive(pCity)) return 0;
            FantasyBuildingDef def = Get(pKey);
            return def == null ? 0 : pCity.countBuildingsType(def.Type, true);
        }

        public static int LimitFor(FantasyBuildingDef pDef, int pTier)
        {
            float limit = pDef.Limit;
            if (pDef.LimitPerTier > 0) limit += pTier / (float)pDef.LimitPerTier;
            return (int)Math.Round(limit * MfeConfig.BuildingFrequency);
        }

        // ---- registration --------------------------------------------------------------------
        public static void Register()
        {
            if (_registered) return;
            foreach (FantasyBuildingDef def in _defs)
            {
                BuildingAsset template = Template(def.Templates);
                if (template == null) { MfeLog.Warn("no template for building " + def.Key); continue; }
                ConstructionCost cost = Affordable(def.Cost);
                if (def.Category == BuildingCategory.Guild || def.Category == BuildingCategory.Annex) cost = Scale(cost, GuildCostFactor);
                List<string> styles = new List<string> { "human" };
                if (def.HasRaceStyles) styles.AddRange(RaceStyles);
                int levels = def.HasLevels ? MaxHallLevel : 1;
                foreach (string style in styles)
                {
                    string camel = style == "human" ? string.Empty : char.ToUpperInvariant(style[0]) + style.Substring(1);
                    for (int level = 1; level <= levels; level++)
                    {
                        string id = def.LevelId(style, level);
                        string art = def.Art + camel + (level > 1 ? "L" + level : string.Empty);
                        // Each hall level is dearer than the one before (the listed cost is the small hall's price).
                        ConstructionCost c = level == 1 ? cost : Scale(cost, level == 2 ? 1.2f : 1.5f);
                        float health = def.HealthMultiplier * (level == 1 ? 1f : (level == 2 ? 1.4f : 2f));
                        BuildingAsset variant = CreateAsset(template, id, def.Type, art, c, health);
                        if (variant == null) continue;
                        if (!def.KeepHousing) variant.housing_slots = 0;
                        variant.build_place_borders = def.Borders;
                        ConfigureTower(variant, def.Tower, def.TowerProjectile);
                        if (levels > 1)
                        {
                            variant.upgrade_level = level;
                            variant.can_be_upgraded = level < levels;
                            variant.upgrade_to = level < levels ? def.LevelId(style, level + 1) : string.Empty;
                            variant.upgraded_from = level > 1 ? def.LevelId(style, level - 1) : string.Empty;
                        }
                        _byAsset[variant.id] = def;
                        string name = def.Category == BuildingCategory.Mine ? MineLevelNames[level]
                                      : (style == "human" ? string.Empty : RaceStyleNames[style] + " ") + def.Name
                                        + (levels > 1 ? " (" + HallLevelNames[level] + ")" : string.Empty);
                        Locale.Add("building_" + variant.id, name);
                        Locale.Add(variant.id, name);
                    }
                }
                if (def.ManualOnly || def.Category == BuildingCategory.Annex) continue; // annexes: GuildHallSystem only

                foreach (ArchitectureAsset arch in AssetManager.architecture_library.list)
                {
                    if (arch == null || arch.isTemplateAsset() || arch.building_ids_for_construction == null) continue;
                    string id = def.HasRaceStyles ? def.StyleId(RaceStyle(arch.id)) : def.Id;
                    if (AssetManager.buildings.get(id) == null) id = def.Id;
                    arch.addBuildingOrderKey(def.OrderId, id);
                }
                AddOrder(def.OrderId, def.MinPopulation);
            }
            _registered = true;
            MfeLog.Info("fantasy buildings registered: " + _assets + " assets, " + _customArt + " with custom art");
        }

        /// <summary>
        /// What cities actually pay, at the scale of vanilla buildings (which cost a few wood or stone, rarely metal, and
        /// some gold): the listed costs are the building's relative price, scaled down and capped so a growing city can
        /// afford it (wood &lt;= 10, stone &lt;= 20, metal &lt;= 2, gold &lt;= 30).
        /// </summary>
        public static ConstructionCost Affordable(ConstructionCost pCost)
        {
            int wood = Math.Min(10, (int)Math.Round(pCost.wood * 0.35f));
            int stone = Math.Min(20, (int)Math.Round(pCost.stone * 0.4f));
            int metal = pCost.common_metals >= 4 ? Math.Min(2, 1 + pCost.common_metals / 8) : 0;
            int gold = Math.Min(30, (int)Math.Round(pCost.gold * 0.4f));
            return new ConstructionCost(wood, stone, metal, gold);
        }

        /// <summary>
        /// Can this city build (another) one of these now? Tier, guild level, castle tier, farm need and per-city limit.
        /// Shared by the vanilla build-order gate and <see cref="CityPlannerSystem"/>.
        /// </summary>
        public static bool CanBuild(FantasyBuildingDef pDef, City pCity)
        {
            if (pDef == null || pDef.ManualOnly || !Mfe.IsAlive(pCity)) return false;
            if (pDef.Category == BuildingCategory.Annex) return false; // raised next to the hall by GuildHallSystem
            if (pDef.Key == ChapterHouse && !KnightOrderSystem.HasOrder(pCity.kingdom)) return false;
            if (pDef.Key == WarTent && !KnightOrderSystem.IsOrderCity(pCity)) return false;
            ActorAsset species = pCity.getActorAsset();
            string race = species != null ? species.id : string.Empty;
            if (pDef.RaceOnly != null && race != pDef.RaceOnly) return false;
            if (pDef.Category == BuildingCategory.Farm && race == RaceLibrary.DarkKnight) return false; // they farm blood, not crops
            int tier = CityTiers.Of(pCity);
            bool orderBase = (pDef.Key == ChapterHouse || pDef.Key == WarTent) && KnightOrderSystem.IsOrderCity(pCity);   // an order's base needs no town size
            if (tier < pDef.MinTier && !orderBase) return false;
            if (pCity.getPopulationPeople() < pDef.MinPopulation && !orderBase) return false;
            if (pDef.Guild != null && GuildSystem.Level(pCity, pDef.Guild) < pDef.GuildLevel) return false;
            if (pDef.MinCastleTier > 0 && CastleSystem.KingdomTier(pCity.kingdom) < pDef.MinCastleTier) return false;
            if (pDef.Category == BuildingCategory.Farm && (!WantsFarm(pCity, pDef) || FarmCount(pCity) >= 1 + tier)) return false;
            int limit = pDef.Category == BuildingCategory.Mine ? MineSystem.LimitFor(tier) : LimitFor(pDef, tier);
            return pCity.countBuildingsType(pDef.Type, false) < limit;
        }

        /// <summary>Mod farmsteads in a city (all crops together).</summary>
        public static int FarmCount(City pCity)
        {
            int n = 0;
            foreach (FantasyBuildingDef def in _defs)
                if (def.Category == BuildingCategory.Farm) n += pCity.countBuildingsType(def.Type, false);
            return n;
        }

        private static bool WantsFarm(City pCity, FantasyBuildingDef pDef)
        {
            if (!MfeConfig.Farming) return false;
            foreach (FarmDef farm in FarmingSystem.FarmsOf(pCity))
                if (farm.Id == pDef.Farm) return true;
            return false;
        }

        public static void AddOrder(string pOrderId, int pMinPopulation)
        {
            foreach (CityBuildOrderAsset orders in AssetManager.city_build_orders.list)
            {
                bool exists = false;
                foreach (BuildOrder order in orders.list) if (order.id == pOrderId) { exists = true; break; }
                if (exists) continue;
                BuildOrder added = orders.addBuilding(pOrderId, 0, pMinPopulation, 4);
                added.requirements_types = new[] { "type_bonfire" };
            }
        }

        public static BuildingAsset Template(string[] pIds)
        {
            foreach (string id in pIds)
            {
                BuildingAsset asset = AssetManager.buildings.get(id);
                if (asset != null) return asset;
            }
            return AssetManager.buildings.get("barracks_human");
        }

        /// <summary>Clone a vanilla building, then point it at custom art and size its footprint from that art.</summary>
        public static BuildingAsset CreateAsset(BuildingAsset pTemplate, string pId, string pType, string pArt, ConstructionCost pCost, float pHealthMult)
        {
            if (AssetManager.buildings.get(pId) != null) return AssetManager.buildings.get(pId);
            BuildingAsset asset;
            AssetManager.buildings.clone(out asset, pTemplate);
            asset.id = pId;
            asset.type = pType;
            asset.cost = new ConstructionCost(pCost.wood, pCost.stone, pCost.common_metals, pCost.gold);
            asset.can_be_upgraded = false;
            asset.upgrade_to = string.Empty;
            asset.upgraded_from = string.Empty;
            asset.upgrade_level = 0;
            asset.priority = pTemplate.priority;
            // Non-serialized runtime fields are not copied by clone().
            asset.atlas_asset = pTemplate.atlas_asset;
            asset.has_step_action = pTemplate.has_step_action;
            asset.has_biome_tags = pTemplate.has_biome_tags;
            asset.has_biome_tags_spread = pTemplate.has_biome_tags_spread;
            asset.buildings = new HashSet<Building>();
            asset.base_stats = pTemplate.base_stats != null ? (BaseStats)pTemplate.base_stats.Clone() : new BaseStats();
            if (pHealthMult != 1f && asset.base_stats.hasStat("health")) asset.base_stats["health"] = asset.base_stats["health"] * pHealthMult;
            asset.sprites_are_initiated = false;
            asset.building_sprites = null;

            Sprite main = MainSprite(pArt);
            if (main != null)
            {
                asset.sprite_path = pArt;
                asset.has_ruins_graphics = true;
                asset.fundament = FundamentFor(main);
                asset.shadow = true;
                _customArt++;
            }
            else
            {
                asset.sprite_path = string.IsNullOrEmpty(pTemplate.sprite_path) ? pTemplate.main_path + pTemplate.id : pTemplate.sprite_path;
                MfeLog.Warn("custom art missing for " + pId + " (" + pArt + "); using " + pTemplate.id + " art");
            }
            AssetManager.buildings.add(asset);
            _assets++;
            return asset;
        }

        private static Sprite MainSprite(string pArt)
        {
            try
            {
                Sprite[] sprites = SpriteTextureLoader.getSpriteList(pArt, true);
                if (sprites == null) return null;
                foreach (Sprite sprite in sprites)
                    if (sprite != null && sprite.name.StartsWith("main_0")) return sprite;
            }
            catch (Exception e)
            {
                MfeLog.Warn("art lookup failed for " + pArt + ": " + e.Message);
            }
            return null;
        }

        /// <summary>Footprint in tiles from the sprite size, calibrated on vanilla (29x24 hall = 3,3,4; 11x25 tower = 1,1,1).</summary>
        public static BuildingFundament FundamentFor(Sprite pMain)
        {
            int w = Mathf.RoundToInt(pMain.rect.width);
            int tilesWide = Mathf.Max(1, Mathf.RoundToInt(w / 4f));
            int side = Mathf.Max(0, (tilesWide - 1) / 2);
            int top = Mathf.Clamp(Mathf.RoundToInt(w / 8f), 1, 8);
            return new BuildingFundament(side, side, top, 0);
        }

        /// <summary>Copy the shooting behaviour of the vanilla watch tower (projectile, reload, offset).</summary>
        public static void ConfigureTower(BuildingAsset pAsset, bool pTower, string pProjectile)
        {
            if (!pTower) { pAsset.tower = false; return; }
            BuildingAsset watch = AssetManager.buildings.get("watch_tower_human");
            pAsset.tower = true;
            if (watch != null)
            {
                pAsset.tower_projectile = watch.tower_projectile;
                pAsset.tower_projectile_offset = watch.tower_projectile_offset;
                pAsset.tower_projectile_reload = watch.tower_projectile_reload;
                pAsset.tower_projectile_amount = watch.tower_projectile_amount;
            }
            if (!string.IsNullOrEmpty(pProjectile) && AssetManager.projectiles.get(pProjectile) != null) pAsset.tower_projectile = pProjectile;
        }

        /// <summary>
        /// Gate this mod's build orders. Runs before the vanilla checks; vanilla checks still apply after.
        /// </summary>
        [HarmonyPatch(typeof(CityBehBuild), "canUseBuildAsset")]
        internal static class CanUseBuildAssetPatch
        {
            private static bool Prefix(BuildOrder pBuildAsset, City pCity, ref bool __result)
            {
                if (pBuildAsset == null || pBuildAsset.id == null || !pBuildAsset.id.StartsWith("order_mfe_")) return true;
                __result = false;
                if (!MfeConfig.Buildings || !Main.ContentReady || !Mfe.IsAlive(pCity)) return false;
                if (pBuildAsset.id.StartsWith(CastleLibrary.OrderPrefix)) return false; // castles are placed by CastleSystem
                FantasyBuildingDef def;
                if (!_byOrder.TryGetValue(pBuildAsset.id, out def) || def.ManualOnly) return false;

                if (!CanBuild(def, pCity)) return false;
                // Compete with vanilla orders often, but leave room for houses and vanilla buildings. There are many farm
                // orders (one per crop), so each competes less, or farms would crowd out every other fantasy building.
                float chance = def.Category == BuildingCategory.Farm ? 0.2f : 0.8f;
                if (!Mfe.Chance(Math.Min(1f, chance * MfeConfig.BuildingFrequency))) return false;
                return true; // continue with vanilla checks (population, resources, requirements)
            }
        }
    }
}
