using System;
using System.Collections.Generic;
using System.Reflection;
using ai.behaviours;
using HarmonyLib;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Farms work like vanilla farming. Every finished farmstead (Wheat Farm, Corn Farm, Vineyard...) is a farm centre
    /// exactly like a vanilla windmill: the city's farmers plough the farmable land within 9 tiles of it into fields,
    /// plant that farm's crop, the crop grows through five stages and the farmers harvest it when ripe. Harvesting
    /// gives the farm's good to the city (wheat, corn, cotton, grapes...) and, for food crops, the matching vanilla
    /// food the farmer carries home. Vanilla wheat fields around windmills also yield the mod's wheat.
    ///   crops: "mfe_crop_&lt;farm&gt;", cloned from vanilla "wheat" (growth, fertilising, harvest and fire behave the
    ///   same) with their own stage sprites (Tools/art/crops.py). The wheat farm plants vanilla wheat.
    /// A city with farmsteads but no windmill still gets farmer jobs.
    /// The Blood Knight Order grows its own crop wherever others would sow wheat (around its blood vats): crimson
    /// bloodvine, harvested as vanilla evil beets.
    /// </summary>
    public static class FarmCrops
    {
        public const string Prefix = "mfe_crop_";
        /// <summary>Vanilla: fields are made within 9 tiles of the windmill (squared distance 81).</summary>
        private const int FarmRadiusSq = 81;

        /// <summary>Vanilla food a farmer carries home from each crop (none for fibre crops).</summary>
        private static readonly Dictionary<string, string> Food = new Dictionary<string, string>
        {
            { "corn", "wheat" }, { "rice", "wheat" }, { "potato", "wheat" }, { "carrot", "wheat" }, { "vegetables", "peppers" },
            { "orchard", "lemons" }, { "vineyard", "berries" }, { "herb", "herbs" }, { "mana_herb", "herbs" }, { "mushroom", "mushrooms" },
        };

        private static readonly Dictionary<string, FarmDef> _byCrop = new Dictionary<string, FarmDef>();
        /// <summary>Species id → its own crop (asset id, art folder, name, vanilla food).</summary>
        private static readonly string[][] RaceCrops =
        {
            new[] { RaceLibrary.DarkKnight, "bloodvine", "Bloodvine", "evil_beets" },
        };
        private static readonly Dictionary<string, string> _raceCrop = new Dictionary<string, string>();
        private static MethodInfo _checkRegion, _addToJob;

        public static int Registered { get; private set; }

        public static string CropOf(FarmDef pFarm) { return pFarm.Id == "wheat" ? "wheat" : Prefix + pFarm.Id; }

        public static void Register()
        {
            BuildingAsset wheat = AssetManager.buildings.get("wheat");
            if (wheat == null) { MfeLog.Warn("farm crops: vanilla wheat not found"); return; }
            foreach (FarmDef def in FarmLibrary.All)
            {
                string id = CropOf(def);
                _byCrop[id] = def;
                if (id == "wheat" || AssetManager.buildings.get(id) != null) continue;
                string food;
                Food.TryGetValue(def.Id, out food);
                if (!CreateCrop(wheat, id, def.Id, Crop(def), food)) { MfeLog.Warn("farm crops: no art for " + def.Id + "; that farm plants wheat"); _byCrop.Remove(id); }
            }
            foreach (string[] rc in RaceCrops)
            {
                string id = Prefix + rc[1];
                if (AssetManager.buildings.get(id) != null || CreateCrop(wheat, id, rc[1], rc[2], rc[3])) _raceCrop[rc[0]] = id;
            }
            _checkRegion = AccessTools.Method(typeof(CityBehCheckFarms), "checkRegion");
            _addToJob = AccessTools.Method(typeof(CityBehCheckCitizenTasks), "addToJob");
            MfeLog.Info("farm crops: " + Registered + " crops" + (_checkRegion == null ? " (farm centres hook missing)" : ""));
        }

        /// <summary>A crop asset cloned from vanilla wheat with its own stage sprites (Buildings/Crops/&lt;Art&gt;).</summary>
        private static bool CreateCrop(BuildingAsset pWheat, string pId, string pArt, string pName, string pFood)
        {
            string path = "MedievalFantasy/Buildings/Crops/" + Camel(pArt);
            Sprite[] own = null;
            try { own = SpriteTextureLoader.getSpriteList(path, true); } catch { own = null; }
            if (own == null || own.Length == 0) return false;
            BuildingAsset b = new BuildingAsset();
            RaceLibrary.CopyFields(pWheat, b);
            b.id = pId;
            b.buildings = new HashSet<Building>();
            b.base_stats = pWheat.base_stats != null ? (BaseStats)pWheat.base_stats.Clone() : new BaseStats();
            b.sprite_path = path;
            b.sprites_are_initiated = false;
            b.building_sprites = null;
            b.resources_given = new List<ResourceContainer>();
            if (!string.IsNullOrEmpty(pFood) && AssetManager.resources.get(pFood) != null) b.addResource(pFood, 1, true);
            AssetManager.buildings.add(b);
            Locale.Add(pId, pName);
            Locale.Add("building_" + pId, pName);
            Registered++;
            return true;
        }

        /// <summary>The crop a city of the new races grows instead of wheat (null = wheat).</summary>
        public static string RaceCrop(City pCity)
        {
            if (!Mfe.IsAlive(pCity) || !MfeConfig.RacialCrops) return null;
            string crop;
            return _raceCrop.TryGetValue(pCity.getSpecies() ?? string.Empty, out crop) ? crop : null;
        }

        /// <summary>The farmstead behind a building, or null.</summary>
        public static FarmDef FarmOf(Building pBuilding)
        {
            if (pBuilding == null || pBuilding.asset == null || !pBuilding.isAlive() || pBuilding.isRuin() || pBuilding.isUnderConstruction()) return null;
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pBuilding.asset.id);
            return def != null && def.Category == BuildingCategory.Farm ? FarmLibrary.Get(def.Farm) : null;
        }

        public static bool HasFarm(City pCity)
        {
            foreach (Building b in pCity.buildings) if (FarmOf(b) != null) return true;
            return false;
        }

        /// <summary>The crop to plant on a field: that of the nearest farmstead within farm range (null = vanilla wheat).</summary>
        public static string CropFor(City pCity, WorldTile pTile)
        {
            if (!Mfe.IsAlive(pCity) || pTile == null) return null;
            FarmDef best = null;
            int bestDist = FarmRadiusSq + 1;
            foreach (Building b in pCity.buildings)
            {
                FarmDef farm = FarmOf(b);
                if (farm == null || b.current_tile == null) continue;
                int d = Toolbox.SquaredDistTile(b.current_tile, pTile);
                if (d < bestDist) { best = farm; bestDist = d; }
            }
            if (best == null) return null;
            string crop = CropOf(best);
            return _byCrop.ContainsKey(crop) && AssetManager.buildings.get(crop) != null ? crop : null;
        }

        /// <summary>A harvest: the farm's good goes into the city's stores (granaries cap it like before).</summary>
        private static void Harvest(Building pCrop, Actor pBy)
        {
            FarmDef def;
            if (pCrop == null || pCrop.asset == null || !_byCrop.TryGetValue(pCrop.asset.id, out def)) return;
            City city = pBy != null && pBy.hasCity() ? pBy.city : null;
            if (!Mfe.IsAlive(city) || Ledger.Get(city, def.Output) >= FarmingSystem.StorageCap(city)) return;
            float amount = def.Yield * MfeConfig.ResourceRate * (def.Magical ? MfeConfig.RareRate : 1f)
                           * (FantasyBuildings.Count(city, "farm_" + def.Id) > 0 ? 1.25f : 1f);
            int whole = (int)amount;
            if (Mfe.Chance(amount - whole)) whole++;
            if (whole > 0) Ledger.Add(city, def.Output, whole);
        }

        private static string Crop(FarmDef pDef)
        {
            string n = pDef.Name;
            foreach (string suffix in new[] { " Farm", " Field", " Garden", " Paddy", " Cellar" })
                if (n.EndsWith(suffix)) return n.Substring(0, n.Length - suffix.Length);
            return n;
        }

        private static string Camel(string pId)
        {
            string r = string.Empty;
            foreach (string p in pId.Split('_')) r += char.ToUpperInvariant(p[0]) + p.Substring(1);
            return r;
        }

        // ---- hooks into vanilla farming -----------------------------------------------------------------

        /// <summary>Farmsteads are farm centres like the windmill: their surroundings become the city's farmland.</summary>
        [HarmonyPatch(typeof(CityBehCheckFarms), "behFindTileForFarm")]
        internal static class FarmCentrePatch
        {
            private static void Postfix(City pCity)
            {
                if (!MfeConfig.Farming || _checkRegion == null || !Main.ContentReady) return;
                try
                {
                    foreach (Building b in pCity.buildings)
                    {
                        if (FarmOf(b) == null || b.current_tile == null || b.current_tile.region == null) continue;
                        MapRegion region = b.current_tile.region;
                        _checkRegion.Invoke(null, new object[] { region, b, pCity });
                        foreach (MapRegion n in region.neighbours) _checkRegion.Invoke(null, new object[] { n, b, pCity });
                    }
                }
                catch (Exception e) { MfeLog.Throttled("farm centres", e); }
            }
        }

        /// <summary>Cities whose only farm centres are farmsteads still hire farmers (vanilla only does for windmills).</summary>
        [HarmonyPatch(typeof(CityBehCheckCitizenTasks), "execute")]
        internal static class FarmerJobsPatch
        {
            private static void Postfix(CityBehCheckCitizenTasks __instance, City pCity)
            {
                if (!MfeConfig.Farming || _addToJob == null || !Main.ContentReady) return;
                try
                {
                    if (pCity.hasBuildingType("type_windmill", true, null) || !HasFarm(pCity)) return;
                    _addToJob.Invoke(__instance, new object[] { CitizenJobLibrary.farmer, pCity.jobs, 1, pCity.calculated_place_for_farms.Count, 0 });
                }
                catch (Exception e) { MfeLog.Throttled("farmer jobs", e); }
            }
        }

        /// <summary>Farmers sow the crop of the farmstead whose fields they work.</summary>
        [HarmonyPatch(typeof(BehPlantCrops), "execute")]
        internal static class PlantPatch
        {
            private static bool Prefix(Actor pActor, ref BehResult __result)
            {
                if (!MfeConfig.Farming || !Main.ContentReady) return true;
                try
                {
                    WorldTile tile = pActor.beh_tile_target;
                    if (tile == null || tile.Type != TopTileLibrary.field || tile.hasBuilding()) return true;
                    City city = pActor.hasCity() ? pActor.city : null;
                    string crop = CropFor(city, tile) ?? RaceCrop(city);
                    if (crop == null || crop == "wheat") return true;
                    World.world.buildings.addBuilding(crop, tile, false, false, BuildPlacingType.New);
                    pActor.addLoot(SimGlobals.m.coins_for_planting);
                    MusicBox.playSound("event:/SFX/CIVILIZATIONS/PlantCrops", tile, true, false);
                    __result = BehResult.Continue;
                    return false;
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("plant crops", e);
                    return true;
                }
            }
        }

        /// <summary>Harvesting a ripe crop pays out the farm's good.</summary>
        [HarmonyPatch(typeof(Building), "extractResources")]
        internal static class HarvestPatch
        {
            private static void Prefix(Building __instance, Actor pBy)
            {
                if (!MfeConfig.Farming || !Main.ContentReady || __instance == null || __instance.asset == null || !__instance.asset.wheat) return;
                try { Harvest(__instance, pBy); }
                catch (Exception e) { MfeLog.Throttled("harvest", e); }
            }
        }
    }
}
