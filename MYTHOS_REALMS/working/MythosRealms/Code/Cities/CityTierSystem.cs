using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Updates city tiers every two months. Promotion needs sustained eligibility (progress points);
    /// demotion happens one tier at a time when a city shrinks well below its tier.
    /// </summary>
    public sealed class CityTierSystem : IWorldSystem
    {
        public string Id { get { return "city_tiers"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.CityTiers; } }

        private readonly List<City> _cities = new List<City>();

        public void OnWorldReset() { _cities.Clear(); }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            float speed = MfeConfig.CitySpeed;
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city)) continue;
                int tier;
                city.data.get(CityTiers.KeyTier, out tier, 0);
                int eligible = CityTiers.Eligible(city);
                float progress;
                city.data.get(CityTiers.KeyProgress, out progress, 0f);

                if (eligible > tier)
                {
                    progress += 10f * speed * (1f + 0.02f * city.getPopulationPeople());
                    int next = NextTier(tier, eligible);
                    if (progress >= CityTiers.ProgressNeeded[next])
                    {
                        city.data.set(CityTiers.KeyTier, next);
                        progress = 0f;
                        OnPromoted(city, next);
                    }
                }
                else if (eligible < tier - 1 || (eligible < tier && city.getPopulationPeople() < CityTiers.PopulationNeeded[tier] / 2))
                {
                    progress -= 10f;
                    if (progress <= -40f)
                    {
                        city.data.set(CityTiers.KeyTier, tier - 1);
                        progress = 0f;
                        Mfe.Notify(Mfe.Name(city) + " has declined to a " + CityTiers.Names[tier - 1], "#C08060");
                    }
                }
                else
                {
                    // Stable: drift back to zero.
                    progress = progress > 0 ? progress : progress + 5f;
                }
                city.data.set(CityTiers.KeyProgress, progress);
            }
        }

        private static int NextTier(int pTier, int pEligible)
        {
            // Capitals skip "Large City" if they qualify for Capital directly.
            int next = pTier + 1;
            if (next == CityTiers.LargeCity && pEligible >= CityTiers.Capital) next = CityTiers.Capital;
            return next > pEligible ? pEligible : next;
        }

        private static void OnPromoted(City pCity, int pTier)
        {
            if (pTier >= CityTiers.City)
                Mfe.Notify(Mfe.Name(pCity) + " has grown into a " + CityTiers.Names[pTier] + "!");
        }
    }
}
