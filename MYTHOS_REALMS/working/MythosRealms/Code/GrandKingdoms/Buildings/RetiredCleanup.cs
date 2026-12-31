using System;
using System.Collections.Generic;

namespace GrandKingdoms
{
    /// <summary>
    /// Takes down buildings this mod no longer places, once, after a world loads:
    ///   * the town clock towers (Bell Tower, "gk_bell_tower", every style) - retired in 1.2.2;
    ///   * the street lamp posts ("gk_decor_lamp_post", every style) - retired in 1.2.2.
    /// It also thins out the kingdom banner poles ("gk_decor_banner_pole") that cities placed before 1.2.3: they are
    /// capped at one plus one per 30 city buildings now, so a town keeps a couple of flags instead of a forest of them.
    ///
    /// Their assets stay registered (so worlds saved with them load without unknown-building errors) but nothing
    /// builds them any more: the Bell Tower has no build order (<see cref="GkBuildingDef.Placed"/>) and the lamp post
    /// is marked <see cref="DecorDef.Retired"/>. This system removes the ones already standing, like WallCleanup does
    /// for the 1.0 city walls. Everything else on the map is left alone.
    /// </summary>
    public sealed class RetiredCleanup : IGkSystem
    {
        private static readonly string[] RetiredIds = { "gk_bell_tower", "gk_decor_lamp_post" };
        private const string BannerPoleId = "gk_decor_banner_pole";

        public string Id { get { return "retired_cleanup"; } }
        public float Interval { get { return 2f; } }
        public bool Enabled { get { return !_done; } }

        private bool _done;
        private readonly List<Building> _found = new List<Building>();

        public void OnWorldReset() { _done = false; _found.Clear(); }

        public void Tick()
        {
            _done = true;
            RemoveRetired();
            try { TrimBannerPoles(); }
            catch (Exception e) { GkLog.Throttled("trim banner poles", e); }
        }

        private void RemoveRetired()
        {
            _found.Clear();
            List<Building> buildings = World.world.buildings.getSimpleList();
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || b.asset == null || !b.isAlive() || b.isRemoved()) continue;
                if (Retired(b.asset.id)) _found.Add(b);
            }
            if (_found.Count == 0) return;
            int removed = 0;
            foreach (Building b in _found)
            {
                try { b.startRemove(); removed++; }
                catch (Exception e) { GkLog.Throttled("remove retired building", e); }
            }
            if (removed > 0) GkLog.Info("retired clock towers and lamp posts removed: " + removed);
        }

        /// <summary>Leave each city a couple of kingdom flags instead of the rows of banner poles older worlds grew.</summary>
        private static void TrimBannerPoles()
        {
            int trimmed = 0;
            List<City> cities = World.world.cities.list;
            for (int c = 0; c < cities.Count; c++)
            {
                City city = cities[c];
                if (!Gk.IsAlive(city) || city.buildings == null) continue;
                int keep = 1 + city.buildings.Count / 30;
                List<Building> poles = new List<Building>();
                foreach (Building b in city.buildings)
                {
                    if (b == null || b.asset == null || !b.isAlive() || b.isRemoved()) continue;
                    if (b.asset.id.StartsWith(BannerPoleId, StringComparison.Ordinal)) poles.Add(b);
                }
                for (int i = keep; i < poles.Count; i++)
                {
                    try { poles[i].startRemove(); trimmed++; }
                    catch (Exception e) { GkLog.Throttled("remove banner pole", e); }
                }
            }
            if (trimmed > 0) GkLog.Info("surplus banner poles removed: " + trimmed);
        }

        private static bool Retired(string pAssetId)
        {
            if (string.IsNullOrEmpty(pAssetId)) return false;
            for (int i = 0; i < RetiredIds.Length; i++)
                if (pAssetId.StartsWith(RetiredIds[i], StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
