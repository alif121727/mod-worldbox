using System;
using System.Collections.Generic;
using HarmonyLib;

namespace DivineGodMod
{
    /// <summary>Zeus-specific combat package. All calls are guarded because the
    /// particle and damage helpers are verified only at the wrapper level.</summary>
    public static class ZeusFatherOfGods
    {
        public static void OnSummon(Actor actor)
        {
            try
            {
                if (actor == null)
                {
                    return;
                }
                AddTrait(actor, "divine_zeus_immunity");
                AddTrait(actor, "divine_zeus_revive");
                if (actor.current_tile != null)
                {
                    DivineEffects.LightningStrike(actor.current_tile, 5, actor);
                    SpawnGuardian(actor, 0);
                    SpawnGuardian(actor, 1);
                }
                Main.LogInfo("Zeus (father_of_gods) has awakened. All Greek gods tremble.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus awakening skipped: " + e.Message);
            }
        }

        public static void OnAttack(Actor attacker, Actor target)
        {
            try
            {
                if (attacker == null || target == null || target.current_tile == null)
                {
                    return;
                }
                DivineEffects.LightningStrike(target.current_tile, 5, attacker);
                DivineEffects.AreaBlast(target.current_tile, 3f, 120f, attacker);
                ChainLightning(attacker, target);
                BlessGreekGods(attacker);
                if (Randy.randomChance(0.05f) && !target.hasTrait("sakuga_tier_primordial")
                    && target.getHealth() <= target.getMaxHealth() * 0.5f)
                {
                    target.dieAndDestroy(AttackType.Other);
                    Main.LogInfo("Zeus executes a weakened foe with a thunderbolt.");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus attack skipped: " + e.Message);
            }
        }

        public static void OnDeath(Actor actor)
        {
            try
            {
                if (actor == null)
                {
                    return;
                }
                if (actor.current_tile != null)
                {
                    DivineEffects.LightningStorm(actor.current_tile, actor);
                    DivineEffects.AreaBlast(actor.current_tile, 8f, 180f, actor);
                }
                Main.LogInfo("Zeus has fallen; the heavens answer with thunder.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus death effect skipped: " + e.Message);
            }
        }

        public static bool Judgment(WorldTile tile)
        {
            try
            {
                if (tile == null)
                {
                    return false;
                }
                DivineEffects.LightningStrike(tile, 10, null);
                DivineEffects.AreaBlast(tile, 15f, 450f, null);
                Main.LogInfo("Zeus divine judgment falls at (" + tile.pos.x + "," + tile.pos.y + ")");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus judgment skipped: " + e.Message);
                return false;
            }
        }

        private static void SpawnGuardian(Actor zeus, int index)
        {
            try
            {
                WorldTile tile = zeus.current_tile;
                if (tile == null) return;
                Actor guard = World.world.units.spawnNewUnit("human", tile, true, true, 6f, null, true, true);
                if (guard == null) return;
                guard.addTrait("divine_core");
                guard.addTrait(index == 0 ? "divine_athena" : "divine_ares");
                guard.setName(index == 0 ? "Guardian of Zeus" : "Thunder Guard", false);
            }
            catch (Exception) { }
        }

        private static void BlessGreekGods(Actor zeus)
        {
            try
            {
                if (zeus.current_tile == null) return;
                foreach (Actor ally in Finder.getUnitsFromChunk(zeus.current_tile, 1, 10f))
                {
                    if (ally == null || ally == zeus || !ally.isAlive() || !ally.hasTrait("divine_core"))
                    {
                        continue;
                    }
                    DeityDef allyDeity = DivineData.FindForActor(ally);
                    if (allyDeity != null && allyDeity.Alignment == "good" && allyDeity.Mythos == "Greek")
                    {
                        ally.addTrait("divine_zeus_blessing");
                    }
                }
            }
            catch (Exception) { }
        }

        private static void ChainLightning(Actor attacker, Actor target)
        {
            int hits = 0;
            for (int i = 0; i < World.world.units.getSimpleList().Count && hits < 3; i++)
            {
                Actor other = World.world.units.getSimpleList()[i];
                if (other == null || other == attacker || other == target || !other.isAlive())
                {
                    continue;
                }
                if (other.current_tile == null) continue;
                float dx = other.current_position.x - target.current_position.x;
                float dy = other.current_position.y - target.current_position.y;
                if (dx * dx + dy * dy > 36f) continue;
                DivineEffects.LightningStrike(other.current_tile, 1, attacker);
                hits++;
            }
        }

        private static void AddTrait(Actor actor, string id)
        {
            try
            {
                if (AssetManager.traits.get(id) != null)
                {
                    actor.addTrait(id);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus trait " + id + " skipped: " + e.Message);
            }
        }
    }

    /// <summary>One revival per five minutes: Zeus comes back instead of dying.</summary>
    [HarmonyPatch(typeof(Actor), "die")]
    internal static class ZeusRevivePatch
    {
        private static readonly Dictionary<long, float> LastRevive = new Dictionary<long, float>();

        private static bool Prefix(Actor __instance)
        {
            try
            {
                if (__instance == null || !__instance.hasTrait("divine_zeus_revive"))
                {
                    return true;
                }
                float now = UnityEngine.Time.unscaledTime;
                float last;
                if (LastRevive.TryGetValue(__instance.id, out last) && now - last < 300f)
                {
                    return true;
                }
                LastRevive[__instance.id] = now;
                __instance.restoreHealthPercent(1f);
                Main.LogInfo("Zeus cannot die; he rises again in golden lightning.");
                return false;
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus revive fallback: " + e.Message);
                return true;
            }
        }
    }
}
