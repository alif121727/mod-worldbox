using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// The medieval production chains, run every two months per city using the profession counts
    /// gathered in the last unit pass:
    ///
    ///   Miners        → coal, extra ore; rare strikes of silver, gold, gems, mythril, adamantine, arcanite
    ///   Woodcutters   → charcoal (wood → coal)
    ///   Smelting      → ore → copper; ore + coal → iron; iron + coal → steel (needs blacksmith guild)
    ///   Hunters       → leather       Fishermen → fish        Herbalists → herbs (+ mana herbs on ley lines)
    ///   Tailors       → cotton / flax → cloth
    ///   Alchemists    → herbs → healing potions; mana herbs + herbs → mana potions
    ///   Kitchens      → corn → bread, vegetables → pie, fruit → jam, grapes → wine (cider), rice + fish → sushi
    ///   Builders, masons, carpenters → speed up the building under construction (wood + stone)
    ///   Merchants     → gold income (more with a market, merchant guild and desert trade routes)
    ///
    /// Everything consumes inputs from the city's real stockpiles, so cities with different land end up
    /// with different surpluses and shortages, which the trade system then balances between kingdoms.
    /// </summary>
    public sealed class ProductionSystem : IWorldSystem
    {
        public string Id { get { return "production"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.Economy; } }

        private readonly List<City> _cities = new List<City>();
        private static readonly List<KeyValuePair<string, int>> _cost = new List<KeyValuePair<string, int>>();

        public void OnWorldReset() { _cities.Clear(); }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city) || city.getPopulationPeople() < 3) continue;
                // One broken building or stockpile in one city must never stop production for every other city
                // (a single NullReferenceException here used to abort the whole pass, and with it all gold income).
                try { RunCity(city); }
                catch (Exception e) { MfeLog.Throttled("production " + city.data.id, e); }
            }
        }

        private static void RunCity(City pCity)
        {
            Mining(pCity);
            Gathering(pCity);
            Smelting(pCity);
            Weaving(pCity);
            Alchemy(pCity);
            Kitchens(pCity);
            Construction(pCity);
            Commerce(pCity);
        }

        private static int N(City pCity, string pProfession) { return ProfessionSystem.Count(pCity, pProfession); }

        /// <summary>Head counts only for professions without a working job: those with one produce per finished shift
        /// (WorkSystem), so counting them here as well would pay their work twice.</summary>
        private static int Idle(City pCity, string pProfession) { return WorkSystem.HasJobFor(pProfession) ? 0 : N(pCity, pProfession); }

        public static int Roll(float pAmount)
        {
            int whole = (int)pAmount;
            if (Mfe.Chance(pAmount - whole)) whole++;
            return whole;
        }

        private static void Mining(City pCity)
        {
            int miners = N(pCity, ProfessionLibrary.Miner);
            if (miners == 0) return;
            Specialization spec = SpecializationSystem.Of(pCity);
            float land = spec == Specialization.Mountain ? 2f : (spec == Specialization.Desert ? 1.2f : 1f);
            float rate = MfeConfig.ResourceRate;
            Ledger.Add(pCity, Goods.Coal, Roll(miners * 0.5f * land * rate));
            Ledger.Add(pCity, Goods.Ore, Roll(miners * 0.25f * land * rate));
            Ledger.Add(pCity, Goods.Stone, Roll(miners * 0.3f * rate));

            // Rare strikes. Deliberately uncommon: these metals are strategic.
            float rare = MfeConfig.RareRate * land * Math.Min(miners, 16);
            Strike(pCity, Goods.Silver, 0.02f * rare, 2, "silver");
            Strike(pCity, Goods.Gold, 0.012f * rare, 3, null);
            Strike(pCity, Goods.Gems, 0.006f * rare, 1, "gems");
            Strike(pCity, Goods.Mythril, 0.0025f * rare, 1, "mythril");
            Strike(pCity, Goods.Adamantine, 0.0012f * rare, 1, "adamantine");
            if (spec == Specialization.Magical || GuildSystem.Level(pCity, GuildLibrary.Mage) >= 2)
                Strike(pCity, Goods.Arcanite, 0.0015f * rare, 1, "arcanite");
        }

        private static void Strike(City pCity, string pGood, float pChance, int pAmount, string pAnnounce)
        {
            if (!Mfe.Chance(pChance)) return;
            if (Ledger.Add(pCity, pGood, pAmount) <= 0) return;
            Good good = Goods.Get(pGood);
            if (pAnnounce != null && good != null && good.Value >= 30)
                Mfe.Notify("Miners of " + Mfe.Name(pCity) + " struck a vein of " + good.Name.ToLower() + "!", "#9FD8FF");
        }

        private static void Gathering(City pCity)
        {
            float rate = MfeConfig.ResourceRate;
            int woodcutters = N(pCity, ProfessionLibrary.Woodcutter);
            if (woodcutters > 0 && Ledger.Get(pCity, Goods.Wood) > 20 && Ledger.Take(pCity, Goods.Wood, 1))
                Ledger.Add(pCity, Goods.Coal, Roll(woodcutters * 0.25f * rate));

            int hunters = N(pCity, ProfessionLibrary.Hunter) + N(pCity, ProfessionLibrary.Ranger);
            float forest = SpecializationSystem.Of(pCity) == Specialization.Forest ? 1.5f : 1f;
            if (hunters > 0 && Ledger.Get(pCity, Goods.Leather) < FarmingSystem.StorageCap(pCity))
                Ledger.Add(pCity, Goods.Leather, Roll((float)Math.Sqrt(hunters) * 0.3f * forest * rate));

            int cap = FarmingSystem.StorageCap(pCity);
            int fishers = Idle(pCity, ProfessionLibrary.Fisherman);
            if (fishers > 0 && Ledger.VanillaExists("fish") && pCity.hasStockpiles() && pCity.getResourcesAmount("fish") < cap)
                pCity.addResourcesToRandomStockpile("fish", Roll((float)Math.Sqrt(fishers) * 0.45f * rate));

            int herbalists = N(pCity, ProfessionLibrary.Herbalist);
            if (herbalists > 0 && Ledger.Get(pCity, Goods.Herbs) < cap)
            {
                Ledger.Add(pCity, Goods.Herbs, Roll((float)Math.Sqrt(herbalists) * 0.35f * rate));
                if (SpecializationSystem.Of(pCity) == Specialization.Magical)
                    Ledger.Add(pCity, Goods.ManaHerb, Roll(herbalists * 0.08f * MfeConfig.RareRate));
            }
        }

        private static void Smelting(City pCity)
        {
            int smiths = Idle(pCity, ProfessionLibrary.Blacksmith) + Idle(pCity, ProfessionLibrary.Armorer);
            int smelters = FantasyBuildings.Count(pCity, FantasyBuildings.Smelter);
            Smelt(pCity, Math.Min(8, smiths + smelters * 3), false);
        }

        /// <summary>Smelting batches (also one blacksmith's or armorer's work shift): the metal the city has least of.</summary>
        public static void Smelt(City pCity, int pBatches, bool pSteelFirst)
        {
            int guild = GuildSystem.Level(pCity, GuildLibrary.Blacksmith);
            for (int i = 0; i < pBatches; i++)
            {
                if (pSteelFirst && guild >= 2 && Ledger.Get(pCity, Goods.Iron) >= 2 && Pay(pCity, Goods.Iron, 2, Goods.Coal, 2))
                {
                    Ledger.Add(pCity, Goods.Steel, 1);
                    continue;
                }
                // Keep a balance: make the metal the city has least of, within what it can make.
                int copper = Ledger.Get(pCity, Goods.Copper);
                int iron = Ledger.Get(pCity, Goods.Iron);
                if (guild >= 2 && iron >= 4 && Ledger.Get(pCity, Goods.Steel) < iron / 2 && Pay(pCity, Goods.Iron, 2, Goods.Coal, 2))
                    Ledger.Add(pCity, Goods.Steel, 1);
                else if ((guild >= 1 || CityTiers.Of(pCity) >= CityTiers.Town) && iron <= copper && Pay(pCity, Goods.Ore, 2, Goods.Coal, 1))
                    Ledger.Add(pCity, Goods.Iron, 1);
                else if (Pay(pCity, Goods.Ore, 1, null, 0))
                    Ledger.Add(pCity, Goods.Copper, 1);
                else break;
            }
        }

        private static void Weaving(City pCity)
        {
            int tailors = Idle(pCity, ProfessionLibrary.Tailor);
            int shops = FantasyBuildings.Count(pCity, FantasyBuildings.TailorShop);
            Weave(pCity, Math.Min(6, tailors * (shops > 0 ? 2 : 1)));
        }

        /// <summary>Weaving batches (also one tailor's work shift).</summary>
        public static void Weave(City pCity, int pBatches)
        {
            for (int i = 0; i < pBatches; i++)
            {
                if (Pay(pCity, Goods.Cotton, 2, null, 0) || Pay(pCity, Goods.Flax, 2, null, 0)) Ledger.Add(pCity, Goods.Cloth, 1);
                else break;
            }
        }

        private static void Alchemy(City pCity)
        {
            int alchemists = Idle(pCity, ProfessionLibrary.Alchemist);
            if (alchemists == 0) return;
            int lab = FantasyBuildings.Count(pCity, FantasyBuildings.AlchemistLab);
            Brew(pCity, Math.Min(6, alchemists + lab));
        }

        /// <summary>Brewing batches (also one alchemist's work shift).</summary>
        public static void Brew(City pCity, int pBatches)
        {
            int guild = GuildSystem.Level(pCity, GuildLibrary.Alchemist);
            for (int i = 0; i < pBatches; i++)
            {
                if (guild >= 2 && Ledger.Get(pCity, Goods.ManaPotion) < Ledger.Get(pCity, Goods.HealingPotion) / 2
                    && Pay(pCity, Goods.ManaHerb, 1, Goods.Herbs, 1))
                    Ledger.Add(pCity, Goods.ManaPotion, 1);
                else if (Pay(pCity, Goods.Herbs, 3 - Math.Min(guild, 2), null, 0))
                    Ledger.Add(pCity, Goods.HealingPotion, 1);
                else break;
            }
        }

        private static void Kitchens(City pCity)
        {
            Cook(pCity, Goods.Corn, 2, "bread", 1);
            Cook(pCity, Goods.Vegetables, 2, "pie", 1);
            Cook(pCity, Goods.Fruit, 2, "jam", 1);
            Cook(pCity, Goods.Grapes, 3, "cider", 1);
            if (Ledger.Get(pCity, Goods.Rice) >= 2 && Ledger.VanillaExists("fish") && pCity.getResourcesAmount("fish") >= 1)
            {
                if (Ledger.VanillaExists("sushi") && pCity.getResourcesAmount("sushi") < FarmingSystem.StorageCap(pCity) && Ledger.Take(pCity, Goods.Rice, 2))
                {
                    pCity.takeResource("fish", 1);
                    pCity.addResourcesToRandomStockpile("sushi", 1);
                }
            }
            else
            {
                Cook(pCity, Goods.Rice, 2, "bread", 1);
            }
        }

        private static void Cook(City pCity, string pCrop, int pIn, string pFood, int pOut)
        {
            if (!Ledger.VanillaExists(pFood) || !pCity.hasStockpiles()) return;
            if (pCity.getResourcesAmount(pFood) >= FarmingSystem.StorageCap(pCity)) return; // pantry is full
            int have = Ledger.Get(pCity, pCrop);
            int batches = Math.Min(2, have / pIn);
            for (int i = 0; i < batches; i++)
            {
                if (!Ledger.Take(pCity, pCrop, pIn)) break;
                pCity.addResourcesToRandomStockpile(pFood, pOut);
            }
        }

        private static void Construction(City pCity)
        {
            Building site = pCity.under_construction_building;
            if (site == null || site.asset == null || !site.isAlive()) return;
            bool building;
            try { building = site.isUnderConstruction(); }
            catch (Exception) { return; }
            if (!building) return;
            int workers = N(pCity, ProfessionLibrary.Builder) + N(pCity, ProfessionLibrary.Mason) + N(pCity, ProfessionLibrary.Carpenter);
            if (workers == 0) return;
            int workshop = FantasyBuildings.Count(pCity, FantasyBuildings.Workshop);
            // Skilled labour costs a little extra material.
            if (!Pay(pCity, Goods.Wood, 1, Goods.Stone, 1)) return;
            int progress = Math.Min(20, workers * 2 + workshop * 3);
            try { site.updateBuild(progress); }
            catch (Exception e) { MfeLog.Throttled("construction", e); }
        }

        private static void Commerce(City pCity)
        {
            int merchants = Idle(pCity, ProfessionLibrary.Merchant) + N(pCity, ProfessionLibrary.Trader);
            // Inns and taverns bring in coin on their own (travellers), even before the city has merchants.
            float trade = FantasyBuildings.Count(pCity, FantasyBuildings.Inn) + FantasyBuildings.Count(pCity, FantasyBuildings.Tavern) * 0.5f;
            if (merchants == 0 && trade <= 0f) return;
            float income = merchants * 0.6f;
            if (pCity.countBuildingsType("type_market") > 0) income *= 1.5f;
            income *= 1f + 0.25f * GuildSystem.Level(pCity, GuildLibrary.Merchant);
            if (SpecializationSystem.Of(pCity) == Specialization.Desert) income *= 1.3f;
            income += trade;
            Ledger.Add(pCity, Goods.Gold, Roll(income * MfeConfig.ResourceRate));
        }

        private static bool Pay(City pCity, string pA, int pAmountA, string pB, int pAmountB)
        {
            _cost.Clear();
            _cost.Add(new KeyValuePair<string, int>(pA, pAmountA));
            if (pB != null && pAmountB > 0) _cost.Add(new KeyValuePair<string, int>(pB, pAmountB));
            return Ledger.TakeAll(pCity, _cost);
        }
    }
}
