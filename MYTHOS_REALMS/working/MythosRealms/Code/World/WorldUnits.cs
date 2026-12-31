using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>Small shared helpers for the world systems (cavalry, caravans, creatures, quests...).</summary>
    public static class WorldUnits
    {
        private static readonly List<Actor> _buffer = new List<Actor>();

        /// <summary>Living units whose asset id is one of this mod's creatures (fresh list each call).</summary>
        public static List<Actor> OfMonster(string pKey)
        {
            string id = MonsterLibrary.Prefix + pKey;
            List<Actor> list = new List<Actor>();
            foreach (Actor a in World.world.units.getSimpleList())
                if (Mfe.IsAlive(a) && a.asset != null && a.asset.id == id) list.Add(a);
            return list;
        }

        /// <summary>Living units matching a test (shared buffer: copy it if you keep it).</summary>
        public static List<Actor> Where(Func<Actor, bool> pTest)
        {
            _buffer.Clear();
            foreach (Actor a in World.world.units.getSimpleList())
                if (Mfe.IsAlive(a) && pTest(a)) _buffer.Add(a);
            return _buffer;
        }

        public static Actor Spawn(string pKey, WorldTile pTile)
        {
            if (pTile == null || AssetManager.actor_library.get(MonsterLibrary.Prefix + pKey) == null) return null;
            Actor a = World.world.units.spawnNewUnit(MonsterLibrary.Prefix + pKey, pTile, false, true, 0f, null, false, true);
            return Mfe.IsAlive(a) ? a : null;
        }

        /// <summary>A random tile matching a test, tried a limited number of times.</summary>
        public static WorldTile FindTile(Func<WorldTile, bool> pTest, int pTries = 60)
        {
            for (int i = 0; i < pTries; i++)
            {
                WorldTile t = Mfe.RandomTile();
                if (t != null && t.Type != null && pTest(t)) return t;
            }
            return null;
        }

        /// <summary>A land tile next to the sea, near a city (where pirates land).</summary>
        public static WorldTile Shore(WorldTile pNear, int pRadius)
        {
            for (int i = 0; i < 80; i++)
            {
                WorldTile t = Mfe.Tile(pNear.x + Mfe.Rand(-pRadius, pRadius + 1), pNear.y + Mfe.Rand(-pRadius, pRadius + 1));
                if (t == null || t.Type == null || t.Type.liquid) continue;
                for (int d = 0; d < 4; d++)
                {
                    WorldTile n = Mfe.Tile(t.x + (d == 0 ? 1 : d == 1 ? -1 : 0), t.y + (d == 2 ? 1 : d == 3 ? -1 : 0));
                    if (n != null && n.Type != null && n.Type.ocean) return t;
                }
            }
            return null;
        }

        public static City NearestEnemyCity(Kingdom pKingdom, WorldTile pFrom, float pMax)
        {
            City best = null;
            float bestDist = pMax;
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c) || c.kingdom == null || !pKingdom.isEnemy(c.kingdom)) continue;
                WorldTile t = c.getTile(false);
                if (t == null || !t.isSameIsland(pFrom)) continue;
                float d = Mfe.Distance(t, pFrom);
                if (d < bestDist) { best = c; bestDist = d; }
            }
            return best;
        }

        public static City CityById(long pId)
        {
            foreach (City c in World.world.cities.list) if (Mfe.IsAlive(c) && c.data.id == pId) return c;
            return null;
        }

        /// <summary>Remove a unit quietly (dismantled engines, caravans that arrived).</summary>
        public static void Remove(Actor pActor)
        {
            if (Mfe.IsAlive(pActor)) pActor.die(true, AttackType.Other, false, false);
        }
    }
}
