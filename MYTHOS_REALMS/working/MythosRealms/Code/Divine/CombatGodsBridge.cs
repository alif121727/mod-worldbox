using System;

namespace DivineGodMod
{
    /// <summary>
    /// Bridge to the bundled Combat Gods (Sakuga) mod. Every summoned deity
    /// receives a Combat Gods tier and school, so Combat Gods supplies the
    /// anime move set, tactical AI, duels, and God abilities while Divine God
    /// supplies the deity identity, alignment, aura, and summon powers.
    /// There is no compile-time dependency on the Sakuga assembly.
    /// </summary>
    public static class CombatGodsBridge
    {
        private static bool _checked;
        private static bool _available;

        public static void Apply(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null || !Available())
            {
                return;
            }

            AddTrait(actor, TierTrait(deity), deity.DeityId);
            AddTrait(actor, SchoolTrait(deity), deity.DeityId);
        }

        private static bool Available()
        {
            if (_checked)
            {
                return _available;
            }

            _checked = true;
            try
            {
                _available = AssetManager.traits != null
                    && AssetManager.traits.get("sakuga_tier_god") != null
                    && AssetManager.traits.get("sakuga_school_iron_fist") != null;
                if (_available)
                {
                    Main.LogInfo("Combat Gods bridge active: deity tiers and schools are applied to every summon.");
                }
                else
                {
                    Main.LogWarning("Combat Gods is not loaded; deity summons keep the fallback Divine Combat layer. Install the bundled CombatGods folder.");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Combat Gods bridge check failed: " + e.Message);
                _available = false;
            }
            return _available;
        }

        private static void AddTrait(Actor actor, string traitId, string deityId)
        {
            try
            {
                if (string.IsNullOrEmpty(traitId) || AssetManager.traits.get(traitId) == null)
                {
                    return;
                }

                actor.addTrait(traitId);
            }
            catch (Exception e)
            {
                Main.LogWarning("Combat Gods trait " + traitId + " skipped for " + deityId + ": " + e.Message);
            }
        }

        private static string TierTrait(DeityDef deity)
        {
            switch (DivineCombat.RankOf(deity))
            {
                case DivineRank.Supreme:
                case DivineRank.Elder:
                    return "sakuga_tier_god";
                case DivineRank.Greater:
                case DivineRank.Lesser:
                    return "sakuga_tier_grandmaster";
                default:
                    return "sakuga_tier_master";
            }
        }

        private static string SchoolTrait(DeityDef deity)
        {
            switch (deity.AttackEffect)
            {
                case DivineAttackEffect.Lightning:
                    return "sakuga_school_tempest_leg";
                case DivineAttackEffect.Projectile:
                    return "sakuga_school_hunters_way";
                case DivineAttackEffect.AreaBlast:
                case DivineAttackEffect.BoneSpikes:
                    return "sakuga_school_earth_breaker";
                case DivineAttackEffect.Multi:
                    return "sakuga_school_thousand_blades";
                case DivineAttackEffect.Status:
                case DivineAttackEffect.DarkCorruption:
                case DivineAttackEffect.FearWave:
                case DivineAttackEffect.MadnessPulse:
                case DivineAttackEffect.SoulDrain:
                    return "sakuga_school_phantom_step";
                case DivineAttackEffect.DragonBreath:
                case DivineAttackEffect.PlagueCloud:
                case DivineAttackEffect.None:
                    return "sakuga_school_spirit_pact";
                case DivineAttackEffect.PoisonMist:
                    return "sakuga_school_phantom_step";
                case DivineAttackEffect.BlackFlame:
                    return "sakuga_school_earth_breaker";
                default:
                    return "sakuga_school_iron_fist";
            }
        }
    }
}
