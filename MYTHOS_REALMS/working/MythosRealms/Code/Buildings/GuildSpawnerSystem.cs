using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Guild halls take in recruits: people of the city JOIN a finished hall as heroes of its own classes, free, up to
    /// a roster limit that grows with the guild level. Higher guild levels unlock better classes
    /// and train recruits to a higher starting level. Each hero lives at the hall that hired them (data
    /// "mfe_spawner" = hall id): they go home there to heal (<see cref="HeroLifeSystem"/>) and a hall only hires
    /// again when its heroes fall.
    ///   Adventurer Guild  any class                Warrior Guild   warriors, berserkers (+ knights at level 2)
    ///   Knight Academy    knights, paladins        Hunter's Lodge  rangers, archers      Archery Range  archers
    ///   Mage Tower        mages                    Magic Academy   wizards               Thieves' Den   assassins
    ///   Grand Temple      priests, healers (+ paladins at level 2)
    /// Craft halls staff the city instead (like before): Forge → blacksmiths, Merchant Guildhall → merchants,
    /// Alchemist Lab → alchemists, Military Camp → soldiers. Forge, Alchemist, Market and Tavern are also where
    /// heroes spend their gold.
    /// </summary>
    public sealed class GuildSpawnerSystem : IWorldSystem
    {
        public const string KeySpawner = "mfe_spawner";
        /// <summary>Most heroes and staff the guild halls of the whole world may keep (performance guard).</summary>
        private const int MaxHired = 900;

        public string Id { get { return "guild_spawners"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.Buildings; } }

        public static int Hired { get; private set; }

        private sealed class SpawnRule
        {
            public string Guild;
            /// <summary>Hero classes this hall hires, with the guild level each needs.</summary>
            public readonly List<KeyValuePair<string, int>> Classes = new List<KeyValuePair<string, int>>();
            public string[] Professions;
            public bool Heroes { get { return Classes.Count > 0; } }
        }

        private static readonly Dictionary<string, SpawnRule> _rules = new Dictionary<string, SpawnRule>();
        private readonly Dictionary<long, int> _alive = new Dictionary<long, int>();
        private readonly List<Building> _halls = new List<Building>();
        private int _hired;

        static GuildSpawnerSystem()
        {
            H(FantasyBuildings.AdventurerGuild, GuildLibrary.Adventurer, "warrior", 1, "archer", 1, "ranger", 1, "healer", 1, "mage", 2, "knight", 2,
                "berserker", 2, "bard", 2, "assassin", 3, "paladin", 3, "priest", 3);
            H(FantasyBuildings.WarriorGuild, GuildLibrary.Warrior, "warrior", 1, "berserker", 1, "knight", 2);
            H(FantasyBuildings.KnightAcademy, GuildLibrary.Warrior, "knight", 1, "paladin", 2);
            H(FantasyBuildings.HunterLodge, GuildLibrary.Hunter, "ranger", 1, "archer", 1, "druid", 2);
            H(FantasyBuildings.ArcheryRange, GuildLibrary.Hunter, "archer", 1);
            H(FantasyBuildings.MageTower, GuildLibrary.Mage, "mage", 1);
            H(FantasyBuildings.MagicAcademy, GuildLibrary.Academy, "wizard", 1, "mage", 1);
            H(FantasyBuildings.ThievesDen, GuildLibrary.Thieves, "assassin", 1);
            H(FantasyBuildings.GrandTemple, GuildLibrary.Priest, "priest", 1, "healer", 1, "paladin", 2);
            W(FantasyBuildings.Forge, GuildLibrary.Blacksmith, ProfessionLibrary.Blacksmith, ProfessionLibrary.Armorer);
            W(FantasyBuildings.MerchantGuild, GuildLibrary.Merchant, ProfessionLibrary.Merchant, ProfessionLibrary.Trader);
            W(FantasyBuildings.AlchemistLab, GuildLibrary.Alchemist, ProfessionLibrary.Alchemist, ProfessionLibrary.Herbalist);
            W(FantasyBuildings.MilitaryCamp, GuildLibrary.Warrior, ProfessionLibrary.Soldier);
        }

        private static void H(string pBuilding, string pGuild, params object[] pClasses)
        {
            SpawnRule rule = new SpawnRule { Guild = pGuild };
            for (int i = 0; i + 1 < pClasses.Length; i += 2)
                rule.Classes.Add(new KeyValuePair<string, int>((string)pClasses[i], (int)pClasses[i + 1]));
            _rules["mfe_" + pBuilding] = rule;
        }

        private static void W(string pBuilding, string pGuild, params string[] pProfessions)
        {
            _rules["mfe_" + pBuilding] = new SpawnRule { Guild = pGuild, Professions = pProfessions };
        }

        private static SpawnRule RuleFor(string pAssetId)
        {
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pAssetId);
            SpawnRule rule;
            return def != null && _rules.TryGetValue(def.Id, out rule) ? rule : null;
        }

        public static bool IsSpawner(string pAssetId) { return RuleFor(pAssetId) != null; }

        /// <summary>Gold a city pays to hire a hero at a guild of this level.</summary>
        public static int HireCost(int pGuildLevel) { return 15 + 10 * Math.Max(1, pGuildLevel); }

        /// <summary>Roster limit of one hall.</summary>
        public static int Cap(int pGuildLevel) { return 4 + Math.Max(1, pGuildLevel); }      // 5 / 6 / 7 (was 3 / 4 / 5)

        /// <summary>Chance per check (every 10 s) that a hall with room takes in a new member.</summary>
        private const float JoinChance = 0.6f;                                                  // was 0.3

        public void OnWorldReset() { _alive.Clear(); _halls.Clear(); _hired = 0; }

        public void Tick()
        {
            _halls.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin() || b.isUnderConstruction()) continue;
                if (b.asset.id.StartsWith("mfe_") && RuleFor(b.asset.id) != null) _halls.Add(b);
            }
            if (_halls.Count == 0) return;

            _alive.Clear();
            _hired = 0;
            foreach (Actor actor in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(actor)) continue;
                long hall;
                actor.data.get(KeySpawner, out hall, -1L);
                if (hall < 0) continue;
                int n;
                _alive.TryGetValue(hall, out n);
                _alive[hall] = n + 1;
                _hired++;
            }

            foreach (Building hall in _halls)
            {
                try
                {
                    SpawnRule rule = RuleFor(hall.asset.id);
                    City city = hall.city;
                    if (city == null || !Mfe.IsAlive(city)) continue; // a guild needs a city to pay its recruits
                    int level = Math.Max(1, GuildSystem.Level(city, rule.Guild));
                    int have;
                    _alive.TryGetValue(hall.data.id, out have);
                    if (have >= Cap(level) + (rule.Heroes ? CompoundLibrary.RosterBonus(city, rule.Guild) : 0)) continue;
                    if (!Mfe.Chance(JoinChance * MfeConfig.CitySpeed)) continue;
                    if (_hired >= MaxHired) continue;   // world-wide budget, not a per-city population gate
                    if (rule.Heroes) Hire(hall, rule, city, level);
                    else Staff(hall, rule, city, level);
                }
                catch (Exception e) { MfeLog.Throttled("guild hall", e); }
            }
        }

        /// <summary>A recruit joins the guild for free and walks out of the hall's door.</summary>
        private static void Hire(Building pHall, SpawnRule pRule, City pCity, int pLevel)
        {
            List<string> open = new List<string>();
            FantasyBuildingDef hallDef = FantasyBuildings.OfAsset(pHall.asset.id);
            GodDef god = hallDef != null && hallDef.Key == FantasyBuildings.GrandTemple ? GodLibrary.Of(pCity) : null;
            if (god != null)
            {
                for (int i = 0; i + 1 < god.Classes.Length; i += 2) if (pLevel >= (int)god.Classes[i + 1]) open.Add((string)god.Classes[i]);
            }
            else foreach (KeyValuePair<string, int> c in pRule.Classes) if (pLevel >= c.Value) open.Add(c.Key);
            AdventurerClass cls = AdventurerLibrary.GetClass(Mfe.Pick(open));
            if (cls == null || (cls.Caster && !MfeConfig.Magic)) return;
            WorldTile door = pHall.door_tile ?? pHall.current_tile;
            if (door == null) return;
            int startLevel = 1 + 3 * (pLevel - 1);
            if (pRule.Guild == GuildLibrary.Warrior && CompoundLibrary.Active(pCity, CompoundLibrary.SparringRing)) startLevel += 2;
            SpawnContext ctx = new SpawnContext { Tile = door, City = pCity, Amount = 1, Rarity = pLevel >= 3 ? RarityTiers.Rare : RarityTiers.Uncommon };
            Spawner.SpawnHero(ctx, cls, startLevel);
            foreach (Actor actor in Spawner.LastSpawned)
            {
                actor.data.set(KeySpawner, pHall.data.id);
                actor.data.removeFlag(Spawner.FlagManual);
                if (god != null) GodLibrary.Bless(actor, pCity);
                GuildSystem.AddXp(pCity, pRule.Guild, 6f);
                Hired++;
                Chronicle.Add(Mfe.Name(actor) + " joined the " + GuildName(pRule.Guild) + " of " + Mfe.Name(pCity) + " as " + Mfe.A(cls.Name));
            }
        }

        private static void Staff(Building pHall, SpawnRule pRule, City pCity, int pLevel)
        {
            WorldTile door = pHall.door_tile ?? pHall.current_tile;
            if (door == null) return;
            SpawnContext ctx = new SpawnContext { Tile = door, City = pCity, Amount = 1, Rarity = pLevel >= 3 ? RarityTiers.Rare : RarityTiers.Uncommon };
            Spawner.SpawnProfession(ctx, ProfessionLibrary.Get(Mfe.Pick(pRule.Professions)));
            foreach (Actor actor in Spawner.LastSpawned)
            {
                actor.data.set(KeySpawner, pHall.data.id);
                actor.data.removeFlag(Spawner.FlagManual); // the city's profession system manages it like any citizen
                ProfessionDef prof = ProfessionLibrary.Of(actor);
                if (prof != null) WorkSystem.AssignJob(actor, prof.Id);   // a craft hall's staff go straight to work
                GuildSystem.AddXp(pCity, pRule.Guild, 5f);
            }
        }

        private static string GuildName(string pGuild)
        {
            GuildDef def = GuildLibrary.Get(pGuild);
            return def != null ? def.Name : "guild";
        }
    }
}
