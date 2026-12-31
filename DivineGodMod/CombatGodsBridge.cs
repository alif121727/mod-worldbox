using System;

namespace DivineGodMod
{
    /// <summary>
    /// Optional bridge to Combat Gods. Divine God's own DivineCombat layer is
    /// always active; when Combat Gods is installed, this bridge additionally
    /// gives each summoned deity its tier and a suitable school. There is no
    /// compile-time dependency on the Sakuga assembly.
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
                _available = AssetManager.traits != null && AssetManager.traits.get("sakuga_tier_god") != null;
                if (_available)
                {
                    Main.LogInfo("Combat Gods bridge active: optional tier and school added on top of Divine Combat.");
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
            if (deity.HealthBonus >= 9000f)
            {
                return "sakuga_tier_god";
            }
            if (deity.HealthBonus >= 6500f)
            {
                return "sakuga_tier_grandmaster";
            }
            if (deity.HealthBonus >= 5000f)
            {
                return "sakuga_tier_master";
            }
            return "sakuga_tier_expert";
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
                case DivineAttackEffect.BlackFlame:
                    return "sakuga_school_earth_breaker";
                default:
                    return "sakuga_school_iron_fist";
            }
        }
    }
}
