using System;
using System.Collections.Generic;

namespace GrandKingdoms
{
    /// <summary>
    /// Keeps every town's roads in its race's style and upgrades them as the town grows: a dirt path that houses
    /// have grown around becomes a street, a street inside the widening town square becomes square paving, and
    /// roads laid before this mod (vanilla, or Fantasy Realms' racial roads) are re-paved. A few cities per tick,
    /// at most 30 tiles per city, only tiles that already are roads.
    /// </summary>
    public sealed class RoadSystem : IGkSystem
    {
        private const int TilesPerCity = 30;

        public string Id { get { return "roads"; } }
        public float Interval { get { return 6f; } }
        public bool Enabled { get { return GkConfig.Roads && RoadLibrary.Registered > 0; } }

        private int _cursor;

        public void OnWorldReset()
        {
            _cursor = 0;
            RoadLibrary.ClearCache();
        }

        public void Tick()
        {
            List<City> cities = World.world.cities.list;
            int n = Math.Min(3, cities.Count);
            for (int k = 0; k < n; k++)
            {
                City city = cities[(_cursor++ & int.MaxValue) % cities.Count];
                try { Repave(city); }
                catch (Exception e) { GkLog.Throttled("roads", e); }
            }
        }

        private static void Repave(City pCity)
        {
            if (!Gk.IsAlive(pCity) || pCity.zones == null) return;
            TerraformOptions options = AssetManager.terraform.get("road");
            int done = 0;
            foreach (TileZone z in pCity.zones)
            {
                foreach (WorldTile t in z.tiles)
                {
                    TileTypeBase type = t.Type;
                    if (type == null || !type.road || t.top_type == null) continue;
                    TopTileType want = RoadLibrary.For(pCity, t);
                    if (want == null || t.top_type == want) continue;
                    MapAction.terraformTop(t, want, options, false);
                    if (++done >= TilesPerCity) return;
                }
            }
        }
    }
}
