using System;

namespace DivineGodMod
{
    /// <summary>Rank-driven visual beats. Scale is already carried by the rank
    /// trait; this adds the readable transition cue and the aura pulse.</summary>
    public static class DragonkinVisualEvolution
    {
        public static void OnEvolve(Actor actor, string oldRank, string newRank, string element)
        {
            try
            {
                string detail = oldRank == DragonkinRanks.Half && newRank == DragonkinRanks.Adult
                    ? "wings grown, posture straightened"
                    : "new rank layer applied";
                Main.LogInfo("Dragonkin " + (actor != null ? actor.getName() : "?")
                    + " visual evolution: " + oldRank + " -> " + newRank + " (" + detail + ").");
                if (actor != null && actor.current_tile != null)
                {
                    DivineScreenEffects.AuraPulse(actor, DragonkinVisual.GetAuraColor(element));
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin visual evolution skipped: " + e.Message);
            }
        }
    }
}
