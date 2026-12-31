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
                        DragonkinVisual.ApplyAttackVisual(self != null ? self.a : null,
                            target != null ? target.a : null, elementId);
                        if (!string.IsNullOrEmpty(element.StatusId) && target != null && target.a != null)
                        {
                            DivineEffects.ApplyStatus(target.a, element.StatusId);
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
