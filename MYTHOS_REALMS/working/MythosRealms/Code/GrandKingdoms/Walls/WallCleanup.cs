using System;
using System.Collections.Generic;

namespace GrandKingdoms
{
    /// <summary>
    /// City walls were removed in 1.1.0. Worlds saved with 1.0 walls are cleaned up once after loading: every wall
    /// tower and gate this mod built is taken down, and in the cities that had them (or around them, when the city
    /// is gone) the wall tiles of the kinds 1.0 used for that race are removed, a few hundred tiles per tick.
    /// Walls you drew yourself elsewhere are left alone.
    /// </summary>
    public sealed class WallCleanup : IGkSystem
    {
        private const int TilesPerTick = 300;

        /// <summary>The wall tiles 1.0 raised per race style (palisade, stone).</summary>
        private static readonly Dictionary<string, string[]> OldWalls = new Dictionary<string, string[]>
        {
            { "human", new[] { "wall_wild", "wall_order" } },
            { "elven", new[] { "wall_green", "wall_light" } },
            { "dwarven", new[] { "wall_order", "wall_iron" } },
            { "orc", new[] { "wall_wild", "wall_ancient" } },
            { "darkknight", new[] { "wall_ancient", "wall_evil" } },
        };
        private static readonly string[] Structures = { KingdomBuildings.WallTower, KingdomBuildings.PalisadeTower, KingdomBuildings.CityGate, KingdomBuildings.PalisadeGate };

        public string Id { get { return "wall_cleanup"; } }
        public float Interval { get { return 2f; } }
        public bool Enabled { get { return !_done; } }

        private bool _scanned, _done;
        private readonly List<City> _cities = new List<City>();
        private readonly List<WorldTile> _orphans = new List<WorldTile>();
        private readonly List<Building> _found = new List<Building>();
        private int _removedTiles;

        public void OnWorldReset()
        {
            _scanned = false;
            _done = false;
            _cities.Clear();
            _orphans.Clear();
            _removedTiles = 0;
        }

        public void Tick()
        {
            if (!_scanned) { Scan(); return; }
            int budget = TilesPerTick;
            while (budget > 0 && _cities.Count > 0)
            {
                City city = _cities[_cities.Count - 1];
                if (!Gk.IsAlive(city)) { _cities.RemoveAt(_cities.Count - 1); continue; }
                HashSet<string> kinds = KindsFor(WallStyle(city));
                bool finished = true;
                foreach (TileZone z in city.zones)
                {
                    foreach (WorldTile t in z.tiles)
                    {
                        if (t.Type == null || !t.Type.wall || !kinds.Contains(t.Type.id)) continue;
                        if (budget-- <= 0) { finished = false; break; }
                        Remove(t);
                    }
                    if (!finished) break;
                }
                if (finished) _cities.RemoveAt(_cities.Count - 1);
            }
            while (budget > 0 && _orphans.Count > 0)
            {
                WorldTile c = _orphans[_orphans.Count - 1];
                _orphans.RemoveAt(_orphans.Count - 1);
                for (int x = c.x - 12; x <= c.x + 12; x++)
                    for (int y = c.y - 12; y <= c.y + 12; y++)
                    {
                        WorldTile t = Gk.Tile(x, y);
                        if (t == null || t.Type == null || !t.Type.wall || !AllKinds.Contains(t.Type.id)) continue;
                        Remove(t);
                        budget--;
                    }
            }
            if (_cities.Count == 0 && _orphans.Count == 0)
            {
                _done = true;
                if (_removedTiles > 0) GkLog.Info("old city walls removed: " + _removedTiles + " wall tiles");
            }
        }

        private void Scan()
        {
            _scanned = true;
            _found.Clear();
            foreach (string key in Structures)
            {
                GkBuildingDef def = KingdomBuildings.Get(key);
                if (def == null) continue;
                foreach (string style in KingdomBuildings.Styles)
                {
                    BuildingAsset asset = AssetManager.buildings.get(def.StyleId(style));
                    if (asset == null || asset.buildings == null) continue;
                    foreach (Building b in asset.buildings) if (b != null && !b.isRemoved()) _found.Add(b);
                }
            }
            if (_found.Count == 0) { _done = true; return; }
            foreach (Building b in _found)
            {
                WorldTile tile = b.current_tile;
                City city = b.city ?? (tile != null && tile.zone != null ? tile.zone.city : null);
                if (Gk.IsAlive(city)) { if (!_cities.Contains(city)) _cities.Add(city); }
                else if (tile != null) _orphans.Add(tile);
                try { b.startRemove(); }
                catch (Exception e) { GkLog.Throttled("remove old wall structure", e); }
            }
            GkLog.Info("removing old city walls: " + _found.Count + " towers and gates in " + _cities.Count + " cities");
        }

        private void Remove(WorldTile pTile)
        {
            MapAction.terraformTile(pTile, pTile.main_type, null, TerraformLibrary.draw, false);
            _removedTiles++;
        }

        private static string WallStyle(City pCity)
        {
            ActorAsset species = pCity.getActorAsset();
            string arch = species != null && species.architecture_asset != null ? species.architecture_asset.id : pCity.getSpecies();
            return KingdomBuildings.StyleFor(arch);
        }

        private static readonly Dictionary<string, HashSet<string>> _kinds = new Dictionary<string, HashSet<string>>();
        private static HashSet<string> _all;

        private static HashSet<string> AllKinds
        {
            get
            {
                if (_all == null)
                {
                    _all = new HashSet<string>();
                    foreach (string[] ids in OldWalls.Values) foreach (string id in ids) _all.Add(id);
                }
                return _all;
            }
        }

        private static HashSet<string> KindsFor(string pStyle)
        {
            HashSet<string> set;
            if (_kinds.TryGetValue(pStyle, out set)) return set;
            string[] ids;
            if (!OldWalls.TryGetValue(pStyle, out ids)) ids = OldWalls["human"];
            set = new HashSet<string>(ids);
            _kinds[pStyle] = set;
            return set;
        }
    }
}
