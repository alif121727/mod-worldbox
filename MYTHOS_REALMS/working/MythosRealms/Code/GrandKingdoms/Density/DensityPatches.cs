using System;
using ai.behaviours;
using HarmonyLib;

namespace GrandKingdoms
{
    /// <summary>
    /// Why vanilla towns are sparse, and what changes (verified in the game's IL, WorldBox 0.51):
    ///
    ///  * Spacing. BuildingManager.canBuildFrom refuses a spot when a city building stands within 1 tile left/right
    ///    or 2 tiles in front/behind (BuildingAsset.check_for_close_building). Grand Kingdoms swaps that check for its
    ///    own, with gaps from the City Density setting (cozy 2/2, dense 1/2, packed 1/1 - never 0, so there is always
    ///    an alley between neighbours and rows). Street decorations never count as neighbours.
    ///  * Homes. City.recalculateMaxHouses allows one house per city district (8x8-tile zone), the main reason
    ///    cities stay villages. The limit is multiplied by the Housing setting.
    ///  * Pace. CityBehBuild.execute starts at most one building every 5 world seconds; the timer is shortened by the
    ///    Building Pace setting (and BuildPaceSystem runs the build step between the city's own turns).
    ///  * Construction. Building.updateBuild progress from each builder is multiplied by Construction Speed.
    ///
    /// All patches are prefixes/postfixes that let the original run, so other mods' patches on the same methods
    /// (e.g. Fantasy Realms' build-order gate) keep working.
    /// </summary>
    public static class Density
    {
        /// <summary>True when no real city building stands in the gap ring around the footprint.</summary>
        public static bool HasRoom(WorldTile pTile, BuildingAsset pAsset)
        {
            BuildingFundament f = pAsset.fundament;
            if (f == null || pTile == null) return true;
            int x0 = pTile.x - f.left, x1 = pTile.x + f.right;
            int y0 = pTile.y - f.bottom, y1 = pTile.y + f.top;
            int gx = GkConfig.GapX, gy = GkConfig.GapY;
            for (int x = x0 - gx; x <= x1 + gx; x++)
            {
                for (int y = y0 - gy; y <= y1 + gy; y++)
                {
                    if (x >= x0 && x <= x1 && y >= y0 && y <= y1) continue;
                    WorldTile t = Gk.Tile(x, y);
                    if (t == null) continue;
                    Building b = t.building;
                    if (b == null || b.asset == null || !b.asset.city_building || DecorLibrary.IsDecor(b.asset)) continue;
                    if (b.isUsable()) return false;
                }
            }
            return true;
        }

        public static bool Active { get { return Main.Ready && GkConfig.Density > 0; } }
    }

    [HarmonyPatch(typeof(BuildingManager), "canBuildFrom")]
    internal static class CanBuildFromPatch
    {
        private static void Prefix(BuildingAsset pNewBuildingAsset, City pCity, BuildPlacingType pType, out bool __state)
        {
            __state = false;
            if (pCity == null || pNewBuildingAsset == null || pType != BuildPlacingType.New) return;
            if (!pNewBuildingAsset.check_for_close_building || !pNewBuildingAsset.city_building || !Density.Active) return;
            pNewBuildingAsset.check_for_close_building = false;   // restored in the finalizer
            __state = true;
        }

        private static void Postfix(WorldTile pTile, BuildingAsset pNewBuildingAsset, ref bool __result, bool __state)
        {
            if (__state && __result) __result = Density.HasRoom(pTile, pNewBuildingAsset);
        }

        private static Exception Finalizer(BuildingAsset pNewBuildingAsset, bool __state, Exception __exception)
        {
            if (__state && pNewBuildingAsset != null) pNewBuildingAsset.check_for_close_building = true;
            return __exception;
        }
    }

    /// <summary>Vanilla's own spacing check (used at City Density 0) must not treat street decorations as neighbours.</summary>
    [HarmonyPatch(typeof(BuildingManager), "isBuildingNearby")]
    internal static class DecorIsNotANeighbourPatch
    {
        private static void Postfix(WorldTile pTile, ref bool __result)
        {
            if (__result && pTile != null && pTile.building != null && DecorLibrary.IsDecor(pTile.building.asset)) __result = false;
        }
    }

    [HarmonyPatch(typeof(City), "recalculateMaxHouses")]
    internal static class MaxHousesPatch
    {
        private static void Postfix(City __instance)
        {
            if (!Main.Ready || __instance == null || __instance.status == null) return;
            int max = __instance.status.houses_max;
            if (max <= 0 || max >= 9999) return;
            float factor = GkConfig.HousingUsed;
            if (factor <= 1f) return;
            __instance.status.houses_max = (int)Math.Round(max * factor);
        }
    }

    [HarmonyPatch(typeof(CityBehBuild), "execute")]
    internal static class BuildTimerPatch
    {
        private static void Postfix(City pCity)
        {
            if (!Main.Ready || pCity == null) return;
            // execute sets the timer to exactly 5 after a build step; anything else means it did not build
            if (pCity.timer_build != 5f) return;
            pCity.timer_build = 5f / GkConfig.BuildPaceUsed;
        }
    }

    [HarmonyPatch(typeof(Building), "updateBuild")]
    internal static class ConstructionSpeedPatch
    {
        private static void Prefix(Building __instance, ref int pProgress)
        {
            if (!Main.Ready || pProgress <= 0 || __instance == null || __instance.asset == null || !__instance.asset.city_building) return;
            pProgress = (int)Math.Ceiling(pProgress * GkConfig.ConstructionUsed);
        }
    }

    /// <summary>
    /// The city's build step is one task in its job cycle, so it can come round less often than its timer allows.
    /// When Building Pace is above 100%, this runs the vanilla step (CityBehBuild.execute, with all its checks:
    /// danger, capture, fire, one construction at a time, resources) for cities whose timer has run out.
    /// </summary>
    public sealed class BuildPaceSystem : IGkSystem
    {
        private readonly CityBehBuild _build = new CityBehBuild();

        public string Id { get { return "build_pace"; } }
        public float Interval { get { return 0.5f; } }   // v2.5: towns look for their next building twice as often
        public bool Enabled { get { return true; } }
        public void OnWorldReset() { }

        public void Tick()
        {
            var cities = World.world.cities.list;
            for (int i = cities.Count - 1; i >= 0; i--)
            {
                City city = cities[i];
                if (!Gk.IsAlive(city) || city.timer_build > 0f || city.under_construction_building != null) continue;
                try { _build.execute(city); }
                catch (Exception e) { GkLog.Throttled("build pace", e); }
            }
        }
    }
}
