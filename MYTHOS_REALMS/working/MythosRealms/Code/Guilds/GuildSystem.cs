using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Founds guilds in cities, grows them through four levels, pays upkeep and appoints guild masters.
    ///
    /// State lives on the city (saved with the world):
    ///   mfe_guild_&lt;id&gt;    int   level 0-4 (0 = no guild)
    ///   mfe_guildxp_&lt;id&gt;  float experience toward the next level
    ///   mfe_gm_&lt;id&gt;       long  actor id of the guild master
    ///   mfe_gtreasury_&lt;id&gt; int  the guild's own coffer (gold)
    ///
    /// Growth comes from members (citizens with the guild's professions), the guild's hall, a living guild master,
    /// the land (affinity) and paid upkeep. A guild that can't pay upkeep or loses its members shrinks.
    /// Like the guilds of Majesty, a guild keeps its own treasury: members pay dues, the guild's heroes tithe part of
    /// their earnings (GuildServicesSystem), and the coffer pays upkeep and hiring before the city's gold is touched.
    /// A guild needs its hall: without a standing hall it cannot grow past level 1, and a grown guild that has lost its
    /// hall slowly declines until it is rebuilt.
    /// </summary>
    public sealed class GuildSystem : IWorldSystem
    {
        public const string FlagGuildMaster = "mfe_guild_master";
        private const string KeyLevel = "mfe_guild_";
        private const string KeyXp = "mfe_guildxp_";
        private const string KeyMaster = "mfe_gm_";
        private const string KeyTreasury = "mfe_gtreasury_";

        public string Id { get { return "guilds"; } }
        public float Interval { get { return 15f; } }
        public bool Enabled { get { return MfeConfig.Guilds; } }

        private readonly List<City> _cities = new List<City>();

        public void OnWorldReset() { _cities.Clear(); }

        // ---- queries -------------------------------------------------------------------------
        public static int Level(City pCity, string pGuild)
        {
            if (!MfeConfig.Guilds || !Mfe.IsAlive(pCity)) return 0;
            int level;
            pCity.data.get(KeyLevel + pGuild, out level, 0);
            return level;
        }

        public static float Xp(City pCity, string pGuild)
        {
            float xp;
            pCity.data.get(KeyXp + pGuild, out xp, 0f);
            return xp;
        }

        public static int CountGuilds(City pCity, int pMinLevel = 1)
        {
            if (!MfeConfig.Guilds || !Mfe.IsAlive(pCity)) return 0;
            int n = 0;
            foreach (GuildDef def in GuildLibrary.All)
                if (Level(pCity, def.Id) >= pMinLevel) n++;
            return n;
        }

        /// <summary>Highest level of a guild anywhere in the kingdom.</summary>
        public static int BestInKingdom(Kingdom pKingdom, string pGuild)
        {
            if (!Mfe.IsAlive(pKingdom)) return 0;
            int best = 0;
            foreach (City city in pKingdom.getCities())
                best = Math.Max(best, Level(city, pGuild));
            return best;
        }

        // ---- treasury -----------------------------------------------------------------------
        public static int Treasury(City pCity, string pGuild)
        {
            if (!Mfe.IsAlive(pCity)) return 0;
            int gold;
            pCity.data.get(KeyTreasury + pGuild, out gold, 0);
            return gold;
        }

        public static void Deposit(City pCity, string pGuild, int pGold)
        {
            if (pGold <= 0 || Level(pCity, pGuild) <= 0) return;
            pCity.data.set(KeyTreasury + pGuild, Math.Min(5000, Treasury(pCity, pGuild) + pGold));
        }

        /// <summary>Take gold from the guild's coffer; false (and nothing taken) when it can't cover it.</summary>
        public static bool Withdraw(City pCity, string pGuild, int pGold)
        {
            if (pGold <= 0) return true;
            int have = Treasury(pCity, pGuild);
            if (have < pGold) return false;
            pCity.data.set(KeyTreasury + pGuild, have - pGold);
            return true;
        }

        /// <summary>The guild's hall stands in the city (or the guild has no hall at all).</summary>
        public static bool HasHall(City pCity, GuildDef pDef)
        {
            return pDef.Building == null || FantasyBuildings.Count(pCity, pDef.Building) > 0;
        }

        /// <summary>Add guild experience from outside (completed quests, cleared dungeons).</summary>
        public static void AddXp(City pCity, string pGuild, float pAmount)
        {
            if (Level(pCity, pGuild) <= 0 || pAmount <= 0f) return;
            pCity.data.set(KeyXp + pGuild, Xp(pCity, pGuild) + pAmount * MfeConfig.CitySpeed);
        }

        public static Actor Master(City pCity, string pGuild)
        {
            long id;
            pCity.data.get(KeyMaster + pGuild, out id, -1L);
            if (id < 0) return null;
            Actor actor = World.world.units.get(id);
            return Mfe.IsAlive(actor) && actor.city == pCity ? actor : null;
        }

        /// <summary>Found (or raise) a guild directly, e.g. from the spawn menu.</summary>
        public static void Found(City pCity, GuildDef pDef, int pLevel)
        {
            if (!Mfe.IsAlive(pCity) || pDef == null) return;
            pLevel = Mfe.Clamp(pLevel, 1, GuildLibrary.MaxLevel);
            bool isNew = Level(pCity, pDef.Id) <= 0;
            pCity.data.set(KeyLevel + pDef.Id, Math.Max(pLevel, Level(pCity, pDef.Id)));
            pCity.data.set(KeyXp + pDef.Id, 0f);
            if (Master(pCity, pDef.Id) == null) AppointMaster(pCity, pDef);
            if (isNew) Chronicle.Add("By divine decree, a " + pDef.Name + " was founded in " + Mfe.Name(pCity));
        }

        public static void Disband(City pCity, GuildDef pDef)
        {
            if (!Mfe.IsAlive(pCity) || pDef == null) return;
            DismissMaster(pCity, pDef);
            pCity.data.set(KeyLevel + pDef.Id, 0);
            pCity.data.set(KeyXp + pDef.Id, 0f);
        }

        // ---- simulation ----------------------------------------------------------------------
        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city) || city.getPopulationPeople() < 5) continue;
                int tier = CityTiers.Of(city);
                foreach (GuildDef def in GuildLibrary.All)
                {
                    int level = Level(city, def.Id);
                    if (level == 0) TryFound(city, def, tier);
                    else Grow(city, def, level, tier);
                }
            }
        }

        private static void TryFound(City pCity, GuildDef pDef, int pTier)
        {
            if (pTier < pDef.MinTier) return;
            // the Adventurer Guild never waits for a free guild slot: every settlement wants one
            if (pDef.Id != GuildLibrary.Adventurer && CountGuilds(pCity) >= CityTiers.GuildSlots(pTier)) return;
            if (!Requirements(pCity, pDef)) return;
            float chance = pDef.FoundChance * MfeConfig.GuildFrequency;
            if (pDef.Affinity != Specialization.None && SpecializationSystem.Of(pCity) == pDef.Affinity) chance *= 2.5f;
            if (!Mfe.Chance(chance)) return;

            pCity.data.set(KeyLevel + pDef.Id, 1);
            pCity.data.set(KeyXp + pDef.Id, 0f);
            pCity.data.set(KeyTreasury + pDef.Id, 40);           // founding purse
            AppointMaster(pCity, pDef);
            if (!pDef.Hidden)
                Mfe.Notify(char.ToUpperInvariant(Mfe.A(pDef.Name)[0]) + Mfe.A(pDef.Name).Substring(1) + " has been founded in " + Mfe.Name(pCity));
            else
                Chronicle.Add("Rumours speak of a secret guild in " + Mfe.Name(pCity) + "...");
        }

        /// <summary>Special founding requirements beyond tier.</summary>
        private static bool Requirements(City pCity, GuildDef pDef)
        {
            switch (pDef.Id)
            {
                case GuildLibrary.Adventurer:
                    return pCity.getPopulationPeople() >= 10;
                case GuildLibrary.Warrior:
                    return pCity.countBuildingsType("type_barracks") > 0 || pCity.countProfession(UnitProfession.Warrior) >= 3;
                case GuildLibrary.Hunter:
                    return ProfessionSystem.Count(pCity, ProfessionLibrary.Hunter) >= 1 || SpecializationSystem.Of(pCity) == Specialization.Forest;
                case GuildLibrary.Merchant:
                    return pCity.countBuildingsType("type_market") > 0 || Ledger.Get(pCity, Goods.Gold) >= 20;
                case GuildLibrary.Blacksmith:
                    return ProfessionSystem.Count(pCity, ProfessionLibrary.Blacksmith) >= 1 || Ledger.Get(pCity, Goods.Ore) >= 5;
                case GuildLibrary.Alchemist:
                    return Ledger.Get(pCity, Goods.Herbs) >= 5 || ProfessionSystem.Count(pCity, ProfessionLibrary.Herbalist) >= 1;
                case GuildLibrary.Mage:
                    return MfeConfig.Magic && pCity.getPopulationPeople() >= 25
                           && (pCity.countBuildingsType("type_library") > 0 || Ledger.Get(pCity, Goods.ManaHerb) > 0
                               || SpecializationSystem.Of(pCity) == Specialization.Magical);
                case GuildLibrary.Academy:
                    return MfeConfig.Magic && Level(pCity, GuildLibrary.Mage) >= 3
                           && (Ledger.Get(pCity, Goods.Mythril) >= 2 || Ledger.Get(pCity, Goods.Arcanite) >= 1 || Ledger.Get(pCity, Goods.Gems) >= 3);
                case GuildLibrary.Thieves:
                    return pCity.getPopulationPeople() >= 35;
                case GuildLibrary.Priest:
                    return pCity.getPopulationPeople() >= 30 && (pCity.countBuildingsType("type_temple") > 0 || FantasyBuildings.Count(pCity, FantasyBuildings.Temple) > 0);
            }
            return true;
        }

        private static void Grow(City pCity, GuildDef pDef, int pLevel, int pTier)
        {
            int members = 0;
            foreach (string prof in pDef.MemberProfessions) members += ProfessionSystem.Count(pCity, prof);
            if (pDef.Id == GuildLibrary.Adventurer) members += AdventurerSystem.CountIn(pCity);

            bool hall = HasHall(pCity, pDef);
            float gain = 3f + Math.Min(members, 20) * 1.5f;
            if (pDef.Building != null && hall) gain *= 1.6f;
            if (pDef.Affinity != Specialization.None && SpecializationSystem.Of(pCity) == pDef.Affinity) gain *= 1.3f;
            if (Master(pCity, pDef.Id) != null) gain *= 1.2f;      // a guild master's leadership
            if (pDef.Id == GuildLibrary.Adventurer && gain > 0f) gain *= 1.6f;   // adventurers flock to it: it grows fastest
            gain *= 1f + CompoundLibrary.GrowthPerAnnex * CompoundLibrary.CountActive(pCity, pDef.Id);   // a growing compound

            // Members pay their dues into the guild's coffer.
            Deposit(pCity, pDef.Id, members / 3 + (pDef.Id == GuildLibrary.Merchant ? pLevel * 2 : 0));

            // Upkeep: the guild's own coffer pays first, then the city in kind, then the city in coin.
            // Paying lets the guild grow, missing it makes it decline.
            int upkeep = (pDef.Upkeep * pLevel + 1) / 2;                     // half the old upkeep, rounded up (v2.4.2)
            bool paid = upkeep <= 0 || Withdraw(pCity, pDef.Id, upkeep) || Ledger.Take(pCity, pDef.UpkeepGood, upkeep)
                        || (pDef.UpkeepGood != Goods.Gold && Ledger.Take(pCity, Goods.Gold, upkeep));
            if (!paid) gain = -6f * pLevel;
            if (members == 0 && pDef.Id != GuildLibrary.Thieves) gain = Math.Min(gain, -3f);
            if (!hall && pLevel >= 2) gain = Math.Min(gain, -2f * pLevel);   // a grown guild without its hall declines

            float xp = Xp(pCity, pDef.Id) + gain * MfeConfig.CitySpeed;
            int maxLevel = Math.Min(GuildLibrary.MaxLevel, CityTiers.MaxGuildLevel(pTier));
            if (pDef.Id == GuildLibrary.Academy && Level(pCity, GuildLibrary.Mage) < 3) maxLevel = Math.Min(maxLevel, 1);
            if (!hall) maxLevel = Math.Min(maxLevel, 1);              // no hall, no growth past a small guild

            if (pLevel < maxLevel && xp >= GuildLibrary.XpToNext[pLevel])
            {
                pLevel++;
                xp = 0f;
                pCity.data.set(KeyLevel + pDef.Id, pLevel);
                if (!pDef.Hidden)
                    Mfe.Notify(Mfe.Name(pCity) + "'s " + pDef.Name + " is now a " + GuildLibrary.LevelNames[pLevel]);
            }
            else if (xp < -60f)
            {
                pLevel--;
                xp = GuildLibrary.XpToNext[Math.Max(0, pLevel)] * 0.5f;
                pCity.data.set(KeyLevel + pDef.Id, pLevel);
                if (pLevel == 0)
                {
                    DismissMaster(pCity, pDef);
                    if (!pDef.Hidden) Mfe.Notify("The " + pDef.Name + " of " + Mfe.Name(pCity) + " has disbanded", "#C08060");
                    return;
                }
            }
            else if (pLevel >= maxLevel)
            {
                xp = Math.Min(xp, GuildLibrary.XpToNext[pLevel] * 0.9f);
            }
            pCity.data.set(KeyXp + pDef.Id, xp);

            if (Master(pCity, pDef.Id) == null)
            {
                long previous;
                pCity.data.get(KeyMaster + pDef.Id, out previous, -1L);
                Actor successor = AppointMaster(pCity, pDef);
                if (previous >= 0 && successor != null && !pDef.Hidden)
                    Chronicle.Add(Mfe.Name(successor) + " became the new master of the " + pDef.Name + " of " + Mfe.Name(pCity));
            }
        }

        /// <summary>The most skilled member becomes guild master (gets the Guild Master profession).</summary>
        private static Actor AppointMaster(City pCity, GuildDef pDef)
        {
            if (pDef.Hidden) return null;
            Actor best = null;
            int bestScore = -1;
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count; i++)
            {
                Actor actor = units[i];
                if (!Mfe.IsAlive(actor) || actor.isBaby() || actor.isKing() || actor.isCityLeader()) continue;
                if (actor.data.hasFlag(FlagGuildMaster)) continue;
                ProfessionDef prof = ProfessionLibrary.Of(actor);
                bool member = prof != null && Array.IndexOf(pDef.MemberProfessions, prof.Id) >= 0;
                if (pDef.Id == GuildLibrary.Adventurer) member = AdventurerSystem.IsAdventurer(actor);
                if (!member) continue;
                int score = ProfessionSystem.Skill(actor) + actor.data.level * 3;
                if (score > bestScore) { best = actor; bestScore = score; }
            }
            if (best == null) return null;
            best.data.addFlag(FlagGuildMaster);
            best.data.set("mfe_gm_of", pDef.Id);
            pCity.data.set(KeyMaster + pDef.Id, best.data.id);
            return best;
        }

        private static void DismissMaster(City pCity, GuildDef pDef)
        {
            Actor master = Master(pCity, pDef.Id);
            if (master != null) master.data.removeFlag(FlagGuildMaster);
            pCity.data.set(KeyMaster + pDef.Id, -1L);
        }
    }
}
