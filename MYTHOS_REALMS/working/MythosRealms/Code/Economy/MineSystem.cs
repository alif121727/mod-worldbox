using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Kingdom mines, in three tiers (FantasyBuildings "mine"; built by cities like any other building):
    ///   1  Mine Shaft  (village)   stone, coal and ore every year
    ///   2  Mine        (town)      more of it, plus silver, gold and gemstones now and then
    ///   3  Deep Mine   (city)      much more, and the rare strikes: mythril and adamantite
    /// A mine is upgraded in place when its city has grown to the next size and can pay for it (the game's own building
    /// upgrade, so it keeps its spot). Cities in the mountains or hills dig half again as much.
    /// One mine per city, two from Large City up (LimitFor); extra mines a city already has are filled in once a year.
    /// </summary>
    public sealed class MineSystem : IWorldSystem
    {
        public string Id { get { return "mines"; } }
        public float Interval { get { return Mfe.SecondsPerYear; } }
        public bool Enabled { get { return MfeConfig.Buildings; } }
        public void OnWorldReset() { }

        private static readonly List<Building> _mines = new List<Building>();
        public static int Upgraded { get; private set; }

        /// <summary>How many mines a city of this tier may have: one, two from Large City up (0 if building is off).</summary>
        public static int LimitFor(int pTier)
        {
            if (MfeConfig.BuildingFrequency <= 0f) return 0;
            return pTier >= CityTiers.LargeCity ? 2 : 1;
        }

        public void Tick()
        {
            Trim();
            Found();
            _mines.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin() || b.isUnderConstruction()) continue;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(b.asset.id);
                if (def != null && def.Category == BuildingCategory.Mine) _mines.Add(b);
            }
            foreach (Building mine in _mines)
            {
                try
                {
                    City city = mine.city;
                    if (!Mfe.IsAlive(city)) continue;
                    int level = FantasyBuildings.LevelOf(mine.asset.id);
                    Dig(city, level);
                    TryUpgrade(mine, city, level);
                }
                catch (Exception e) { MfeLog.Throttled("mines", e); }
            }
        }

        /// <summary>Every city that may have (another) mine and can pay for it opens one this year (most of them).</summary>
        private static void Found()
        {
            FantasyBuildingDef def = FantasyBuildings.Get(FantasyBuildings.Mine);
            if (def == null) return;
            foreach (City city in new List<City>(World.world.cities.list))
            {
                try
                {
                    if (!Mfe.IsAlive(city) || city.isInDanger() || city.isGettingCaptured() || !FantasyBuildings.CanBuild(def, city)) continue;
                    if (!Mfe.Chance(0.3f)) continue;
                    BuildingAsset asset = AssetManager.buildings.get(FantasyBuildings.AssetFor(def, city, 1));
                    if (GuildHallSystem.RaiseFor(city, asset)) Chronicle.Add(Mfe.Name(city) + " opened a Mine Shaft");
                }
                catch (Exception e) { MfeLog.Throttled("mine founding", e); }
            }
        }

        /// <summary>
        /// Cities over their mine limit (worlds from before the limit) fill in the extra mines, keeping the deepest ones.
        /// </summary>
        private static void Trim()
        {
            Dictionary<City, List<Building>> byCity = new Dictionary<City, List<Building>>();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin()) continue;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(b.asset.id);
                if (def == null || def.Category != BuildingCategory.Mine || !Mfe.IsAlive(b.city)) continue;
                List<Building> list;
                if (!byCity.TryGetValue(b.city, out list)) byCity[b.city] = list = new List<Building>();
                list.Add(b);
            }
            foreach (KeyValuePair<City, List<Building>> pair in byCity)
            {
                int limit = Math.Max(1, LimitFor(CityTiers.Of(pair.Key)));
                if (pair.Value.Count <= limit) continue;
                // deepest and finished first; the rest are filled in
                pair.Value.Sort((a, b) =>
                {
                    int la = FantasyBuildings.LevelOf(a.asset.id) * 2 + (a.isUnderConstruction() ? 0 : 1);
                    int lb = FantasyBuildings.LevelOf(b.asset.id) * 2 + (b.isUnderConstruction() ? 0 : 1);
                    return lb.CompareTo(la);
                });
                int removed = 0;
                for (int i = limit; i < pair.Value.Count; i++)
                {
                    try { pair.Value[i].removeBuildingFinal(); removed++; }
                    catch (Exception e) { MfeLog.Throttled("mine trim", e); }
                }
                if (removed > 0) MfeLog.Info(Mfe.Name(pair.Key) + ": filled in " + removed + " extra mine(s)");
            }
        }

        /// <summary>A year of digging.</summary>
        private static void Dig(City pCity, int pLevel)
        {
            float land = SpecializationSystem.Of(pCity) == Specialization.Mountain ? 1.5f : 1f;
            float rate = MfeConfig.ResourceRate * land;
            int[] stone = { 0, 3, 5, 8 }, coal = { 0, 2, 4, 7 }, ore = { 0, 2, 4, 6 };
            Ledger.Add(pCity, Goods.Stone, ProductionSystem.Roll(stone[pLevel] * rate));
            Ledger.Add(pCity, Goods.Coal, ProductionSystem.Roll(coal[pLevel] * rate));
            Ledger.Add(pCity, Goods.Ore, ProductionSystem.Roll(ore[pLevel] * rate));
            float rare = MfeConfig.RareRate * land;
            if (pLevel >= 2)
            {
                Strike(pCity, Goods.Silver, 0.25f * rare, 2);
                Strike(pCity, Goods.Gold, 0.2f * rare, 3);
                Strike(pCity, Goods.Gems, 0.08f * rare, 1);
            }
            if (pLevel >= 3)
            {
                Strike(pCity, Goods.Gold, 0.3f * rare, 4);
                Strike(pCity, Goods.Gems, 0.12f * rare, 1);
                Strike(pCity, Goods.Mythril, 0.05f * rare, 1);
                Strike(pCity, Goods.Adamantine, 0.02f * rare, 1);
            }
        }

        private static void Strike(City pCity, string pGood, float pChance, int pAmount)
        {
            if (!Mfe.Chance(pChance) || Ledger.Add(pCity, pGood, pAmount) <= 0) return;
            Good good = Goods.Get(pGood);
            if (good != null && good.Value >= 50) Chronicle.Add("The Deep Mine of " + Mfe.Name(pCity) + " struck " + good.Name.ToLower() + "!");
        }

        /// <summary>Mine Shaft to Mine once the city is a town, Mine to Deep Mine once it is a city.</summary>
        private static void TryUpgrade(Building pMine, City pCity, int pLevel)
        {
            if (pLevel >= FantasyBuildings.MaxHallLevel || !pMine.asset.can_be_upgraded || pCity.isInDanger()) return;
            int need = pLevel == 1 ? CityTiers.Town : CityTiers.City;
            if (CityTiers.Of(pCity) < need || !Mfe.Chance(0.8f * MfeConfig.CitySpeed)) return;
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pMine.asset.id);
            if (!GuildHallSystem.TryUpgrade(pMine, pCity)) return;
            Upgraded++;
            Chronicle.Add("The " + FantasyBuildings.LevelName(def, pLevel) + " of " + Mfe.Name(pCity) + " was dug deeper into " + Mfe.A(FantasyBuildings.LevelName(def, pLevel + 1)));
        }
    }
}
