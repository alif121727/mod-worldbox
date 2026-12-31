using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// What the town buildings do:
    ///   Arena            every so often two of the city's fighters (warriors, soldiers, adventurers) walk INTO the
    ///                    arena, onto the sand in the middle, and fight there with real blows (attack animation, weapon
    ///                    sound, hits) in front of the crowd. Duels are not to the death: a duellist's hits never take
    ///                    the other below a fifth of their health, and the loser yields at 30%.
    ///                    The winner takes the prize purse (gold, partly paid by the city) and experience; five wins
    ///                    make an Arena Champion. Spectators nearby cheer (happiness).
    ///   Military Camp    soldiers and warriors near the camp drill: they gain experience and their wounds are tended.
    ///   Wayside Shrine   people near the shrine are blessed: a little healing, coughs and fevers cured, a calmer mood.
    ///   Festival Ground  every few years the city holds a festival: people gather at the maypole, and when it ends
    ///                    the whole city is happier (no fireworks).
    /// </summary>
    public sealed class TownLifeSystem : IWorldSystem
    {
        public const string ChampionTrait = "mfe_arena_champion";
        public const string KeyArenaWins = "mfe_arena_wins";
        public const string KeyNextFestival = "mfe_next_festival";

        public string Id { get { return "town_life"; } }
        public float Interval { get { return 1.5f; } }
        public bool Enabled { get { return MfeConfig.Buildings; } }

        public static int Duels { get; private set; }
        public static int Festivals { get; private set; }

        private sealed class Duel
        {
            public Building Arena;
            public Actor A, B;
            public bool Fighting;
            public int Rounds;
            public double GiveUp;
        }

        private sealed class Festival
        {
            public City City;
            public Building Ground;
            public double Ends;
            public readonly List<Actor> Guests = new List<Actor>();
        }

        private static readonly List<Duel> _duels = new List<Duel>();
        private static readonly List<Festival> _festivals = new List<Festival>();
        private static readonly HashSet<long> _busy = new HashSet<long>();
        private readonly List<Building> _arenas = new List<Building>(), _camps = new List<Building>(), _shrines = new List<Building>(), _grounds = new List<Building>();
        private int _tick;

        public static void RegisterContent()
        {
            if (AssetManager.traits.get(ChampionTrait) != null) return;
            ActorTrait t = TraitFactory.Create(ChampionTrait, "MedievalFantasy/Icons/Categories/all", AdventurerLibrary.Group, 70);
            t.base_stats["damage"] = 4f;
            t.base_stats["armor"] = 2f;
            t.base_stats["health"] = 20f;
            TraitFactory.Add(t, "Arena Champion", "Five times victorious in the arena. The crowd chants their name.");
        }

        /// <summary>In a duel or at a festival (other systems leave them alone).</summary>
        public static bool IsBusy(Actor pActor) { return pActor != null && pActor.data != null && _busy.Contains(pActor.data.id); }

        public void OnWorldReset() { _duels.Clear(); _festivals.Clear(); _busy.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _tick++;
            if (_tick % 4 == 1) Collect();
            double now = Mfe.Now;
            try { TickDuels(now); } catch (Exception e) { MfeLog.Throttled("arena", e); }
            try { TickFestivals(now); } catch (Exception e) { MfeLog.Throttled("festival", e); }
            if (_tick % 7 == 0)
            {
                try { Camps(); Shrines(); } catch (Exception e) { MfeLog.Throttled("camp/shrine", e); }
            }
        }

        private void Collect()
        {
            _arenas.Clear(); _camps.Clear(); _shrines.Clear(); _grounds.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin() || b.isUnderConstruction() || !b.asset.id.StartsWith("mfe_")) continue;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(b.asset.id);
                if (def == null || b.city == null || !Mfe.IsAlive(b.city)) continue;
                if (def.Key == FantasyBuildings.Arena) _arenas.Add(b);
                else if (def.Key == FantasyBuildings.MilitaryCamp) _camps.Add(b);
                else if (def.Key == FantasyBuildings.Temple || def.Key == FantasyBuildings.GrandTemple) _shrines.Add(b);
                else if (def.Key == FantasyBuildings.FestivalGround) _grounds.Add(b);
            }
            foreach (Building arena in _arenas)
            {
                bool active = false;
                foreach (Duel d in _duels) if (d.Arena == arena) { active = true; break; }
                if (!active && Mfe.Chance(0.06f * MfeConfig.CitySpeed)) StartDuel(arena);
            }
            foreach (Building ground in _grounds) MaybeFestival(ground);
        }

        // ---- arena -------------------------------------------------------------------------------------
        private static bool CanFight(Actor a)
        {
            if (!Mfe.IsAlive(a) || a.isBaby() || a.isKing() || a.isCityLeader() || a.isFighting() || a.isInsideSomething()) return false;
            if (IsBusy(a) || BountySystem.IsOnBounty(a) || HeroLifeSystem.IsBusy(a)) return false;
            if (!(a.isWarrior() || AdventurerSystem.IsAdventurer(a))) return false;
            return a.getHealth() >= a.getMaxHealth() * 0.7f;
        }

        private static void StartDuel(Building pArena)
        {
            List<Actor> pool = new List<Actor>();
            foreach (Actor a in pArena.city.units) if (CanFight(a)) pool.Add(a);
            if (pool.Count < 2) return;
            Actor first = Mfe.Pick(pool);
            pool.Remove(first);
            Actor second = Mfe.Pick(pool);
            Duel d = new Duel { Arena = pArena, A = first, B = second, GiveUp = Mfe.Now + 60.0 };
            _duels.Add(d);
            _busy.Add(first.data.id);
            _busy.Add(second.data.id);
            AdventureSystem.Go(first, Spot(pArena, -1));
            AdventureSystem.Go(second, Spot(pArena, 1));
        }

        /// <summary>A place on the sand in the middle of the arena (the building's footprint rises from its pivot tile).</summary>
        private static WorldTile Spot(Building pArena, int pSide)
        {
            WorldTile c = pArena.current_tile;
            if (c == null) return null;
            BuildingFundament f = pArena.asset != null ? pArena.asset.fundament : null;
            int up = f != null ? Math.Max(1, (f.top + 1) / 2) : 2;
            return Mfe.Tile(c.x + pSide, c.y + up) ?? c;
        }

        /// <summary>Both fighters of the same duel (their hits are kept non-lethal).</summary>
        public static bool SameDuel(Actor pA, Actor pB)
        {
            if (pA == null || pB == null) return false;
            foreach (Duel d in _duels)
                if (d.Fighting && ((d.A == pA && d.B == pB) || (d.A == pB && d.B == pA))) return true;
            return false;
        }

        private static void TickDuels(double pNow)
        {
            for (int i = _duels.Count - 1; i >= 0; i--)
            {
                Duel d = _duels[i];
                bool aliveA = Mfe.IsAlive(d.A), aliveB = Mfe.IsAlive(d.B);
                if (!d.Arena.isAlive() || !aliveA || !aliveB || pNow > d.GiveUp)
                {
                    EndDuel(d, null, null);
                    _duels.RemoveAt(i);
                    continue;
                }
                WorldTile center = Spot(d.Arena, 0);
                bool here = d.A.current_tile != null && d.B.current_tile != null && center != null
                            && Mfe.Distance(d.A.current_tile, center) <= 2.5f && Mfe.Distance(d.B.current_tile, center) <= 2.5f;
                if (!d.Fighting)
                {
                    if (!here)
                    {
                        if (!d.A.isTask(AdventureSystem.TaskId) && !d.A.isFighting()) AdventureSystem.Go(d.A, Spot(d.Arena, -1));
                        if (!d.B.isTask(AdventureSystem.TaskId) && !d.B.isFighting()) AdventureSystem.Go(d.B, Spot(d.Arena, 1));
                        continue;
                    }
                    d.Fighting = true;
                    d.GiveUp = pNow + 40.0;
                }
                // a round: both stand in the middle and trade real blows (kept non-lethal by DuelNonLethal)
                d.A.makeWait(1.6f);
                d.B.makeWait(1.6f);
                Strike(d.A, d.B);
                Strike(d.B, d.A);
                d.Rounds++;
                Actor loser = d.A.getHealth() <= d.A.getMaxHealth() * 0.3f ? d.A : (d.B.getHealth() <= d.B.getMaxHealth() * 0.3f ? d.B : null);
                if (loser == null && d.Rounds >= 8) loser = d.A.getHealth() / (float)d.A.getMaxHealth() < d.B.getHealth() / (float)d.B.getMaxHealth() ? d.A : d.B;
                if (loser != null)
                {
                    EndDuel(d, loser == d.A ? d.B : d.A, loser);
                    _duels.RemoveAt(i);
                }
            }
        }

        /// <summary>A real attack (animation, weapon sound, hit); the old scripted blow if the game refuses it.</summary>
        private static void Strike(Actor pFrom, Actor pTo)
        {
            if (!Mfe.IsAlive(pFrom) || !Mfe.IsAlive(pTo) || pTo.current_tile == null) return;
            bool attacked = false;
            try
            {
                if (pFrom.isAttackReady())
                    attacked = pFrom.tryToAttack(pTo, false, null, pTo.current_position, null, pTo.current_tile, 0f);
                else attacked = true;                                       // still recovering from the last swing
            }
            catch (Exception e) { MfeLog.Throttled("arena strike", e); }
            if (!attacked) Blow(pFrom, pTo);
        }

        private static void Blow(Actor pFrom, Actor pTo)
        {
            float dmg = pFrom.stats != null ? pFrom.stats["damage"] : 10f;
            float armor = pTo.stats != null ? pTo.stats["armor"] : 0f;
            int hit = (int)Math.Max(1f, (dmg * (0.6f + Mfe.Rand() * 0.8f) + pFrom.data.level) * (1f - Math.Min(0.6f, armor / 100f)));
            int floor = (int)(pTo.getMaxHealth() * 0.25f);
            pTo.setHealth(Math.Max(floor, pTo.getHealth() - hit), true);
            if (pTo.current_tile != null)
            {
                try { EffectsLibrary.spawnAt("fx_mfe_cleave", pTo.current_position, 0.08f); } catch { }
            }
        }

        private static void EndDuel(Duel pDuel, Actor pWinner, Actor pLoser)
        {
            if (pDuel.A != null && pDuel.A.data != null) _busy.Remove(pDuel.A.data.id);
            if (pDuel.B != null && pDuel.B.data != null) _busy.Remove(pDuel.B.data.id);
            // the bout is over: no grudges carried out of the arena
            foreach (Actor a in new[] { pDuel.A, pDuel.B })
                if (Mfe.IsAlive(a) && a.attack_target != null && (a.attack_target == (BaseSimObject)pDuel.A || a.attack_target == (BaseSimObject)pDuel.B))
                    a.clearAttackTarget();
            if (pWinner == null || pLoser == null) return;
            Duels++;
            City city = pDuel.Arena.city;
            int prize = 20 + 5 * CityTiers.Of(city) + pLoser.data.level;
            if (Mfe.IsAlive(city) && Ledger.Take(city, Goods.Gold, prize / 2)) { } // the city pays half the purse, the crowd the rest
            pWinner.addMoney(prize);
            pWinner.addExperience(20 + 4 * pLoser.data.level);
            pLoser.addExperience(6);
            if (AdventurerSystem.IsAdventurer(pWinner)) AdventurerSystem.GrantXp(pWinner, 15 + prize / 2, "arena");
            pWinner.setHappiness(pWinner.getHappiness() + 20, true);
            pLoser.restoreHealthPercent(0.2f);
            int wins;
            pWinner.data.get(KeyArenaWins, out wins, 0);
            wins++;
            pWinner.data.set(KeyArenaWins, wins);
            if (wins == 5 && !pWinner.hasTrait(ChampionTrait))
            {
                pWinner.addTrait(ChampionTrait);
                Chronicle.Add(Mfe.Name(pWinner) + " became Arena Champion of " + Mfe.Name(city) + " after five victories");
            }
            else
                Chronicle.Add(Mfe.Name(pWinner) + " defeated " + Mfe.Name(pLoser) + " in the arena of " + Mfe.Name(city) + " and won " + prize + " gold");
            try { EffectsLibrary.spawnAt("fx_mfe_holy", pWinner.current_position, 0.1f); } catch { }
            if (pDuel.Arena.current_tile != null)
                foreach (Actor fan in Spawner.UnitsNear(pDuel.Arena.current_tile, 12f))
                    if (Mfe.IsAlive(fan) && fan.city == city) fan.setHappiness(fan.getHappiness() + 4, true);
        }

        // ---- military camp and shrine ------------------------------------------------------------------
        private void Camps()
        {
            foreach (Building camp in _camps)
            {
                if (camp.current_tile == null) continue;
                foreach (Actor a in Spawner.UnitsNear(camp.current_tile, 12f))
                {
                    if (!Mfe.IsAlive(a) || a.city != camp.city || a.isFighting() || !(a.isWarrior() || AdventurerSystem.IsAdventurer(a))) continue;
                    a.addExperience(3);
                    if (a.getHealth() < a.getMaxHealth()) a.restoreHealthPercent(0.05f);
                }
            }
        }

        private void Shrines()
        {
            foreach (Building shrine in _shrines)
            {
                if (shrine.current_tile == null) continue;
                foreach (Actor a in Spawner.UnitsNear(shrine.current_tile, 9f))
                {
                    if (!Mfe.IsAlive(a) || a.city != shrine.city || !a.isSapient()) continue;
                    if (a.getHealth() < a.getMaxHealth()) a.restoreHealthPercent(0.04f);
                    if (a.hasStatus("cough")) a.finishStatusEffect("cough");
                    if (a.hasStatus("ash_fever")) a.finishStatusEffect("ash_fever");
                    if (Mfe.Chance(0.3f)) a.setHappiness(a.getHappiness() + 2, true);
                    if ((a.isWarrior() || AdventurerSystem.IsAdventurer(a)) && Mfe.Chance(0.2f)) GodLibrary.Bless(a, shrine.city);
                }
            }
        }

        // ---- festivals ---------------------------------------------------------------------------------
        private static void MaybeFestival(Building pGround)
        {
            City city = pGround.city;
            foreach (Festival fe in _festivals) if (fe.City == city) return;
            float next;
            city.data.get(KeyNextFestival, out next, 0f);
            double now = Mfe.Now;
            if (next <= 0f) { city.data.set(KeyNextFestival, (float)(now + Mfe.SecondsPerYear * Mfe.Rand(1, 3))); return; }
            if (now < next || city.isInDanger()) return;
            city.data.set(KeyNextFestival, (float)(now + Mfe.SecondsPerYear * Mfe.Rand(3, 5)));
            Festival f = new Festival { City = city, Ground = pGround, Ends = now + 30.0 };
            foreach (Actor a in city.units)
            {
                if (f.Guests.Count >= 14) break;
                if (!Mfe.IsAlive(a) || a.isKing() || a.isFighting() || a.isInsideSomething() || a.hasArmy() || IsBusy(a)
                    || BountySystem.IsOnBounty(a) || HeroLifeSystem.IsBusy(a) || !Mfe.Chance(0.5f)) continue;
                f.Guests.Add(a);
                _busy.Add(a.data.id);
                AdventureSystem.Go(a, Around(pGround));
            }
            _festivals.Add(f);
            Festivals++;
            Chronicle.Add("The people of " + Mfe.Name(city) + " gathered for a festival at the maypole");
        }

        private static WorldTile Around(Building pGround)
        {
            WorldTile c = pGround.current_tile;
            return c == null ? null : (Mfe.Tile(c.x + Mfe.Rand(-3, 4), c.y + Mfe.Rand(0, 4)) ?? c);
        }

        private static void TickFestivals(double pNow)
        {
            for (int i = _festivals.Count - 1; i >= 0; i--)
            {
                Festival f = _festivals[i];
                bool over = pNow >= f.Ends || !f.Ground.isAlive() || !Mfe.IsAlive(f.City);
                foreach (Actor g in f.Guests)
                {
                    if (!Mfe.IsAlive(g)) continue;
                    if (over) { _busy.Remove(g.data.id); continue; }
                    // dance around the maypole
                    if (!g.isTask(AdventureSystem.TaskId) && !g.isFighting() && Mfe.Chance(0.35f)) AdventureSystem.Go(g, Around(f.Ground));
                    if (Mfe.Chance(0.1f)) g.setHappiness(g.getHappiness() + 3, true);
                }
                if (!over) continue;
                if (Mfe.IsAlive(f.City))
                    foreach (Actor a in f.City.units)
                        if (Mfe.IsAlive(a)) a.setHappiness(a.getHappiness() + (f.Guests.Contains(a) ? 25 : 10), true);
                _festivals.RemoveAt(i);
            }
        }
    
        /// <summary>Duels are not to the death: a duellist's hit never takes the other below a fifth of their health.</summary>
        [HarmonyPatch(typeof(Actor), "getHit")]
        internal static class DuelNonLethal
        {
            private static void Prefix(Actor __instance, ref float pDamage, BaseSimObject pAttacker)
            {
                if (_duels.Count == 0 || pAttacker == null || !pAttacker.isActor() || __instance == null) return;
                if (!SameDuel(__instance, pAttacker.a)) return;
                float floor = __instance.getMaxHealth() * 0.2f;
                pDamage = Math.Max(0f, Math.Min(pDamage, __instance.getHealth() - floor));
            }
        }
    }
}
