using System;
using System.Collections.Generic;
using NeoModLoader.General;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>Shared constants and small helpers. Every asset id of this mod starts with "gk_".</summary>
    public static class Gk
    {
        public const string Prefix = "gk_";
        public const string HarmonyId = "algapriahmed7.grandkingdoms";

        private static readonly System.Random _rng = new System.Random();

        public static float Rand() { return (float)_rng.NextDouble(); }
        public static int Rand(int pMinInclusive, int pMaxExclusive) { return _rng.Next(pMinInclusive, pMaxExclusive); }
        public static bool Chance(float pChance) { return pChance > 0f && _rng.NextDouble() < pChance; }

        public static T Pick<T>(IList<T> pList)
        {
            if (pList == null || pList.Count == 0) return default(T);
            return pList[_rng.Next(pList.Count)];
        }

        public static bool WorldReady
        {
            get
            {
                MapBox world = World.world;
                return world != null && world.map_stats != null && world.cities != null && world.buildings != null
                       && world.tiles_list != null && world.tiles_list.Length > 0;
            }
        }

        public static bool IsAlive(City pCity)
        {
            return pCity != null && pCity.data != null && pCity.isAlive();
        }

        public static WorldTile Tile(int pX, int pY)
        {
            if (World.world == null || pX < 0 || pY < 0 || pX >= MapBox.width || pY >= MapBox.height) return null;
            return World.world.GetTileSimple(pX, pY);
        }

        public static string Camel(string pKey)
        {
            string result = string.Empty;
            foreach (string part in pKey.Split('_'))
                if (part.Length > 0) result += char.ToUpperInvariant(part[0]) + part.Substring(1);
            return result;
        }

        /// <summary>English display text; NML falls back to English for languages without a translation.</summary>
        public static void Text(string pKey, string pValue)
        {
            if (!string.IsNullOrEmpty(pKey) && pValue != null) LM.Add("en", pKey, pValue);
        }
    }

    /// <summary>Logging through NML (Player.log); repeated warnings from a tick are rate limited.</summary>
    public static class GkLog
    {
        private static readonly Dictionary<string, float> _last = new Dictionary<string, float>();

        public static void Info(string pMessage)
        {
            try { Main.LogInfo(pMessage); }
            catch { Debug.Log("[GrandKingdoms] " + pMessage); }
        }

        public static void Warn(string pMessage)
        {
            try { Main.LogWarning(pMessage); }
            catch { Debug.LogWarning("[GrandKingdoms] " + pMessage); }
        }

        public static void Error(string pMessage)
        {
            try { Main.LogError(pMessage); }
            catch { Debug.LogError("[GrandKingdoms] " + pMessage); }
        }

        public static void Throttled(string pKey, Exception pException)
        {
            float now = Time.unscaledTime;
            float last;
            if (_last.TryGetValue(pKey, out last) && now - last < 30f) return;
            _last[pKey] = now;
            Warn(pKey + ": " + pException);
        }
    }
}
