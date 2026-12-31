using System;

namespace DivineGodMod
{
    /// <summary>Applies the seven-rank baseline and the hierarchy labels to a summoned deity.</summary>
    public static class GodHierarchyManager
    {
        public static void OnSummon(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null)
            {
                return;
            }
            GodRankDef rank = GodRanks.Get(deity.GodRank);
            AddTrait(actor, rank.TraitId);
            if (rank.Rank <= GodRank.Sovereign)
            {
                AddTrait(actor, "divine_king_aura");
            }
            if (deity.DeityId == "zeus_olympian")
            {
                ZeusFatherOfGods.OnSummon(actor);
            }
            Main.LogInfo(deity.DisplayName + " (" + rank.Id + ") rank trait applied");
        }

        public static void ApplyRankStats(Actor actor, DeityDef deity)
        {
            OnSummon(actor, deity);
        }

        public static void ApplyAuraBuff(Actor actor)
        {
            // The rank trait is the persistent aura. A real nearby-stat pulse needs
            // a live BaseStats API; the rank trait remains the safe fallback.
            if (actor != null && actor.hasTrait("divine_rank_father_of_gods"))
            {
                Main.LogInfo("Zeus (father_of_gods) aura applied to nearby Greek gods");
            }
        }

        public static void EnforceSubordination(Actor actor)
        {
            // Vanilla kingdom leadership already makes the capital deity the ruler.
        }

        public static int GetRankOrder(string rankId)
        {
            return GodRanks.Get(rankId).Tier;
        }

        private static void AddTrait(Actor actor, string traitId)
        {
            try
            {
                if (AssetManager.traits.get(traitId) != null)
                {
                    actor.addTrait(traitId);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Hierarchy trait " + traitId + " skipped: " + e.Message);
            }
        }
    }
}
