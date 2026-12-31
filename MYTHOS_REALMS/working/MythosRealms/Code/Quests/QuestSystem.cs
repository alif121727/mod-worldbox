using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum QuestType { Hunt, Bounty, SlayBoss, Gather, Explore, Escort }

    public sealed class QuestDef
    {
        public QuestType Type;
        public string Id;
        public string Name;
        public string Description;
        public string Icon { get { return "MedievalFantasy/Icons/Quests/" + Id; } }
    }

    /// <summary>A contract posted on an Adventurer Guild's notice board.</summary>
    public sealed class Quest
    {
        public QuestDef Def;
        public City City;
        public string Title;
        public int Needed;
        public int Progress;
        public int RewardGold;
        public int RankRequired;
        public string Good;
        public double Expires;
        public bool Done;
    }

    /// <summary>Quest definitions and their text.</summary>
    public static class QuestTasks
    {
        public static readonly List<QuestDef> All = new List<QuestDef>
        {
            new QuestDef { Type = QuestType.Hunt, Id = "hunt", Name = "Monster Hunt", Description = "Slay beasts and monsters threatening the roads around the city." },
            new QuestDef { Type = QuestType.Bounty, Id = "bounty", Name = "Bandit Bounty", Description = "Hunt down bandits, raiders and outlaws for a bounty paid by the guild." },
            new QuestDef { Type = QuestType.SlayBoss, Id = "slay_boss", Name = "Dungeon Conquest", Description = "Defeat the master of a nearby dungeon and claim its treasure." },
            new QuestDef { Type = QuestType.Gather, Id = "gather", Name = "Supply Run", Description = "Bring rare materials back to the city's guilds." },
            new QuestDef { Type = QuestType.Explore, Id = "explore", Name = "Expedition", Description = "Map the wilds beyond the borders. Explorers sometimes uncover hidden dungeons." },
            new QuestDef { Type = QuestType.Escort, Id = "escort", Name = "Caravan Escort", Description = "Protect a merchant caravan on its way to a neighbouring city." }
        };

        public static QuestDef Get(QuestType pType)
        {
            foreach (QuestDef def in All) if (def.Type == pType) return def;
            return All[0];
        }

        public static void Register()
        {
            foreach (QuestDef def in All)
            {
                Locale.Add("mfe_quest_" + def.Id, def.Name);
                Locale.Add("mfe_quest_" + def.Id + "_info", def.Description);
            }
        }
    }

    /// <summary>
    /// Adventurer Guilds post quests; adventurers of that city complete them by fighting, exploring and gathering.
    /// Rewards: gold to the hero, guild experience, adventurer experience and sometimes commissioned gear.
    /// Quests are a living notice board (session state): they are re-posted after a world load.
    /// </summary>
    public sealed class QuestSystem : IWorldSystem
    {
        public string Id { get { return "quests"; } }
        public float Interval { get { return 12f; } }
        public bool Enabled { get { return MfeConfig.Quests && MfeConfig.Adventurers; } }

        private static readonly List<Quest> _quests = new List<Quest>();
        private static readonly List<City> _cities = new List<City>();
        public static IList<Quest> Active { get { return _quests; } }
        public static int Completed { get; private set; }

        public void OnWorldReset() { _quests.Clear(); Completed = 0; }

        public static List<Quest> For(City pCity)
        {
            List<Quest> result = new List<Quest>();
            foreach (Quest q in _quests) if (q.City == pCity && !q.Done) result.Add(q);
            return result;
        }

        public void Tick()
        {
            double now = Mfe.Now;
            for (int i = _quests.Count - 1; i >= 0; i--)
            {
                Quest q = _quests[i];
                if (q.Done || !Mfe.IsAlive(q.City) || now > q.Expires) { _quests.RemoveAt(i); continue; }
                AdvancePassive(q);
            }

            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                int guild = GuildSystem.Level(city, GuildLibrary.Adventurer);
                if (guild <= 0 || AdventurerSystem.CountIn(city) == 0) continue;
                if (For(city).Count >= 2 + guild + (CompoundLibrary.Active(city, CompoundLibrary.QuestBoard) ? 1 : 0)) continue;
                if (Mfe.Chance(0.6f)) Post(city, guild);
            }
        }

        public static Quest Post(City pCity, int pGuildLevel)
        {
            QuestType type = Pick(pCity);
            QuestDef def = QuestTasks.Get(type);
            Quest q = new Quest
            {
                Def = def, City = pCity, Expires = Mfe.Now + Mfe.SecondsPerYear * 3f,
                RankRequired = Math.Max(0, Mfe.Rand(0, pGuildLevel + 1) - 1)
            };
            switch (type)
            {
                case QuestType.Hunt: q.Needed = 3 + pGuildLevel * 2; q.RewardGold = 25 + 13 * pGuildLevel; q.Title = "Hunt " + q.Needed + " monsters near " + Mfe.Name(pCity); break;
                case QuestType.Bounty: q.Needed = 2 + pGuildLevel; q.RewardGold = 38 + 15 * pGuildLevel; q.Title = "Bring down " + q.Needed + " outlaws"; break;
                case QuestType.SlayBoss: q.Needed = 1; q.RewardGold = 150 + 50 * pGuildLevel; q.Title = "Conquer a dungeon near " + Mfe.Name(pCity); break;
                case QuestType.Gather:
                    q.Good = Mfe.Pick(new[] { Goods.Herbs, Goods.Ore, Goods.Leather, Goods.ManaHerb, Goods.Gems });
                    q.Needed = Goods.Get(q.Good).Rare ? 2 : 6;
                    q.RewardGold = 20 + 10 * pGuildLevel;
                    q.Title = "Gather " + q.Needed + " " + Goods.NameOf(q.Good).ToLower();
                    break;
                case QuestType.Explore: q.Needed = 3; q.RewardGold = 32 + 13 * pGuildLevel; q.Title = "Expedition into the wilds"; break;
                default: q.Needed = 2; q.RewardGold = 32 + 13 * pGuildLevel; q.Title = "Escort a caravan from " + Mfe.Name(pCity); break;
            }
            _quests.Add(q);
            return q;
        }

        private static QuestType Pick(City pCity)
        {
            List<QuestType> pool = new List<QuestType> { QuestType.Hunt, QuestType.Hunt, QuestType.Gather, QuestType.Explore, QuestType.Bounty };
            if (GuildSystem.Level(pCity, GuildLibrary.Merchant) > 0) pool.Add(QuestType.Escort);
            WorldTile tile = pCity.getTile(false);
            if (tile != null && DungeonSystem.Nearest(tile, 90f) != null) { pool.Add(QuestType.SlayBoss); pool.Add(QuestType.SlayBoss); }
            return Mfe.Pick(pool);
        }

        /// <summary>Quests that progress with time and party strength rather than kills.</summary>
        private static void AdvancePassive(Quest pQuest)
        {
            IList<Actor> heroes = AdventurerSystem.RosterOf(pQuest.City);
            if (heroes.Count == 0) return;
            Actor hero = heroes[Mfe.Rand(0, heroes.Count)];
            if (!Mfe.IsAlive(hero)) return;
            float strength = 0.25f + AdventurerSystem.Level(hero) * 0.01f;
            switch (pQuest.Def.Type)
            {
                case QuestType.Gather:
                    if (Mfe.Chance(strength)) { pQuest.Progress++; Ledger.Add(pQuest.City, pQuest.Good, 1); }
                    break;
                case QuestType.Explore:
                    if (Mfe.Chance(strength))
                    {
                        pQuest.Progress++;
                        if (pQuest.Progress >= pQuest.Needed && MfeConfig.Dungeons && Mfe.Chance(0.35f))
                            DungeonSystem.TrySpawnNear(hero.current_tile, Mfe.Name(hero));
                    }
                    break;
                case QuestType.Escort:
                    if (Mfe.Chance(strength)) { pQuest.Progress++; Ledger.Add(pQuest.City, Goods.Gold, 5); }
                    break;
            }
            if (pQuest.Progress >= pQuest.Needed) Complete(pQuest, hero);
        }

        /// <summary>Kill hook (from <see cref="AdventurerSystem"/>'s patch on Actor.newKillAction).</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (!MfeConfig.Quests || !AdventurerSystem.IsAdventurer(pKiller) || !pKiller.hasCity()) return;
            bool boss = pDead.data.hasFlag(DungeonSystem.FlagBoss);
            bool monster = !pDead.isSapient() || pDead.data.hasFlag(DungeonSystem.FlagMinion) || boss;
            string id = pDead.asset != null ? pDead.asset.id : string.Empty;
            bool outlaw = id.Contains("bandit") || (pDead.isSapient() && !pDead.hasCity() && pDead.kingdom != null && !pDead.kingdom.isCiv());
            foreach (Quest q in _quests)
            {
                if (q.Done || q.City != pKiller.city) continue;
                bool counts = (q.Def.Type == QuestType.Hunt && monster) || (q.Def.Type == QuestType.Bounty && outlaw) || (q.Def.Type == QuestType.SlayBoss && boss);
                if (!counts) continue;
                q.Progress++;
                if (q.Progress >= q.Needed) Complete(q, pKiller);
                return;
            }
        }

        private static void Complete(Quest pQuest, Actor pHero)
        {
            if (pQuest.Done) return;
            pQuest.Done = true;
            Completed++;
            int reward = pQuest.RewardGold;
            // The Adventurer Guild pays from its coffer first (that is what dues and tithes are for), then the city.
            bool fromCoffer = GuildSystem.Withdraw(pQuest.City, GuildLibrary.Adventurer, reward);
            bool fromCity = !fromCoffer && Ledger.Take(pQuest.City, Goods.Gold, reward);
            pHero.addMoney(reward);
            pHero.data.change(AdventurerSystem.KeyQuests, 1, 0, int.MaxValue);
            AdventurerSystem.GrantXp(pHero, 30 + reward / 2, "quest");
            GuildSystem.AddXp(pQuest.City, GuildLibrary.Adventurer, 15f + reward / 4f);
            Chronicle.Add(Mfe.Name(pHero) + " completed the quest '" + pQuest.Title + "' (" + reward + " gold"
                          + (fromCoffer ? ", paid from the guild coffer" : (fromCity ? ", paid by the city" : "")) + ")");
        }
    }
}
