using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Magic resistance from armor and weapons (mage robes, paladin/holy armor, the holy hammer...).
    /// WorldBox has no magic-resistance stat, so this prefix reduces damage that comes from magic:
    /// fire and divine damage, and any damage dealt by a spell-caster (vanilla mages, this mod's casters).
    /// Capped at 60% so nothing becomes immune.
    /// </summary>
    [HarmonyPatch(typeof(Actor), "getHit")]
    internal static class MagicResistPatch
    {
        private static void Prefix(Actor __instance, ref float pDamage, AttackType pAttackType, BaseSimObject pAttacker)
        {
            if (!Main.ContentReady || pDamage <= 0f || __instance == null || __instance.data == null) return;
            if (!__instance.hasEquipment()) return;
            if (!IsMagic(pAttackType, pAttacker)) return;
            float resist = 0f;
            foreach (ActorEquipmentSlot slot in __instance.equipment)
            {
                if (slot == null || slot.isEmpty()) continue;
                resist += EquipmentRegistry.MagicResist(slot.getItem().getAsset());
            }
            if (resist <= 0f) return;
            pDamage *= 1f - Mfe.Clamp(resist, 0f, 0.6f);
        }

        private static bool IsMagic(AttackType pType, BaseSimObject pAttacker)
        {
            if (pType == AttackType.Fire || pType == AttackType.Divine) return true;
            Actor caster = pAttacker as Actor;
            if (caster == null || caster.data == null) return false;
            string school;
            caster.data.get(MagicSystem.KeySchool, out school, null);
            if (!string.IsNullOrEmpty(school)) return true;
            string id = caster.asset != null ? caster.asset.id : null;
            return id == "evil_mage" || id == "white_mage" || id == "necromancer" || id == "druid" || id == "plague_doctor";
        }
    }
}
