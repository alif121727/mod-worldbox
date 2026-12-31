using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Trade caravans. Cities with a market send covered wagons to cities of their own or a friendly neighbouring
    /// kingdom on the same island. A caravan that arrives brings gold to both ends (more for longer routes). Caravans
    /// are slow and weak: bandits sometimes lie in ambush along the route, monsters attack them, and a free hero of
    /// the home city may ride along as escort. Caravans whose trip was lost (e.g. after loading a save) are removed.
    /// </summary>
    public sealed class CaravanSystem : IWorldSystem
    {
        private sealed class Trip
        {
            public Actor Wagon;
            public City From, To;
            public double Start;
        }

        public string Id { get { return "caravans"; } }
        public float Interval { get { return 6f; } }
        public bool Enabled { get { return MfeConfig.Caravans; } }

        public static int Arrived { get; private set; }

        private readonly Dictionary<Actor, Trip> _trips = new Dictionary<Actor, Trip>();
        private int _tick;

        public void OnWorldReset() { _trips.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _tick++;
            try { Steer(); } catch (Exception e) { MfeLog.Throttled("caravan steer", e); }
            if (_tick % 4 == 0)
            {
                try { Dispatch(); } catch (Exception e) { MfeLog.Throttled("caravan dispatch", e); }
                foreach (Actor orphan in WorldUnits.OfMonster("caravan"))
                    if (!_trips.ContainsKey(orphan) && !orphan.data.hasFlag(DungeonSystem.FlagMinion)) WorldUnits.Remove(orphan);   // spawn-menu wagons stay
            }
        }

        private void Steer()
        {
            List<Actor> done = new List<Actor>();
            foreach (KeyValuePair<Actor, Trip> kv in _trips)
            {
                Trip trip = kv.Value;
                Actor w = trip.Wagon;
                if (!Mfe.IsAlive(w)) { done.Add(kv.Key); continue; }
                WorldTile goal = Mfe.IsAlive(trip.To) ? trip.To.getTile(false) : null;
                if (goal == null || Mfe.Now - trip.Start > 400) { WorldUnits.Remove(w); done.Add(kv.Key); continue; }
                if (w.current_tile != null && Mfe.Distance(w.current_tile, goal) <= 5f)
                {
                    Arrive(trip);
                    WorldUnits.Remove(w);
                    done.Add(kv.Key);
                    continue;
                }
                if (!w.is_moving && !w.isFighting()) w.goTo(goal);
            }
            foreach (Actor a in done) _trips.Remove(a);
        }

        private static void Arrive(Trip pTrip)
        {
            WorldTile a = pTrip.From.getTile(false), b = pTrip.To.getTile(false);
            float dist = a != null && b != null ? Mfe.Distance(a, b) : 40f;
            int profit = (int)(8 + dist / 6f);
            if (Mfe.IsAlive(pTrip.From)) Ledger.Add(pTrip.From, Goods.Gold, profit);
            Ledger.Add(pTrip.To, Goods.Gold, Math.Max(1, profit / 2));
            Arrived++;
            if (profit >= 25) Chronicle.Add("A caravan from " + Mfe.Name(pTrip.From) + " reached " + Mfe.Name(pTrip.To) + " (+" + profit + " gold)");
        }

        private void Dispatch()
        {
            if (_trips.Count >= 12) return;
            foreach (City from in World.world.cities.list)
            {
                if (_trips.Count >= 12) break;
                if (!Mfe.IsAlive(from) || from.kingdom == null || !from.kingdom.isCiv() || from.getPopulationPeople() < 20) continue;
                bool yard = CompoundLibrary.Active(from, CompoundLibrary.CaravanYard);
                bool market = yard || FantasyBuildings.Count(from, FantasyBuildings.MarketSquare) > 0 || from.hasBuildingType("type_market", true, null);
                if (!market || !Mfe.Chance(yard ? 0.12f : 0.06f)) continue;
                WorldTile start = from.getTile(false);
                City to = Destination(from, start);
                if (start == null || to == null) continue;
                Actor wagon = WorldUnits.Spawn("caravan", start);
                if (wagon == null) continue;
                wagon.setKingdom(from.kingdom);
                wagon.goTo(to.getTile(false));
                _trips[wagon] = new Trip { Wagon = wagon, From = from, To = to, Start = Mfe.Now };
                Escort(from, to);
                if (Mfe.Chance(0.15f)) Ambush(start, to.getTile(false));
            }
        }

        private static City Destination(City pFrom, WorldTile pStart)
        {
            List<City> options = new List<City>();
            foreach (City c in World.world.cities.list)
            {
                if (c == pFrom || !Mfe.IsAlive(c) || c.kingdom == null) continue;
                if (c.kingdom != pFrom.kingdom && (pFrom.kingdom.isEnemy(c.kingdom) || !c.kingdom.isCiv())) continue;
                WorldTile t = c.getTile(false);
                if (t == null || !t.isSameIsland(pStart)) continue;
                float d = Mfe.Distance(t, pStart);
                if (d >= 25f && d <= 160f) options.Add(c);
            }
            return options.Count > 0 ? Mfe.Pick(options) : null;
        }

        /// <summary>A free hero of the home city rides along to the destination.</summary>
        private static void Escort(City pFrom, City pTo)
        {
            foreach (Actor hero in AdventurerSystem.RosterOf(pFrom))
            {
                if (!AdventureSystem.Idle(hero, true) || !Mfe.Chance(0.5f)) continue;
                AdventureSystem.Go(hero, pTo.getTile(false));
                return;
            }
        }

        /// <summary>Bandits waiting half way.</summary>
        private static void Ambush(WorldTile pA, WorldTile pB)
        {
            if (pB == null) return;
            WorldTile mid = Mfe.Tile((pA.x + pB.x) / 2, (pA.y + pB.y) / 2);
            if (mid == null || mid.Type == null || mid.Type.liquid || AssetManager.actor_library.get("bandit") == null) return;
            int n = Mfe.Rand(2, 4);
            for (int i = 0; i < n; i++)
            {
                WorldTile t = Mfe.Tile(mid.x + Mfe.Rand(-2, 3), mid.y + Mfe.Rand(-2, 3));
                if (t != null && t.Type != null && !t.Type.liquid) World.world.units.spawnNewUnit("bandit", t, false, true, 0f, null, false, true);
            }
        }
    }
}
