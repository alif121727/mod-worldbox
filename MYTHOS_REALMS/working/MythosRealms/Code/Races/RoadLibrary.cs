using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Every race paves its own kind of road. Roads are a top tile drawn as a coloured pixel; each racial road is a copy
    /// of the vanilla road tile (same walking speed, same rules). Every style has three shades, scattered tile by tile,
    /// so a road reads as a texture rather than a flat line. A prefix on MapAction.createRoadTile lays the road of the
    /// race of the city that owns the tile:
    ///   human        the vanilla dirt-and-gravel road
    ///   elven        living grass and moss, with pale blossoms
    ///   dwarven      golden sandstone slabs
    ///   orc          paved with bones and skulls over dark mud
    ///   Blood Order  blood-soaked crimson cobbles
    /// Roads built before the mod (or by other races) keep their look. While the Grand Kingdoms "Racial roads" setting is
    /// on, its own three-tier roads (Code/GrandKingdoms/Roads) are laid instead and these stand aside.
    /// </summary>
    public static class RoadLibrary
    {
        private sealed class RoadStyle
        {
            public string Name;
            public string[] Colors;     // main, second, accent
            public int[] Weights;       // out of 100
            public TopTileType[] Tiles;
        }

        private static readonly Dictionary<string, RoadStyle> Styles = new Dictionary<string, RoadStyle>
        {
            { "elven", new RoadStyle { Name = "Grass Road", Colors = new[] { "#7DB84C", "#93C95A", "#DCE8B0" }, Weights = new[] { 55, 35, 10 } } },
            { "dwarven", new RoadStyle { Name = "Dwarven Road", Colors = new[] { "#B59860", "#A08450", "#C8AE74" }, Weights = new[] { 50, 35, 15 } } },
            { "orc", new RoadStyle { Name = "Bone Road", Colors = new[] { "#DCD2B8", "#BFB293", "#6A5A44" }, Weights = new[] { 45, 35, 20 } } },
            { "darkknight", new RoadStyle { Name = "Blood Road", Colors = new[] { "#8E1424", "#6E0C1A", "#B8283A" }, Weights = new[] { 50, 35, 15 } } },
        };

        public static int Registered { get; private set; }

        public static void Register()
        {
            TopTileType road = TopTileLibrary.road ?? AssetManager.top_tiles.get("road");
            if (road == null) { MfeLog.Warn("roads: vanilla road tile not found"); return; }
            foreach (KeyValuePair<string, RoadStyle> kv in Styles)
            {
                RoadStyle style = kv.Value;
                style.Tiles = new TopTileType[style.Colors.Length];
                for (int i = 0; i < style.Colors.Length; i++)
                {
                    // shade 0 keeps the original id so roads in older saves load as the main shade
                    string id = "mfe_road_" + kv.Key + (i == 0 ? string.Empty : "_" + i);
                    TopTileType t = AssetManager.top_tiles.get(id);
                    if (t == null)
                    {
                        if (TileTypeBase.last_index_id >= 250) { MfeLog.Warn("roads: no free tile slots"); break; }
                        t = new TopTileType();
                        RaceLibrary.CopyFields(road, t);
                        t.id = id;
                        t.color_hex = style.Colors[i];
                        t.color = Toolbox.makeColor(style.Colors[i]);
                        t.hashset = new HashSetWorldTile();
                        t._current_tiles = new List<WorldTile>();
                        t._hashset_dirty = false;
                        AssetManager.top_tiles.add(t);
                        Registered++;
                    }
                    if (t.sprites == null || t.sprites == road.sprites) GiveSprite(t, road, style.Colors[i]);
                    style.Tiles[i] = t;
                    Locale.Add(id, style.Name);
                    Locale.Add("tile_" + id, style.Name);
                }
            }
            MfeLog.Info("racial roads: " + Registered + " tiles, sprites " + _w + "x" + _h + (_pattern != null ? " from the vanilla road" : " (flat colour)"));
        }

        // ---- road sprites ---------------------------------------------------------------------------
        // A tile's look in the world comes from its TileSprites ("tiles/<id>", loaded at startup); TileTypeBase.color
        // only colours the minimap. A copied road shares the vanilla road's sprites and looks exactly like it, so each
        // road gets its own sprite: the vanilla road's light/dark pattern recoloured, same size, pivot and ppu.
        private static bool _read;
        private static Color32[] _pattern;
        private static int _w = 1, _h = 1;
        private static float _ppu = 1f, _avg = 1f;
        private static Vector2 _pivot = new Vector2(0.5f, 0.5f);

        private static void ReadVanillaRoad(TopTileType pRoad)
        {
            _read = true;
            Sprite src = pRoad.sprites != null && pRoad.sprites.main != null ? pRoad.sprites.main.sprite : null;
            if (src == null) return;
            Rect r = src.textureRect;
            _w = Mathf.Max(1, Mathf.RoundToInt(r.width));
            _h = Mathf.Max(1, Mathf.RoundToInt(r.height));
            _ppu = src.pixelsPerUnit;
            _pivot = new Vector2(src.pivot.x / Mathf.Max(1f, src.rect.width), src.pivot.y / Mathf.Max(1f, src.rect.height));
            Color32[] all = UnitLooks.ReadPixels(src.texture);
            if (all == null) return;
            int tw = src.texture.width, x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
            _pattern = new Color32[_w * _h];
            float sum = 0f;
            int n = 0;
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int i = (y0 + y) * tw + x0 + x;
                    Color32 c = i >= 0 && i < all.Length ? all[i] : new Color32(0, 0, 0, 0);
                    _pattern[y * _w + x] = c;
                    if (c.a > 0) { sum += Lum(c); n++; }
                }
            _avg = n > 0 ? Mathf.Max(1f, sum / n) : 1f;
        }

        private static float Lum(Color32 c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        private static void GiveSprite(TopTileType pTile, TopTileType pRoad, string pHex)
        {
            if (!_read) ReadVanillaRoad(pRoad);
            Color32 col = Toolbox.makeColor(pHex);
            Color32[] px = new Color32[_w * _h];
            for (int i = 0; i < px.Length; i++)
            {
                float k = 1f;
                byte a = 255;
                if (_pattern != null) { a = _pattern[i].a; k = Lum(_pattern[i]) / _avg; }
                px[i] = new Color32((byte)Mathf.Clamp(col.r * k, 0, 255), (byte)Mathf.Clamp(col.g * k, 0, 255), (byte)Mathf.Clamp(col.b * k, 0, 255), a);
            }
            Texture2D tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = pTile.id;
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, _w, _h), _pivot, _ppu, 0, SpriteMeshType.FullRect);
            sprite.name = pTile.id;
            pTile.sprites = new TileSprites();
            pTile.sprites.addVariation(sprite, pTile.id);
        }

        /// <summary>The road tile for this spot of the city's race (null = the vanilla road).</summary>
        public static TopTileType For(City pCity, WorldTile pTile)
        {
            if (!Mfe.IsAlive(pCity)) return null;
            RoadStyle style;
            if (!Styles.TryGetValue(FantasyBuildings.RaceStyle(FantasyBuildings.ArchitectureOf(pCity)), out style) || style.Tiles == null) return null;
            // a stable per-tile hash picks the shade, so the pattern does not change when a road is rebuilt
            int h = (pTile.x * 73856093) ^ (pTile.y * 19349663);
            int roll = ((h % 100) + 100) % 100;
            for (int i = 0; i < style.Tiles.Length; i++)
            {
                roll -= style.Weights[i];
                if (roll < 0 && style.Tiles[i] != null) return style.Tiles[i];
            }
            return style.Tiles[0];
        }

        [HarmonyPatch(typeof(MapAction), "createRoadTile")]
        internal static class RoadPatch
        {
            private static bool Prefix(WorldTile pTile)
            {
                try
                {
                    if (!Main.ContentReady || pTile == null || pTile.zone == null) return true;
                    // Grand Kingdoms' path/street/square roads take over while its "Racial roads" setting is on
                    if (GrandKingdoms.Main.Ready && GrandKingdoms.GkConfig.Roads) return true;
                    TopTileType road = For(pTile.zone.city, pTile);
                    if (road == null) return true;
                    MapAction.terraformTop(pTile, road, AssetManager.terraform.get("road"), false);
                    return false;
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("racial road", e);
                    return true;
                }
            }
        }
    }
}
