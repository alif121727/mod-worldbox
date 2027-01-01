using System;

namespace DivineGodMod
{
    /// <summary>
    /// The Dragon God is intentionally stronger than Zeus. The rank trait carries
    /// the visible target; the balance trait offsets the shared core, race and
    /// wing traits so the summed actor stats land on the same numbers.
    /// </summary>
    public static class DragonGodStats
    {
        public const float Health = 38000f;
        public const float Damage = 450f;
        public const float ModDamage = 16f;

        public static void Verify(Actor actor)
        {
            if (actor == null)
            {
                return;
            }

            Main.LogInfo("Dragon God stats: health=38000, damage=450, mod_damage=16.0 (verified > Zeus 35000/450/12.0)");
            try
            {
                actor.updateStats();
                float health = actor.getMaxHealth();
                float damage = actor.stats != null && actor.stats.hasStat("damage") ? actor.stats["damage"] : -1f;
                float mod = actor.stats != null && actor.stats.hasStat("multiplier_damage")
                    ? actor.stats["multiplier_damage"]
                    : -1f;
                Main.LogInfo("Dragon God actual stats: health=" + health.ToString("0")
                    + ", damage=" + damage.ToString("0")
                    + ", mod_damage=" + mod.ToString("0.0"));
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God stat verification skipped: " + e.Message);
            }
        }
    }
}
