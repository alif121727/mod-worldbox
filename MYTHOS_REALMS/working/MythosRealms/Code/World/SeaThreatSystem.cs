using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Sea monsters and pirates.
    ///  * Krakens and sea serpents rise in the open ocean (a few per world, more in worlds with many kingdoms) and hunt
    ///    the boats sailing near them.
    ///  * Pirate crews (a captain and three to five pirates) land on the shore next to a coastal city and raid it.
    /// </summary>
    public sealed class SeaThreatSystem : IWorldSystem
    {
        public string Id { get { return "sea_threats"; } }
        public float Interval { get { return 15f; } }
        public bool Enabled { get { return MfeConfig.SeaThreats; } }

        public static int Raids { get; private set; }

        private readonly Dictionary<Actor, City> _raiders = new Dictionary<Actor, City>();

        public void OnWorldReset() { _raiders.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            try { Monsters(); } catch (Exception e) { MfeLog.Throttled("sea monsters", e); }
            try { SteerRaiders(); if (Mfe.Chance(0.05f)) Raid(); } catch (Exception e) { MfeLog.Throttled("pirates", e); }
        }

        // ---- sea monsters -------------------------------------------------------------------------------------
        private static void Monsters()
        {
            List<Actor> beasts = new List<Actor>(WorldUnits.OfMonster("kraken"));
            beasts.AddRange(WorldUnits.OfMonster("sea_serpent"));
            int cap = Math.Min(3, 1 + World.world.kingdoms.list.Count / 6);
            if (beasts.Count < cap && Mfe.Chance(0.1f))
            {
                WorldTile sea = WorldUnits.FindTile(t => t.Type.ocean && (t.zone == null || t.zone.city == null), 80);
                if (sea != null)
                {
                    string kind = Mfe.Chance(0.35f) ? "kraken" : "sea_serpent";
                    Actor beast = WorldUnits.Spawn(kind, sea);
                    if (beast != null)
                    {
                        beasts.Add(beast);
                        Chronicle.Add((kind == "kraken" ? "A kraken" : "A sea serpent") + " has been sighted in the deep waters");
                    }
                }
            }
            // hunt boats nearby
            List<Actor> boats = WorldUnits.Where(a => a.asset != null && a.asset.is_boat);
            foreach (Actor beast in beasts)
            {
                if (beast.isFighting() || beast.current_tile == null) continue;
                Actor prey = null;
                float best = 40f;
                foreach (Actor boat in boats)
                {
                    if (boat.current_tile == null) continue;
                    float d = Mfe.Distance(boat.current_tile, beast.current_tile);
                    if (d < best) { best = d; prey = boat; }
                }
                if (prey == null) continue;
                if (best <= 4f) AdventureSystem.Engage(beast, prey);
                else if (!beast.is_moving) beast.goTo(prey.current_tile);
            }
        }

        // ---- pirates ------------------------------------------------------------------------------------------
        private void Raid()
        {
            List<City> coast = new List<City>();
            foreach (City c in World.world.cities.list)
                if (Mfe.IsAlive(c) && c.kingdom != null && c.getPopulationPeople() >= 15 && SpecializationSystem.IsCoastal(c)) coast.Add(c);
            if (coast.Count == 0) return;
            City target = Mfe.Pick(coast);
            WorldTile center = target.getTile(false);
            WorldTile landing = center != null ? WorldUnits.Shore(center, 18) : null;
            if (landing == null) return;
            int crew = Mfe.Rand(3, 6);
            List<Actor> landed = new List<Actor>();
            Actor captain = WorldUnits.Spawn("pirate_captain", landing);
            if (captain != null) landed.Add(captain);
            for (int i = 0; i < crew; i++)
            {
                WorldTile t = Mfe.Tile(landing.x + Mfe.Rand(-2, 3), landing.y + Mfe.Rand(-2, 3));
                if (t == null || t.Type == null || t.Type.liquid) t = landing;
                Actor p = WorldUnits.Spawn("pirate", t);
                if (p != null) landed.Add(p);
            }
            if (landed.Count == 0) return;
            foreach (Actor p in landed) { _raiders[p] = target; p.goTo(center); }
            Raids++;
            string text = "Pirates! A crew of " + landed.Count + (captain != null ? " led by " + Mfe.Name(captain) : "") + " has landed near " + Mfe.Name(target);
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#E05050");
        }

        private void SteerRaiders()
        {
            List<Actor> done = new List<Actor>();
            foreach (KeyValuePair<Actor, City> kv in _raiders)
            {
                Actor p = kv.Key;
                if (!Mfe.IsAlive(p) || !Mfe.IsAlive(kv.Value)) { done.Add(p); continue; }
                if (!p.isFighting() && !p.is_moving) p.goTo(kv.Value.getTile(false));
            }
            foreach (Actor p in done) _raiders.Remove(p);
        }
    }
}
