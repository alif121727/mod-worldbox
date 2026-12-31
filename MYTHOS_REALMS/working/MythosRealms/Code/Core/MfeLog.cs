using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Logging wrapper. Goes through NeoModLoader's logger (which writes to the game's Player.log and
    /// NML's console) and rate-limits repeated warnings so a broken edge case cannot flood the log.
    /// </summary>
    public static class MfeLog
    {
        private static readonly Dictionary<string, float> _lastWarn = new Dictionary<string, float>();
        private const float WarnCooldown = 30f;

        public static void Info(string pMessage)
        {
            try { Main.LogInfo(pMessage); }
            catch { Debug.Log("[MedievalFantasy] " + pMessage); }
        }

        public static void Warn(string pMessage)
        {
            try { Main.LogWarning(pMessage); }
            catch { Debug.LogWarning("[MedievalFantasy] " + pMessage); }
        }

        public static void Error(string pMessage)
        {
            try { Main.LogError(pMessage); }
            catch { Debug.LogError("[MedievalFantasy] " + pMessage); }
        }

        /// <summary>Log an exception from a system tick at most once per <see cref="WarnCooldown"/> seconds per key.</summary>
        public static void Throttled(string pKey, Exception pException)
        {
            float now = Time.unscaledTime;
            float last;
            if (_lastWarn.TryGetValue(pKey, out last) && now - last < WarnCooldown) return;
            _lastWarn[pKey] = now;
            Warn(pKey + ": " + pException);
        }
    }
}
