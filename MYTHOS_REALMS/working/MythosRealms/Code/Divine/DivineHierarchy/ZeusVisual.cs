using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Gold-and-blue Father of Gods presentation: crown, lightning
    /// eyes, standing humanoid, and a single halo. Kept distinct from the
    /// six-winged, triple-halo Dragon God.</summary>
    public static class ZeusVisual
    {
        private static float _next = 8f;

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 12f;
            try
            {
                if (World.world == null) return;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;
                    if (!actor.hasTrait("divine_zeus_olympian")) continue;
                    DivineEffects.LightningStrike(actor.current_tile, 2, actor);
                    return;
                }
            }
            catch (Exception)
            {
            }
        }

        public static Sprite CreateIcon()
        {
            const int n = 64;
            Color gold = new Color(1f, 0.8f, 0.2f, 1f);
            Color blue = new Color(0.45f, 0.75f, 1f, 1f);
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - 31.5f;
                    float dy = y - 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = new Color(0.04f, 0.04f, 0.08f, 1f);
                    if (d < 29f) c = gold;
                    if (d < 22f) c = new Color(0.1f, 0.08f, 0.03f, 1f);
                    if (d > 24f && d < 27f) c = Color.white;
                    if (d < 3f) c = blue;
                    if (Mathf.Abs(dx) < 2f && dy > -22f && dy < 22f) c = blue;
                    if (Mathf.Abs(dy) < 2f && dx > -22f && dx < 22f) c = blue;
                    if (y > 43 && Mathf.Abs(dx) < 11f - (y - 43) * 0.45f) c = gold;
                    pixels[y * n + x] = c;
                }
            }
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 64f);
        }

        public static void ApplySummon(Actor actor)
        {
            try
            {
                if (actor == null || actor.current_tile == null) return;
                Vector2 at = new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y);
                DivineSummonEffects.PlayDeity(DivineData.Get("zeus_olympian"), at);
                DivineEffects.LightningStrike(actor.current_tile, 10, actor);
                Main.LogInfo("Zeus, Father of Gods, has descended. The heavens roar.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus summon visual skipped: " + e.Message);
            }
        }

        public static void ApplyAttack(Actor actor, Actor target)
        {
            try
            {
                if (actor == null || target == null || target.current_tile == null) return;
                DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y),
                    new Color(0.4f, 0.75f, 1f));
            }
            catch (Exception) { }
        }

        public static void ApplyDeath(Actor actor)
        {
            try
            {
                if (actor == null || actor.current_tile == null) return;
                DivineVisuals.ZeusDeath(new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y));
                DivineEffects.LightningStrike(actor.current_tile, 15, actor);
                Main.LogInfo("Zeus has fallen — the heavens weep. Reviving in 30 seconds.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus death visual skipped: " + e.Message);
            }
        }
    }
}
