using System;
using System.Collections.Generic;
using ai.behaviours;

namespace MedievalFantasy
{
    /// <summary>
    /// Adventurers roam the world. Every few seconds an idle, healthy adventurer may set out:
    ///   1. on a monster hunt: toward the nearest hostile wild creature (dungeon monsters, undead, demons, beasts...)
    ///      within a range that grows with rank;
    ///   2. on a dungeon raid (Adept rank and up): toward the lair of a nearby dungeon;
    ///   3. on a journey: to another friendly city on the same island, preferring cities with an Adventurer Guild,
    ///      where they look for new monsters (and later wander home with their city's citizens).
    /// The trip is a custom actor task ("mfe_adventure") built from the game's own walk-to-tile behaviour; the task
    /// does not ignore fights, so heroes attack monsters they meet on the way like any warrior would.
    /// </summary>
    public sealed class AdventureSystem : IWorldSystem
    {
        public const string TaskId = "mfe_adventure";
        private const string KeyLastJourney = "mfe_adv_journey";
        /// <summary>World seconds a hero stays around before setting out on another journey to a different city.</summary>
        private const float JourneyCooldown = 300f;

        public string Id { get { return "adventures"; } }
        public float Interval { get { return 4f; } }
        public bool Enabled { get { return MfeConfig.Adventurers && _taskReady; } }

        public static int Hunts { get; private set; }
        public static int Raids { get; private set; }
        public static int Journeys { get; private set; }

        private static bool _taskReady;
        private readonly List<Actor> _heroes = new List<Actor>();
        private readonly List<Actor> _monsters = new List<Actor>();
        private readonly List<City> _cities = new List<City>();

        /// <summary>Register the adventure task (walk to the chosen tile, look around, done).</summary>
        public static void RegisterTask()
        {
            if (AssetManager.tasks_actor.get(TaskId) != null) { _taskReady = true; return; }
            BehaviourTaskActor task = new BehaviourTaskActor();
            task.id = TaskId;
            task.locale_key = TaskId;
            AssetManager.tasks_actor.add(task);
            task.setIcon("ui/Icons/iconArrowAttackTarget");
            task.addBeh(new BehGoToTileTarget());
            task.addBeh(new BehRandomWait(1f, 3f, false));
            Locale.Add(TaskId, "Adventuring");
            Locale.Add("task_" + TaskId, "Adventuring");
            _taskReady = true;
        }

        public void OnWorldReset() { }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _heroes.Clear();
            _heroes.AddRange(AdventurerSystem.All);
            if (_heroes.Count == 0) return;
            CollectMonsters();
            float chance = Math.Min(1f, 0.15f * MfeConfig.CitySpeed);
            foreach (Actor hero in _heroes)
            {
                try
                {
                    if (BountySystem.IsOnBounty(hero) || HeroLifeSystem.IsBusy(hero) || TownLifeSystem.IsBusy(hero) || PartySystem.InParty(hero)) continue; // following gold, resting or shopping
                    if (!Idle(hero, false) || !Mfe.Chance(chance)) continue;
                    SetOut(hero);
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("adventure", e);
                }
            }
        }

        /// <summary>Free to set out: alive, adult, not ruling, not in an army, not fighting or already travelling.
        /// pForHire: bounties may also tempt heroes who are only lightly wounded.</summary>
        public static bool Idle(Actor pHero, bool pForHire)
        {
            if (!Mfe.IsAlive(pHero) || pHero.isBaby() || pHero.current_tile == null) return false;
            if (pHero.isKing() || pHero.isCityLeader() || pHero.hasArmy()) return false;
            if (pHero.isFighting() || pHero.isInsideSomething() || pHero.isTask(TaskId)) return false;
            if (pHero.asset != null && pHero.asset.is_boat) return false;
            int max = pHero.getMaxHealth();
            return max <= 0 || pHero.getHealth() >= max * (pForHire ? 0.45f : 0.6f); // wounded heroes rest at home first
        }

