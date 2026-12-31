using System;
using System.Reflection;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Plays a mod animation when available; otherwise uses a hash-selected
    /// vanilla effect so every deity still produces a different visible flash.
    /// The NML effect-player method is not stable across versions, so it is
    /// invoked reflectively and every failure falls back safely.
    /// </summary>
    public static class DivineAnimations
    {
        public static void PlayAnimation(string effectId, WorldTile tile, Actor source)
        {
            if (string.IsNullOrEmpty(effectId) || tile == null)
            {
                return;
            }

            try
            {
                if (TryNativeEffect(effectId, tile))
                {
                    Main.LogInfo("Played animation: " + effectId);
                    return;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Native animation failed for " + effectId + ": " + e.Message);
            }

            Main.LogInfo("Animation API not found, fallback for: " + effectId);
            PlayFallbackAnimation(effectId, tile);
        }

        private static bool TryNativeEffect(string effectId, WorldTile tile)
        {
            // unverified — reflection fallback for NML/game effect players.
            MethodInfo[] methods = World.world.GetType().GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Vector2 position = new Vector2(tile.pos.x, tile.pos.y);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "spawnEffect" && method.Name != "PlayEffect")
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length != 2 || parameters[0].ParameterType != typeof(string))
                {
                    continue;
                }

                if (parameters[1].ParameterType == typeof(Vector2))
                {
                    method.Invoke(World.world, new object[] { effectId, position });
                    return true;
                }
            }

            return false;
        }

        private static void PlayFallbackAnimation(string effectId, WorldTile tile)
        {
            try
            {
                string id = effectId.ToLowerInvariant();
                string fx = "fx_slash";
                if (id.Contains("lightning") || id.Contains("thunder") || id.Contains("storm") || id.Contains("bolt"))
                {
                    fx = "fx_lightning_big";
                }
                else if (id.Contains("fire") || id.Contains("flame") || id.Contains("sun") || id.Contains("burst") || id.Contains("star"))
                {
                    fx = "fx_fireball_explosion";
                }
                else if (id.Contains("heal") || id.Contains("mend") || id.Contains("light"))
                {
                    fx = "fx_spark";
                }
                else if (id.Contains("dark") || id.Contains("shadow") || id.Contains("void") || id.Contains("death")
                    || id.Contains("soul") || id.Contains("curse") || id.Contains("madness") || id.Contains("fear")
                    || id.Contains("chaos") || id.Contains("corrupt") || id.Contains("poison") || id.Contains("venom"))
                {
                    fx = "fx_explosion_wave";
                }
                else if (id.Contains("blood") || id.Contains("cleave") || id.Contains("slash") || id.Contains("axe")
                    || id.Contains("spear") || id.Contains("sword") || id.Contains("claw") || id.Contains("bite"))
                {
                    fx = "fx_slash";
                }

                uint hash = 2166136261u;
                for (int i = 0; i < effectId.Length; i++)
                {
                    hash = (hash ^ effectId[i]) * 16777619u;
                }

                float scale = 0.25f + (hash % 25) / 100f;
                EffectsLibrary.spawnAtTile(fx, tile, scale);
            }
            catch (Exception e)
            {
                Main.LogWarning("Fallback animation failed: " + e.Message);
            }
        }
    }
}
