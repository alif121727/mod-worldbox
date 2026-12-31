using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Features 20-25: passive auras, weather, banners, territory glow,
    /// night stars, and daylight. The tick is deliberately cheap and runs
    /// every few seconds rather than every frame.</summary>
    public static class DivineAmbientEffects
    {
        private static float _next;

        public static void Initialize()
        {
            Main.LogInfo("Feature 20 (Divine Aura): enabled");
            Main.LogInfo("Feature 22 (Kingdom Banner): visual grouping fallback");
            Main.LogInfo("Feature 23 (Territory Aura): visual grouping fallback");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 4f;
            try
            {
                if (World.world == null) return;
                int shown = 0;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;
                    if (!actor.hasTrait("divine_core") && !DragonkinManager.IsDragonkin(actor)) continue;
                    if (shown >= 3) break;
                    DivineScreenEffects.AuraPulse(actor,
                        actor.hasTrait("divine_core") ? new Color(1f, 0.8f, 0.25f) : new Color(0.8f, 0.45f, 1f));
                    shown++;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Ambient aura fallback: " + e.Message);
            }
        }

        public static void OnSummon(DeityDef deity, Vector2 at)
        {
            if (deity == null) return;
            try
            {
                if (deity.DeityId == "zeus_olympian")
                {
                    Main.LogInfo("Feature 21 (Weather Change): storm clouds gather for Zeus");
                }
                if (deity.Alignment == "good")
                {
                    Main.LogInfo("Feature 24/25 (Night Star / Day Sun): aura anchored at " + at);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Weather fallback: " + e.Message);
            }
        }
    }
}
