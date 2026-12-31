using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>A Grand Kingdoms city building: its art, footprint and when cities build it.</summary>
    public sealed class GkBuildingDef
    {
        public string Key;
        public string Name;
        public string Description;
        /// <summary>Vanilla buildings whose behaviour (housing, sounds, kingdom colours) is copied, best first.</summary>
        public string[] Templates;
        /// <summary>Homes count as houses (vanilla type_house), so they share the city's house limit.</summary>
        public bool IsHouse;
        public float HousingMultiplier = 1f;
        public int MinPopulation;
        public int MinBuildings;
        /// <summary>Per-city limit for non-houses; one more for every PerPopulation citizens when set.</summary>
        public int Limit = 1;
        public int PerPopulation;
        public bool CapitalOnly;
        /// <summary>Footprint in tiles (left, right, top, bottom), sized for dense streets.</summary>
        public int[] Fundament;
        public ConstructionCost Cost;
        public float HealthMultiplier = 1f;
        /// <summary>Chance per build check to compete with the vanilla orders (keeps vanilla buildings coming).</summary>
        public float Appeal = 0.6f;
        /// <summary>Never built through a build order (the retired city-wall towers and gates; see WallCleanup).</summary>
        public bool Placed;
        /// <summary>Shoots arrows at enemies like the vanilla watch tower.</summary>
        public bool Tower;

        public string Id { get { return Gk.Prefix + Key; } }
        public string OrderId { get { return "order_gk_" + Key; } }
        public string Type { get { return IsHouse ? "type_house" : "type_gk_" + Key; } }
        public string StyleId(string pStyle) { return pStyle == null || pStyle == "human" ? Id : Id + "_" + pStyle; }
        public string Art(string pStyle) { return "GrandKingdoms/Buildings/" + Gk.Camel(Key) + (pStyle == "human" ? string.Empty : Gk.Camel(pStyle)); }
    }

    /// <summary>
    /// Tall medieval-fantasy town architecture: Townhouse and Rowhouse (homes in three/two looks), Noble Manor
    /// and the capital's Grand Spire. Each comes in five styles (human, elven, dwarven, orc, plus the
    /// Blood Order style used by the Fantasy Realms Blood Knights), picked from the city's architecture.
    /// (The Bell Tower is retired: its assets still register for old saves but no city builds it any more.)
    ///
    /// Registration follows the vanilla pattern: a BuildingAsset per style cloned from a fitting vanilla building,
    /// an order "order_gk_&lt;key&gt;" mapped in every architecture and appended to every city build-order list.
    /// A prefix on CityBehBuild.canUseBuildAsset adds this mod's conditions; vanilla's own checks still apply.
    /// </summary>
    public static class KingdomBuildings
    {
        public static readonly string[] Styles = { "human", "elven", "dwarven", "orc", "darkknight" };

        /// <summary>The town clock tower, retired in 1.2.2: registered (old saves) but never built; see RetiredCleanup.</summary>
        public const string BellTower = "bell_tower";

        private static readonly List<GkBuildingDef> _defs = new List<GkBuildingDef>();
        private static readonly Dictionary<string, GkBuildingDef> _byOrder = new Dictionary<string, GkBuildingDef>();
        private static readonly HashSet<string> _assetIds = new HashSet<string>();

        public static IList<GkBuildingDef> All { get { return _defs; } }
        public static bool IsOurs(BuildingAsset pAsset) { return pAsset != null && _assetIds.Contains(pAsset.id); }

        static KingdomBuildings()
        {
            Add(new GkBuildingDef
            {
                Key = "townhouse", Name = "Townhouse", IsHouse = true, MinPopulation = 14, MinBuildings = 6, Appeal = 0.55f,
                Description = "A roomy town house under a big kingdom-coloured roof, built like the old homes of the realm but for larger families.",
                Templates = new[] { "house_human_3", "house_human_2" }, Fundament = new[] { 2, 2, 2, 0 },
                Cost = new ConstructionCost(6, 2, 0, 2), HousingMultiplier = 1.25f
            });
            Add(new GkBuildingDef
            {
                Key = "rowhouse", Name = "Rowhouse", IsHouse = true, MinPopulation = 30, MinBuildings = 12, Appeal = 0.45f,
                Description = "Houses built wall to wall under one row of kingdom-coloured roofs: homes for a crowded town.",
                Templates = new[] { "house_human_4", "house_human_3" }, Fundament = new[] { 3, 3, 2, 0 },
                Cost = new ConstructionCost(8, 4, 0, 3), HousingMultiplier = 1.75f
            });
            Add(new GkBuildingDef
            {
                Key = "noble_manor", Name = "Noble Manor", IsHouse = false, MinPopulation = 45, MinBuildings = 16, Limit = 1, PerPopulation = 90,
                Description = "A stone manor with a wide kingdom-coloured roof, two gabled wings and a corner turret flying the banner.",
                Templates = new[] { "house_human_5", "hall_human_0" }, Fundament = new[] { 4, 4, 3, 0 },
                Cost = new ConstructionCost(10, 12, 1, 15), HealthMultiplier = 1.6f, HousingMultiplier = 1.5f
            });
            Add(new GkBuildingDef
            {
                // Retired in 1.2.2 at the user's request (the town clock tower). The assets stay registered so worlds
                // saved with one still load; Placed means no city ever gets a build order for it, and RetiredCleanup
                // takes the standing ones down.
                Key = BellTower, Name = "Bell Tower", Placed = true, MinPopulation = 25, MinBuildings = 10, Limit = 1, PerPopulation = 120,
                Description = "A square stone tower with a town clock and a golden bell under a tall spire.",
                Templates = new[] { "library_human", "temple_human", "barracks_human" }, Fundament = new[] { 1, 1, 1, 0 },
                Cost = new ConstructionCost(4, 14, 1, 6), HealthMultiplier = 1.4f
            });
            Add(new GkBuildingDef
            {
                Key = "grand_spire", Name = "Grand Spire", MinPopulation = 60, MinBuildings = 20, Limit = 1, CapitalOnly = true, Appeal = 0.8f,
                Description = "The capital's landmark: a towering hall with a turreted gallery, an open belfry and a soaring spire.",
                Templates = new[] { "temple_human", "library_human", "barracks_human" }, Fundament = new[] { 4, 4, 3, 0 },
                Cost = new ConstructionCost(10, 20, 2, 25), HealthMultiplier = 2.5f
            });
            AddWallStructures();
        }

        /// <summary>
        /// Retired city-wall towers and gates. City walls were removed in 1.1.0; these assets stay registered (never
        /// built) so worlds saved with them still load, and <see cref="WallCleanup"/> takes them down.
        /// </summary>
        public const string WallTower = "wall_tower", PalisadeTower = "palisade_tower", CityGate = "city_gate", PalisadeGate = "palisade_gate";

        private static void AddWallStructures()
        {
            Add(new GkBuildingDef
            {
                Key = WallTower, Name = "Wall Tower", Placed = true, Tower = true, HealthMultiplier = 2f,
                Description = "A crenellated stone tower on the city wall. Archers on top shoot at enemies.",
                Templates = new[] { "watch_tower_human" }, Fundament = new[] { 1, 1, 1, 0 }, Cost = new ConstructionCost(0, 0, 0, 0)
            });
            Add(new GkBuildingDef
            {
                Key = PalisadeTower, Name = "Palisade Tower", Placed = true, Tower = true,
                Description = "A wooden watch platform on the palisade. Archers on top shoot at enemies.",
                Templates = new[] { "watch_tower_human" }, Fundament = new[] { 1, 1, 1, 0 }, Cost = new ConstructionCost(0, 0, 0, 0)
            });
            Add(new GkBuildingDef
            {
                Key = CityGate, Name = "City Gate", Placed = true, Tower = true, HealthMultiplier = 3f,
                Description = "A stone gatehouse between two towers, guarding the road through the city wall.",
                Templates = new[] { "watch_tower_human" }, Fundament = new[] { 2, 2, 1, 0 }, Cost = new ConstructionCost(0, 0, 0, 0)
            });
            Add(new GkBuildingDef
            {
                Key = PalisadeGate, Name = "Palisade Gate", Placed = true, Tower = true, HealthMultiplier = 1.5f,
                Description = "A timber gate in the palisade, lit by torches.",
                Templates = new[] { "watch_tower_human" }, Fundament = new[] { 2, 2, 1, 0 }, Cost = new ConstructionCost(0, 0, 0, 0)
            });
        }

        public static GkBuildingDef Get(string pKey)
        {
            foreach (GkBuildingDef def in _defs) if (def.Key == pKey) return def;
            return null;
        }

        private static void Add(GkBuildingDef pDef)
        {
            _defs.Add(pDef);
            _byOrder[pDef.OrderId] = pDef;
        }

        /// <summary>Style of an architecture or species id: the races of Fantasy Realms get their own looks.</summary>
        /// <summary>Each race builds the Grand Kingdoms buildings in its own architecture, under its own names.</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> StyleNames = new Dictionary<string, Dictionary<string, string>>
        {
            { "elven", new Dictionary<string, string> { { "townhouse", "Elven House" }, { "rowhouse", "Elven Row" },
                { "noble_manor", "Elven Manor" }, { "bell_tower", "Lantern Tree" }, { "grand_spire", "Elven Grand Spire" } } },
            { "orc", new Dictionary<string, string> { { "townhouse", "Orc House" }, { "rowhouse", "Orc Row" },
                { "noble_manor", "Warlord's Hall" }, { "bell_tower", "War Drum Tower" }, { "grand_spire", "Great War Spire" } } },
            { "dwarven", new Dictionary<string, string> { { "townhouse", "Stone House" }, { "rowhouse", "Hillside Row" },
                { "noble_manor", "Thane's Hall" }, { "bell_tower", "Rune Tower" }, { "grand_spire", "Thane's Spire" } } },
            { "darkknight", new Dictionary<string, string> { { "townhouse", "Blood Order House" }, { "rowhouse", "Blood Order Row" },
                { "noble_manor", "Vampire Manor" }, { "bell_tower", "Blood Clock Spire" }, { "grand_spire", "Blood Spire" } } },
        };

        public static string NameFor(GkBuildingDef pDef, string pStyle)
        {
            Dictionary<string, string> names;
            string name;
            if (StyleNames.TryGetValue(pStyle, out names) && names.TryGetValue(pDef.Key, out name)) return name;
            return (pStyle == "human" ? string.Empty : StyleName(pStyle) + " ") + pDef.Name;
        }

        /// <summary>The racial style of a city, from its species' architecture.</summary>
        public static string StyleOf(City pCity)
        {
            if (pCity == null) return "human";
            ActorAsset species = pCity.getActorAsset();
            string arch = species != null && species.architecture_asset != null ? species.architecture_asset.id : pCity.getSpecies();
            return StyleFor(arch);
        }

        public static string StyleFor(string pArchitecture)
        {
            string id = (pArchitecture ?? string.Empty).ToLowerInvariant();
            if (id.Contains("dark_knight") || id.Contains("vampire") || id.Contains("necromancer") || id.Contains("demon") || id.Contains("evil_mage")) return "darkknight";
            if (id.Contains("elf") || id.Contains("wild_hunt") || id.Contains("druid") || id.Contains("fairy")) return "elven";
            if (id.Contains("dwarf")) return "dwarven";
            if (id.Contains("orc")) return "orc";
            return "human";
        }

        public static void Register()
        {
            int assets = 0;
            foreach (GkBuildingDef def in _defs)
            {
                BuildingAsset template = Template(def.Templates);
                if (template == null) { GkLog.Warn("no vanilla template for " + def.Key); continue; }
                foreach (string style in Styles)
                {
                    BuildingAsset asset = Create(def, template, style);
                    if (asset == null) continue;
                    assets++;
                    string name = NameFor(def, style);
                    Gk.Text("building_" + asset.id, name);
                    Gk.Text(asset.id, name);
                    Gk.Text("building_info_" + asset.id, def.Description);
                }
                if (def.Placed) continue;
                foreach (ArchitectureAsset arch in AssetManager.architecture_library.list)
                {
                    if (arch == null || arch.isTemplateAsset() || arch.building_ids_for_construction == null) continue;
                    string id = def.StyleId(StyleFor(arch.id));
                    if (AssetManager.buildings.get(id) == null) id = def.Id;
                    arch.addBuildingOrderKey(def.OrderId, id);
                }
                foreach (CityBuildOrderAsset orders in AssetManager.city_build_orders.list)
                {
                    bool exists = false;
                    foreach (BuildOrder order in orders.list) if (order.id == def.OrderId) { exists = true; break; }
                    if (exists) continue;
                    BuildOrder added = orders.addBuilding(def.OrderId, 0, def.MinPopulation, def.MinBuildings, false, def.IsHouse, 0);
                    added.requirements_types = new[] { "type_bonfire" };
                }
            }
            GkLog.Info("buildings registered: " + _defs.Count + " types, " + assets + " assets");
        }

        private static string StyleName(string pStyle)
        {
            switch (pStyle)
            {
                case "elven": return "Elven";
                case "dwarven": return "Dwarven";
                case "orc": return "Orcish";
                case "darkknight": return "Blood Order";
                default: return "Human";
            }
        }

        private static BuildingAsset Template(string[] pIds)
        {
            foreach (string id in pIds)
            {
                BuildingAsset asset = AssetManager.buildings.get(id);
                if (asset != null) return asset;
            }
            return null;
        }

        private static BuildingAsset Create(GkBuildingDef pDef, BuildingAsset pTemplate, string pStyle)
        {
            string id = pDef.StyleId(pStyle);
            if (AssetManager.buildings.get(id) != null) return AssetManager.buildings.get(id);
            string art = pDef.Art(pStyle);
            if (!HasArt(art))
            {
                if (pStyle != "human") return null;   // the other styles fall back to the human design
                GkLog.Warn("art missing for " + id + " (" + art + ")");
                return null;
            }
            BuildingAsset asset;
            AssetManager.buildings.clone(out asset, pTemplate);
            asset.id = id;
            asset.type = pDef.Type;
            asset.cost = new ConstructionCost(pDef.Cost.wood, pDef.Cost.stone, pDef.Cost.common_metals, pDef.Cost.gold);
            asset.can_be_upgraded = false;
            asset.upgrade_to = string.Empty;
            asset.upgraded_from = string.Empty;
            asset.upgrade_level = 0;
            asset.priority = pTemplate.priority;
            asset.tower = pDef.Tower && pTemplate.tower;
            asset.can_be_placed_on_blocks = pDef.Placed;
            asset.build_road_to = true;
            asset.build_place_borders = false;
            asset.build_place_single = false;
            asset.build_place_batch = false;
            asset.build_prefer_replace_house = false;
            asset.check_for_close_building = !pDef.Placed;
            asset.book_slots = 0;
            asset.storage = false;
            asset.spawn_units = false;
            if (pDef.IsHouse || pDef.HousingMultiplier > 1f && pTemplate.housing_slots > 0)
                asset.housing_slots = Mathf.Max(1, Mathf.RoundToInt(pTemplate.housing_slots * pDef.HousingMultiplier));
            else
                asset.housing_slots = 0;
            // runtime fields clone() leaves alone
            asset.atlas_asset = pTemplate.atlas_asset;
            asset.has_step_action = pTemplate.has_step_action;
            asset.has_biome_tags = pTemplate.has_biome_tags;
            asset.has_biome_tags_spread = pTemplate.has_biome_tags_spread;
            asset.buildings = new HashSet<Building>();
            asset.base_stats = pTemplate.base_stats != null ? (BaseStats)pTemplate.base_stats.Clone() : new BaseStats();
            if (pDef.HealthMultiplier != 1f && asset.base_stats.hasStat("health"))
                asset.base_stats["health"] = asset.base_stats["health"] * pDef.HealthMultiplier;
            asset.sprites_are_initiated = false;
            asset.building_sprites = null;
            asset.sprite_path = art;
            asset.has_ruins_graphics = true;
            asset.shadow = true;
            int[] f = pDef.Fundament;
            asset.fundament = new BuildingFundament(f[0], f[1], f[2], f[3]);
            AssetManager.buildings.add(asset);
            _assetIds.Add(asset.id);
            return asset;
        }

        internal static bool HasArt(string pPath)
        {
            try
            {
                Sprite[] sprites = SpriteTextureLoader.getSpriteList(pPath, true);
                if (sprites == null) return false;
                foreach (Sprite sprite in sprites)
                    if (sprite != null && sprite.name.StartsWith("main_0")) return true;
            }
            catch (Exception e)
            {
                GkLog.Warn("art lookup failed for " + pPath + ": " + e.Message);
            }
            return false;
        }

        public static int Limit(GkBuildingDef pDef, City pCity)
        {
            int limit = pDef.Limit;
            if (pDef.PerPopulation > 0) limit += pCity.getPopulationPeople() / pDef.PerPopulation;
            return limit;
        }

        /// <summary>This mod's conditions for one of its orders; vanilla checks (population, resources) run after.</summary>
        public static bool Allowed(GkBuildingDef pDef, City pCity)
        {
            if (pDef.IsHouse ? !GkConfig.Townhouses : !GkConfig.Landmarks) return false;
            if (pCity.getPopulationPeople() < pDef.MinPopulation) return false;
            if (pDef.CapitalOnly && !pCity.isCapitalCity()) return false;
            if (!pDef.IsHouse && pCity.countBuildingsType(pDef.Type, false) >= Limit(pDef, pCity)) return false;
            return Gk.Chance(pDef.Appeal);
        }

        [HarmonyPatch(typeof(CityBehBuild), "canUseBuildAsset")]
        internal static class CanUseBuildAssetPatch
        {
            private static bool Prefix(BuildOrder pBuildAsset, City pCity, ref bool __result)
            {
                if (pBuildAsset == null || pBuildAsset.id == null || !pBuildAsset.id.StartsWith("order_gk_")) return true;
                __result = false;
                GkBuildingDef def;
                if (!Main.Ready || !Gk.IsAlive(pCity) || !_byOrder.TryGetValue(pBuildAsset.id, out def)) return false;
                return Allowed(def, pCity);
            }
        }
    }
}
