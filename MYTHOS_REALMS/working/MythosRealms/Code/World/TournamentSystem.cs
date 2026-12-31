using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Grand tournaments. Every few years a kingdom whose capital has an Arena or a Knight Academy holds a tournament:
    /// its best fighters (knights, warriors, soldiers, heroes, riders of allied kingdoms too) joust in a knock-out
    /// bracket. Each bout is decided by skill (level) and luck. The champion wins a purse of gold, the arena
    /// champion's title and experience; every contestant gains a little experience. Capital data "mfe_tourney_t".
    /// </summary>
    public sealed class TournamentSystem : IWorldSystem
    {
        private const string KeyLast = "mfe_tourney_t";
        private const double YearsBetween = 3;               // 60 world seconds = 1 year

        public string Id { get { return "tournaments"; } }
        public float Interval { get { return 30f; } }
        public bool Enabled { get { return MfeConfig.Tournaments; } }

        public static int Held { get; private set; }

        public void OnWorldReset() { Held = 0; }

        public void Tick()
        {
            if (!Main.ContentReady || Mfe.Now < 0) return;
            foreach (Kingdom k in World.world.kingdoms.list)
            {
                try { TryHold(k); }
                catch (Exception e) { MfeLog.Throttled("tournament", e); }
            }
        }

        private static void TryHold(Kingdom pKingdom)
        {
            if (!Mfe.IsAlive(pKingdom) || !pKingdom.isCiv() || !pKingdom.hasCapital()) return;
            City capital = pKingdom.capital;
            if (FantasyBuildings.Count(capital, FantasyBuildings.Arena) + FantasyBuildings.Count(capital, FantasyBuildings.KnightAcademy) == 0) return;
            float last;
            capital.data.get(KeyLast, out last, -9999f);
            if (Mfe.Now - last < YearsBetween * 60 || !Mfe.Chance(0.5f)) return;
            List<Actor> field = Contestants(pKingdom);
            if (field.Count < 4) return;
            if (Run(pKingdom, capital, field)) capital.data.set(KeyLast, (float)Mfe.Now);
        }

        private static List<Actor> Contestants(Kingdom pKingdom)
        {
            List<Actor> pool = new List<Actor>();
            foreach (Actor a in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(a) || a.isBaby() || a.kingdom == null || a.isFighting() || a.isKing()) continue;
                bool ally = a.kingdom != pKingdom && pKingdom.hasAlliance() && a.kingdom.getAlliance() == pKingdom.getAlliance();
                if (a.kingdom != pKingdom && !ally) continue;
                if (!Fighter(a)) continue;
                pool.Add(a);
            }
            pool.Sort((x, y) => Skill(y).CompareTo(Skill(x)));
            int size = pool.Count >= 8 ? 8 : (pool.Count >= 4 ? 4 : pool.Count);
            return pool.GetRange(0, size);
        }

        private static bool Fighter(Actor pActor)
        {
            if (AdventurerSystem.IsAdventurer(pActor) || CavalrySystem.IsRider(pActor)) return true;
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            return prof != null && (prof.Category == ProfessionCategory.Military || prof.Category == ProfessionCategory.Elite);
        }

        private static int Skill(Actor pActor)
        {
            return AdventurerSystem.IsAdventurer(pActor) ? AdventurerSystem.Level(pActor) : pActor.data.level * 2;
        }

        private static bool Run(Kingdom pKingdom, City pCapital, List<Actor> pField)
        {
            List<Actor> round = new List<Actor>(pField);
            for (int i = round.Count - 1; i > 0; i--) { int j = Mfe.Rand(0, i + 1); Actor t = round[i]; round[i] = round[j]; round[j] = t; }
            Actor runnerUp = null;
            while (round.Count > 1)
            {
                List<Actor> next = new List<Actor>();
                for (int i = 0; i + 1 < round.Count; i += 2)
                {
                    Actor a = round[i], b = round[i + 1];
                    bool aWins = Skill(a) * 3 + Mfe.Rand(0, 30) >= Skill(b) * 3 + Mfe.Rand(0, 30);
                    next.Add(aWins ? a : b);
                    if (round.Count == 2) runnerUp = aWins ? b : a;
                }
                round = next;
            }
            Actor champion = round[0];
            int purse = 50 + pField.Count * 12;
            // The crown pays the purse; a capital that cannot afford it holds a smaller tournament.
            int paid = Math.Min(purse, Ledger.Get(pCapital, Goods.Gold));
            if (paid < purse / 2) return false;
            Ledger.Take(pCapital, Goods.Gold, paid);
            champion.addMoney(paid);
            if (AssetManager.traits.get(TownLifeSystem.ChampionTrait) != null) champion.addTrait(TownLifeSystem.ChampionTrait, false);
            foreach (Actor a in pField)
            {
                if (!Mfe.IsAlive(a)) continue;
                int xp = a == champion ? 150 : (a == runnerUp ? 70 : 30);
                if (AdventurerSystem.IsAdventurer(a)) AdventurerSystem.GrantXp(a, xp, "tournament");
                else a.addExperience(xp / 3);
            }
            Held++;
            string text = Mfe.Name(champion) + " won the Grand Tournament of " + Mfe.Name(pKingdom) + " in " + Mfe.Name(pCapital)
                          + (runnerUp != null ? ", unhorsing " + Mfe.Name(runnerUp) + " in the final" : "") + " (" + paid + " gold)";
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#FFD24A");
            return true;
        }
    }
}
