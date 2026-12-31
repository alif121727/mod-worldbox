using System;
using System.Collections.Generic;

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
        private static readonly string[] FormTraits = new string[]
        {
            "divine_tiamat_serpent",
            "divine_tiamat_druid",
            "divine_tiamat_golem",
            "divine_tiamat_wanderer",
            "divine_tiamat_dragon_form"
        };

        public static void Register(Actor actor)
        {
            if (actor != null)
            {
                Main.LogInfo("Tiamat registered: actor id=" + actor.id);
            }
        }

        public static bool Tick(BaseSimObject target, WorldTile tile)
        {
            try
            {
                Actor actor = target as Actor;
                if (actor == null || !actor.hasTrait(DivineData.TiamatId))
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
                species = "snake";
                formTrait = "divine_tiamat_serpent";
                terrain = "water";
            }
            else if (tile.zone != null && tile.zone.city != null)
            {
                species = "human";
                formTrait = "divine_tiamat_wanderer";
                terrain = "city";
            }
            else if (tile.Type.mountains || tile.Type.rocks)
            {
                species = "orc";
                formTrait = "divine_tiamat_golem";
                terrain = "mountain";
            }
            else if (tile.Type.grass)
            {
                species = "elf";
                formTrait = "divine_tiamat_druid";
                terrain = "forest";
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

            if (actor.asset != null && actor.asset.id == species && actor.hasTrait(formTrait))
            {
                return false;
            }

            ActorAsset asset = AssetManager.actor_library.get(species);
            if (asset == null)
            {
                Main.LogWarning("Tiamat form species missing: " + species);
                return false;
            }

            try
            {
                actor.setAsset(asset);
            }
            catch (Exception e)
            {
                Main.LogWarning("Tiamat setAsset failed for " + species + ": " + e.Message);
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
            return actor.asset != null && actor.asset.id == "human";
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
                DivineEffects.SpawnMinions(tile, "human", followers, true);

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

            DivineEffects.SpawnMinions(tile, "human", 6, true);
            Main.LogWarning("Tiamat kingdom API unavailable; followers spawned for vanilla AI");
            return false;
        }
    }
}
