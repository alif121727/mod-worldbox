using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Tiamat's brood layer: named superior/matriarch broods and a
    /// bounded search used by the summon and death hooks.</summary>
    public static class BroodManager
    {
        public const string SuperiorId = "brood_superior";
        public const string MatriarchId = "brood_matriarch";

        public static Actor SpawnBrood(string broodId, string affinity, Vector2 position, bool guardian)
        {
            return BroodSummoner.SpawnBrood(broodId, affinity, position, guardian);
        }

        public static bool HasMatriarch()
        {
            try
            {
                if (World.world == null) return false;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor != null && actor.isAlive() && actor.hasTrait("dragonkin_brood_" + MatriarchId))
                    {
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Matriarch search skipped: " + e.Message);
            }
            return false;
        }
    }
}
