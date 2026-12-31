using System;
using System.Collections.Generic;

namespace GrandKingdoms
{
    /// <summary>
    /// Fills the gaps of growing towns with street life. Every few seconds a handful of cities (round robin) may get
    /// one decoration: on the town square near the city centre (stalls, fountain, well, statue, bunting) or beside
    /// a home along the street (lamps, crates and pots, flower beds, carts, trees, banners). The number follows the
    /// city's size and the Street Decorations setting. Decorations never stand right in front of a door, never on
    /// fields or water, and keep one tile from each other so each stays readable.
    /// Decorations of abandoned or lost cities are cleared.
    /// </summary>
    public sealed class DecorSystem : IGkSystem
    {
        public string Id { get { return "decor"; } }
        public float Interval { get { return 2.5f; } }
        public bool Enabled { get { return GkConfig.Decorations > 0f; } }

        private int _cursor;
        private readonly List<Building> _main = new List<Building>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly List<DecorDef> _pool = new List<DecorDef>();
        private readonly List<Building> _clear = new List<Building>();
        private readonly List<Building> _sweep = new List<Building>();
        private int _sweepAsset;

        public static int Placed { get; private set; }

        public void OnWorldReset() { _cursor = 0; }

        public void Tick()
        {
            List<City> cities = World.world.cities.list;
            int n = Math.Min(8, cities.Count);
            for (int k = 0; k < n; k++)
            {
                City city = cities[(_cursor++ & int.MaxValue) % cities.Count];
                try { Decorate(city); }
                catch (Exception e) { GkLog.Throttled("decorate", e); }
            }
            Sweep();
        }

        private void Decorate(City pCity)
        {
            if (!Gk.IsAlive(pCity) || pCity.isInDanger() || pCity.isGettingCaptured()) return;
            if (pCity.getPopulationPeople() < 12) return;
            _main.Clear();
            _counts.Clear();
            int decor = 0;
            foreach (Building b in pCity.buildings)
            {
                if (b == null || b.asset == null || !b.isUsable()) continue;
                if (DecorLibrary.IsDecor(b.asset))
                {
                    decor++;
                    int c;
                    DecorDef kind = DecorLibrary.Of(b.asset);
                    string key = kind != null ? kind.Key : b.asset.id;
                    _counts.TryGetValue(key, out c);
                    _counts[key] = c + 1;
                }
                else if (!b.isUnderConstruction())
                {
                    _main.Add(b);
                }
            }
            if (_main.Count < 6) return;
            int budget = (int)(_main.Count * 0.55f * GkConfig.Decorations);
            if (decor >= budget) return;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                bool square = Gk.Chance(0.35f);
                WorldTile tile;
                if (square)
                {
                    WorldTile center = pCity.getTile(false);
                    if (center == null) return;
                    int r = Math.Min(9, 3 + _main.Count / 10);
                    tile = Gk.Tile(center.x + Gk.Rand(-r, r + 1), center.y + Gk.Rand(-r, r + 1));
                }
                else
                {
                    tile = BesideBuilding(Gk.Pick(_main));
                }
                if (tile == null) continue;
                DecorDef def = Choose(square);
                if (def == null) continue;
                if (!CanPlace(def, tile, pCity)) continue;
                if (Place(def, tile, pCity)) return;
            }
        }

        private static WorldTile BesideBuilding(Building pBuilding)
        {
            if (pBuilding == null || pBuilding.current_tile == null || pBuilding.asset.fundament == null) return null;
            BuildingFundament f = pBuilding.asset.fundament;
            WorldTile t = pBuilding.current_tile;
            int x0 = t.x - f.left, x1 = t.x + f.right, y0 = t.y - f.bottom, y1 = t.y + f.top;
            switch (Gk.Rand(0, 4))
            {
                case 0: return Gk.Tile(Gk.Rand(x0 - 1, x1 + 2), y0 - 1 - Gk.Rand(0, 2));    // in front
                case 1: return Gk.Tile(Gk.Rand(x0 - 1, x1 + 2), y1 + 1 + Gk.Rand(0, 2));    // behind
                case 2: return Gk.Tile(x0 - 1 - Gk.Rand(0, 2), Gk.Rand(y0, y1 + 1));        // left
                default: return Gk.Tile(x1 + 1 + Gk.Rand(0, 2), Gk.Rand(y0, y1 + 1));      // right
            }
        }

