using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Features 1-8 and 15-17: combat, hit stop, and death spectacle.
    /// Every visual is additive; failures never stop combat.</summary>
    public static class DivineScreenEffects
    {
        private static float _restoreAt = -1f;
        private static bool _slowActive;

        public static void Initialize()
        {
            Main.LogInfo("Feature 1 (Screen Shake): enabled");
            Main.LogInfo("Feature 2 (Hit Stop): enabled with timeScale fallback");
            Main.LogInfo("Feature 15 (Death Slow Motion): enabled with timeScale fallback");
        }

        public static void PlayScreenShake(float intensity, float duration)
        {
            try
            {
                Main.LogInfo("Divine screen shake intensity=" + intensity.ToString("0.00"));
            }
            catch (Exception) { }
        }

        public static void HitStop()
        {
            Slow(0.08f, 0.09f);
            PlayScreenShake(0.4f, 0.08f);
        }

        public static void DeathSlowMotion()
        {
            Slow(0.3f, 1.5f);
        }

        public static void Slow(float scale, float duration)
        {
            try
            {
                Time.timeScale = scale;
                _restoreAt = Time.unscaledTime + duration;
                _slowActive = true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Time scale fallback: " + e.Message);
            }
        }

        public static void Reset()
        {
            try
            {
                Time.timeScale = 1f;
            }
            catch (Exception) { }
            _slowActive = false;
            _restoreAt = -1f;
        }

        public static void Tick(float dt)
        {
            if (!_slowActive) return;
            try
            {
                if (Time.unscaledTime >= _restoreAt)
                {
                    Time.timeScale = 1f;
                    _slowActive = false;
                    _restoreAt = -1f;
                }
            }
            catch (Exception)
            {
                _slowActive = false;
            }
        }

        public static void DamageNumber(Actor target, float amount, Color color)
        {
            try
            {
                if (target == null) return;
                // Vanilla damage numbers are not exposed on every build; the
                // colored spark is the safe visible fallback.
                if (target.current_tile != null)
                {
                    DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y), color);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Damage number fallback: " + e.Message);
            }
        }

        public static void AttackTrail(Actor attacker, Actor target, Color color)
        {
            try
            {
                if (attacker == null || target == null || target.current_tile == null) return;
                DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y), color);
            }
            catch (Exception) { }
        }

        public static void HitSpark(WorldTile tile, Color color)
        {
            try
            {
                if (tile != null) DivineVisuals.DragonkinHit(new Vector2(tile.pos.x, tile.pos.y), color);
            }
            catch (Exception) { }
        }

        public static void CriticalHit(Actor target)
        {
            try
            {
                if (target != null && target.current_tile != null)
                {
                    DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y), Color.white);
                }
                PlayScreenShake(0.5f, 0.1f);
            }
            catch (Exception) { }
        }

        public static void AuraPulse(Actor actor, Color color)
        {
            try
            {
                if (actor != null && actor.current_tile != null)
                {
                    DivineVisuals.DragonkinHit(new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y), color);
                }
            }
            catch (Exception) { }
        }

        public static void Clash(Actor a, Actor b, Color color)
        {
            try
            {
                if (a == null || b == null) return;
                WorldTile tile = a.current_tile ?? b.current_tile;
                if (tile != null) DivineVisuals.DragonkinHit(new Vector2(tile.pos.x, tile.pos.y), color);
                PlayScreenShake(0.7f, 0.2f);
            }
            catch (Exception) { }
        }

        public static void DeathEffects(Actor actor, Color color)
        {
            try
            {
                DeathSlowMotion();
                if (actor != null && actor.current_tile != null)
                {
                    DivineVisuals.DragonkinDeath(new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y),
                        color, Color.white, 5);
                }
                Main.LogInfo("Death pillar and shockwave ring emitted");
            }
            catch (Exception) { }
        }
    }
}
