using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Chooses each city's farm types from the surrounding land (which farmsteads its builders want).
    /// The crops themselves are grown the vanilla way: farmers work fields around each farmstead, plant its crop and
    /// harvest it when ripe (see <see cref="FarmCrops"/>); there is no production without fields.
    /// City data: "mfe_farms" = comma separated farm ids.
    /// </summary>
    public sealed class FarmingSystem : IWorldSystem
    {
        public const string KeyFarms = "mfe_farms";

        public string Id { get { return "farming"; } }
        public float Interval { get { return 15f; } }
        public bool Enabled { get { return MfeConfig.Farming; } }

        private readonly List<City> _cities = new List<City>();
        private readonly Dictionary<string, string[]> _parseCache = new Dictionary<string, string[]>();

        public void OnWorldReset() { _cities.Clear(); _parseCache.Clear(); }

        public static IList<FarmDef> FarmsOf(City pCity)
        {
            List<FarmDef> result = new List<FarmDef>();
            if (!Mfe.IsAlive(pCity)) return result;
            string stored;
            pCity.data.get(KeyFarms, out stored, null);
            if (string.IsNullOrEmpty(stored)) return result;
            foreach (string id in stored.Split(','))
            {
                FarmDef def = FarmLibrary.Get(id);
                if (def != null) result.Add(def);
            }
            return result;
        }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city) || city.getPopulationPeople() < 3) continue;
                Farms(city);   // (re)choose the farm types this city wants to build
            }
        }

        /// <summary>How much of one crop or food a city stores before production stops (grows with the city).</summary>
        public static int StorageCap(City pCity)
        {
            return 20 + pCity.getPopulationPeople() / 4;
        }

        private string[] Farms(City pCity)
        {
            string stored;
            pCity.data.get(KeyFarms, out stored, null);
            int slots = CityTiers.FarmSlots(CityTiers.Of(pCity));
            string[] parsed = Parse(stored);
            // (Re)choose farms when the city has none or gained a slot.
            if (parsed.Length < slots && Mfe.Chance(parsed.Length == 0 ? 1f : 0.2f))
            {
                stored = Choose(pCity, parsed, slots);
                pCity.data.set(KeyFarms, stored);
                parsed = Parse(stored);
            }
            return parsed;
        }

        private string[] Parse(string pStored)
        {
            if (string.IsNullOrEmpty(pStored)) return new string[0];
            string[] parsed;
            if (!_parseCache.TryGetValue(pStored, out parsed))
            {
                parsed = pStored.Split(',');
                _parseCache[pStored] = parsed;
            }
            return parsed;
        }

        /// <summary>Pick the best-suited farms the city doesn't have yet.</summary>
        private static string Choose(City pCity, string[] pExisting, int pSlots)
        {
            List<string> chosen = new List<string>(pExisting);
            List<KeyValuePair<FarmDef, float>> scored = new List<KeyValuePair<FarmDef, float>>();
            foreach (FarmDef def in FarmLibrary.All)
            {
                if (chosen.Contains(def.Id)) continue;
                float score = Suitability(pCity, def) + Mfe.Rand() * 0.4f;
                if (def.Magical && SpecializationSystem.Of(pCity) != Specialization.Magical) continue;
                scored.Add(new KeyValuePair<FarmDef, float>(def, score));
            }
            scored.Sort((a, b) => b.Value.CompareTo(a.Value));
            // Every city wants a staple first.
            if (chosen.Count == 0)
            {
                string staple = SpecializationSystem.IsCoastal(pCity) && Mfe.Chance(0.4f) ? "rice" : "wheat";
                chosen.Add(staple);
                scored.RemoveAll(p => p.Key.Id == staple);
            }
            foreach (KeyValuePair<FarmDef, float> pair in scored)
            {
                if (chosen.Count >= pSlots) break;
                chosen.Add(pair.Key.Id);
            }
            return string.Join(",", chosen.ToArray());
        }

        /// <summary>0.5 (poor fit) .. 1.6 (perfect fit) based on region and the city's dominant biome.</summary>
        public static float Suitability(City pCity, FarmDef pDef)
        {
            float score = 0.8f;
            Specialization spec = SpecializationSystem.Of(pCity);
            if (pDef.Regions != null)
                foreach (Specialization region in pDef.Regions)
                    if (region == spec) { score += 0.5f; break; }
            WorldTile center = pCity.getTile();
            if (center != null && center.Type != null && pDef.Biomes.Contains(center.Type.biome_id ?? "")) score += 0.3f;
            if (pDef.Regions == null && pDef.Biomes.Count == 0) score = 1f;
            return Mfe.Clamp(score, 0.5f, 1.6f);
        }
    }
}
