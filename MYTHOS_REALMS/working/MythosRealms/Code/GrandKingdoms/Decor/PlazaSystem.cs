using System;
using System.Collections.Generic;

namespace GrandKingdoms
{
    /// <summary>
    /// Cobbled town squares. Once a town is established (10+ buildings, 25+ people) the free ground around its
    /// centre is paved a few tiles at a time, the square widening as the town grows (radius 2 to 6), and the
    /// doorsteps of its landmarks (Bell Tower, Grand Spire, Noble Manor) are paved too. Paving uses the game's road
    /// tile through MapAction.createRoadTile, so with Fantasy Realms each race lays its own road style.
    /// Fields, water, trees and buildings are left alone.
    /// </summary>
    public sealed class PlazaSystem : IGkSystem
    {
        private const int TilesPerCity = 10;

        public string Id { get { return "plaza"; } }
        public float Interval { get { return 5f; } }
        public bool Enabled { get { return GkConfig.Plazas; } }

        private int _cursor;
        private readonly List<Building> _landmarks = new List<Building>();

        public void OnWorldReset() { _cursor = 0; }

        public void Tick()
        {
            List<City> cities = World.world.cities.list;
            int n = Math.Min(4, cities.Count);
            for (int k = 0; k < n; k++)
            {
                City city = cities[(_cursor++ & int.MaxValue) % cities.Count];
                try { Pave(city); }
                catch (Exception e) { GkLog.Throttled("plaza", e); }
            }
        }

        /// <summary>Real (non-decoration) buildings of a city.</summary>
        private static int CountBuildings(City pCity)
        {
            int n = 0;
            foreach (Building b in pCity.buildings)
                if (b != null && b.asset != null && !DecorLibrary.IsDecor(b.asset) && b.isUsable()) n++;
            return n;
        }

        /// <summary>Radius of the town square: 0 until the town has 10 buildings and 25 people, then 2..6.</summary>
        public static int Radius(City pCity)
        {
            if (!Gk.IsAlive(pCity) || pCity.getPopulationPeople() < 25) return 0;
            int main = CountBuildings(pCity);
            return main < 10 ? 0 : Math.Max(2, Math.Min(6, 1 + main / 14));
        }

        /// <summary>Square with rounded corners around the centre.</summary>
        public static bool InSquare(int pDx, int pDy, int pRadius)
        {
            return Math.Max(Math.Abs(pDx), Math.Abs(pDy)) <= pRadius && Math.Abs(pDx) + Math.Abs(pDy) <= pRadius + pRadius / 2;
        }

        private void Pave(City pCity)
        {
            if (!Gk.IsAlive(pCity) || pCity.isInDanger()) return;
            int radius = Radius(pCity);
            if (radius == 0) return;
            _landmarks.Clear();
            foreach (Building b in pCity.buildings)
            {
                if (b == null || b.asset == null || !b.isUsable()) continue;
                string id = b.asset.id;
                if (id.StartsWith("gk_grand_spire") || id.StartsWith("gk_noble_manor")) _landmarks.Add(b);
            }
            WorldTile center = pCity.getTile(false);
            if (center == null) return;

            int paved = 0;
            for (int d = 0; d <= radius && paved < TilesPerCity; d++)
            {
                for (int dx = -d; dx <= d && paved < TilesPerCity; dx++)
                {
                    for (int dy = -d; dy <= d && paved < TilesPerCity; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;       // ring d only
                        if (!InSquare(dx, dy, radius)) continue;                       // rounded corners
                        if (TryPave(Gk.Tile(center.x + dx, center.y + dy), pCity)) paved++;
                    }
                }
            }
            foreach (Building b in _landmarks)
            {
                if (paved >= TilesPerCity) break;
                BuildingFundament f = b.asset.fundament;
                if (f == null || b.current_tile == null) continue;
                int y = b.current_tile.y - f.bottom - 1;
                for (int x = b.current_tile.x - f.left - 1; x <= b.current_tile.x + f.right + 1 && paved < TilesPerCity; x++)
                {
                    if (TryPave(Gk.Tile(x, y), pCity)) paved++;
                    if (TryPave(Gk.Tile(x, y - 1), pCity)) paved++;
                }
            }
        }

        private static bool TryPave(WorldTile pTile, City pCity)
        {
            if (pTile == null || pTile.zone == null || pTile.zone.city != pCity) return false;
            TileTypeBase type = pTile.Type;
            if (type == null || type.road || !type.ground || type.liquid || type.block || type.lava || type.farm_field || !type.can_build_on) return false;
            Building b = pTile.building;
            if (b != null && !DecorLibrary.IsDecor(b.asset)) return false;
            MapAction.createRoadTile(pTile);
            return true;
        }
    }
}
