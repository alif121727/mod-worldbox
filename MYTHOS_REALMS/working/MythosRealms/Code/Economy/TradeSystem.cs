using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Caravans between neighbouring cities of the same kingdom or of allied kingdoms.
    /// Each run moves a batch of a good from a city with a surplus to a neighbour with a shortage; the seller earns
    /// gold (more with merchant guilds and desert/coastal trade routes). Rare goods travel further over time, so
    /// mountain kingdoms end up selling metal and magical kingdoms selling mana herbs.
    /// </summary>
    public sealed class TradeSystem : IWorldSystem
    {
        public string Id { get { return "trade"; } }
        public float Interval { get { return 20f; } }
        public bool Enabled { get { return MfeConfig.Trade && MfeConfig.Economy; } }

        private readonly List<City> _cities = new List<City>();
        public static int Caravans { get; private set; }

        private static readonly string[] Traded =
        {
            Goods.Ore, Goods.Coal, Goods.Copper, Goods.Steel, Goods.Cloth, Goods.Cotton, Goods.Flax, Goods.Corn, Goods.Rice,
            Goods.Vegetables, Goods.Fruit, Goods.Grapes, Goods.HealingPotion, Goods.ManaPotion, Goods.ManaHerb, Goods.Arcanite
        };

        public void OnWorldReset() { _cities.Clear(); Caravans = 0; }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city) || city.getPopulationPeople() < 8) continue;
                int merchants = ProfessionSystem.Count(city, ProfessionLibrary.Merchant) + ProfessionSystem.Count(city, ProfessionLibrary.Trader);
                if (merchants == 0 && GuildSystem.Level(city, GuildLibrary.Merchant) == 0) continue;
                if (!Mfe.Chance(0.4f + 0.1f * GuildSystem.Level(city, GuildLibrary.Merchant))) continue;
                RunCaravan(city);
            }
        }

        private static bool CanTrade(City pA, City pB)
        {
            if (!Mfe.IsAlive(pA) || !Mfe.IsAlive(pB) || pA == pB) return false;
            if (pA.kingdom == pB.kingdom) return true;
            if (pA.kingdom == null || pB.kingdom == null || !pA.kingdom.hasAlliance()) return false;
            return pA.kingdom.getAlliance() == pB.kingdom.getAlliance() && !pA.kingdom.isEnemy(pB.kingdom);
        }

        private static void RunCaravan(City pSeller)
        {
            City buyer = null;
            foreach (City neighbour in pSeller.neighbours_cities)
                if (CanTrade(pSeller, neighbour) && (buyer == null || Mfe.Chance(0.5f))) buyer = neighbour;
            if (buyer == null) return;

            string best = null;
            int bestGap = 0;
            foreach (string good in Traded)
            {
                int gap = Ledger.Get(pSeller, good) - Ledger.Get(buyer, good);
                if (gap > bestGap) { bestGap = gap; best = good; }
            }
            if (best == null || bestGap < 4) return;
            int amount = Math.Min(bestGap / 2, 10 + 5 * GuildSystem.Level(pSeller, GuildLibrary.Merchant));
            if (!Ledger.Take(pSeller, best, amount)) return;
            Ledger.Add(buyer, best, amount);

            Good good2 = Goods.Get(best);
            float price = amount * (good2 != null ? good2.Value : 1) * 0.5f;
            Specialization spec = SpecializationSystem.Of(pSeller);
            if (spec == Specialization.Desert || spec == Specialization.Coastal) price *= 1.3f;
            price *= 1f + 0.2f * GuildSystem.Level(pSeller, GuildLibrary.Merchant);
            Ledger.Add(pSeller, Goods.Gold, Math.Max(1, (int)price));
            Caravans++;
            if (good2 != null && good2.Rare && amount >= 3)
                Chronicle.Add("A caravan carried " + amount + " " + good2.Name.ToLower() + " from " + Mfe.Name(pSeller) + " to " + Mfe.Name(buyer));
        }
    }
}
