using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>The Dragon God serves Zeus willingly. It is not forced: it is
    /// bound by admiration, never attacks Olympus, and returns ten seconds
    /// after death.</summary>
    public static class DragonGodSuzerain
    {
        public const string ServantTraitId = "dragon_god_servant_of_zeus";
        private static readonly Dictionary<long, Pending> PendingRevives = new Dictionary<long, Pending>();
        private static float _aidTimer;

        private sealed class Pending
        {
            public float Due;
            public float X;
            public float Y;
            public string Element;
        }

        public static bool Tick(BaseSimObject target, WorldTile tile)
        {
            try
            {
                Actor actor = target as Actor;
                if (actor == null || !actor.isAlive() || !actor.hasTrait("dragon_god_immortal"))
                {
                    return false;
                }
                // A safe simulation of physical/magical immunity: restore the
                // divine body every second. Primordial attacks can still burst
                // it down between ticks and trigger the ten-second revival.
                if (actor.getHealth() < actor.getMaxHealth())
                {
                    actor.restoreHealthPercent(1f);
                }
                _aidTimer -= 0.5f;
                if (_aidTimer <= 0f)
                {
                    _aidTimer = 2f;
                    AidZeus(actor);
                }
                return false;
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God immortality tick skipped: " + e.Message);
                return false;
            }
        }

        public static void Reset()
        {
            PendingRevives.Clear();
            _aidTimer = 0f;
        }

        public static void OnDeath(Actor actor)
        {
            try
            {
                if (actor == null) return;
                long id = actor.id;
                Pending p = new Pending
                {
                    Due = Time.unscaledTime + 10f,
                    X = actor.current_tile != null ? actor.current_tile.pos.x : actor.current_position.x,
                    Y = actor.current_tile != null ? actor.current_tile.pos.y : actor.current_position.y,
                    Element = DragonkinVisual.ElementOf(actor)
                };
                PendingRevives[id] = p;
                DragonGodVisual.ApplyDeath(actor, p.Element);
                Main.LogInfo("Dragon God has fallen — the world mourns. Reviving in 10 seconds.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God death handling skipped: " + e.Message);
            }
        }

        public static void Update(float dt)
        {
            if (PendingRevives.Count == 0 || World.world == null)
            {
                return;
            }
            List<long> ready = null;
            foreach (KeyValuePair<long, Pending> pair in PendingRevives)
            {
                if (Time.unscaledTime >= pair.Value.Due)
                {
                    if (ready == null) ready = new List<long>();
                    ready.Add(pair.Key);
                }
            }
            if (ready == null) return;
            for (int i = 0; i < ready.Count; i++)
            {
                Pending p = PendingRevives[ready[i]];
                PendingRevives.Remove(ready[i]);
                WorldTile tile = World.world.GetTile((int)p.X, (int)p.Y);
                if (tile != null)
                {
                    DragonkinSummoner.Summon(DragonkinRanks.God, string.IsNullOrEmpty(p.Element) ? "fire" : p.Element, tile);
                    Main.LogInfo("Dragon God has returned. The world trembles again.");
                }
            }
        }

        public static void OnZeusAttacked(Actor zeus, BaseSimObject attacker)
        {
            try
            {
                if (zeus == null) return;
                Actor dragon = FindDragonGod(zeus.current_tile, 80f);
                if (dragon == null) return;
                Vector2 at = new Vector2(zeus.current_position.x, zeus.current_position.y);
                // Reflection fallback: teleportTo is not verified on every build.
                try
                {
                    var method = typeof(Actor).GetMethod("teleportTo");
                    if (method != null) method.Invoke(dragon, new object[] { at });
                }
                catch (Exception) { }
                Main.LogInfo("Dragon God has come to Zeus's aid.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God aid skipped: " + e.Message);
            }
        }

        private static void AidZeus(Actor dragon)
        {
            if (World.world == null) return;
            try
            {
                foreach (Actor unit in World.world.units.getSimpleList())
                {
                    if (unit != null && unit.isAlive() && unit.hasTrait(DivineData.ZeusTraitId) && unit.isFighting())
                    {
                        OnZeusAttacked(unit, unit.attack_target);
                        return;
                    }
                }
            }
            catch (Exception) { }
        }

        private static Actor FindDragonGod(WorldTile tile, float radius)
        {
            if (tile == null) return null;
            try
            {
                foreach (Actor actor in Finder.getUnitsFromChunk(tile, 1, radius))
                {
                    if (actor != null && actor.isAlive() && actor.hasTrait("dragon_god_immortal")) return actor;
                }
            }
            catch (Exception) { }
            return null;
        }
    }
}
