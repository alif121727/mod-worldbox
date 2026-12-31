using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Epic hero quests. A great hero (level 30+) may swear to slay one of the mightiest beasts of the world on their
    /// island: a dragon, a dungeon lord, an ent, a wyvern, a phoenix, a griffin... They ride out, hunt it down and fight
    /// it. If the beast dies while the hero lives, the hero returns a legend: a legendary weapon, a great deal of
    /// experience and a title ("the Dragonslayer"). A hero who falls is remembered in the chronicle; a quest left
    /// unfinished for ten years is abandoned. At most three quests run at once.
    /// </summary>
    public sealed class EpicQuestSystem : IWorldSystem
    {
        private sealed class Quest
        {
            public Actor Hero, Beast;
            public string BeastName;
            public double Start;
        }

        private const int MinLevel = 30;
        public const string KeyLegend = "mfe_legend";

        public string Id { get { return "epic_quests"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.EpicQuests && MfeConfig.Adventurers; } }

        public static int Completed { get; private set; }

        private readonly List<Quest> _quests = new List<Quest>();

        public void OnWorldReset() { _quests.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            try { Progress(); } catch (Exception e) { MfeLog.Throttled("epic quest", e); }
            if (_quests.Count < 3 && Mfe.Chance(0.25f))
            {
                try { Begin(); } catch (Exception e) { MfeLog.Throttled("epic quest start", e); }
            }
        }

        private void Progress()
        {
            for (int i = _quests.Count - 1; i >= 0; i--)
            {
                Quest q = _quests[i];
                if (!Mfe.IsAlive(q.Hero))
                {
                    Chronicle.Add(Mfe.Name(q.Hero) + " fell on the quest to slay " + q.BeastName);
                    _quests.RemoveAt(i);
                    continue;
                }
                if (!Mfe.IsAlive(q.Beast)) { Triumph(q); _quests.RemoveAt(i); continue; }
                if (Mfe.Now - q.Start > 600) { Chronicle.Add(Mfe.Name(q.Hero) + " gave up the hunt for " + q.BeastName); _quests.RemoveAt(i); continue; }
                if (q.Hero.isFighting() || q.Beast.current_tile == null || q.Hero.current_tile == null) continue;
                if (Mfe.Distance(q.Hero.current_tile, q.Beast.current_tile) <= 6f) AdventureSystem.Engage(q.Hero, q.Beast);
                else if (!q.Hero.is_moving) AdventureSystem.Go(q.Hero, q.Beast.current_tile);
            }
        }

        private void Begin()
        {
            List<Actor> heroes = new List<Actor>();
            foreach (Actor a in WorldUnits.Where(x => AdventurerSystem.IsAdventurer(x) && AdventurerSystem.Level(x) >= MinLevel))
                if (AdventureSystem.Idle(a, false) && !OnQuest(a)) heroes.Add(a);
            if (heroes.Count == 0) return;
            Actor hero = Mfe.Pick(heroes);
            List<Actor> beasts = new List<Actor>();
            foreach (Actor b in WorldUnits.Where(Mighty))
                if (b.current_tile != null && b.current_tile.isSameIsland(hero.current_tile) && !Hunted(b)) beasts.Add(b);
            if (beasts.Count == 0) return;
            Actor beast = Mfe.Pick(beasts);
            Quest q = new Quest { Hero = hero, Beast = beast, BeastName = BeastName(beast), Start = Mfe.Now };
            _quests.Add(q);
            AdventureSystem.Go(hero, beast.current_tile);
            string text = Mfe.Name(hero) + " swore an epic quest to slay " + q.BeastName;
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#C9A0FF");
        }

        private bool OnQuest(Actor pHero) { foreach (Quest q in _quests) if (q.Hero == pHero) return true; return false; }
        private bool Hunted(Actor pBeast) { foreach (Quest q in _quests) if (q.Beast == pBeast) return true; return false; }

        /// <summary>The worthy foes: dragons, dungeon lords and the great mythic beasts.</summary>
        private static bool Mighty(Actor pActor)
        {
            if (pActor.asset == null) return false;
            string id = pActor.asset.id;
            if (id == "dragon" || id == "zombie_dragon") return true;
            MonsterDef def = MonsterLibrary.Get(id);
            if (def == null) return false;
            if (def.Boss) return true;
            return def.Kind == "wild" && def.Key != "pegasus";
        }

        private static string BeastName(Actor pBeast)
        {
            MonsterDef def = MonsterLibrary.Get(pBeast.asset.id);
            string kind = def != null ? def.Name : "the dragon";
            string named = Mfe.Name(pBeast);
            return string.IsNullOrEmpty(named) || named == kind ? "the " + kind.ToLower() : named + " the " + kind;
        }

        private static void Triumph(Quest pQuest)
        {
            Actor hero = pQuest.Hero;
            Completed++;
            EquipmentAsset relic = SmithingSystem.RandomFantasyWeapon();
            if (relic != null)
            {
                Item item = Forge.Create(relic, hero.hasCity() ? hero.city : null, null, RarityTiers.Legendary);
                if (item != null && !Forge.Equip(hero, item) && hero.hasCity()) hero.city.tryToPutItem(item);
            }
            AdventurerSystem.GrantXp(hero, 500, "epic quest");
            bool dragon = pQuest.BeastName.ToLower().Contains("dragon") || pQuest.BeastName.ToLower().Contains("wyrm") || pQuest.BeastName.ToLower().Contains("drake");
            string title = dragon ? "the Dragonslayer" : "the Beastslayer";
            bool titled;
            hero.data.get(KeyLegend, out titled, false);
            if (!titled && hero.data.name != null && !hero.data.name.Contains(" the "))
            {
                hero.data.name = hero.data.name + " " + title;
                hero.data.set(KeyLegend, true);
            }
            string text = Mfe.Name(hero) + " slew " + pQuest.BeastName + " and returned a legend" + (relic != null ? ", bearing " + EquipmentRegistry.DisplayName(relic) : "");
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#FFD24A");
        }
    }
}
