using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>A system that runs on world time (5 world seconds = 1 month), so it pauses and speeds up with the game.</summary>
    public interface IGkSystem
    {
        string Id { get; }
        float Interval { get; }
        bool Enabled { get; }
        void Tick();
        void OnWorldReset();
    }

    /// <summary>One MonoBehaviour drives every system when its interval has elapsed.</summary>
    public sealed class Ticker : MonoBehaviour
    {
        private static Ticker _instance;
        private static readonly List<IGkSystem> _systems = new List<IGkSystem>();
        private static readonly Dictionary<IGkSystem, double> _due = new Dictionary<IGkSystem, double>();
        private static MapStats _world;

        public static void Install()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("GrandKingdoms_Ticker");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<Ticker>();
        }

        public static void Register(IGkSystem pSystem)
        {
            if (pSystem != null && !_systems.Contains(pSystem)) _systems.Add(pSystem);
        }

        private void Update()
        {
            if (!Main.Ready || !Gk.WorldReady) return;
            MapStats stats = World.world.map_stats;
            if (_world != stats)
            {
                _world = stats;
                _due.Clear();
                foreach (IGkSystem system in _systems)
                {
                    try { system.OnWorldReset(); }
                    catch (Exception e) { GkLog.Throttled("reset " + system.Id, e); }
                }
            }
            double now = stats.world_time;
            for (int i = 0; i < _systems.Count; i++)
            {
                IGkSystem system = _systems[i];
                double due;
                if (!_due.TryGetValue(system, out due))
                {
                    _due[system] = now + system.Interval * (0.3 + 0.7 * Gk.Rand());
                    continue;
                }
                if (now < due) continue;
                _due[system] = now + system.Interval;
                if (!system.Enabled) continue;
                try { system.Tick(); }
                catch (Exception e) { GkLog.Throttled("system " + system.Id, e); }
            }
        }
    }
}
