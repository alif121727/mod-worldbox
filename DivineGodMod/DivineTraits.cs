using System;

namespace DivineGodMod
{
    /// <summary>
    /// Builds and registers divine_core plus one exclusive trait per deity.
    /// All stat ids used here exist in the vanilla BaseStatsLibrary.
    /// </summary>
    public static class DivineTraits
    {
        private const string TraitIcon = "ui/Icons/actor_traits/iconDivineScar";

        public static void Register()
        {
            RegisterCore();

            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                try
                {
                    AssetManager.traits.add(BuildDeityTrait(deity));
                    Main.LogInfo("Registered trait: " + deity.TraitId);
                }
                catch (Exception e)
                {
                    Main.LogError("Failed to register trait " + deity.TraitId + ": " + e.Message);
                }
            }
        }

        private static void RegisterCore()
        {
            try
            {
                ActorTrait core = NewTrait(DivineData.CoreTraitId);
                core.base_stats["health"] = 2000f;
                core.base_stats["damage"] = 20f;
                core.base_stats["armor"] = 5f;
                core.base_stats["lifespan"] = 500f;
                core.base_stats["multiplier_lifespan"] = 5f;
                core.base_stats["multiplier_health"] = 0.5f;
                AssetManager.traits.add(core);
                Main.LogInfo("Registered trait: " + DivineData.CoreTraitId);
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + DivineData.CoreTraitId + ": " + e.Message);
            }
        }

        private static ActorTrait BuildDeityTrait(DeityDef deity)
        {
            ActorTrait trait = NewTrait(deity.TraitId);
            trait.base_stats["health"] = deity.HealthBonus;
            trait.base_stats["damage"] = deity.DamageBonus;
            trait.base_stats["multiplier_damage"] = deity.DamageMult;
            trait.base_stats["armor"] = deity.ArmorBonus;
            trait.base_stats["speed"] = deity.SpeedBonus;
            trait.base_stats["scale"] = deity.ScaleBonus;
            trait.base_stats["lifespan"] = deity.LifespanBonus;
            trait.base_stats["multiplier_lifespan"] = deity.LifespanMult;
            ApplyAura(trait, deity.Aura);
            return trait;
        }

        private static ActorTrait NewTrait(string id)
        {
            ActorTrait trait = new ActorTrait();
            trait.id = id;
            trait.path_icon = TraitIcon;
            trait.group_id = "special";
            trait.type = TraitType.Positive;
            trait.is_mutation_box_allowed = false;
            trait.rate_birth = 0;
            trait.rate_acquire_grow_up = 0;
            trait.rate_inherit = 0;
            trait.can_be_given = true;
            trait.base_stats = new BaseStats();
            return trait;
        }

        private static void ApplyAura(ActorTrait trait, DivineAura aura)
        {
            switch (aura)
            {
                case DivineAura.Heal:
                    trait.action_special_effect = HealAura;
                    trait.special_effect_interval = 8f;
                    break;
                case DivineAura.Sun:
                    trait.action_special_effect = ActionLibrary.sunblessedEffect;
                    trait.special_effect_interval = 5f;
                    break;
                case DivineAura.Regeneration:
                    trait.action_special_effect = ActionLibrary.regenerationEffect;
                    trait.special_effect_interval = 6f;
                    break;
                case DivineAura.Destruction:
                    trait.action_special_effect = DestructionAura;
                    trait.special_effect_interval = 20f;
                    break;
                case DivineAura.Vegetation:
                    trait.action_special_effect = VegetationAura;
                    trait.special_effect_interval = 15f;
                    break;
                case DivineAura.Teleport:
                    trait.action_special_effect = TeleportAura;
                    trait.special_effect_interval = 20f;
                    break;
                case DivineAura.Lightning:
                    trait.action_special_effect = LightningAura;
                    trait.special_effect_interval = 15f;
                    break;
                case DivineAura.Madness:
                    trait.action_special_effect = MadnessAura;
                    trait.special_effect_interval = 10f;
                    break;
            }
        }

        private static bool HealAura(BaseSimObject target, WorldTile tile)
        {
            if (tile == null || target == null)
            {
                return false;
            }

            return ActionLibrary.healingAuraEffect(target, tile);
        }

        private static bool DestructionAura(BaseSimObject target, WorldTile tile)
        {
            if (tile == null || target == null)
            {
                return false;
            }

            bool pushed = ActionLibrary.megaHeartbeat(target, tile);
            ActionLibrary.castLightning(target, null, tile);
            return pushed;
        }

        private static bool VegetationAura(BaseSimObject target, WorldTile tile)
        {
            if (tile == null || tile.Type == null || !tile.Type.ground)
            {
                return false;
            }

            return ActionLibrary.tryToGrowTree(target, tile);
        }

        private static bool TeleportAura(BaseSimObject target, WorldTile tile)
        {
            if (target == null || !target.isAlive())
            {
                return false;
            }

            if (!Randy.randomChance(0.25f))
            {
                return false;
            }

            return ActionLibrary.teleportRandom(target, target, tile);
        }

        private static bool LightningAura(BaseSimObject target, WorldTile tile)
        {
            Actor actor = target as Actor;
            if (tile == null || actor == null)
            {
                return false;
            }

            if (!Randy.randomChance(0.5f))
            {
                return false;
            }

            MapBox.spawnLightningSmall(tile, 0.15f, actor);
            return true;
        }

        private static bool MadnessAura(BaseSimObject target, WorldTile tile)
        {
            if (tile == null || target == null)
            {
                return false;
            }

            bool affected = false;
            try
            {
                foreach (Actor other in Finder.getUnitsFromChunk(tile, 1, 7f))
                {
                    if (other == null || other == target || !other.isAlive())
                    {
                        continue;
                    }

                    if (other.hasTrait(DivineData.CoreTraitId))
                    {
                        continue;
                    }

                    if (!Randy.randomChance(0.2f))
                    {
                        continue;
                    }

                    if (other.addTrait("madness"))
                    {
                        affected = true;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }

            return affected;
        }
    }
}
