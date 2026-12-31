using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>Where a road tile lies in its town, which decides how it is paved.</summary>
    public enum RoadKind { Path = 0, Street = 1, Square = 2 }

    /// <summary>
    /// Racial roads: every race paves three kinds of road in its own style.
    ///   Path   - outskirts and roads between districts (no building within 2 tiles)
    ///   Street - between the houses (a city building within 2 tiles)
    ///   Square - the town square around the centre (the area <see cref="PlazaSystem"/> paves)
    ///
    ///   human        dirt path        / grey cobbled street     / pale flagstone square
    ///   elven        moss path        / woven root street       / blossom glade
    ///   dwarven      gravel path      / sandstone street        / gold-inlaid square
    ///   orc          mud track        / bone road               / skull yard
    ///   Blood Order  ash path         / blood cobbles           / obsidian court
    ///
    /// Each road is a copy of the vanilla road tile (same walking speed and rules) in two shades scattered tile by
    /// tile. A prefix on MapAction.createRoadTile lays the right one; it runs after Fantasy Realms' racial-road
    /// prefix (low priority) and replaces it while "Racial roads" is on. <see cref="RoadSystem"/> re-paves existing
    /// roads (vanilla, Fantasy Realms, or an outskirts path the town has grown around) to match.
    /// Tile types are limited to 256 in total; these 36 are registered only while slots remain.
    ///
    /// How a tile looks in the world comes from its TileSprites (TopTileLibrary loads "tiles/&lt;id&gt;" at startup;
    /// TileTypeBase.color only colours the minimap). A copied road would share the vanilla road's sprites and look
    /// exactly like it, so each road gets its own sprite: the vanilla road sprite (read through a render texture)
    /// recoloured with the road's colour, same size, pivot and pixels-per-unit.
    /// </summary>
    public static class RoadLibrary
    {
        private sealed class RoadType
        {
            public string Name;
            public string[] Colors;          // shade 0 (65%), shade 1 (35%)
            public TopTileType[] Tiles;
        }

        private static readonly Dictionary<string, RoadType[]> Styles = new Dictionary<string, RoadType[]>
        {
            { "human", new[] {
                new RoadType { Name = "Dirt Path", Colors = new[] { "#9C7E5E", "#8A6E52" } },
                new RoadType { Name = "Cobbled Street", Colors = new[] { "#9A978E", "#827F78" } },
                new RoadType { Name = "Flagstone Square", Colors = new[] { "#C4BEAE", "#ADA797" } } } },
            { "elven", new[] {
                new RoadType { Name = "Moss Path", Colors = new[] { "#8E9C5A", "#77864A" } },
                new RoadType { Name = "Root Street", Colors = new[] { "#9A8462", "#7E6A4C" } },
                new RoadType { Name = "Blossom Glade", Colors = new[] { "#A8C878", "#E6C8DC" } } } },
            { "dwarven", new[] {
                new RoadType { Name = "Gravel Path", Colors = new[] { "#9A8C74", "#857862" } },
                new RoadType { Name = "Sandstone Street", Colors = new[] { "#B59860", "#A08450" } },
                new RoadType { Name = "Gold-Inlaid Square", Colors = new[] { "#C8AE74", "#DDB848" } } } },
            { "orc", new[] {
                new RoadType { Name = "Mud Track", Colors = new[] { "#6A5644", "#584636" } },
                new RoadType { Name = "Bone Road", Colors = new[] { "#D8CEB2", "#BCAE8E" } },
                new RoadType { Name = "Skull Yard", Colors = new[] { "#857560", "#E4DAC0" } } } },
            { "darkknight", new[] {
                new RoadType { Name = "Ash Path", Colors = new[] { "#5E5862", "#4C4650" } },
                new RoadType { Name = "Blood Cobbles", Colors = new[] { "#8E1424", "#6E0C1A" } },
                new RoadType { Name = "Obsidian Court", Colors = new[] { "#3C3046", "#56445F" } } } },
        };

        public static int Registered { get; private set; }

        public static void Register()
        {
            TopTileType road = TopTileLibrary.road ?? AssetManager.top_tiles.get("road");
            if (road == null) { GkLog.Warn("roads: vanilla road tile not found"); return; }
            foreach (KeyValuePair<string, RoadType[]> style in Styles)
            {
                for (int k = 0; k < style.Value.Length; k++)
                {
                    RoadType type = style.Value[k];
                    type.Tiles = new TopTileType[type.Colors.Length];
                    for (int i = 0; i < type.Colors.Length; i++)
                    {
                        string id = "gk_road_" + style.Key + "_" + ((RoadKind)k).ToString().ToLowerInvariant() + "_" + i;
                        TopTileType t = AssetManager.top_tiles.get(id);
                        if (t == null)
                        {
                            if (TileTypeBase.last_index_id >= 250) { GkLog.Warn("roads: no free tile slots left, " + id + " and later skipped"); return; }
                            t = new TopTileType();
                            CopyFields(road, t);
                            t.id = id;
                            t.color_hex = type.Colors[i];
                            t.color = Toolbox.makeColor(type.Colors[i]);
                            t.hashset = new HashSetWorldTile();
                            t._current_tiles = new List<WorldTile>();
                            t._hashset_dirty = false;
                            AssetManager.top_tiles.add(t);
                            Registered++;
                        }
                        if (t.sprites == null || t.sprites == road.sprites)
                            GiveSprite(t, road, type.Colors[i]);
                        type.Tiles[i] = t;
                        Gk.Text(id, type.Name);
                        Gk.Text("tile_" + id, type.Name);
                    }
                }
            }
            GkLog.Info("racial roads: " + Registered + " road tiles, sprites " + _w + "x" + _h + (_pattern != null ? " from the vanilla road" : " (flat colour)"));
        }

        // ---- road sprites -------------------------------------------------------------------------------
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
            Color32[] all = ReadTexture(src.texture);
            if (all == null) return;
            int tw = src.texture.width, x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
            _pattern = new Color32[_w * _h];
            float sum = 0f;
            int n = 0;
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    int i = (y0 + y) * tw + x0 + x;
                    Color32 c = i >= 0 && i < all.Length ? all[i] : new Color32(0, 0, 0, 0);
                    _pattern[y * _w + x] = c;
                    if (c.a > 0) { sum += Lum(c); n++; }
                }
            }
            _avg = n > 0 ? Mathf.Max(1f, sum / n) : 1f;
        }

        private static float Lum(Color32 c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        /// <summary>Pixels of any texture, readable or not (copied through a render texture).</summary>
        private static Color32[] ReadTexture(Texture2D pTex)
        {
            if (pTex == null) return null;
            try
            {
                if (pTex.isReadable) return pTex.GetPixels32();
                RenderTexture rt = RenderTexture.GetTemporary(pTex.width, pTex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(pTex, rt);
                RenderTexture.active = rt;
                Texture2D copy = new Texture2D(pTex.width, pTex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, pTex.width, pTex.height), 0, 0);
                copy.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Color32[] result = copy.GetPixels32();
                UnityEngine.Object.Destroy(copy);
                return result;
            }
            catch (Exception e)
            {
                GkLog.Warn("roads: could not read the vanilla road texture (" + e.Message + "), using flat colours");
                return null;
            }
        }

        /// <summary>A sprite for this road: the vanilla road's light and dark pattern in the road's colour.</summary>
        private static void GiveSprite(TopTileType pTile, TopTileType pRoad, string pHex)
        {
            if (!_read) ReadVanillaRoad(pRoad);
            Color baseColor = Toolbox.makeColor(pHex);
            Color32 col = baseColor;
            Color32[] px = new Color32[_w * _h];
            for (int i = 0; i < px.Length; i++)
            {
                float k;
                byte a = 255;
                if (_pattern != null)
                {
                    Color32 v = _pattern[i];
                    a = v.a;
                    k = Lum(v) / _avg;
                }
                else
                {
                    int h = (i * 73856093) ^ (pTile.id.GetHashCode() * 19349663);
                    k = 0.9f + (((h % 5) + 5) % 5) * 0.05f;
                }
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

        /// <summary>Copy every instance field (the vanilla road's rules) onto a new tile type.</summary>
        private static void CopyFields(object pFrom, object pTo)
        {
            for (Type type = pFrom.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsLiteral || f.IsInitOnly) continue;
                    f.SetValue(pTo, f.GetValue(pFrom));
                }
            }
        }

        // ---- choosing the road for a tile -----------------------------------------------------------------
        private static readonly Dictionary<City, KeyValuePair<double, int>> _squareRadius = new Dictionary<City, KeyValuePair<double, int>>();

        public static void ClearCache() { _squareRadius.Clear(); }

        /// <summary>Radius of the town square (0 = none yet), the same rule <see cref="PlazaSystem"/> paves with.</summary>
        public static int SquareRadius(City pCity)
        {
            double now = World.world.map_stats.world_time;
            KeyValuePair<double, int> cached;
            if (_squareRadius.TryGetValue(pCity, out cached) && now - cached.Key < 30) return cached.Value;
            int radius = PlazaSystem.Radius(pCity);
            _squareRadius[pCity] = new KeyValuePair<double, int>(now, radius);
            return radius;
        }

        public static RoadKind KindOf(City pCity, WorldTile pTile)
        {
            int r = SquareRadius(pCity);
            WorldTile center = r > 0 ? pCity.getTile(false) : null;
            if (center != null && PlazaSystem.InSquare(pTile.x - center.x, pTile.y - center.y, r)) return RoadKind.Square;
            for (int x = pTile.x - 2; x <= pTile.x + 2; x++)
            {
                for (int y = pTile.y - 2; y <= pTile.y + 2; y++)
                {
                    WorldTile t = Gk.Tile(x, y);
                    Building b = t != null ? t.building : null;
                    if (b != null && b.asset != null && b.asset.city_building && !DecorLibrary.IsDecor(b.asset) && b.isUsable()) return RoadKind.Street;
                }
            }
            return RoadKind.Path;
        }

        /// <summary>The road for this tile of this city (null when the city has no style or roads are off).</summary>
        public static TopTileType For(City pCity, WorldTile pTile)
        {
            if (!Gk.IsAlive(pCity) || pTile == null) return null;
            RoadType[] types;
            if (!Styles.TryGetValue(StyleOf(pCity), out types)) return null;
            RoadType type = types[(int)KindOf(pCity, pTile)];
            if (type.Tiles == null) return null;
            // a stable per-tile hash picks the shade, so the pattern does not change when a road is re-paved
            int h = (pTile.x * 73856093) ^ (pTile.y * 19349663);
            int roll = ((h % 100) + 100) % 100;
            return type.Tiles[roll < 65 || type.Tiles.Length < 2 || type.Tiles[1] == null ? 0 : 1];
        }

        public static string StyleOf(City pCity) { return KingdomBuildings.StyleOf(pCity); }

        /// <summary>Lay this mod's road instead of the vanilla (or Fantasy Realms) one.</summary>
        [HarmonyPatch(typeof(MapAction), "createRoadTile")]
        [HarmonyPriority(Priority.Low)]
        internal static class CreateRoadPatch
        {
            private static bool Prefix(WorldTile pTile)
            {
                try
                {
                    if (!Main.Ready || !GkConfig.Roads || pTile == null || pTile.zone == null) return true;
                    TopTileType road = For(pTile.zone.city, pTile);
                    if (road == null) return true;
                    MapAction.terraformTop(pTile, road, AssetManager.terraform.get("road"), false);
                    return false;
                }
                catch (Exception e)
                {
                    GkLog.Throttled("racial road", e);
                    return true;
                }
            }
        }
    }
}
