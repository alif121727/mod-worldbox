using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Mounted cavalry. A city with a Knight Academy or a Military Camp raises riders of its race (paid in gold):
    /// knights on war horses, elven unicorn riders, orc wolf riders, dwarven goat riders, and Blood Knight nightmares. Riders belong to the kingdom: in peace they patrol around their home city, at war they
    /// charge the nearest enemy city. Home city: unit data "mfe_cav_home".
    /// </summary>
    public sealed class CavalrySystem : IWorldSystem
    {
        public const string KeyHome = "mfe_cav_home";
        private const int Cost = 25;

        public string Id { get { return "cavalry"; } }
        public float Interval { get { return 8f; } }
        public bool Enabled { get { return MfeConfig.Cavalry; } }

        private readonly Dictionary<long, int> _count = new Dictionary<long, int>();
        private readonly List<Actor> _riders = new List<Actor>();
        private int _tick;

        public void OnWorldReset() { _count.Clear(); _riders.Clear(); }

        public static bool IsRider(Actor pActor)
        {
            return pActor != null && pActor.asset != null && pActor.asset.id.StartsWith(MonsterLibrary.Prefix + "cav_");
        }

        public static MonsterDef DefFor(string pSpecies)
        {
            foreach (MonsterDef d in MonsterLibrary.OfKind("cavalry")) if (d.Race == pSpecies) return d;
            return null;
        }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _tick++;
            _riders.Clear();
            _count.Clear();
            _riders.AddRange(WorldUnits.Where(IsRider));
            foreach (Actor r in _riders)
            {
                long home;
                r.data.get(KeyHome, out home, -1L);
                if (home >= 0) { int n; _count.TryGetValue(home, out n); _count[home] = n + 1; }
                try { Steer(r, home); } catch (Exception e) { MfeLog.Throttled("cavalry steer", e); }
            }
            if (_tick % 3 == 0)
            {
                try { Raise(); } catch (Exception e) { MfeLog.Throttled("cavalry raise", e); }
            }
        }

        private static void Steer(Actor pRider, long pHome)
        {
            if (pRider.kingdom == null || !pRider.kingdom.isCiv() || pRider.isFighting() || pRider.current_tile == null) return;
            City enemy = pRider.kingdom.hasEnemies() ? WorldUnits.NearestEnemyCity(pRider.kingdom, pRider.current_tile, 160f) : null;
            if (enemy != null)
            {
                if (!pRider.is_moving) pRider.goTo(enemy.getTile(false));
                return;
            }
            City home = pHome >= 0 ? WorldUnits.CityById(pHome) : null;
            if (home == null || home.kingdom != pRider.kingdom) return;
            WorldTile c = home.getTile(false);
            if (c == null || pRider.is_moving) return;
            if (Mfe.Distance(c, pRider.current_tile) > 12f || Mfe.Chance(0.3f))
            {
                WorldTile patrol = Mfe.Tile(c.x + Mfe.Rand(-10, 11), c.y + Mfe.Rand(-10, 11));
                if (patrol != null && patrol.Type != null && !patrol.Type.liquid && patrol.isSameIsland(c)) pRider.goTo(patrol);
            }
        }

        private void Raise()
        {
            foreach (City city in World.world.cities.list)
            {
                if (!Mfe.IsAlive(city) || city.kingdom == null || !city.kingdom.isCiv()) continue;
                int academies = FantasyBuildings.Count(city, FantasyBuildings.KnightAcademy);
                int camps = FantasyBuildings.Count(city, FantasyBuildings.MilitaryCamp);
                if (academies + camps == 0) continue;
                MonsterDef def = DefFor(city.getSpecies());
                if (def == null) continue;
                int cap = Math.Min(6, academies * 2 + camps + city.getPopulationPeople() / 60);
                int have;
                _count.TryGetValue(city.data.id, out have);
                if (have >= cap || !Mfe.Chance(0.2f * MfeConfig.CitySpeed) || !Ledger.Has(city, Goods.Gold, Cost)) continue;
                Actor rider = WorldUnits.Spawn(def.Key, city.getTile(false));
                if (rider == null) continue;
                Ledger.Take(city, Goods.Gold, Cost);
                Enlist(rider, city);
                _count[city.data.id] = have + 1;
                if (have == 0) Chronicle.Add(Mfe.Name(city) + " raised its first " + def.Name.ToLower() + "s");
            }
        }

        private static void Enlist(Actor pRider, City pCity)
        {
            pRider.setKingdom(pCity.kingdom);
            pRider.data.set(KeyHome, pCity.data.id);
        }

        /// <summary>Spawn menu: riders join the kingdom of the city clicked on (wild elsewhere).</summary>
        public static int SpawnFor(SpawnContext pCtx, MonsterDef pDef)
        {
            City city = pCtx.City ?? (pCtx.Tile != null && pCtx.Tile.zone != null ? pCtx.Tile.zone.city : null);
            int made = 0;
            for (int i = 0; i < Math.Max(1, pCtx.Amount); i++)
            {
                WorldTile t = Mfe.Tile(pCtx.Tile.x + Mfe.Rand(-2, 3), pCtx.Tile.y + Mfe.Rand(-2, 3)) ?? pCtx.Tile;
                if (t.Type == null || t.Type.liquid) t = pCtx.Tile;
                Actor rider = WorldUnits.Spawn(pDef.Key, t);
                if (rider == null) continue;
                if (Mfe.IsAlive(city) && city.kingdom != null) Enlist(rider, city);
                made++;
            }
            pCtx.Result = made > 0 ? "Spawned " + made + " x " + pDef.Name + (Mfe.IsAlive(city) ? " for " + Mfe.Name(city) : "") : "Could not spawn here (click on land).";
            return made;
        }
    }
}
