using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// A system that runs on world time. Intervals are in world seconds (5 s = 1 month, 60 s = 1 year),
    /// so they pause with the game and scale with the game's speed setting.
    /// </summary>
    public interface IWorldSystem
    {
        string Id { get; }
        float Interval { get; }
        bool Enabled { get; }
        void Tick();
        void OnWorldReset();
    }

    /// <summary>A system that wants to visit every living citizen once per pass.</summary>
    public interface IUnitVisitor
    {
        bool Enabled { get; }
        void BeginPass();
        void Visit(Actor pActor);
        void EndPass();
    }

    /// <summary>
    /// Central scheduler. One MonoBehaviour drives everything:
    ///  * world systems run when their interval elapses (city/kingdom level work, cheap);
    ///  * unit visitors share one incremental pass over the unit list, processed in slices under a
    ///    per-frame time budget, so large worlds never get a frame spike from this mod.
    /// </summary>
    public sealed class Scheduler : MonoBehaviour
    {
        private const double FrameBudgetMs = 1.5;
        private const int SliceLimit = 400;
        /// <summary>Minimum world seconds between two unit passes.</summary>
        private const float UnitPassInterval = 6f;

        private static Scheduler _instance;
        private static readonly List<IWorldSystem> _systems = new List<IWorldSystem>();
        private static readonly Dictionary<IWorldSystem, double> _due = new Dictionary<IWorldSystem, double>();
        private static readonly List<IUnitVisitor> _visitors = new List<IUnitVisitor>();

        private static readonly List<Actor> _pass = new List<Actor>();
        private static readonly List<IUnitVisitor> _activeVisitors = new List<IUnitVisitor>();
        private static int _cursor;
        private static double _nextPass;
        private static MapStats _worldIdentity;
        private static readonly Stopwatch _watch = new Stopwatch();

        public static int PassSize { get { return _pass.Count; } }
        public static double LastPassMs { get; private set; }

        public static void Install()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("MedievalFantasy_Scheduler");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<Scheduler>();
        }

        public static void Register(IWorldSystem pSystem)
        {
            if (pSystem == null || _systems.Contains(pSystem)) return;
            _systems.Add(pSystem);
        }

        public static void Register(IUnitVisitor pVisitor)
        {
            if (pVisitor == null || _visitors.Contains(pVisitor)) return;
            _visitors.Add(pVisitor);
        }

        /// <summary>Called when a world is cleared or a different world is loaded.</summary>
        public static void ResetWorld()
        {
            _pass.Clear();
            _activeVisitors.Clear();
            _cursor = 0;
            _nextPass = 0;
            _due.Clear();
            _worldIdentity = null;
            Chronicle.Clear();
            MythosRealms.MythosRuntime.Reset();
            foreach (IWorldSystem system in _systems)
            {
                try { system.OnWorldReset(); }
                catch (Exception e) { MfeLog.Throttled("reset " + system.Id, e); }
            }
        }

        private void Update()
        {
            if (!Mfe.WorldReady) return;
            MapStats stats = World.world.map_stats;
            if (_worldIdentity != stats)
            {
                ResetWorld();
                _worldIdentity = stats;
                WorldHooks.OnWorldReady();
            }

            double now = stats.world_time;
            RunSystems(now);
            RunUnitPass(now);
        }

        private static void RunSystems(double pNow)
        {
            for (int i = 0; i < _systems.Count; i++)
            {
                IWorldSystem system = _systems[i];
                double due;
                if (!_due.TryGetValue(system, out due))
                {
                    // Stagger first runs so all systems don't fire on the same frame.
                    _due[system] = pNow + system.Interval * (0.25 + 0.75 * Mfe.Rand());
                    continue;
                }
                if (pNow < due) continue;
                // If the clock jumped backwards (new world, time travel) re-arm instead of firing.
                if (due - pNow > system.Interval * 4) { _due[system] = pNow + system.Interval; continue; }
                _due[system] = pNow + system.Interval;
                if (!system.Enabled) continue;
                try { system.Tick(); }
                catch (Exception e) { MfeLog.Throttled("tick " + system.Id, e); }
            }
        }

        private static void RunUnitPass(double pNow)
        {
            if (_pass.Count == 0)
            {
                if (pNow < _nextPass) return;
                _nextPass = pNow + UnitPassInterval;
                _activeVisitors.Clear();
                foreach (IUnitVisitor visitor in _visitors)
                    if (visitor.Enabled) _activeVisitors.Add(visitor);
                if (_activeVisitors.Count == 0) return;
                List<Actor> units = World.world.units.getSimpleList();
                for (int i = 0; i < units.Count; i++)
                {
                    Actor actor = units[i];
                    if (Mfe.IsCitizen(actor)) _pass.Add(actor);
                }
                _cursor = 0;
                foreach (IUnitVisitor visitor in _activeVisitors)
                {
                    try { visitor.BeginPass(); }
                    catch (Exception e) { MfeLog.Throttled("begin pass", e); }
                }
                if (_pass.Count == 0) { FinishPass(); return; }
            }

            _watch.Reset();
            _watch.Start();
            int processed = 0;
            while (_cursor < _pass.Count && processed < SliceLimit)
            {
                Actor actor = _pass[_cursor++];
                processed++;
                if (!Mfe.IsCitizen(actor)) continue;
                for (int v = 0; v < _activeVisitors.Count; v++)
                {
                    try { _activeVisitors[v].Visit(actor); }
                    catch (Exception e) { MfeLog.Throttled("visit " + _activeVisitors[v].GetType().Name, e); }
                }
                if (_watch.Elapsed.TotalMilliseconds >= FrameBudgetMs) break;
            }
            _watch.Stop();
            LastPassMs = _watch.Elapsed.TotalMilliseconds;
            if (_cursor >= _pass.Count) FinishPass();
        }

        private static void FinishPass()
        {
            foreach (IUnitVisitor visitor in _activeVisitors)
            {
                try { visitor.EndPass(); }
                catch (Exception e) { MfeLog.Throttled("end pass", e); }
            }
            _pass.Clear();
            _activeVisitors.Clear();
            _cursor = 0;
        }

        /// <summary>Clearing the world invalidates every cached reference this mod holds.</summary>
        [HarmonyPatch(typeof(MapBox), "clearWorld")]
        internal static class ClearWorldPatch
        {
            private static void Prefix() { ResetWorld(); }
        }
    }
}