        /// <summary>Hostile wild creatures: not part of any civilization (monsters, undead, demons, beasts, dungeon mobs).</summary>
        private void CollectMonsters()
        {
            _monsters.Clear();
            foreach (Actor unit in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(unit) || unit.kingdom == null || unit.current_tile == null) continue;
                if (unit.kingdom.isCiv() || unit.kingdom.isNomads()) continue;
                if (unit.asset == null || unit.asset.is_boat || unit.isInsideSomething()) continue;
                _monsters.Add(unit);
            }
        }

        private void SetOut(Actor pHero)
        {
            int rank = AdventurerLibrary.RankIndex(AdventurerSystem.Level(pHero));
            WorldTile from = pHero.current_tile;

            // dungeon raid for experienced heroes
            if (rank >= 2 && MfeConfig.Dungeons && Mfe.Chance(0.35f))
            {
                Dungeon d = DungeonSystem.Nearest(from, 50f + rank * 15f);
                if (d != null && d.Lair != null)
                {
                    Go(pHero, d.Lair);
                    Raids++;
                    if (rank >= 3 && Mfe.Chance(0.3f))
                        Chronicle.Add(Mfe.Name(pHero) + " set out to raid the " + d.Name);
                    return;
                }
            }

            // monster hunt
            Actor prey = NearestPrey(pHero, 25f + rank * 10f);
            if (prey != null)
            {
                Go(pHero, prey.current_tile);
                Hunts++;
                return;
            }

            // journey to another city to look for monsters there: rarely, and never again soon after the last one
            // (heroes used to walk from city to city almost non-stop whenever no monster was near)
            float last;
            pHero.data.get(KeyLastJourney, out last, -9999f);
            if (Mfe.Now - last < JourneyCooldown || Mfe.Now < last || !Mfe.Chance(0.2f)) return;
            City next = NextCity(pHero);
            if (next != null)
            {
                WorldTile tile = next.getTile(false);
                if (tile == null) return;
                Go(pHero, tile);
                pHero.data.set(KeyLastJourney, (float)Mfe.Now);
                Journeys++;
                if (rank >= 2 && Mfe.Chance(0.15f))
                    Chronicle.Add(Mfe.Name(pHero) + " left " + Mfe.Name(pHero.city) + " for " + Mfe.Name(next) + " in search of monsters");
            }
        }

        private Actor NearestPrey(Actor pHero, float pRange)
        {
            Kingdom own = pHero.kingdom;
            if (own == null) return null;
            WorldTile from = pHero.current_tile;
            Actor best = null;
            float bestDist = pRange;
            foreach (Actor m in _monsters)
            {
                if (!Mfe.IsAlive(m) || !own.isEnemy(m.kingdom)) continue;
                float dist = Mfe.Distance(from, m.current_tile);
                if (dist >= bestDist || !m.current_tile.isSameIsland(from)) continue;
                best = m;
                bestDist = dist;
            }
            return best;
        }

        private City NextCity(Actor pHero)
        {
            City home = pHero.city;
            WorldTile from = pHero.current_tile;
            _cities.Clear();
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c) || c == home || c.kingdom == null) continue;
                if (pHero.kingdom != null && pHero.kingdom.isEnemy(c.kingdom)) continue;
                WorldTile tile = c.getTile(false);
                if (tile == null || !tile.isSameIsland(from)) continue;
                float dist = Mfe.Distance(from, tile);
                if (dist < 15f || dist > 110f) continue;
                int weight = GuildSystem.Level(c, GuildLibrary.Adventurer) > 0 ? 3 : 1;
                for (int i = 0; i < weight; i++) _cities.Add(c);
            }
            return _cities.Count > 0 ? Mfe.Pick(_cities) : null;
        }

        public static void Go(Actor pHero, WorldTile pTile)
        {
            if (pTile == null) return;
            // setTask(clean) runs Actor.clearBeh, which wipes beh_tile_target: set the destination afterwards,
            // or the walk behaviour finds no target and the trip ends on the spot.
            pHero.setTask(TaskId, true, false, true);
            pHero.beh_tile_target = pTile;
        }

        /// <summary>Make a hero attack a specific target, even one their kingdom is not at war with (bounties).</summary>
        public static void Engage(Actor pHero, Actor pTarget)
        {
            if (!Mfe.IsAlive(pHero) || !Mfe.IsAlive(pTarget) || pHero == pTarget) return;
            pHero.addAggro(pTarget);
            pHero.startFightingWith(pTarget);
        }
    }
}
