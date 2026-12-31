using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Kingdoms raise castles as they grow.
    ///
    ///  * Kingdom power = people + 15 per city + 25 per strong guild (level 3+).
    ///    Fort at 20, Fortress at 90, Castle at 220, Royal Citadel at 450 (and a Grand Capital).
    ///  * The capital builds a Fort through the city's own construction (placement, cost, builders), then upgrades it
    ///    in place one tier at a time while the kingdom stays powerful enough.
    ///  * Large non-capital cities may raise a Fort or Fortress of their own.
    ///  * A Grand Capital of a kingdom at citadel power also builds the Royal Palace.
    ///  * The architecture (human, elven, dwarven, orc, dark) follows the city's race.
    /// Vanilla's random building upgrades are blocked for castles, so tiers always reflect kingdom power.
    /// </summary>
    public sealed class CastleSystem : IWorldSystem
    {
        public const string KeyKingdomTier = "mfe_castle_tier";
        private const string KeyFails = "mfe_castle_fails";
        public static readonly int[] PowerNeeded = { 0, 20, 90, 220, 450 };

        public string Id { get { return "castles"; } }
        public float Interval { get { return 20f; } }
        public bool Enabled { get { return MfeConfig.Castles && MfeConfig.Buildings; } }

        private static bool _allowUpgrade;
        private readonly List<Kingdom> _kingdoms = new List<Kingdom>();

        public void OnWorldReset() { _kingdoms.Clear(); }

        public static int Power(Kingdom pKingdom)
        {
            if (!Mfe.IsAlive(pKingdom)) return 0;
            int power = pKingdom.getPopulationPeople() + 15 * pKingdom.countCities();
            foreach (City city in pKingdom.getCities()) power += 25 * GuildSystem.CountGuilds(city, 3);
            return power;
        }

        public static int DesiredTier(Kingdom pKingdom)
        {
            int power = Power(pKingdom);
            int tier = 0;
            for (int t = 1; t <= 4; t++) if (power >= PowerNeeded[t]) tier = t;
            City capital = pKingdom.capital;
            if (tier == 4 && (!Mfe.IsAlive(capital) || CityTiers.Of(capital) < CityTiers.Capital)) tier = 3;
            return tier;
        }

        /// <summary>Highest finished castle tier anywhere in the kingdom (0 = none).</summary>
        public static int KingdomTier(Kingdom pKingdom)
        {
            if (!Mfe.IsAlive(pKingdom)) return 0;
            int tier;
            pKingdom.data.get(KeyKingdomTier, out tier, 0);
            return tier;
        }

        public static Building CastleOf(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return null;
            return pCity.getBuildingOfType(CastleLibrary.Type, false, false, false, null);
        }

        public static int TierOf(Building pBuilding)
        {
            CastleDef def = pBuilding != null && pBuilding.asset != null ? CastleLibrary.Get(pBuilding.asset.id) : null;
            return def != null ? def.Tier : 0;
        }

        public void Tick()
        {
            _kingdoms.Clear();
            _kingdoms.AddRange(World.world.kingdoms.list);
            foreach (Kingdom kingdom in _kingdoms)
            {
                if (!Mfe.IsAlive(kingdom)) continue;
                int desired = DesiredTier(kingdom);
                int best = 0;
                foreach (City city in kingdom.getCities())
                {
                    if (!Mfe.IsAlive(city)) continue;
                    bool capital = city == kingdom.capital;
                    int target = capital ? desired : (CityTiers.Of(city) >= CityTiers.LargeCity ? Math.Min(2, desired - 1) : 0);
                    best = Math.Max(best, Advance(city, target));
                    if (capital && desired >= 4 && CityTiers.Of(city) >= CityTiers.GrandCapital) TryPalace(city);
                }
                int before = KingdomTier(kingdom);
                kingdom.data.set(KeyKingdomTier, best);
                if (best > before && best >= 2)
                    Mfe.Notify("The kingdom of " + Mfe.Name(kingdom) + " now rules from a " + CastleLibrary.TierNames[best] + "!", "#E8C34A");
            }
        }

        /// <summary>Build or upgrade the city's castle toward pTarget. Returns the finished tier it has.</summary>
        private static int Advance(City pCity, int pTarget)
        {
            Building castle = CastleOf(pCity);
            if (castle == null || !castle.isAlive())
            {
                if (pTarget <= 0 || !Mfe.Chance(0.5f * MfeConfig.CastleSpeed)) return 0;
                if (pCity.getBuildingOfType(CastleLibrary.Type, false, false, false, null) != null) return 0; // one castle site at a time
                CastleDef fort = CastleLibrary.Get(CastleLibrary.StyleFor(pCity), 1);
                BuildingAsset asset = fort != null ? AssetManager.buildings.get(fort.Id) : null;
                if (asset == null) return 0;
                Building built = CityBehBuild.tryToBuild(pCity, asset);
                if (built != null) Chronicle.Add(Mfe.Name(pCity) + " began building " + Mfe.A(fort.Name));
                return 0;
            }
            if (castle.isUnderConstruction()) return 0;
            int tier = TierOf(castle);
            if (tier >= pTarget || tier >= 4) return tier;
            if (!Mfe.Chance(0.35f * MfeConfig.CastleSpeed)) return tier;

            CastleDef next = CastleLibrary.Get(CastleLibrary.Get(castle.asset.id).Style.Id, tier + 1);
            _allowUpgrade = true;
            bool ok;
            try { ok = CityBehBuild.upgradeBuilding(castle, pCity); }
            finally { _allowUpgrade = false; }
            if (ok)
            {
                pCity.data.set(KeyFails, 0);
                Mfe.Notify(Mfe.Name(pCity) + " has raised its " + CastleLibrary.Get(castle.asset.id).Name + "!", "#E8C34A");
                return tier + 1;
            }
            int fails;
            pCity.data.get(KeyFails, out fails, 0);
            pCity.data.set(KeyFails, fails + 1);
            // Hemmed in by houses: after several tries, build the bigger castle on a free spot instead and retire the old one.
            if (fails >= 4 && next != null && pCity.hasEnoughResourcesFor(next.Cost))
            {
                Building built = CityBehBuild.tryToBuild(pCity, AssetManager.buildings.get(next.Id));
                if (built != null)
                {
                    pCity.data.set(KeyFails, 0);
                    castle.startRemove();
                }
            }
            return tier;
        }

        private static void TryPalace(City pCity)
        {
            if (pCity.getBuildingOfType(CastleLibrary.PalaceType, false, false, false, null) != null) return;
            if (!Mfe.Chance(0.3f * MfeConfig.CastleSpeed)) return;
            BuildingAsset asset = AssetManager.buildings.get(CastleLibrary.PalaceFor(CastleLibrary.StyleFor(pCity)).Id)
                                  ?? AssetManager.buildings.get(CastleLibrary.Palace.Id);
            if (asset != null && CityBehBuild.tryToBuild(pCity, asset) != null)
                Mfe.Notify(Mfe.Name(pCity) + " has begun building a Royal Palace!", "#FFD24A");
        }

        /// <summary>Only this system upgrades castles.</summary>
        [HarmonyPatch(typeof(CityBehBuild), "upgradeBuilding")]
        internal static class CastleUpgradeGate
        {
            private static bool Prefix(Building pBuilding, ref bool __result)
            {
                if (_allowUpgrade || pBuilding == null || pBuilding.asset == null || pBuilding.asset.type != CastleLibrary.Type) return true;
                __result = false;
                return false;
            }
        }
    }
}
