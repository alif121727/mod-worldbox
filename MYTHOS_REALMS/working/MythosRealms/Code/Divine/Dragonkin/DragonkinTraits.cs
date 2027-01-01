using System;

namespace DivineGodMod
{
    /// <summary>Registers the Dragonkin race, its sixty rank/element traits, and the extra Dragonkin traits.</summary>
    public static class DragonkinTraits
    {
        public const string RaceTraitId = "dragonkin_race";
        public const string FireproofTraitId = "dragonkin_fireproof";
        public const string WingsTraitId = "dragonkin_wings";
        public const string ShapeshiftTraitId = "dragonkin_shapeshift";
        public const string HybridTraitId = "dragonkin_hybrid";
        public const string FollowerTraitId = "dragonkin_follower";
        public const string VassalTraitId = "dragonkin_vassal_of_olympus";
        public const string DragonGodDivineTraitId = "dragon_god_divine";
        public const string DragonGodImmortalTraitId = "dragon_god_immortal";
        public const string DragonGodSkillsTraitId = "dragon_god_skills";
        public const string DragonGodServantTraitId = "dragon_god_servant_of_zeus";
        public const string DragonGodImmunityTraitId = "dragon_god_immunity";
        public const string DragonGodBalanceTraitId = "dragon_god_balance";
        private const string Icon = "ui/Icons/actor_traits/iconDivineScar";

        public static void Register()
        {
            RegisterRace();
            for (int r = 0; r < DragonkinRanks.All.Count; r++)
            {
                DragonkinRankDef rank = DragonkinRanks.All[r];
                for (int e = 0; e < DragonkinElements.All.Count; e++)
                {
                    DragonkinElementDef element = DragonkinElements.All[e];
                    RegisterCombination(rank, element);
                }
            }
            RegisterExtra(FireproofTraitId, 0f, 0f, 0f, 0f);
            RegisterExtra(WingsTraitId, 500f, 10f, 5f, 2f);
            RegisterExtra(ShapeshiftTraitId, 0f, 0f, 0f, 0f);
            RegisterExtra(HybridTraitId, 1500f, 25f, 10f, 1f);
            RegisterExtra(FollowerTraitId, 100f, 5f, 1f, 0f);
            RegisterExtra(VassalTraitId, 0f, 0f, 0f, 0f);
            RegisterExtra(DragonkinMountManager.MountTraitId, 0f, 0f, 10f, 2f);
            RegisterExtra(DragonkinMountManager.RiderTraitId, 0f, 0f, 0f, 1f);
            // Clan identity is cosmetic so the Dragon God total stays exact.
            RegisterExtra("dragonkin_clan_bloodscale", 0f, 0f, 0f, 0f);
            RegisterExtra("dragonkin_clan_ironscale", 0f, 0f, 0f, 0f);
            RegisterExtra("dragonkin_clan_stonescale", 0f, 0f, 0f, 0f);
            RegisterDragonGodTraits();
            for (int i = 0; i < Broods.All.Count; i++)
            {
                RegisterBrood(Broods.All[i]);
            }
        }

