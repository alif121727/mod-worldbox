using System;
using System.Reflection;
using HarmonyLib;

namespace GrandKingdoms
{
    /// <summary>
    /// Working together with Fantasy Realms (GUID algapriahmed7.MedievalFantasyExpansion).
    ///
    /// Nothing here is required: Grand Kingdoms only uses vanilla hooks, and G&amp;C's own patches (build-order gate,
    /// guild-hall upgrades, racial roads) keep working because this mod never replaces a vanilla method, it only adds
    /// prefixes/postfixes that let the original run. What it adds when G&amp;C is present:
    ///  * Load order: mod.json lists G&amp;C as an optional dependency, so the Blood Knight Order
    ///    architectures already exist when this mod registers its build orders, and get their own building styles.
    ///  * G&amp;C places guild statues, dungeon lairs, bounty flags and spawn-menu buildings through
    ///    Spawner.ClearFootprint, which refuses tiles holding other mods' city buildings. Street decorations are
    ///    meant to make way, so a prefix clears them from the footprint first.
    ///  * Plazas are paved with MapAction.createRoadTile, which G&amp;C turns into each race's own road.
    /// </summary>
    public static class Compat
    {
        public const string GuildsAndCastlesGuid = "algapriahmed7.MedievalFantasyExpansion";
        public static bool GuildsAndCastles { get; private set; }
        private static Type _spawner;

        public static void Detect()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type;
                try { type = assembly.GetType("MedievalFantasy.Spawner", false); }
                catch { continue; }
                if (type == null) continue;
                _spawner = type;
                GuildsAndCastles = true;
                break;
            }
        }

        public static void Patch(Harmony pHarmony)
        {
            if (_spawner == null) return;
            try
            {
                MethodInfo target = AccessTools.Method(_spawner, "ClearFootprint", new[] { typeof(BuildingAsset), typeof(WorldTile) });
                if (target == null) { GkLog.Warn("Fantasy Realms: Spawner.ClearFootprint not found, decorations may block its spawns"); return; }
                pHarmony.Patch(target, prefix: new HarmonyMethod(typeof(Compat), nameof(ClearDecorPrefix)));
                GkLog.Info("Fantasy Realms: spawns clear street decorations");
            }
            catch (Exception e)
            {
                GkLog.Warn("Fantasy Realms compatibility patch failed: " + e.Message);
            }
        }

        private static void ClearDecorPrefix(BuildingAsset pAsset, WorldTile pTile)
        {
            if (pAsset == null || pTile == null) return;
            BuildingFundament f = pAsset.fundament;
            int left = f != null ? f.left : 1, right = f != null ? f.right : 1, top = f != null ? f.top : 1, bottom = f != null ? f.bottom : 0;
            for (int x = pTile.x - left; x <= pTile.x + right; x++)
            {
                for (int y = pTile.y - bottom; y <= pTile.y + top; y++)
                {
                    WorldTile t = Gk.Tile(x, y);
                    Building b = t != null ? t.building : null;
                    if (b != null && DecorLibrary.IsDecor(b.asset)) DecorSystem.Remove(b);
                }
            }
        }
    }
}
