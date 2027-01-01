using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Outer Gods cannot be permanently killed. The safe fallback is a
    /// delayed respawn at the same tile because a verified revive API is not
    /// available in every 0.51.x build.</summary>
    public static class OuterGodManager
    {
        private static readonly Dictionary<string, float> Pending = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> X = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> Y = new Dictionary<string, int>();

        public static void Reset()
        {
            Pending.Clear();
            X.Clear();
            Y.Clear();
        }

        public static Dictionary<string, float> GetPending()
        {
            return new Dictionary<string, float>(Pending);
        }

        public static Dictionary<string, int> GetX()
        {
            return new Dictionary<string, int>(X);
        }

        public static Dictionary<string, int> GetY()
        {
            return new Dictionary<string, int>(Y);
        }

        public static void SetPending(Dictionary<string, float> pending,
            Dictionary<string, int> x, Dictionary<string, int> y)
        {
            Pending.Clear();
            X.Clear();
            Y.Clear();
            if (pending == null) return;
            foreach (KeyValuePair<string, float> pair in pending)
            {
                Pending[pair.Key] = pair.Value;
                if (x != null && x.ContainsKey(pair.Key)) X[pair.Key] = x[pair.Key];
                if (y != null && y.ContainsKey(pair.Key)) Y[pair.Key] = y[pair.Key];
            }
        }

        public static void Initialize()
        {
            Main.LogInfo("OuterGodManager initialized. Azathoth, Cthulhu, and Nyarlathotep are beyond death.");
        }

        public static void OnDeath(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null) return;
            if (deity.GodRank != "outer_god") return;
            Pending[deity.DeityId] = UnityEngine.Time.unscaledTime + 60f;
            X[deity.DeityId] = actor.current_tile != null ? actor.current_tile.pos.x : 0;
            Y[deity.DeityId] = actor.current_tile != null ? actor.current_tile.pos.y : 0;
            Main.LogInfo("Outer God awakened: " + deity.DisplayName + ". The world trembles.");
        }

        public static void Tick(float dt)
        {
            if (Pending.Count == 0 || World.world == null) return;
            List<string> ready = null;
            foreach (KeyValuePair<string, float> pair in Pending)
            {
                if (UnityEngine.Time.unscaledTime >= pair.Value)
                {
                    if (ready == null) ready = new List<string>();
                    ready.Add(pair.Key);
                }
            }
            if (ready == null) return;
            for (int i = 0; i < ready.Count; i++)
            {
                string id = ready[i];
                Pending.Remove(id);
                int x, y;
                X.TryGetValue(id, out x);
                Y.TryGetValue(id, out y);
                WorldTile tile = World.world.GetTile(x, y);
                if (tile != null)
                {
                    DivineSummoner.Summon(id, tile);
                    Main.LogInfo("Outer God returned: " + id);
                }
            }
        }
    }
}