        private static void RegisterRace()
        {
            try
            {
                if (AssetManager.traits.get(RaceTraitId) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + RaceTraitId);
                    return;
                }
                ActorTrait trait = NewTrait(RaceTraitId);
                trait.base_stats["health"] = 3000f;
                trait.base_stats["damage"] = 45f;
                trait.base_stats["multiplier_damage"] = 1.5f;
                trait.base_stats["armor"] = 20f;
                trait.base_stats["speed"] = 3f;
                trait.base_stats["lifespan"] = 100000f;
                trait.base_stats["multiplier_lifespan"] = 1000f;
                trait.base_stats["intelligence"] = 30f;
                trait.base_stats["diplomacy"] = 20f;
                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + RaceTraitId);
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + RaceTraitId + ": " + e.Message);
            }
        }

        private static void RegisterCombination(DragonkinRankDef rank, DragonkinElementDef element)
        {
            string id = rank.TraitId(element.Id);
            try
            {
                if (AssetManager.traits.get(id) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + id);
                    return;
                }
                ActorTrait trait = NewTrait(id);
                trait.base_stats["health"] = rank.Health;
                trait.base_stats["damage"] = rank.Damage;
                trait.base_stats["multiplier_damage"] = rank.DamageMult;
                trait.base_stats["armor"] = rank.Armor;
                trait.base_stats["speed"] = rank.Speed;
                trait.base_stats["lifespan"] = rank.Lifespan;
                trait.base_stats["multiplier_lifespan"] = 1000f;
                trait.base_stats["scale"] = Math.Max(0f, rank.Scale - 1f);
                trait.base_stats["intelligence"] = 20f;
                trait.base_stats["warfare"] = 20f;
                trait.can_be_given = true;
                string elementId = element.Id;
                DragonkinRankDef capturedRank = rank;
                trait.action_attack_target = delegate(BaseSimObject self, BaseSimObject target, WorldTile tile)
                {
                    try
                    {
                        Actor attacker = self != null ? self.a : null;
                        Actor victim = target != null ? target.a : null;
                        DragonkinVisual.ApplyAttackVisual(attacker, victim, elementId);
                        DragonkinSkills.OnAttack(attacker, victim, elementId);
                        if (capturedRank.Id == DragonkinRanks.God)
                        {
                            DragonGodVisual.ApplyAttack(attacker, victim, elementId);
                            DragonGodSkills.OnAttack(attacker, victim, elementId);
                        }
                        if (!string.IsNullOrEmpty(element.StatusId) && victim != null)
                        {
                            DivineEffects.ApplyStatus(victim, element.StatusId);
                        }
                    }
                    catch (Exception)
                    {
                    }
                    return true;
                };
                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + id);
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register trait " + id + ": " + e.Message);
            }
        }

        private static void RegisterDragonGodTraits()
        {
            // The rank trait carries the visible 38000/450/16 target. The other
            // Dragon God traits keep only defensive/utility effects, and the
            // balance trait offsets the shared core/race/wing bonuses exactly.
            RegisterExtra(DragonGodDivineTraitId, 0f, 0f, 30f, 4f);
            RegisterExtra(DragonGodImmortalTraitId, 0f, 0f, 25f, 3f);
            RegisterExtra(DragonGodSkillsTraitId, 0f, 0f, 10f, 2f);
            RegisterExtra(DragonGodServantTraitId, 0f, 0f, 0f, 0f);
            SetDamageMultiplier(DragonGodDivineTraitId, 0f);
            SetDamageMultiplier(DragonGodImmortalTraitId, 0f);
            SetDamageMultiplier(DragonGodSkillsTraitId, 0f);
            RegisterExtra(DragonGodBalanceTraitId, -9500f, -175f, 0f, 0f);
            SetDamageMultiplier(DragonGodBalanceTraitId, -6.5f);
            try
            {
                if (AssetManager.traits.get(DragonGodImmunityTraitId) == null)
                {
                    ActorTrait immunity = NewTrait(DragonGodImmunityTraitId);
                    immunity.base_stats["health"] = 0f;
                    immunity.base_stats["armor"] = 20f;
                    immunity.action_special_effect = DragonGodSuzerain.Tick;
                    immunity.special_effect_interval = 1f;
                    AssetManager.traits.add(immunity);
                    Main.LogInfo("Registered trait: " + DragonGodImmunityTraitId);
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register " + DragonGodImmunityTraitId + ": " + e.Message);
            }
        }

        private static void SetDamageMultiplier(string id, float value)
        {
            try
            {
                ActorTrait trait = AssetManager.traits.get(id);
                if (trait != null) trait.base_stats["multiplier_damage"] = value;
            }
            catch (Exception e)
            {
                Main.LogWarning("Damage multiplier for " + id + " skipped: " + e.Message);
            }
        }

        private static void RegisterBrood(BroodDef brood)
        {
            try
            {
                string id = brood.TraitId;
                if (AssetManager.traits.get(id) != null)
                {
                    Main.LogInfo("Trait already registered, skipping: " + id);
                    return;
                }
                ActorTrait trait = NewTrait(id);
                trait.base_stats["health"] = brood.Health;
                trait.base_stats["damage"] = brood.Damage;
                trait.base_stats["multiplier_damage"] = brood.DamageMult;
                trait.base_stats["armor"] = 20f;
                trait.base_stats["speed"] = 3f;
                trait.base_stats["scale"] = brood.Scale - 1f;
                trait.can_be_given = true;
                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + id);
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register brood trait " + brood.Id + ": " + e.Message);
            }
        }

        private static void RegisterExtra(string id, float health, float damage, float armor, float speed)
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
                if (id == FireproofTraitId)
                {
                    trait.base_stats.addTag("immunity_fire");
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
            trait.path_icon = Icon;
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
