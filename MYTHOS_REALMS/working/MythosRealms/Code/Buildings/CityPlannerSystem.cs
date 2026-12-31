using System;
using System.Collections.Generic;
using ai.behaviours;

namespace MedievalFantasy
{
    /// <summary>
    /// Kingdoms invest in medieval-fantasy buildings on purpose instead of only when a random vanilla build order
    /// happens to pick one. Every few seconds an idle city (nothing under construction, not in danger, enough homes)
    /// may start one fantasy building it is allowed to have (<see cref="FantasyBuildings.CanBuild"/>), using the
    /// game's own placement and paying the normal cost. Preference:
    ///   the hall of a guild the city has founded but not yet housed  (strongest)
    ///   town, military and defence buildings
    ///   farmsteads (weakest: there are many crops, and vanilla farms already feed the city)
    /// </summary>
    public sealed class CityPlannerSystem : IWorldSystem
    {
        public string Id { get { return "city_planner"; } }
        public float Interval { get { return 3f; } }   // v1.0: towns plan more often
        public bool Enabled { get { return MfeConfig.Buildings; } }

        public static int Started { get; private set; }

        private readonly List<City> _cities = new List<City>();
        private readonly List<FantasyBuildingDef> _pool = new List<FantasyBuildingDef>();

        public void OnWorldReset() { }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            float chance = Math.Min(1f, 0.6f * MfeConfig.BuildingFrequency);
            foreach (City city in _cities)
            {
                try
                {
                    if (!Mfe.IsAlive(city) || city.getPopulationPeople() < 8) continue;
                    if (city.under_construction_building != null || city.isInDanger() || city.isGettingCaptured()) continue;
                    // Homes come first - except that a founded guild without its hall gets its plot even in a full
                    // town (GuildHallSystem can also buy a block out when there is really no room).
                    // (a full town still raises one now and then: its people want more than homes)
                    if (city.status != null && city.status.housing_free <= 0 && !NeedsHall(city) && !Mfe.Chance(0.5f)) continue;
                    if (!Mfe.Chance(chance)) continue;
                    FantasyBuildingDef def = Choose(city);
                    if (def == null) continue;
                    BuildingAsset asset = AssetManager.buildings.get(FantasyBuildings.AssetFor(def, city));
                    if (asset == null || !city.hasEnoughResourcesFor(asset.cost)) continue;
                    Building built = CityBehBuild.tryToBuild(city, asset);
                    if (built == null) continue;
                    Started++;
                    if (def.Category != BuildingCategory.Farm)
                        Chronicle.Add(Mfe.Name(city) + " began building " + Mfe.A(def.Name));
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("city planner", e);
                }
            }
        }

        /// <summary>A founded guild in this city that has no hall yet.</summary>
        private static bool NeedsHall(City pCity)
        {
            foreach (GuildDef def in GuildLibrary.All)
            {
                if (def.Building == null) continue;
                if (GuildSystem.Level(pCity, def.Id) <= 0) continue;
                if (FantasyBuildings.Count(pCity, def.Building) > 0) continue;
                return true;
            }
            return false;
        }

        private FantasyBuildingDef Choose(City pCity)
        {
            _pool.Clear();
            foreach (FantasyBuildingDef def in FantasyBuildings.All)
            {
                if (!FantasyBuildings.CanBuild(def, pCity)) continue;
                int have = pCity.countBuildingsType(def.Type, false);
                int weight;
                switch (def.Category)
                {
                    case BuildingCategory.Guild: weight = have == 0 ? 8 : 2; break;
                    case BuildingCategory.Military:
                    case BuildingCategory.Defense: weight = have == 0 ? 4 : 2; break;
                    case BuildingCategory.Farm: weight = 1; break;
                    case BuildingCategory.Mine: weight = have == 0 ? 20 : 4; break;   // kingdoms want their mines early
                    default: weight = have == 0 ? 4 : 1; break;
                }
                for (int i = 0; i < weight; i++) _pool.Add(def);
            }
            return _pool.Count > 0 ? Mfe.Pick(_pool) : null;
        }
    }
}
