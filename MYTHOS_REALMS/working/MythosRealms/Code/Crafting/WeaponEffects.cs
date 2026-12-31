using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// On-hit effects for fantasy weapons and magic traits, built only from the game's own status effects
    /// (burning, frozen, stunned, slowness, spell_silence) and its normal damage function.
    /// </summary>
    public static class WeaponEffects
    {
        public const string Burn = "burn", Freeze = "freeze", Shock = "shock", Holy = "holy", Drain = "drain", Crush = "crush", Arcane = "arcane";

        public static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { Burn, "Burning: sets the target on fire" },
            { Freeze, "Frost: may freeze the target solid" },
            { Shock, "Lightning: may stun the target" },
            { Holy, "Holy: heavy damage to undead and demons" },
            { Drain, "Life Drain: heals the wielder on hit" },
            { Crush, "Crushing: staggers and slows the target" },
            { Arcane, "Arcane: silences enemy spellcasters" }
        };

        private static readonly Dictionary<string, AttackAction> _actions = new Dictionary<string, AttackAction>
        {
            { Burn, BurnAction },
            { Freeze, FreezeAction },
            { Shock, ShockAction },
            { Holy, HolyAction },
            { Drain, DrainAction },
            { Crush, CrushAction },
            { Arcane, ArcaneAction }
        };

        public static AttackAction Get(string pId)
        {
            AttackAction action;
            return pId != null && _actions.TryGetValue(pId, out action) ? action : null;
        }

        private static Actor Victim(BaseSimObject pTarget)
        {
            return pTarget != null && pTarget.isActor() ? pTarget.a : null;
        }

        private static bool BurnAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim) || !Mfe.Chance(0.35f)) return false;
            victim.addStatusEffect("burning", 4f, true);
            return true;
        }

        private static bool FreezeAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim)) return false;
            if (Mfe.Chance(0.15f)) victim.addStatusEffect("frozen", 3f, true);
            else if (Mfe.Chance(0.4f)) victim.addStatusEffect("slowness", 4f, true);
            return true;
        }

        private static bool ShockAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim) || !Mfe.Chance(0.2f)) return false;
            victim.addStatusEffect("stunned", 1.5f, true);
            return true;
        }

        private static bool HolyAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim) || victim.asset == null) return false;
            string id = victim.asset.id ?? string.Empty;
            bool unholy = victim.hasTrait("undead") || id.Contains("skeleton") || id.Contains("zombie") || id.Contains("ghost")
                          || id.Contains("demon") || id == "necromancer" || id == "evil_mage";
            if (!unholy) return false;
            victim.getHit(15f + victim.getMaxHealth() * 0.05f, true, AttackType.Divine, pSelf, false, false, false);
            return true;
        }

        private static bool DrainAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor wielder = pSelf != null && pSelf.isActor() ? pSelf.a : null;
            if (!Mfe.IsAlive(wielder) || Victim(pTarget) == null) return false;
            wielder.restoreHealth(System.Math.Max(2, wielder.getMaxHealth() / 40));
            return true;
        }

        private static bool CrushAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim)) return false;
            if (Mfe.Chance(0.25f)) victim.addStatusEffect("slowness", 3f, true);
            if (Mfe.Chance(0.08f)) victim.addStatusEffect("stunned", 1f, true);
            return true;
        }

        private static bool ArcaneAction(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            Actor victim = Victim(pTarget);
            if (!Mfe.IsAlive(victim) || !Mfe.Chance(0.25f)) return false;
            victim.addStatusEffect("spell_silence", 5f, true);
            return true;
        }
    }
}
