using System;

namespace DivineGodMod
{
    /// <summary>
    /// Registers divine_core, one exclusive combat trait per deity, Tiamat's
    /// form traits, and the follower marker used by her kingdom.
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
                    if (AssetManager.traits.get(deity.TraitId) != null)
                    {
                        Main.LogInfo("Trait already registered, skipping: " + deity.TraitId);
                        continue;
                    }

                    AssetManager.traits.add(BuildDeityTrait(deity));
                    Main.LogInfo("Registered trait: " + deity.TraitId);
                }
                catch (Exception e)
                {
                    Main.LogError("Failed to register trait " + deity.TraitId + ": " + e.Message);
                }
            }

            RegisterRankTraits();
            RegisterZeusTraits();
            RegisterDragonkinTraits();
            RegisterTiamatForms();
            RegisterVisualForms();
            RegisterCombatTraits();
        }

        private static void RegisterCore()
        {
            try
            {
                if (AssetManager.traits.get(DivineData.CoreTraitId) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + DivineData.CoreTraitId);
                    return;
                }

                ActorTrait core = NewTrait(DivineData.CoreTraitId);
                core.base_stats["health"] = 2000f;
                core.base_stats["damage"] = 20f;
                core.base_stats["armor"] = 5f;
                core.base_stats["lifespan"] = 500f;
                core.base_stats["multiplier_lifespan"] = 5f;
                core.base_stats["multiplier_health"] = 0.5f;
                core.action_special_effect = DivineCombat.Tick;
                core.special_effect_interval = 4f;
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
            trait.base_stats["lifespan"] = deity.LifespanBonus;
            trait.base_stats["multiplier_lifespan"] = 5f;
            trait.base_stats["scale"] = deity.Scale > 1f ? deity.Scale - 1f : 0f;
            trait.can_be_given = true;

            DeityDef captured = deity;
            trait.action_attack_target = delegate(BaseSimObject self, BaseSimObject target, WorldTile tile)
            {
                WorldTile effectTile = target != null && target.current_tile != null ? target.current_tile : tile;
                DivineAnimations.PlayAnimation(captured.AttackAnimationId, effectTile, self != null ? self.a : null);
                return DivineEffects.RunAttack(captured, self, target, tile);
            };

            if (deity.DeityId == DivineData.TiamatId)
            {
                trait.action_special_effect = TiamatManager.Tick;
                trait.special_effect_interval = 60f;
            }

            return trait;
        }

        private static void RegisterRankTraits()
        {
            for (int i = 0; i < GodRanks.All.Count; i++)
            {
                GodRankDef rank = GodRanks.All[i];
                try
                {
                    if (AssetManager.traits.get(rank.TraitId) != null)
                    {
                        Main.LogInfo("Trait already registered, skipping: " + rank.TraitId);
                        continue;
                    }
                    ActorTrait trait = NewTrait(rank.TraitId);
                    trait.base_stats["health"] = rank.Health;
                    trait.base_stats["damage"] = rank.Damage;
                    trait.base_stats["multiplier_damage"] = rank.DamageMult;
                    trait.base_stats["armor"] = rank.Tier * 3f;
                    trait.can_be_given = false;
                    AssetManager.traits.add(trait);
                    Main.LogInfo("Registered trait: " + rank.TraitId);
                }
                catch (Exception e)
                {
                    Main.LogError("Failed to register rank trait " + rank.Id + ": " + e.Message);
                }
            }
            AddSimpleTrait("divine_king_aura", 1000f, 10f, 15f, 0f, 0f, null);
        }

        private static void RegisterZeusTraits()
        {
            AddSimpleTrait("divine_zeus_immunity", 1000f, 0f, 20f, 0f, 0f, null);
            AddSimpleTrait("divine_zeus_revive", 0f, 0f, 0f, 0f, 0f, null);
            AddSimpleTrait("divine_zeus_blessing", 2000f, 20f, 10f, 1f, 0f, null);
            AddSimpleTrait("divine_zeus_vengeance", 1000f, 50f, 5f, 1f, 0f, null);
        }

        private static void RegisterDragonkinTraits()
        {
            try
            {
                if (AssetManager.traits.get(DragonkinManager.TraitId) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + DragonkinManager.TraitId);
                }
                else
                {
                    ActorTrait core = NewTrait(DragonkinManager.TraitId);
                    core.base_stats["health"] = 6000f;
                    core.base_stats["damage"] = 120f;
                    core.base_stats["multiplier_damage"] = 3f;
                    core.base_stats["armor"] = 30f;
                    core.base_stats["speed"] = 4f;
                    core.base_stats["lifespan"] = 100000f;
                    core.base_stats["multiplier_lifespan"] = 1000f;
                    core.base_stats["warfare"] = 40f;
                    core.base_stats["diplomacy"] = 40f;
                    core.base_stats["stewardship"] = 40f;
                    core.base_stats["intelligence"] = 60f;
                    core.action_special_effect = DragonkinManager.Tick;
                    core.special_effect_interval = 20f;
                    AssetManager.traits.add(core);
                    Main.LogInfo("Registered trait: " + DragonkinManager.TraitId);
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + DragonkinManager.TraitId + ": " + e.Message);
            }

            try
            {
                if (AssetManager.traits.get(DragonkinManager.HybridTraitId) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + DragonkinManager.HybridTraitId);
                }
                else
                {
                    ActorTrait hybrid = NewTrait(DragonkinManager.HybridTraitId);
                    hybrid.base_stats["health"] = 3000f;
                    hybrid.base_stats["damage"] = 70f;
                    hybrid.base_stats["multiplier_damage"] = 1.5f;
                    hybrid.base_stats["armor"] = 20f;
                    hybrid.base_stats["speed"] = 2f;
                    hybrid.base_stats["scale"] = 0.2f;
                    hybrid.base_stats["intelligence"] = 25f;
                    AssetManager.traits.add(hybrid);
                    Main.LogInfo("Registered trait: " + DragonkinManager.HybridTraitId);
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + DragonkinManager.HybridTraitId + ": " + e.Message);
            }

            try
            {
                if (AssetManager.traits.get(DragonkinManager.LineageTraitId) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + DragonkinManager.LineageTraitId);
                }
                else
                {
                    ActorTrait lineage = NewTrait(DragonkinManager.LineageTraitId);
                    lineage.base_stats["health"] = 500f;
                    lineage.base_stats["damage"] = 10f;
                    lineage.base_stats["intelligence"] = 10f;
                    AssetManager.traits.add(lineage);
                    Main.LogInfo("Registered trait: " + DragonkinManager.LineageTraitId);
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + DragonkinManager.LineageTraitId + ": " + e.Message);
            }
        }

        private static void RegisterTiamatForms()
        {
            AddSimpleTrait("divine_tiamat_serpent", 3000f, 20f, 10f, 15f, 0f, null);
            AddSimpleTrait("divine_tiamat_druid", 1500f, 5f, 5f, 3f, 0f, ActionLibrary.healingAuraEffect);
            AddSimpleTrait("divine_tiamat_golem", 5000f, 25f, 40f, -2f, 0f, null);
            AddSimpleTrait("divine_tiamat_wanderer", 1000f, 10f, 5f, 12f, 0f, null);
            AddSimpleTrait("divine_tiamat_dragon_form", 3000f, 30f, 15f, 0f, 0f, null);
            AddSimpleTrait("divine_tiamat_follower", 200f, 10f, 2f, 0f, 0f, null);
        }

        private static void RegisterCombatTraits()
        {
            AddSimpleTrait(DivineCombat.DuelistTraitId, 500f, 25f, 10f, 1f, 0f, null);
            AddSimpleTrait(DivineCombat.ChampionTraitId, 1000f, 50f, 15f, 1f, 0f, null);
        }

        private static void RegisterVisualForms()
        {
            AddSimpleTrait("divine_pangu_form", 1000f, 10f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_cthulhu_form", 1000f, 10f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_azathoth_form", 1000f, 10f, 5f, 0f, 0f, null);
            AddSimpleTrait("divine_typhon_form", 1500f, 15f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_apophis_form", 1500f, 15f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_balor_form", 1000f, 10f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_jormungandr_form", 1500f, 15f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_orochi_form", 1500f, 15f, 10f, 0f, 0f, null);
            AddSimpleTrait("divine_gonggong_form", 1000f, 10f, 5f, 0f, 0f, null);
        }

        private static void AddSimpleTrait(string id, float health, float damage, float armor, float speed, float scale, WorldAction special)
        {
            try
            {
                if (AssetManager.traits.get(id) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + id);
                    return;
                }

                ActorTrait trait = NewTrait(id);
                trait.base_stats["health"] = health;
                trait.base_stats["damage"] = damage;
                trait.base_stats["armor"] = armor;
                trait.base_stats["speed"] = speed;
                trait.base_stats["scale"] = scale;
                if (special != null)
                {
                    trait.action_special_effect = special;
                    trait.special_effect_interval = 8f;
                }

                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + id);
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + id + ": " + e.Message);
            }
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
            trait.can_be_given = false;
            trait.base_stats = new BaseStats();
            return trait;
        }
    }
}
