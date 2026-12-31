using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Shared constants and small helpers used by every system.
    /// All custom save data written by this mod uses the "mfe_" prefix so it is easy to recognise
    /// (and harmless if the mod is removed: the game simply ignores unknown custom keys).
    /// </summary>
    public static class Mfe
    {
        public const string Prefix = "mfe_";
        public const string HarmonyId = "algapriahmed7.medievalfantasy";

        /// <summary>Game seconds per in-game month. WorldBox advances one month every 5 world seconds.</summary>
        public const float SecondsPerMonth = 5f;
        public const float SecondsPerYear = 60f;

        private static readonly System.Random _rng = new System.Random();

        public static float Rand() { return (float)_rng.NextDouble(); }
        public static int Rand(int pMinInclusive, int pMaxExclusive) { return _rng.Next(pMinInclusive, pMaxExclusive); }
        public static bool Chance(float pChance) { return pChance > 0f && _rng.NextDouble() < pChance; }

        public static T Pick<T>(IList<T> pList)
        {
            if (pList == null || pList.Count == 0) return default(T);
            return pList[_rng.Next(pList.Count)];
        }

        public static float Clamp(float pValue, float pMin, float pMax)
        {
            return pValue < pMin ? pMin : (pValue > pMax ? pMax : pValue);
        }

        public static int Clamp(int pValue, int pMin, int pMax)
        {
            return pValue < pMin ? pMin : (pValue > pMax ? pMax : pValue);
        }

        /// <summary>Current world time in seconds, or -1 when no world is loaded.</summary>
        public static double Now
        {
            get
            {
                MapBox world = World.world;
                if (world == null || world.map_stats == null) return -1;
                return world.map_stats.world_time;
            }
        }

        public static int CurrentYear
        {
            get
            {
                double now = Now;
                return now < 0 ? 0 : (int)(now / SecondsPerYear);
            }
        }

        public static bool WorldReady
        {
            get
            {
                MapBox world = World.world;
                return world != null && world.map_stats != null && world.units != null && world.cities != null
                       && world.kingdoms != null && world.tiles_list != null && world.tiles_list.Length > 0;
            }
        }

        public static bool IsAlive(Actor pActor)
        {
            return pActor != null && pActor.data != null && pActor.isAlive();
        }

        public static bool IsCitizen(Actor pActor)
        {
            return IsAlive(pActor) && pActor.isSapient() && pActor.hasCity() && pActor.city != null;
        }

        public static bool IsAlive(City pCity)
        {
            return pCity != null && pCity.data != null && pCity.isAlive();
        }

        public static bool IsAlive(Kingdom pKingdom)
        {
            return pKingdom != null && pKingdom.data != null && pKingdom.isAlive() && pKingdom.isCiv();
        }

        public static WorldTile Tile(int pX, int pY)
        {
            MapBox world = World.world;
            if (world == null) return null;
            if (pX < 0 || pY < 0 || pX >= MapBox.width || pY >= MapBox.height) return null;
            return world.GetTileSimple(pX, pY);
        }

        public static WorldTile RandomTile()
        {
            MapBox world = World.world;
            if (world == null || world.tiles_list == null || world.tiles_list.Length == 0) return null;
            return world.tiles_list[_rng.Next(world.tiles_list.Length)];
        }

        public static float Distance(WorldTile pA, WorldTile pB)
        {
            if (pA == null || pB == null) return float.MaxValue;
            float dx = pA.x - pB.x;
            float dy = pA.y - pB.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Record a notable event in the Chronicle window (Fantasy Realms tab). Nothing is shown on screen:
        /// the mod never puts pop-up text over the world.
        /// </summary>
        public static void Notify(string pText, string pColor = "#F3C25F")
        {
            if (string.IsNullOrEmpty(pText)) return;
            Chronicle.Add(pText);
        }

        /// <summary>"a" or "an" for a noun phrase ("an Abandoned Castle", "a Goblin Cave").</summary>
        public static string A(string pNoun)
        {
            if (string.IsNullOrEmpty(pNoun)) return "a";
            return "AEIOUaeiou".IndexOf(pNoun[0]) >= 0 ? "an " + pNoun : "a " + pNoun;
        }

        public static string Name(City pCity)
        {
            return pCity != null && pCity.data != null ? pCity.data.name : "?";
        }

        public static string Name(Kingdom pKingdom)
        {
            return pKingdom != null && pKingdom.data != null ? pKingdom.data.name : "?";
        }

        public static string Name(Actor pActor)
        {
            return pActor != null && pActor.data != null ? pActor.getName() : "?";
        }
    }
}
