using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Layered gold/affinity presentation for the Dragon God. The game
    /// does not allow a safe per-actor mesh swap, so the majesty is carried by
    /// the button art, six-wing silhouette, triple halo rings, and bursts.</summary>
    public static class DragonGodVisual
    {
        public static string Tooltip { get { return "Dragon God — The Majestic One, Servant of Zeus, Immortal"; } }

        public static Sprite CreateIcon(string elementId)
        {
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            Color affinity = element != null ? element.AuraColor() : Color.white;
            Color gold = new Color(1f, 0.78f, 0.18f, 1f);
            const int n = 64;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - 31.5f;
                    float dy = y - 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color color = new Color(0.05f, 0.03f, 0.01f, 1f);
                    if (d < 30f) color = Color.Lerp(gold, affinity, 0.18f);
                    if (d > 24f && d < 30f) color = gold;
                    if (d > 17f && d < 19f) color = Color.white;
                    if (d > 10f && d < 12f) color = affinity;
                    if (d < 5f) color = gold;
                    // six wing strokes
                    if (Mathf.Abs(dx) > 8f && Mathf.Abs(dy) < 3f + Mathf.Abs(dx) * 0.35f)
                    {
                        color = Color.Lerp(gold, Color.white, 0.3f);
                    }
                    // five crown points
                    if (y > 45 && Mathf.Abs(dx) < 3f + (y - 45) * 0.15f)
                    {
                        color = gold;
                    }
                    pixels[y * n + x] = color;
                }
            }
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 64f);
        }

        public static void ApplySummon(Actor actor, string elementId)
        {
            try
            {
                if (actor == null || actor.current_tile == null) return;
                Vector2 at = new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y);
                Color affinity = DragonkinVisual.GetAuraColor(elementId);
                DivineSummonEffects.PlayDragonGod(at, elementId);
                DivineEffects.LightningStrike(actor.current_tile, 5, actor);
                Main.LogInfo("Dragon God has descended. The world trembles.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God summon visual skipped: " + e.Message);
            }
        }

        public static void ApplyAttack(Actor actor, Actor target, string elementId)
        {
            try
            {
                if (actor == null || target == null || target.current_tile == null) return;
                Color affinity = DragonkinVisual.GetAuraColor(elementId);
                DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y), affinity);
                DivineVisuals.DragonGodSummon(new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y),
                    affinity, new Color(1f, 0.78f, 0.18f));
            }
            catch (Exception) { }
        }

        public static void ApplyDeath(Actor actor, string elementId)
        {
            try
            {
                if (actor == null || actor.current_tile == null) return;
                Vector2 at = new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y);
                DivineVisuals.DragonGodDeath(at, DragonkinVisual.GetAuraColor(elementId), new Color(1f, 0.78f, 0.18f));
                DivineEffects.LightningStrike(actor.current_tile, 10, actor);
                Main.LogInfo("Dragon God has fallen — the world mourns. Reviving in 10 seconds.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God death visual skipped: " + e.Message);
            }
        }
    }
}
