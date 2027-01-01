using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Procedural crown, halo, robe and weapon overlays. WorldBox has
    /// no runtime model import, so these are lightweight sprites that follow a
    /// summoned actor instead of replacing its body.</summary>
    public static class DivineOverlay
    {
        private static GameObject _root;
        private static readonly Dictionary<long, OverlaySet> Sets = new Dictionary<long, OverlaySet>();
        private static Sprite _crown;
        private static Sprite _halo;
        private static Sprite _robe;
        private static Sprite _weapon;
        private static float _next;

        public static void Install()
        {
            if (_root != null) return;
            _root = new GameObject("divine_overlays");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            _crown = BuildCrown();
            _halo = BuildHalo();
            _robe = BuildRobe();
            _weapon = BuildWeapon();
        }

        public static void Attach(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null || DivinePerformance.VisualLevel == "low") return;
            try
            {
                Install();
                OverlaySet set;
                if (!Sets.TryGetValue(actor.id, out set))
                {
                    set = new OverlaySet();
                    Sets[actor.id] = set;
                }
                if (set.Halo == null)
                {
                    set.Halo = Make("halo", _halo, "EffectsBack", -22);
                }
                if (set.Crown == null)
                {
                    set.Crown = Make("crown", _crown, "EffectsTop", 92);
                }
                if (set.Robe == null && IsGreater(deity.GodRank))
                {
                    set.Robe = Make("robe", _robe, "EffectsBack", -18);
                }
                if (set.Weapon == null && IsWar(deity))
                {
                    set.Weapon = Make("weapon", _weapon, "EffectsTop", 91);
                }
                Update(actor, set);
                Main.LogInfo("Divine overlay attached: " + deity.DisplayName + " id=" + actor.id);
                Main.LogDebug("Overlay detail: rank=" + deity.GodRank + " crown=" + (set.Crown != null)
                    + " halo=" + (set.Halo != null) + " robe=" + (set.Robe != null)
                    + " weapon=" + (set.Weapon != null));
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine overlay skipped: " + e.Message);
            }
        }

        public static void Remove(long actorId)
        {
            OverlaySet set;
            if (!Sets.TryGetValue(actorId, out set)) return;
            Destroy(set);
            Sets.Remove(actorId);
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 0.15f;
            if (Sets.Count == 0 || World.world == null) return;
            List<long> dead = null;
            foreach (KeyValuePair<long, OverlaySet> pair in Sets)
            {
                Actor actor = World.world.units.get(pair.Key);
                if (actor == null || !actor.isAlive() || actor.current_tile == null)
                {
                    if (dead == null) dead = new List<long>();
                    dead.Add(pair.Key);
                    continue;
                }
                Update(actor, pair.Value);
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++) Remove(dead[i]);
            }
        }

        public static void Clear()
        {
            foreach (OverlaySet set in Sets.Values) Destroy(set);
            Sets.Clear();
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            DestroySprite(ref _crown);
            DestroySprite(ref _halo);
            DestroySprite(ref _robe);
            DestroySprite(ref _weapon);
        }

        private static void DestroySprite(ref Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D texture = sprite.texture;
            UnityEngine.Object.Destroy(sprite);
            if (texture != null) UnityEngine.Object.Destroy(texture);
            sprite = null;
        }

        private static void Update(Actor actor, OverlaySet set)
        {
            Vector3 at = new Vector3(actor.current_tile.pos.x, actor.current_tile.pos.y, 0f);
            if (set.Halo != null) set.Halo.transform.position = at + new Vector3(0f, 0.20f, -0.05f);
            if (set.Crown != null) set.Crown.transform.position = at + new Vector3(0f, 0.42f, -0.06f);
            if (set.Robe != null) set.Robe.transform.position = at + new Vector3(0f, -0.12f, -0.04f);
            if (set.Weapon != null) set.Weapon.transform.position = at + new Vector3(0.38f, 0.05f, -0.06f);
        }

        private static SpriteRenderer Make(string name, Sprite sprite, string layer, int order)
        {
            GameObject go = new GameObject("divine_" + name);
            go.transform.SetParent(_root.transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = SortingLayer.NameToID(layer);
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void Destroy(OverlaySet set)
        {
            if (set.Halo != null) UnityEngine.Object.Destroy(set.Halo.gameObject);
            if (set.Crown != null) UnityEngine.Object.Destroy(set.Crown.gameObject);
            if (set.Robe != null) UnityEngine.Object.Destroy(set.Robe.gameObject);
            if (set.Weapon != null) UnityEngine.Object.Destroy(set.Weapon.gameObject);
        }

        private static bool IsGreater(string rank)
        {
            return rank == "father_of_gods" || rank == "outer_god"
                || rank == "primordial" || rank == "sovereign";
        }

        private static bool IsWar(DeityDef deity)
        {
            return deity.GodRank == "major" || deity.GodRank == "strong"
                || deity.Alignment == "evil";
        }

        private static Sprite BuildCrown()
        {
            const int n = 32;
            Color32[] px = new Color32[n * n];
            Color32 gold = new Color32(255, 205, 60, 255);
            Color32 gem = new Color32(200, 30, 50, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(0, 0, 0, 0);
            for (int x = 6; x < 26; x++)
                for (int y = 8; y < 14; y++)
                    px[y * n + x] = gold;
            for (int i = 0; i < 5; i++)
            {
                int cx = 7 + i * 4;
                for (int y = 14; y < 25; y++)
                {
                    int half = Mathf.Max(0, (25 - y) / 2);
                    for (int x = cx - half; x <= cx + half; x++)
                        if (x >= 0 && x < n) px[y * n + x] = gold;
                }
            }
            px[11 * n + 16] = gem;
            return MakeSprite("divine_crown", n, px);
        }

        private static Sprite BuildHalo()
        {
            const int n = 32;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - 15.5f;
                    float dy = y - 15.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = d > 10f && d < 13f
                        ? new Color32(255, 235, 140, 220)
                        : new Color32(0, 0, 0, 0);
                }
            return MakeSprite("divine_halo", n, px);
        }

        private static Sprite BuildRobe()
        {
            const int n = 32;
            Color32[] px = new Color32[n * n];
            Color32 cloth = new Color32(70, 40, 120, 210);
            Color32 trim = new Color32(230, 190, 70, 230);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(0, 0, 0, 0);
            for (int y = 4; y < 28; y++)
            {
                int half = 5 + (27 - y) / 2;
                for (int x = 16 - half; x <= 16 + half; x++)
                    if (x >= 0 && x < n) px[y * n + x] = cloth;
            }
            for (int x = 9; x < 23; x++) px[4 * n + x] = trim;
            return MakeSprite("divine_robe", n, px);
        }

        private static Sprite BuildWeapon()
        {
            const int n = 32;
            Color32[] px = new Color32[n * n];
            Color32 steel = new Color32(210, 220, 235, 255);
            Color32 gold = new Color32(255, 200, 60, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(0, 0, 0, 0);
            for (int y = 6; y < 28; y++)
                for (int x = 15; x <= 17; x++)
                    px[y * n + x] = steel;
            for (int x = 11; x <= 21; x++) px[7 * n + x] = gold;
            for (int y = 3; y <= 8; y++) px[y * n + 16] = gold;
            return MakeSprite("divine_weapon", n, px);
        }

        private static Sprite MakeSprite(string name, int n, Color32[] px)
        {
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 32f);
        }

        private sealed class OverlaySet
        {
            public SpriteRenderer Halo;
            public SpriteRenderer Crown;
            public SpriteRenderer Robe;
            public SpriteRenderer Weapon;
        }
    }
}
