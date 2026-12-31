using System.Collections.Generic;
using NeoModLoader.api;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Typed access to the NeoModLoader configuration (default_config.json + the player's saved copy).
    /// Values are re-read at most once per second, so systems can call these properties freely.
    /// The NML "Mod Settings" window shows every entry; labels and tooltips come from Locales/*.json
    /// ("&lt;id&gt;" and "&lt;id&gt; Description").
    /// </summary>
    public static class MfeConfig
    {
        public const string GroupSystems = "mfe_systems";
        public const string GroupBalance = "mfe_balance";
        public const string GroupWorld = "mfe_world";

        // ---- world & wonders switches ------------------------------------------------------
        public const string IdSiegeEngines = "mfe.siege_engines";
        public const string IdRacialCrops = "mfe.racial_crops";
        public const string IdFictionDungeons = "mfe.fiction_dungeons";
        public const string IdCavalry = "mfe.cavalry";
        public const string IdTournaments = "mfe.tournaments";
        public const string IdRoyalPolitics = "mfe.royal_politics";
        public const string IdEpicQuests = "mfe.epic_quests";
        public const string IdHeists = "mfe.heists";
        public const string IdSeaThreats = "mfe.sea_threats";
        public const string IdMythicCreatures = "mfe.mythic_creatures";
        public const string IdCaravans = "mfe.caravans";
        public const string IdDragonkinMount = "mfe.dragonkin_mount";

        // ---- system switches -------------------------------------------------------------
        public const string IdProfessions = "mfe.professions";
        public const string IdGuilds = "mfe.guilds";
        public const string IdSmithing = "mfe.smithing";
        public const string IdFarming = "mfe.farming";
        public const string IdBuildings = "mfe.buildings";
        public const string IdCastles = "mfe.castles";
        public const string IdCityTiers = "mfe.city_tiers";
        public const string IdEconomy = "mfe.economy";
        public const string IdTrade = "mfe.trade";
        public const string IdAdventurers = "mfe.adventurers";
        public const string IdQuests = "mfe.quests";
        public const string IdDungeons = "mfe.dungeons";
        public const string IdMagic = "mfe.magic";
        public const string IdNotifications = "mfe.notifications";
        public const string IdVanillaCrafting = "mfe.vanilla_crafting";

        // ---- balance sliders (percent unless noted) --------------------------------------
        public const string IdResourceRate = "mfe.resource_rate";
        public const string IdRareRate = "mfe.rare_rate";
        public const string IdMonsterDifficulty = "mfe.monster_difficulty";
        public const string IdGuildFrequency = "mfe.guild_frequency";
        public const string IdCitySpeed = "mfe.city_speed";
        public const string IdRarityLuck = "mfe.rarity_luck";
        public const string IdBuildingFrequency = "mfe.building_frequency";
        public const string IdDungeonMax = "mfe.dungeon_max";
        public const string IdAdventurerShare = "mfe.adventurer_share";
        public const string IdCastleSpeed = "mfe.castle_speed";

        private static float _cacheTime = -10f;
        private static readonly Dictionary<string, bool> _bools = new Dictionary<string, bool>();
        private static readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        public static bool Professions { get { return B(IdProfessions, true); } }
        public static bool Guilds { get { return B(IdGuilds, true); } }
        public static bool Smithing { get { return B(IdSmithing, true); } }
        public static bool Farming { get { return B(IdFarming, true); } }
        public static bool Buildings { get { return B(IdBuildings, true); } }
        public static bool Castles { get { return B(IdCastles, true); } }
        public static bool CityTiers { get { return B(IdCityTiers, true); } }
        public static bool Economy { get { return B(IdEconomy, true); } }
        public static bool Trade { get { return B(IdTrade, true); } }
        public static bool Adventurers { get { return B(IdAdventurers, true); } }
        public static bool Quests { get { return B(IdQuests, true); } }
        public static bool Dungeons { get { return B(IdDungeons, true); } }
        public static bool Magic { get { return B(IdMagic, true); } }
        public static bool Notifications { get { return B(IdNotifications, true); } }
        public static bool VanillaCrafting { get { return B(IdVanillaCrafting, false); } }

        // world & wonders
        public static bool SiegeEngines { get { return B(IdSiegeEngines, true); } }
        public static bool RacialCrops { get { return B(IdRacialCrops, true); } }
        public static bool FictionDungeons { get { return B(IdFictionDungeons, true); } }
        public static bool Cavalry { get { return B(IdCavalry, true); } }
        public static bool Tournaments { get { return B(IdTournaments, true); } }
        public static bool RoyalPolitics { get { return B(IdRoyalPolitics, true); } }
        public static bool EpicQuests { get { return B(IdEpicQuests, true); } }
        public static bool Heists { get { return B(IdHeists, true); } }
        public static bool SeaThreats { get { return B(IdSeaThreats, true); } }
        public static bool MythicCreatures { get { return B(IdMythicCreatures, true); } }
        public static bool Caravans { get { return B(IdCaravans, true); } }
        public static bool DragonkinMount { get { return B(IdDragonkinMount, true); } }

        /// <summary>Multiplier for common resource production (1.0 = default).</summary>
        public static float ResourceRate { get { return I(IdResourceRate, 100) / 100f; } }
        /// <summary>Multiplier for rare material discovery (silver, gold, mythril, adamantine, arcanite).</summary>
        public static float RareRate { get { return I(IdRareRate, 100) / 100f; } }
        /// <summary>
        /// Multiplier for dungeon monster count, and for the health/damage/armour of the creatures a lair spawns.
        /// Newly spawned and respawned creatures only, so a change applies as dungeons refill.
        /// </summary>
        public static float MonsterDifficulty { get { return I(IdMonsterDifficulty, 100) / 100f; } }
        /// <summary>Multiplier for guild founding chance.</summary>
        public static float GuildFrequency { get { return I(IdGuildFrequency, 100) / 100f; } }
        /// <summary>Multiplier for city development, guild experience and skill growth.</summary>
        public static float CitySpeed { get { return I(IdCitySpeed, 100) / 100f; } }
        /// <summary>Multiplier for the chance of rolling higher equipment rarities.</summary>
        public static float RarityLuck { get { return I(IdRarityLuck, 100) / 100f; } }
        /// <summary>Multiplier for how many fantasy buildings a city may build.</summary>
        public static float BuildingFrequency { get { return I(IdBuildingFrequency, 150) / 100f; } }
        public static int DungeonMax { get { return I(IdDungeonMax, 4); } }
        /// <summary>Maximum share of a city's adults that may become adventurers, in percent.</summary>
        public static int AdventurerShare { get { return I(IdAdventurerShare, 6); } }
        /// <summary>Multiplier for how quickly kingdoms raise and upgrade castles.</summary>
        public static float CastleSpeed { get { return I(IdCastleSpeed, 100) / 100f; } }

        private static void Refresh()
        {
            if (Time.unscaledTime - _cacheTime < 1f) return;
            _cacheTime = Time.unscaledTime;
            _bools.Clear();
            _ints.Clear();
            ModConfig config = Main.Instance != null ? Main.Instance.GetConfig() : null;
            if (config == null) return;
            ReadGroup(config, GroupSystems);
            ReadGroup(config, GroupBalance);
            ReadGroup(config, GroupWorld);
        }

        private static void ReadGroup(ModConfig pConfig, string pGroup)
        {
            Dictionary<string, ModConfigItem> group;
            try { group = pConfig[pGroup]; }
            catch (KeyNotFoundException) { return; }
            if (group == null) return;
            foreach (KeyValuePair<string, ModConfigItem> pair in group)
            {
                ModConfigItem item = pair.Value;
                if (item == null) continue;
                if (item.Type == ConfigItemType.SWITCH) _bools[pair.Key] = item.BoolVal;
                else if (item.Type == ConfigItemType.INT_SLIDER) _ints[pair.Key] = item.IntVal;
                else if (item.Type == ConfigItemType.SLIDER) _ints[pair.Key] = Mathf.RoundToInt(item.FloatVal);
            }
        }

        private static bool B(string pId, bool pDefault)
        {
            Refresh();
            bool value;
            return _bools.TryGetValue(pId, out value) ? value : pDefault;
        }

        private static int I(string pId, int pDefault)
        {
            Refresh();
            int value;
            return _ints.TryGetValue(pId, out value) ? value : pDefault;
        }

        /// <summary>Invalidate the cache; used by config callbacks so changes apply immediately.</summary>
        public static void Invalidate() { _cacheTime = -10f; }

        // NML calls these through the "Callback" field of default_config.json ("Class:Method").
        public static void OnSwitchChanged(bool pValue) { Invalidate(); }
        public static void OnSliderChanged(int pValue) { Invalidate(); }
    }
}
