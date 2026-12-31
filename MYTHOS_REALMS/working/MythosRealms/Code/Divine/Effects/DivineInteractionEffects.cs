using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Features 45-50: proximity flavour, dragonkin roar/flight/camo,
    /// and the GodPower combo tracker. All are best-effort and isolated.</summary>
    public static class DivineInteractionEffects
    {
        private static string _lastPower;
        private static float _lastPowerAt = -10f;
        private static float _next;
        private static readonly HashSet<string> KnownCombos = new HashSet<string>
        {
            "summon_zeus_olympian>zeus_divine_judgment",
            "summon_athena_olympian>summon_zeus_olympian",
            "summon_thor_asgard>summon_odin_asgard",
            "summon_shiva_hindu>summon_vishnu_hindu",
            "summon_dragon_god>summon_dragon_king"
        };

        public static void Initialize()
        {
            Main.LogInfo("Feature 45 (Deity Greeting): proximity fallback enabled");
            Main.LogInfo("Feature 46 (Deity Rivalry): proximity fallback enabled");
            Main.LogInfo("Feature 47 (Dragonkin Roar): enabled");
            Main.LogInfo("Feature 50 (GodPower Combo): tracker enabled");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 6f;
            try
            {
                if (World.world == null) return;
                int checkedActors = 0;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;
                    if (DragonkinManager.IsDragonkin(actor) && checkedActors < 2)
                    {
                        string rank = DragonkinVisual.RankOf(actor);
                        if (rank == DragonkinRanks.Adult || rank == DragonkinRanks.Elder
                            || rank == DragonkinRanks.Superior || rank == DragonkinRanks.King
                            || rank == DragonkinRanks.God)
                        {
                            DivineEffects.ApplyStatusArea(actor.current_tile, 4f, "fear");
                            Main.LogInfo("Dragonkin roar: " + actor.getName());
                        }
                        checkedActors++;
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Interaction tick fallback: " + e.Message);
            }
        }

        public static void Greeting(Actor a, Actor b)
        {
            if (a == null || b == null || a.current_tile == null) return;
            try
            {
                DivineVisuals.DragonkinHit(new Vector2(a.current_tile.pos.x, a.current_tile.pos.y), new Color(1f, 0.9f, 0.5f));
                Main.LogInfo("Deity greeting: " + a.getName() + " meets " + b.getName());
            }
            catch (Exception) { }
        }

        public static void Rivalry(Actor a, Actor b)
        {
            if (a == null || b == null || a.current_tile == null) return;
            try
            {
                DivineVisuals.DragonkinHit(new Vector2(a.current_tile.pos.x, a.current_tile.pos.y), new Color(0.9f, 0.1f, 0.1f));
                DivineScreenEffects.PlayScreenShake(0.3f, 0.15f);
                Main.LogInfo("Deity rivalry: " + a.getName() + " vs " + b.getName());
            }
            catch (Exception) { }
        }

        public static void OnPowerUsed(string powerId)
        {
            try
            {
                float now = Time.unscaledTime;
                string key = (_lastPower ?? "") + ">" + (powerId ?? "");
                bool combo = KnownCombos.Contains(key);
                if (!combo && _lastPower != null && powerId != null)
                {
                    combo = _lastPower.StartsWith("summon_dragonkin_dragon_god_", StringComparison.Ordinal)
                        && powerId.StartsWith("summon_dragonkin_dragon_king_", StringComparison.Ordinal);
                }
                if (now - _lastPowerAt <= 3f && combo)
                {
                    Main.LogInfo("Feature 50 (GodPower Combo): combo detected — " + key);
                    DivineScreenEffects.PlayScreenShake(0.5f, 0.3f);
                }
                _lastPower = powerId;
                _lastPowerAt = now;
            }
            catch (Exception e)
            {
                Main.LogWarning("Combo tracker fallback: " + e.Message);
            }
        }
    }
}
