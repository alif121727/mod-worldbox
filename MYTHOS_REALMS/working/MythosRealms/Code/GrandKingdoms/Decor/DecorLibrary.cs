using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>Where a decoration belongs: along the streets between homes, on the town square, or both.</summary>
    public enum DecorPlace { Street, Square, Both }

    public sealed class DecorDef
    {
        public string Key;
        public string Name;
        public DecorPlace Place;
        public int Weight;
        /// <summary>Footprint (left, right, top, bottom).</summary>
        public int[] Fundament;
        /// <summary>At most this many per city (plus one per PerBuildings city buildings when set); 0 = no cap.</summary>
        public int Cap;
        public int PerBuildings;
        public bool Light;
        /// <summary>Retired decorations are never placed again (they stay registered so old saves still load).</summary>
        public bool Retired;

        public string Id { get { return "gk_decor_" + Key; } }
        public string Art { get { return "GrandKingdoms/Decor/" + Gk.Camel(Key); } }
    }

    /// <summary>
    /// Street decorations: banner poles, market stalls, carts, crates and pots, wells, town trees,
    /// flower beds, bunting, statues, notice boards and fountains.
    ///
    /// They are city buildings of the owner's kingdom (banners, awnings and pennants take its colours, they burn and
    /// fall with the city) but cities ignore them when planning (ignored_by_cities, lowest priority): any real
    /// building may be placed over one, which removes it. They are never counted as neighbours by the spacing rule.
    /// </summary>
    public static class DecorLibrary
    {
        public const string Type = "type_gk_decor";

        private static readonly List<DecorDef> _defs = new List<DecorDef>
        {
            // Fewer banner poles than the other props: cities used to fill up with kingdom flags on every street
            // corner (the user's "too many flags"), so they are capped at one, plus one per 30 city buildings.
            new DecorDef { Key = "banner_pole", Name = "Banner Pole", Place = DecorPlace.Both, Weight = 2, Fundament = new[] { 0, 0, 0, 0 }, Cap = 1, PerBuildings = 30 },
            // Retired in 1.2.2 at the user's request: lamp posts are never placed again (RetiredCleanup takes down the
            // standing ones). The entry stays in the list so the per-style name arrays below keep their order.
            new DecorDef { Key = "lamp_post", Name = "Lamp Post", Place = DecorPlace.Both, Weight = 5, Fundament = new[] { 0, 0, 0, 0 }, Light = true, Retired = true },
            new DecorDef { Key = "market_stall", Name = "Market Stall", Place = DecorPlace.Square, Weight = 4, Fundament = new[] { 1, 1, 0, 0 }, Cap = 2, PerBuildings = 12 },
            new DecorDef { Key = "cart", Name = "Merchant Cart", Place = DecorPlace.Street, Weight = 2, Fundament = new[] { 1, 1, 0, 0 } },
            new DecorDef { Key = "crates_pots", Name = "Crates and Pots", Place = DecorPlace.Street, Weight = 4, Fundament = new[] { 1, 1, 0, 0 } },
            new DecorDef { Key = "well", Name = "Town Well", Place = DecorPlace.Square, Weight = 2, Fundament = new[] { 1, 1, 0, 0 }, Cap = 1, PerBuildings = 30 },
            new DecorDef { Key = "town_tree", Name = "Town Tree", Place = DecorPlace.Both, Weight = 4, Fundament = new[] { 1, 1, 0, 0 } },
            new DecorDef { Key = "flower_bed", Name = "Flower Bed", Place = DecorPlace.Street, Weight = 3, Fundament = new[] { 1, 1, 0, 0 } },
            new DecorDef { Key = "bunting", Name = "Festival Bunting", Place = DecorPlace.Square, Weight = 3, Fundament = new[] { 2, 2, 0, 0 }, Cap = 2, PerBuildings = 15 },
            new DecorDef { Key = "statue", Name = "Hero Statue", Place = DecorPlace.Square, Weight = 1, Fundament = new[] { 0, 0, 0, 0 }, Cap = 1, PerBuildings = 35 },
            new DecorDef { Key = "notice_board", Name = "Notice Board", Place = DecorPlace.Both, Weight = 1, Fundament = new[] { 0, 0, 0, 0 }, Cap = 1, PerBuildings = 25 },
            new DecorDef { Key = "fountain", Name = "Fountain", Place = DecorPlace.Square, Weight = 2, Fundament = new[] { 1, 1, 1, 0 }, Cap = 1, PerBuildings = 50 },
        };

        private static readonly Dictionary<string, DecorDef> _byAsset = new Dictionary<string, DecorDef>();
        private static readonly List<BuildingAsset> _assets = new List<BuildingAsset>();

        public static IList<DecorDef> All { get { return _defs; } }
        public static IList<BuildingAsset> Assets { get { return _assets; } }

        public static bool IsDecor(BuildingAsset pAsset)
        {
            return pAsset != null && pAsset.type == Type;
        }

        public static DecorDef Of(BuildingAsset pAsset)
        {
            DecorDef def;
            return pAsset != null && _byAsset.TryGetValue(pAsset.id, out def) ? def : null;
        }

        /// <summary>Races with their own set of street decorations; the others use the base (human) set.</summary>
        public static readonly string[] RaceStyles = { "elven", "orc", "dwarven", "darkknight" };

        private static readonly Dictionary<string, string[]> StyleNames = new Dictionary<string, string[]>
        {
            // same order as _defs: banner pole, lamp post, market stall, cart, crates and pots, well, town tree,
            // flower bed, bunting, statue, notice board, fountain
            { "elven", new[] { "Leaf Banner", "Branch Lantern", "Leaf Stall", "Flower Cart", "Fruit Baskets", "Moonwell", "Glowblossom Tree",
                "Glowcap Bed", "Vine Garland", "Archer Statue", "Rune Stone", "Crystal Pond" } },
            { "orc", new[] { "Skull Banner", "Spear Torch", "Meat Stall", "War Cart", "Loot Pile", "Water Barrel", "War Totem",
                "Bone Pile", "Rag Line", "Tusk Arch", "Trophy Rack", "Fire Pit" } },
            { "dwarven", new[] { "Stone Banner", "Brazier Post", "Ale Stall", "Mine Cart", "Barrels and Ingots", "Rune Well", "Snowy Pine",
                "Mushroom Planter", "Shield Chain", "Ancestor Statue", "Rune Stone", "Anvil and Forge" } },
            { "darkknight", new[] { "Blood Banner", "Red Lantern", "Night Market Stall", "Hearse", "Coffins and Urns", "Blood Well", "Dead Tree",
                "Blood Roses", "Chained Pennants", "Gargoyle", "Gravestone", "Blood Fountain" } },
        };

        /// <summary>The decoration asset of this kind for a city of this style (its race's version when there is one).</summary>
        public static BuildingAsset AssetFor(DecorDef pDef, string pStyle)
        {
            if (pStyle != null && pStyle != "human")
            {
                BuildingAsset own = AssetManager.buildings.get(pDef.Id + "_" + pStyle);
                if (own != null) return own;
            }
            return AssetManager.buildings.get(pDef.Id);
        }

        public static int CapFor(DecorDef pDef, int pCityBuildings)
        {
            if (pDef.Cap <= 0) return int.MaxValue;
            return pDef.Cap + (pDef.PerBuildings > 0 ? pCityBuildings / pDef.PerBuildings : 0);
        }

        public static void Register()
        {
            BuildingAsset template = AssetManager.buildings.get("statue") ?? AssetManager.buildings.get("barracks_human");
            if (template == null) { GkLog.Warn("no template for decorations"); return; }
            BuildingAsset fire = AssetManager.buildings.get("bonfire");
            for (int i = 0; i < _defs.Count; i++)
            {
                DecorDef def = _defs[i];
                Create(def, template, fire, "human", def.Id, def.Art, def.Name);
                foreach (string style in RaceStyles)
                {
                    string art = def.Art + Gk.Camel(style);
                    if (!KingdomBuildings.HasArt(art)) continue;
                    Create(def, template, fire, style, def.Id + "_" + style, art, StyleNames[style][i]);
                }
            }
            GkLog.Info("decorations registered: " + _assets.Count);
        }

        private static void Create(DecorDef def, BuildingAsset template, BuildingAsset fire, string pStyle, string pId, string pArt, string pName)
        {
            {
                if (AssetManager.buildings.get(pId) != null) return;
                BuildingAsset asset;
                AssetManager.buildings.clone(out asset, template);
                asset.id = pId;
                asset.type = Type;
                asset.cost = new ConstructionCost(0, 0, 0, 0);
                asset.priority = -100;                  // anything a city builds may replace it
                asset.ignored_by_cities = true;
                asset.city_building = true;
                asset.check_for_close_building = false;
                asset.build_road_to = false;
                asset.can_be_upgraded = false;
                asset.upgrade_to = string.Empty;
                asset.upgraded_from = string.Empty;
                asset.upgrade_level = 0;
                asset.housing_slots = 0;
                asset.max_houses = 0;
                asset.can_be_living_house = false;
                asset.book_slots = 0;
                asset.storage = false;
                asset.tower = false;
                asset.spawn_units = false;
                asset.smoke = false;
                asset.has_resources_to_collect = false;
                asset.has_ruins_graphics = false;      // removed cleanly, never leaves ruins
                asset.construction_progress_needed = 5;
                asset.limit_per_zone = 0;
                asset.atlas_asset = template.atlas_asset;
                asset.has_step_action = template.has_step_action;
                asset.has_biome_tags = template.has_biome_tags;
                asset.has_biome_tags_spread = template.has_biome_tags_spread;
                asset.buildings = new HashSet<Building>();
                asset.base_stats = template.base_stats != null ? (BaseStats)template.base_stats.Clone() : new BaseStats();
                if (asset.base_stats.hasStat("health")) asset.base_stats["health"] = 60f;
                asset.sprites_are_initiated = false;
                asset.building_sprites = null;
                asset.sprite_path = pArt;
                asset.shadow = def.Fundament[0] + def.Fundament[1] > 0 || def.Key == "statue" || def.Key == "town_tree";
                int[] f = def.Fundament;
                asset.fundament = new BuildingFundament(f[0], f[1], f[2], f[3]);
                if (def.Light && fire != null && fire.draw_light_area)
                {
                    asset.draw_light_area = true;
                    asset.draw_light_size = fire.draw_light_size * 0.6f;
                    asset.draw_light_area_offset_x = 0f;
                    asset.draw_light_area_offset_y = fire.draw_light_area_offset_y;
                }
                else
                {
                    asset.draw_light_area = false;
                }
                AssetManager.buildings.add(asset);
                _byAsset[asset.id] = def;
                _assets.Add(asset);
                Gk.Text("building_" + asset.id, pName);
                Gk.Text(asset.id, pName);
            }
        }
    }
}