        private DecorDef Choose(bool pSquare)
        {
            _pool.Clear();
            foreach (DecorDef def in DecorLibrary.All)
            {
                if (def.Retired) continue;   // retired props (lamp posts) are never placed again
                if (pSquare ? def.Place == DecorPlace.Street : def.Place == DecorPlace.Square) continue;
                int have;
                _counts.TryGetValue(def.Key, out have);
                if (have >= DecorLibrary.CapFor(def, _main.Count)) continue;
                for (int i = 0; i < def.Weight; i++) _pool.Add(def);
            }
            return Gk.Pick(_pool);
        }

        private bool CanPlace(DecorDef pDef, WorldTile pTile, City pCity)
        {
            _clear.Clear();
            int[] f = pDef.Fundament;
            int x0 = pTile.x - f[0], x1 = pTile.x + f[1], y0 = pTile.y - f[3], y1 = pTile.y + f[2];
            for (int x = x0 - 1; x <= x1 + 1; x++)
            {
                for (int y = y0 - 1; y <= y1 + 1; y++)
                {
                    WorldTile t = Gk.Tile(x, y);
                    bool inside = x >= x0 && x <= x1 && y >= y0 && y <= y1;
                    if (t == null) { if (inside) return false; continue; }
                    Building b = t.building;
                    if (!inside)
                    {
                        if (b != null && DecorLibrary.IsDecor(b.asset)) return false;    // keep props apart
                        continue;
                    }
                    if (t.zone == null || t.zone.city != pCity) return false;
                    TileTypeBase type = t.Type;
                    if (type == null || !type.ground || type.liquid || type.block || type.lava || type.farm_field || !type.can_build_on) return false;
                    if (BlocksDoor(x, y)) return false;
                    if (b == null) continue;
                    if (b.asset == null) return false;
                    bool plant = b.asset.flora || b.asset.is_vegetation || !b.asset.city_building
                                 && (b.asset.building_type == BuildingType.Building_Plant || b.asset.building_type == BuildingType.Building_Tree);
                    if (!plant) return false;
                    if (!_clear.Contains(b)) _clear.Add(b);
                }
            }
            return true;
        }

        /// <summary>True when (x, y) is on the doorstep of a real building: the two rows in front of its door.</summary>
        private static bool BlocksDoor(int pX, int pY)
        {
            for (int dy = 1; dy <= 2; dy++)
            {
                WorldTile above = Gk.Tile(pX, pY + dy);
                Building b = above != null ? above.building : null;
                if (b == null || b.asset == null || !b.asset.city_building || DecorLibrary.IsDecor(b.asset) || b.current_tile == null) continue;
                BuildingFundament f = b.asset.fundament;
                int front = b.current_tile.y - (f != null ? f.bottom : 0);
                if (pY + dy == front && Math.Abs(pX - b.current_tile.x) <= 1) return true;
            }
            return false;
        }

        private bool Place(DecorDef pDef, WorldTile pTile, City pCity)
        {
            BuildingAsset asset = DecorLibrary.AssetFor(pDef, KingdomBuildings.StyleOf(pCity));
            if (asset == null) return false;
            foreach (Building plant in _clear)
            {
                try { plant.removeBuildingFinal(); }
                catch (Exception e) { GkLog.Throttled("clear plant", e); return false; }
            }
            Building built = World.world.buildings.addBuilding(asset, pTile, false, false, BuildPlacingType.New);
            if (built == null) return false;
            if (pCity.kingdom != null) built.setKingdom(pCity.kingdom);
            Placed++;
            return true;
        }

        /// <summary>Remove a decoration at once (used when another mod needs the tile).</summary>
        public static void Remove(Building pBuilding)
        {
            try { pBuilding.removeBuildingFinal(); }
            catch (Exception e) { GkLog.Throttled("remove decoration", e); }
        }

        /// <summary>One decoration type per tick: clear those whose city is gone.</summary>
        private void Sweep()
        {
            IList<BuildingAsset> assets = DecorLibrary.Assets;
            if (assets.Count == 0) return;
            BuildingAsset asset = assets[(_sweepAsset++ & int.MaxValue) % assets.Count];
            if (asset.buildings == null || asset.buildings.Count == 0) return;
            _sweep.Clear();
            foreach (Building b in asset.buildings)
            {
                if (b == null || b.isRemoved() || b.isOnRemove()) continue;
                City city = b.city;
                if (b.isAbandoned() || b.isRuin() || city == null || !Gk.IsAlive(city)) _sweep.Add(b);
            }
            foreach (Building b in _sweep)
            {
                try { b.startRemove(); }
                catch (Exception e) { GkLog.Throttled("sweep decoration", e); }
            }
        }
    }
}
