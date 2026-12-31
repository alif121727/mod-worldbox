using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Guild docks and ferries. A coastal city with an Adventurer Guild builds a Guild Dock on its shore. Its adventurers
    /// can then answer bounties on other islands: they walk to the dock, board one of the game's transport boats, sail
    /// to the coast nearest their target and land there; when the bounty is over the guild's boat takes them home again
    /// (back to their city's dock, or its coast).
    ///   * A boat sunk on the way (sea monsters, pirates) drowns the trip as the game would; a boat that cannot find its
    ///     way (no sea route, stuck) lands its passengers anyway after a while, so nobody is left adrift.
    ///   * Each adventurer sails in a boat of their own (the game's own small trading boat, with gold sails);
    ///     each dock has at most four ships at sea at once (the rest wait on the pier), with no world limit, and a
    ///     guild ship without a voyage is taken off the sea.
    ///   * Only bounty heroes sail; everyone else keeps to their island.
    /// </summary>
    public sealed class FerrySystem : IWorldSystem
    {
        public const string DockAsset = "mfe_guild_dock";
        public const string DockType = "type_mfe_guild_dock";
        private const float WalkTimeout = 90f;
        public const string ShipAsset = "mfe_guild_ship";
        private const int ShipsPerDock = 4;            // guild ships at sea at once from one dock (or one beach); no world limit
        private const float WaitLimit = 120f;          // nobody waits at the dock for ever when its four ships are at sea

        private enum Leg { Walking, Waiting, Aboard }

        private sealed class Trip
        {
            public Actor Hero;
            public WorldTile Start;        // where the hero boards (a dock or a coast tile)
            public WorldTile Landing;      // coast on the far island
            public Leg Leg;
            public double Since;
            public Voyage Voyage;
        }

        /// <summary>One guild ship and everyone aboard it.</summary>
        private sealed class Voyage
        {
            public Actor Ship;
            public WorldTile Start, Launch, Landing, LandingWater;
            public readonly List<Trip> Crew = new List<Trip>();
            public double ArriveBy;
            public double NextSteer;
            public bool Done;
        }

        private static readonly Dictionary<Actor, Trip> _trips = new Dictionary<Actor, Trip>();
        private static readonly List<Voyage> _voyages = new List<Voyage>();
        private static readonly Dictionary<City, Building> _docks = new Dictionary<City, Building>();
        private static readonly Dictionary<City, double> _noShore = new Dictionary<City, double>();
        private static readonly List<Actor> _done = new List<Actor>();
        private static double _nextDocks, _nextBuild, _nextSweep;

        public static int Sailed { get; private set; }
        public static int DocksBuilt { get; private set; }

        public string Id { get { return "ferries"; } }
        public float Interval { get { return 1f; } }
        public bool Enabled { get { return MfeConfig.Adventurers; } }
        public void OnWorldReset() { _trips.Clear(); _voyages.Clear(); _docks.Clear(); _coastCache.Clear(); _noShore.Clear(); _nextDocks = 0; _nextBuild = 0; _nextSweep = 0; }

        // ---- content ---------------------------------------------------------------------------------------------
        public const string GoldSails = "mfe_guild_sails";
        private static bool _goldSails;

        public static void RegisterContent()
        {
            // the guild's boats fly gold sails (actors/boats/mfe_guild_sails): checked once here, so a missing or broken
            // sprite set can never make the game fail while drawing a boat; then they simply keep the plain sails
            try
            {
                AnimationDataBoat gold = ActorAnimationLoader.loadAnimationBoat(GoldSails);
                _goldSails = gold != null && gold.normal != null && gold.normal.frames != null && gold.normal.frames.Length > 0
                             && gold.normal.frames[0] != null && gold.dict != null && gold.dict.Count > 0;
                AnimationDataBoat plain = ActorAnimationLoader.loadAnimationBoat("boat_trading_human");
                if (plain != null && plain.dict != null && gold != null && gold.dict != null && gold.dict.Count < plain.dict.Count) _goldSails = false;   // every heading must be there
            }
            catch (Exception e) { _goldSails = false; MfeLog.Warn("guild gold sails not loaded (" + e.Message + "): guild boats keep plain sails"); }
            // Saves from the short-lived painted "guild ship" still hold units of that type: point the old name at the
            // game's own transport boat so they load as plain boats (they carry the guild mark, so the sweep clears them).
            try
            {
                ActorAsset boat = AssetManager.actor_library.get("boat_transport_human");
                if (boat != null && !AssetManager.actor_library.dict.ContainsKey(ShipAsset)) AssetManager.actor_library.dict[ShipAsset] = boat;
            }
            catch (Exception e) { MfeLog.Throttled("guild ship alias", e); }
            if (AssetManager.buildings.get(DockAsset) != null) return;
            BuildingAsset monolith = AssetManager.buildings.get("monolith");
            if (monolith == null) return;
            BuildingAsset dock = FantasyBuildings.CreateAsset(monolith, DockAsset, DockType, "MedievalFantasy/Buildings/Town/GuildDock",
                new ConstructionCost(10, 0, 0, 5), 1f);
            if (dock == null) return;
            if (dock.base_stats != null) dock.base_stats["health"] = 800f;
            dock.can_be_living_house = false;
            dock.has_kingdom_color = true;
            dock.city_building = true;
            dock.housing_slots = 0;
            dock.tower = false;
            dock.spawn_units = false;
            dock.has_special_animation_state = false;
            Locale.Add("building_" + DockAsset, "Guild Dock");
            Locale.Add(DockAsset, "Guild Dock");
            Locale.Add(DockAsset + "_description", "The Adventurer Guild's pier: its boats carry adventurers to bounties on other islands and bring them home.");
        }

        // ---- queries ----------------------------------------------------------------------------------------------
        public static bool IsSailing(Actor pHero) { return pHero != null && _trips.ContainsKey(pHero); }

        public static Building DockOf(City pCity)
        {
            Building b;
            return pCity != null && _docks.TryGetValue(pCity, out b) && b != null && b.isAlive() && !b.isRuin() ? b : null;
        }

        /// <summary>Can this hero sail to a target on another island? (Their city has a Guild Dock and the target's
        /// island has a coast to land on.)</summary>
        public static bool CanSail(Actor pHero, WorldTile pGoal)
        {
            if (!Mfe.IsAlive(pHero) || pGoal == null || pHero.current_tile == null) return false;
            if (pHero.current_tile.isSameIsland(pGoal)) return false;
            Building dock = DockOf(pHero.city);
            return dock != null && dock.current_tile != null && dock.current_tile.isSameIsland(pHero.current_tile) && Coast(pGoal, 30) != null;
        }

        // ---- trips ------------------------------------------------------------------------------------------------
        /// <summary>Send a hero across the water towards a goal on another island: from their city's dock, or (on the
        /// way home) from the nearest coast. Returns false when no trip is possible.</summary>
        public static bool Sail(Actor pHero, WorldTile pGoal, bool pFromCoast = false)
        {
            if (!Mfe.IsAlive(pHero) || pGoal == null || pHero.current_tile == null) return false;
            if (_trips.ContainsKey(pHero)) return true;
            if (pHero.current_tile.isSameIsland(pGoal)) return false;
            WorldTile start;
            if (pFromCoast) start = Coast(pHero.current_tile, 40);
            else
            {
                Building dock = DockOf(pHero.city);
                start = dock != null ? dock.current_tile : null;
                if (start == null || !start.isSameIsland(pHero.current_tile)) return false;
            }
            WorldTile landing = Coast(pGoal, 30);
            if (start == null || landing == null || Water(start, 5) == null || Water(landing, 4) == null) return false;
            _trips[pHero] = new Trip { Hero = pHero, Start = start, Landing = landing, Leg = Leg.Walking, Since = Mfe.Now };
            AdventureSystem.Go(pHero, start);
            return true;
        }

        /// <summary>After a bounty: a hero far from home on another island sails back to their city.</summary>
        public static void ReturnHome(Actor pHero)
        {
            if (!Mfe.IsAlive(pHero) || pHero.current_tile == null || !Mfe.IsAlive(pHero.city)) return;
            Building dock = DockOf(pHero.city);
            WorldTile home = dock != null ? dock.current_tile : pHero.city.getTile(false);
            if (home == null || pHero.current_tile.isSameIsland(home)) return;
            Sail(pHero, home, true);
        }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            double now = Mfe.Now;
            if (now >= _nextDocks) { _nextDocks = now + 10.0; ScanDocks(); }
            if (now >= _nextBuild) { _nextBuild = now + 20.0; try { BuildDocks(); } catch (Exception e) { MfeLog.Throttled("guild docks", e); } }
            if (now >= _nextSweep) { _nextSweep = now + 10.0; try { SweepShips(); } catch (Exception e) { MfeLog.Throttled("guild ships sweep", e); } }
            _done.Clear();
            foreach (Trip t in _trips.Values)
            {
                try { if (StepTrip(t, now)) _done.Add(t.Hero); }
                catch (Exception e) { MfeLog.Throttled("ferry", e); _done.Add(t.Hero); }
            }
            foreach (Actor a in _done) _trips.Remove(a);
            try { Launch(now); } catch (Exception e) { MfeLog.Throttled("ferry launch", e); }
            for (int i = _voyages.Count - 1; i >= 0; i--)
            {
                Voyage v = _voyages[i];
                try { StepVoyage(v, now); } catch (Exception e) { MfeLog.Throttled("ferry voyage", e); End(v); }
                if (v.Done) _voyages.RemoveAt(i);
            }
        }

        /// <summary>A trip on land: walking to the dock, then waiting there for the ship. True when it is over.</summary>
        private static bool StepTrip(Trip t, double pNow)
        {
            Actor hero = t.Hero;
            if (t.Leg == Leg.Aboard) return t.Voyage == null || t.Voyage.Done;
            if (!Mfe.IsAlive(hero) || hero.current_tile == null) return true;
            if (t.Leg == Leg.Walking)
            {
                if (pNow - t.Since > WalkTimeout) return true;                     // never reached the dock: give up
                if (Mfe.Distance(hero.current_tile, t.Start) > 4f)
                {
                    if (!hero.isFighting() && !hero.isTask(AdventureSystem.TaskId)) AdventureSystem.Go(hero, t.Start);
                    return false;
                }
                t.Leg = Leg.Waiting;
                t.Since = pNow;
                return false;
            }
            // waiting on the pier for the ship
            if (pNow - t.Since > WaitLimit) return true;
            if (Mfe.Distance(hero.current_tile, t.Start) > 6f && !hero.isFighting()) AdventureSystem.Go(hero, t.Start);
            return false;
        }

        /// <summary>Put to sea: an adventurer at the dock sails at once in a ship of their own, as long as fewer than
        /// four of that dock's ships are at sea; otherwise they wait on the pier for one to come free.</summary>
        private static void Launch(double pNow)
        {
            List<Trip> waiting = new List<Trip>();
            foreach (Trip t in _trips.Values) if (t.Leg == Leg.Waiting) waiting.Add(t);
            waiting.Sort((a, b) => a.Since.CompareTo(b.Since));                      // first come, first served
            foreach (Trip t in waiting)
            {
                int out_ = 0;
                foreach (Voyage v in _voyages) if (Mfe.Distance(v.Start, t.Start) <= 8f) out_++;
                if (out_ >= ShipsPerDock) continue;
                Sailaway(new List<Trip> { t }, pNow);
            }
        }

        private static void Sailaway(List<Trip> pCrew, double pNow)
        {
            Trip lead = pCrew[0];
            Voyage v = new Voyage { Start = lead.Start, Launch = Water(lead.Start, 5), Landing = lead.Landing };
            v.LandingWater = Water(v.Landing, 4);
            if (v.Launch == null || v.LandingWater == null) { foreach (Trip t in pCrew) t.Since = -1e9; return; }   // ends the trips
            float dist = Mfe.Distance(v.Launch, v.LandingWater);
            v.ArriveBy = pNow + 25.0 + dist / 2.0;                                    // time limit for the crossing
            v.Ship = SpawnShip(lead.Hero, v.Launch);
            Boat boat = v.Ship != null ? BoatOf(v.Ship) : null;
            if (v.Ship != null && boat == null) { try { v.Ship.dieSimpleNone(); } catch (Exception) { } v.Ship = null; }
            foreach (Trip t in pCrew)
            {
                t.Leg = Leg.Aboard;
                t.Voyage = v;
                v.Crew.Add(t);
                if (boat != null)
                {
                    try { t.Hero.embarkInto(boat); } catch (Exception e) { MfeLog.Throttled("ferry board", e); }
                }
            }
            if (v.Ship != null) { v.Ship.goTo(v.LandingWater, true); Sailed++; }
            else v.ArriveBy = pNow + 6.0 + dist / 8.0;                                  // no ship could be launched: a quick crossing
            _voyages.Add(v);
        }

        private static void StepVoyage(Voyage v, double pNow)
        {
            if (v.Ship != null)
            {
                if (!Mfe.IsAlive(v.Ship))
                {
                    v.Done = true;                                                       // sunk: whoever survived is freed
                    foreach (Trip t in v.Crew) if (Mfe.IsAlive(t.Hero) && t.Hero.is_inside_boat) Free(t.Hero);
                    return;
                }
                v.Ship.data.set("existence_check", (int)World.world.getCurWorldTime());   // a guild ship has no home dock: keep it afloat
                bool there = v.Ship.current_tile != null && Mfe.Distance(v.Ship.current_tile, v.LandingWater) <= 3f;
                if (!there && pNow < v.ArriveBy)
                {
                    // a trading boat has a mind of its own (it heads for trade docks): every few seconds the guild
                    // takes the helm back and points it at the landing again
                    if (!v.Ship.is_moving || pNow >= v.NextSteer)
                    {
                        v.NextSteer = pNow + 4.0;
                        try { v.Ship.cancelAllBeh(); } catch (Exception) { }
                        v.Ship.goTo(v.LandingWater, true);
                    }
                    return;
                }
                End(v);
                return;
            }
            if (pNow >= v.ArriveBy) End(v);
        }

        /// <summary>Land everyone aboard on the far coast and send the ship away.</summary>
        private static void End(Voyage v)
        {
            if (v.Done) return;
            v.Done = true;
            Boat boat = v.Ship != null && Mfe.IsAlive(v.Ship) ? BoatOf(v.Ship) : null;
            try { if (boat != null && boat.hasPassengers()) boat.unloadPassengers(v.Landing, true); } catch (Exception e) { MfeLog.Throttled("ferry unload", e); }
            foreach (Trip t in v.Crew)
            {
                Actor hero = t.Hero;
                if (!Mfe.IsAlive(hero)) continue;
                if (hero.is_inside_boat)
                {
                    try { if (boat != null) hero.disembarkTo(boat, v.Landing); else hero.exitBoat(); }
                    catch (Exception) { try { hero.exitBoat(); } catch (Exception) { } }
                }
                if (hero.current_tile == null || !hero.current_tile.isSameIsland(v.Landing))
                {
                    try { hero.spawnOn(v.Landing, 0f); } catch (Exception e) { MfeLog.Throttled("ferry landing", e); }
                }
                try { hero.cancelAllBeh(); } catch (Exception) { }
            }
            if (v.Ship != null && Mfe.IsAlive(v.Ship)) { Release(v.Ship, v.Landing); try { v.Ship.dieSimpleNone(); } catch (Exception) { } }
        }

        private static Actor SpawnShip(Actor pHero, WorldTile pWater)
        {
            string species = pHero.asset != null ? pHero.asset.id : "human";
            // the small one-masted trading boat of the hero's people (the guild's look), else a transport boat
            foreach (string id in new[] { "boat_trading_" + species, "boat_trading_human", "boat_transport_" + species, "boat_transport_human" })
            {
                if (AssetManager.actor_library.get(id) == null) continue;
                Actor ship = World.world.units.spawnNewUnit(id, pWater, false, false, 0f, null, false, true);
                if (!Mfe.IsAlive(ship)) continue;
                try { if (Mfe.IsAlive(pHero.kingdom)) ship.setKingdom(pHero.kingdom); } catch (Exception) { }
                ship.data.set("existence_check", (int)World.world.getCurWorldTime());
                ship.data.addFlag(ShipFlag);
                return ship;
            }
            return null;
        }

        private const string ShipFlag = "mfe_guild_ship";

        /// <summary>The ship's boat part, or null (a ship being removed has lost it: asking then throws).</summary>
        private static Boat BoatOf(Actor pShip)
        {
            if (pShip == null || !pShip.isAlive()) return null;
            try { return pShip.getSimpleComponent<Boat>(); } catch (Exception) { return null; }
        }

        /// <summary>Put everyone aboard a ship ashore before it goes (otherwise they stay "inside" a ship that no longer
        /// exists, and the game fails on them every frame).</summary>
        private static void Release(Actor pShip, WorldTile pLand)
        {
            Boat b = BoatOf(pShip);
            if (b == null) return;
            List<Actor> aboard = new List<Actor>();
            try { foreach (Actor p in b.getPassengers()) aboard.Add(p); } catch (Exception) { }
            WorldTile land = pLand ?? (pShip.current_tile != null ? FindCoast(pShip.current_tile, 30) : null);
            foreach (Actor p in aboard)
            {
                if (p == null) continue;
                try { if (land != null) p.disembarkTo(b, land); else p.exitBoat(); }
                catch (Exception) { Free(p); }
                if (p.is_inside_boat) Free(p);
            }
        }

        /// <summary>A unit left "inside" a ship that is gone: out of the boat and onto the nearest land.</summary>
        internal static void Free(Actor pActor)
        {
            if (pActor == null) return;
            try
            {
                pActor.is_inside_boat = false;
                pActor.inside_boat = null;
                if (pActor.data != null) pActor.data.transportID = -1;
                WorldTile at = pActor.current_tile;
                WorldTile land = null;
                if (at != null)
                    foreach (WorldTile t in Spawner.Spiral(at, 40, 1))
                        if (t != null && t.Type != null && !t.Type.liquid && !t.Type.block) { land = t; break; }
                if (land != null && pActor.isAlive()) pActor.spawnOn(land, 0f);
                if (pActor.isAlive()) pActor.cancelAllBeh();
            }
            catch (Exception e) { MfeLog.Throttled("free passenger", e); }
        }

        /// <summary>The game's per-frame "inside a boat" check: a unit whose boat is gone is freed instead of failing
        /// every frame (heals units already stuck in a saved world too).</summary>
        [HarmonyPatch(typeof(Actor), "u1_checkInside")]
        internal static class StuckPassengerPatch
        {
            private static bool Prefix(Actor __instance)
            {
                if (__instance == null || !__instance.is_inside_boat) return true;
                Boat b = __instance.inside_boat;
                Actor ship = b != null ? b.actor : null;
                if (ship != null && ship.isAlive()) return true;
                Free(__instance);
                return false;
            }
        }

        /// <summary>The game draws a boat from its animation set: a guild boat (it carries the guild mark) gets the
        /// gold-sailed set. Any trouble switches the gold sails off for good rather than failing every frame.</summary>
        [HarmonyPatch(typeof(Boat), "getAnimationDataBoat")]
        internal static class GoldSailsPatch
        {
            private static void Postfix(Boat __instance, ref AnimationDataBoat __result)
            {
                if (!_goldSails || __instance == null) return;
                try
                {
                    Actor a = __instance.actor;
                    if (a == null || a.data == null || !a.data.hasFlag(ShipFlag)) return;
                    AnimationDataBoat gold = ActorAnimationLoader.loadAnimationBoat(GoldSails);
                    if (gold != null) __result = gold;
                }
                catch (Exception) { _goldSails = false; }
            }
        }

        /// <summary>Guild ships never take the game's own transport requests (armies boarding them).</summary>
        [HarmonyPatch(typeof(life.taxi.TaxiManager), "getNewRequestForBoat")]
        internal static class NoTaxiPatch
        {
            private static bool Prefix(Actor pBoatActor, ref life.taxi.TaxiRequest __result)
            {
                if (pBoatActor == null || pBoatActor.data == null || !pBoatActor.data.hasFlag(ShipFlag)) return true;
                __result = null;
                return false;
            }
        }

        /// <summary>A guild ship with no voyage (from a trip cut short, or from an older save) is taken off the sea.</summary>
        private static void SweepShips()
        {
            HashSet<Actor> live = new HashSet<Actor>();
            foreach (Voyage v in _voyages) if (v.Ship != null) live.Add(v.Ship);
            List<Actor> stray = new List<Actor>();
            foreach (Actor a in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(a) || a.data == null || live.Contains(a)) continue;
                bool guild = a.data.hasFlag(ShipFlag) || (a.asset != null && a.asset.id == ShipAsset);   // (the old guild-ship asset of older saves too)
                if (!guild) continue;
                stray.Add(a);
            }
            foreach (Actor a in stray) { Release(a, null); try { a.dieSimpleNone(); } catch (Exception) { } }
            if (stray.Count > 0) MfeLog.Info("guild ships: took " + stray.Count + " stray ship(s) off the sea");
        }

        // ---- docks -------------------------------------------------------------------------------------------------
        private static void ScanDocks()
        {
            _docks.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
                if (b != null && b.asset != null && b.asset.id == DockAsset && b.isAlive() && !b.isRuin() && b.city != null && !_docks.ContainsKey(b.city))
                    _docks[b.city] = b;
        }

        /// <summary>Coastal cities with an Adventurer Guild raise a Guild Dock on their shore.</summary>
        private static void BuildDocks()
        {
            BuildingAsset asset = AssetManager.buildings.get(DockAsset);
            if (asset == null) return;
            foreach (City city in World.world.cities.list)
            {
                if (!Mfe.IsAlive(city) || city.isInDanger() || DockOf(city) != null) continue;
                if (GuildSystem.Level(city, GuildLibrary.Adventurer) <= 0 || !Mfe.Chance(0.5f)) continue;
                double retry;
                if (_noShore.TryGetValue(city, out retry) && Mfe.Now < retry) continue;   // an inland city: look again later
                WorldTile spot = ShoreSpot(city, asset);
                if (spot == null) { _noShore[city] = Mfe.Now + 180.0; continue; }
                Building dock = World.world.buildings.addBuilding(asset, spot, false, false, BuildPlacingType.New);
                if (dock == null) continue;
                try { dock.completeConstruction(); } catch (Exception) { }
                _docks[city] = dock;
                DocksBuilt++;
                Chronicle.Add("The Adventurer Guild of " + Mfe.Name(city) + " built a dock: its adventurers can sail to other islands");
                return;                                                              // one dock a pass
            }
        }

        /// <summary>A free land tile of the city right on the shore, with open sea beside it.</summary>
        private static WorldTile ShoreSpot(City pCity, BuildingAsset pAsset)
        {
            if (pCity.zones == null) return null;
            foreach (TileZone zone in pCity.zones)
            {
                if (zone == null || zone.tiles == null) continue;
                foreach (WorldTile t in zone.tiles)
                {
                    if (t == null || t.Type == null || t.Type.liquid || t.building != null || !t.IsOceanAround()) continue;
                    WorldTile water = Water(t, 2);
                    if (water == null || !OpenSea(water)) continue;
                    if (Spawner.ClearFootprint(pAsset, t)) return t;
                }
            }
            return null;
        }

        /// <summary>Water good for a boat within the radius, or null.</summary>
        private static WorldTile Water(WorldTile pTile, int pRadius)
        {
            foreach (WorldTile t in Spawner.Spiral(pTile, pRadius, 1))
                if (t != null && t.Type != null && t.Type.ocean && t.isGoodForBoat()) return t;
            return null;
        }

        /// <summary>More than a puddle: a few ocean tiles around.</summary>
        private static bool OpenSea(WorldTile pWater)
        {
            int n = 0;
            foreach (WorldTile t in Spawner.Spiral(pWater, 4, 2))
                if (t != null && t.Type != null && t.Type.ocean && ++n >= 6) return true;
            return false;
        }

        // coast searches are remembered for a minute per small area of the map (bounties ask about the same places
        // over and over, for every hero): one search instead of thousands
        private static readonly Dictionary<long, KeyValuePair<WorldTile, double>> _coastCache = new Dictionary<long, KeyValuePair<WorldTile, double>>();

        /// <summary>A land tile on the same island as the goal, on the shore, nearest the goal (cached).</summary>
        private static WorldTile Coast(WorldTile pGoal, int pRadius)
        {
            if (pGoal == null) return null;
            long key = ((long)(pGoal.x / 6) << 20) ^ (pGoal.y / 6) ^ ((long)pRadius << 40);
            KeyValuePair<WorldTile, double> hit;
            double now = Mfe.Now;
            if (_coastCache.TryGetValue(key, out hit) && now - hit.Value < 60.0) return hit.Key;
            if (_coastCache.Count > 4000) _coastCache.Clear();
            WorldTile found = FindCoast(pGoal, pRadius);
            _coastCache[key] = new KeyValuePair<WorldTile, double>(found, now);
            return found;
        }

        private static WorldTile FindCoast(WorldTile pGoal, int pRadius)
        {
            foreach (WorldTile t in Spawner.Spiral(pGoal, pRadius, 1))
                if (t != null && t.Type != null && !t.Type.liquid && !t.Type.block && t.isSameIsland(pGoal) && t.IsOceanAround()) return t;
            return null;
        }
    }
}
