using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Tiamat-specific behaviour. The trait's special effect calls Tick every
    /// 60 seconds, so no Unity Update hook or custom AI is needed.
    /// </summary>
    public static class TiamatManager
    {
        private static readonly Dictionary<long, double> LastTransform = new Dictionary<long, double>();
        private static readonly Dictionary<long, double> LastKingdom = new Dictionary<long, double>();
        private static Vector2 _lastSummonPosition;
        private static bool _awakened;
        private static readonly string[] FormTraits = new string[]
        {
            "divine_tiamat_serpent",
            "divine_tiamat_druid",
            "divine_tiamat_golem",
            "divine_tiamat_wanderer",
            "divine_tiamat_dragon_form"
        };

        public static bool Awakened { get { return _awakened; } }

        public static void SetAwakened(bool value)
        {
            _awakened = value;
        }

        public static void Reset()
        {
            LastTransform.Clear();
            LastKingdom.Clear();
            _awakened = false;
            _lastSummonPosition = Vector2.zero;
        }

        public static void Register(Actor actor)
        {
            if (actor != null)
            {
                Main.LogInfo("Tiamat registered: actor id=" + actor.id);
            }
        }

        public static void OnTiamatSummoned(Vector2 position)
        {
            _lastSummonPosition = position;
            try
            {
                string[] affinities = { "void", "shadow", "poison", "fire", "ice" };
                int count = Randy.randomInt(5, 11);
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = position + new Vector2(
                        Randy.randomFloat(-3f, 3f), Randy.randomFloat(-3f, 3f));
                    BroodManager.SpawnBrood(BroodManager.SuperiorId,
                        affinities[Randy.randomInt(0, affinities.Length)], at, true);
                }
                if (!BroodManager.HasMatriarch())
                {
                    BroodManager.SpawnBrood(BroodManager.MatriarchId, "void",
                        position + new Vector2(2f, 0f), true);
                }
                _awakened = true;
                Main.LogInfo("Tiamat awakened: " + count + " superior broods answer the mother's call");
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat brood awakening skipped: " + e.Message);
            }
        }

        public static void OnTiamatKilled(Actor actor)
        {
            if (actor == null)
            {
                return;
            }
            Vector2 at = actor.current_tile != null
                ? new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y)
                : _lastSummonPosition;
            try
            {
                if (BroodManager.HasMatriarch())
                {
                    BroodManager.SpawnBrood(BroodManager.MatriarchId, "void",
                        at + new Vector2(1f, 0f), true);
                    Main.LogInfo("Tiamat has fallen. The Brood Matriarch rises in her place.");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat death brood skipped: " + e.Message);
            }
        }

        public static bool Tick(BaseSimObject target, WorldTile tile)
        {
            try
            {
                Actor actor = target as Actor;
                if (actor == null || !actor.hasTrait(DivineData.TiamatTraitId))
                {
                    return false;
                }

                WorldTile current = tile != null ? tile : actor.current_tile;
                if (current == null)
                {
                    return false;
                }

                double now = World.world.getCurWorldTime();
                double last;
                if (LastTransform.TryGetValue(actor.id, out last) && now - last < 60.0)
                {
                    return false;
                }

                LastTransform[actor.id] = now;
                TryTransform(actor, current, now);

                if (IsHumanForm(actor))
                {
                    TryFoundKingdom(actor, current, now);
                }

                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat tick skipped: " + e.Message);
                return false;
            }
        }

        private static bool TryTransform(Actor actor, WorldTile tile, double now)
        {
            if (tile.Type == null)
            {
                return false;
            }

            string species = null;
            string formTrait = null;
            string terrain = null;

            if (tile.Type.liquid)
            {
                species = "dragon";
                formTrait = "divine_tiamat_dragon_form";
                terrain = "water";
            }
            else if (tile.zone != null && tile.zone.city != null && Randy.randomChance(0.25f))
            {
                species = "human";
                formTrait = "divine_tiamat_wanderer";
                terrain = "city";
            }
            else
            {
                species = "dragon";
                formTrait = "divine_tiamat_dragon_form";
                terrain = "land";
            }

            if (species == null)
            {
                return false;
            }

            double last;
            if (LastTransform.TryGetValue(actor.id + 1000000L, out last) && now - last < 180.0)
            {
                return false;
            }

            string targetAsset = species == "dragon" ? "dragon" : DragonkinManager.FormId(species);
            if (actor.asset != null && actor.asset.id == targetAsset)
            {
                return false;
            }

            bool shifted = species == "dragon"
                ? DragonkinManager.ShiftToDragon(actor)
                : DragonkinManager.ShiftTo(actor, species);
            if (!shifted)
            {
                Main.LogWarning("Tiamat dragonkin shift failed for " + species);
                return false;
            }

            RemoveFormTraits(actor);
            try
            {
                actor.addTrait(formTrait);
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat form trait failed for " + formTrait + ": " + e.Message);
            }

            LastTransform[actor.id + 1000000L] = now;
            Main.LogInfo("Tiamat transformed to " + species + " at (" + tile.pos.x + ", " + tile.pos.y + ") (terrain=" + terrain + ")");
            return true;
        }

        private static void RemoveFormTraits(Actor actor)
        {
            for (int i = 0; i < FormTraits.Length; i++)
            {
                try
                {
                    actor.removeTrait(FormTraits[i]);
                }
                catch (Exception)
                {
                }
            }
        }

        private static bool IsHumanForm(Actor actor)
        {
            return DragonkinManager.IsHumanForm(actor);
        }

        private static bool TryFoundKingdom(Actor actor, WorldTile tile, double now)
        {
            if (actor.kingdom != null && !actor.kingdom.wild)
            {
                return false;
            }

            if (actor.city != null)
            {
                return false;
            }

            double last;
            if (LastKingdom.TryGetValue(actor.id, out last) && now - last < 300.0)
            {
                return false;
            }

            LastKingdom[actor.id] = now;
            try
            {
                Kingdom kingdom = World.world.kingdoms.makeNewCivKingdom(actor);
                int followers = 6;
                DivineEffects.SpawnMinions(tile, DragonkinManager.FormId("human"), followers, true);

                string name = "Tiamat's Domain";
                if (kingdom != null)
                {
                    try
                    {
                        kingdom.data.name = name;
                    }
                    catch (Exception e)
                    {
                        Main.LogWarning("Could not rename Tiamat kingdom: " + e.Message);
                    }

                    Main.LogInfo("Tiamat founded kingdom: " + name + " with " + followers + " followers");
                    return true;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat kingdom creation failed: " + e.Message);
            }

            DivineEffects.SpawnMinions(tile, DragonkinManager.FormId("human"), 6, true);
            Main.LogWarning("Tiamat kingdom API unavailable; followers spawned for vanilla AI");
            return false;
        }
    }
}
