using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Hero parties. Idle heroes of a city band together (2-4, preferring a mix of fighter, ranged, healer and caster)
    /// to raid a nearby dungeon that one hero alone could not take. The strongest hero leads: the leader marches on the
    /// lair, the others keep close, and near the boss the whole party engages it. When the boss falls, every member
    /// still standing shares the glory: gold and experience on top of the dungeon's own treasure. A party breaks up when
    /// its dungeon is cleared, when too few members are left, or after three years.
    /// </summary>
    public sealed class PartySystem : IWorldSystem
    {
        public string Id { get { return "parties"; } }
        public float Interval { get { return 3f; } }
        public bool Enabled { get { return MfeConfig.Adventurers && MfeConfig.Dungeons; } }

        public static int Formed { get; private set; }
        public static int Victories { get; private set; }

        public sealed class Party
        {
            public readonly List<Actor> Members = new List<Actor>();
            public Actor Leader;
            public Dungeon Target;
            public double Expires;
            public string Names()
            {
                List<string> n = new List<string>();
                foreach (Actor a in Members) if (Mfe.IsAlive(a)) n.Add(Mfe.Name(a));
                return n.Count <= 1 ? string.Join("", n.ToArray()) : string.Join(", ", n.GetRange(0, n.Count - 1).ToArray()) + " and " + n[n.Count - 1];
            }
        }

        private static readonly List<Party> _parties = new List<Party>();
        private static readonly Dictionary<long, Party> _byHero = new Dictionary<long, Party>();
        public static IList<Party> Active { get { return _parties; } }
        private int _tick;

        public static bool InParty(Actor pHero) { return pHero != null && pHero.data != null && _byHero.ContainsKey(pHero.data.id); }

        public void OnWorldReset() { _parties.Clear(); _byHero.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _tick++;
            double now = Mfe.Now;
            for (int i = _parties.Count - 1; i >= 0; i--)
            {
                Party p = _parties[i];
                try
                {
                    p.Members.RemoveAll(a => !Mfe.IsAlive(a));
                    bool cleared = p.Target == null || !DungeonSystem.Active.Contains(p.Target) || !Mfe.IsAlive(p.Target.Boss);
                    if (cleared || p.Members.Count < 2 || now > p.Expires) { Disband(p); _parties.RemoveAt(i); continue; }
                    Steer(p);
                }
                catch (Exception e) { MfeLog.Throttled("party", e); }
            }
            if (_tick % 4 == 0) { try { Form(now); } catch (Exception e) { MfeLog.Throttled("party forming", e); } }
        }

        private static bool Free(Actor a)
        {
            return AdventureSystem.Idle(a, false) && !InParty(a) && !BountySystem.IsOnBounty(a) && !HeroLifeSystem.IsBusy(a) && !TownLifeSystem.IsBusy(a);
        }

        private static void Form(double pNow)
        {
            if (DungeonSystem.Active.Count == 0) return;
            foreach (City city in World.world.cities.list)
            {
                if (!Mfe.IsAlive(city) || !Mfe.Chance(0.25f * MfeConfig.CitySpeed)) continue;   // twice as often (was 0.12)
                List<Actor> free = new List<Actor>();
                foreach (Actor h in AdventurerSystem.RosterOf(city)) if (Free(h)) free.Add(h);
                if (free.Count < 2) continue;
                free.Sort((a, b) => AdventurerSystem.Level(b).CompareTo(AdventurerSystem.Level(a)));
                Actor leader = free[0];
                Dungeon target = DungeonSystem.Nearest(leader.current_tile, 160f);           // from farther away (was 100)
                if (target == null) continue;
                Party p = new Party { Leader = leader, Target = target, Expires = pNow + Mfe.SecondsPerYear * 3f };
                p.Members.Add(leader);
                // a balanced party: one of each role first, then the strongest of the rest
                HashSet<string> roles = new HashSet<string> { Role(leader) };
                int size = Math.Min(4, Math.Max(2, 1 + target.Level / 2 + 1));
                foreach (Actor h in free) if (p.Members.Count < size && h != leader && roles.Add(Role(h))) p.Members.Add(h);
                foreach (Actor h in free) if (p.Members.Count < size && !p.Members.Contains(h)) p.Members.Add(h);
                if (p.Members.Count < 2) continue;
                foreach (Actor m in p.Members) _byHero[m.data.id] = p;
                _parties.Add(p);
                Formed++;
                Chronicle.Add(p.Names() + " formed a party in " + Mfe.Name(city) + " to raid the " + target.Name);
            }
        }

        private static string Role(Actor pHero)
        {
            string cls;
            pHero.data.get(AdventurerSystem.KeyClass, out cls, "warrior");
            switch (cls)
            {
                case "healer": case "priest": case "bard": return "healer";
                case "mage": case "wizard": case "druid": return "caster";
                case "archer": case "ranger": return "ranged";
                default: return "fighter";
            }
        }

        private static void Steer(Party pParty)
        {
            Actor boss = pParty.Target.Boss;
            WorldTile lair = pParty.Target.Lair;
            if (!Mfe.IsAlive(pParty.Leader)) pParty.Leader = pParty.Members[0];
            foreach (Actor m in pParty.Members)
            {
                if (m.current_tile == null || m.isInsideSomething() || HeroLifeSystem.IsBusy(m)) continue;
                if (boss.current_tile != null && Mfe.Distance(m.current_tile, boss.current_tile) <= 9f)
                {
                    if (m.attack_target != boss) AdventureSystem.Engage(m, boss);
                    continue;
                }
                if (m.isFighting() || m.isTask(AdventureSystem.TaskId)) continue;
                if (m == pParty.Leader) AdventureSystem.Go(m, boss.current_tile ?? lair);
                else if (pParty.Leader.current_tile != null && Mfe.Distance(m.current_tile, pParty.Leader.current_tile) > 4f) AdventureSystem.Go(m, pParty.Leader.current_tile);
            }
        }

        /// <summary>Kill hook: a party that slays its dungeon boss shares the glory.</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (pDead == null || pKiller == null || pKiller.data == null) return;
            Party p;
            if (!_byHero.TryGetValue(pKiller.data.id, out p) || p.Target == null || p.Target.Boss != pDead) return;
            Victories++;
            int gold = 30 + 20 * p.Target.Level;
            foreach (Actor m in p.Members)
            {
                if (!Mfe.IsAlive(m)) continue;
                m.addMoney(gold);
                AdventurerSystem.GrantXp(m, 40 + 15 * p.Target.Level, "party");
            }
            Chronicle.Add("The party of " + p.Names() + " defeated " + Mfe.Name(pDead) + " together (" + gold + " gold each)");
        }

        private static void Disband(Party pParty)
        {
            foreach (KeyValuePair<long, Party> kv in new List<KeyValuePair<long, Party>>(_byHero))
                if (kv.Value == pParty) _byHero.Remove(kv.Key);
        }
    }
}
