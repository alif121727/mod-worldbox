using System;

namespace DivineGodMod
{
    public static class BroodSummoner
    {
        public static Actor Summon(string broodId, WorldTile targetTile)
        {
            BroodDef brood = Broods.Get(broodId);
            DragonkinElementDef element = brood != null ? DragonkinElements.Get(brood.Affinity) : null;
            if (brood == null || element == null || targetTile == null)
            {
                Main.LogWarning("Brood summon skipped: unknown brood or tile");
                return null;
            }
            try
            {
                Actor actor = World.world.units.spawnNewUnit("dragonkin", targetTile, true, true, 6f, null, true, true);
                if (actor == null)
                {
                    actor = World.world.units.spawnNewUnit("human", targetTile, true, true, 6f, null, true, true);
                }
                if (actor == null)
                {
                    return null;
                }
                actor.addTrait(DragonkinManager.TraitId);
                actor.addTrait(DragonkinTraits.RaceTraitId);
                actor.addTrait(brood.TraitId);
                DragonkinRankDef adult = DragonkinRanks.Get(DragonkinRanks.Adult);
                if (adult != null)
                {
                    actor.addTrait(adult.TraitId(brood.Affinity));
                }
                actor.addTrait(DragonkinTraits.FireproofTraitId);
                actor.setActorScale(brood.Scale);
                actor.setName(brood.DisplayName, false);
                DivineLooks.ApplyDragonkin(actor, DragonkinRanks.Adult);
                DragonkinVisual.ApplySummonVisual(new UnityEngine.Vector2(targetTile.pos.x, targetTile.pos.y),
                    DragonkinRanks.Adult, brood.Affinity);
                Main.LogInfo("Brood summoned: " + brood.DisplayName + " id=" + actor.id);
                return actor;
            }
            catch (Exception e)
            {
                Main.LogWarning("Brood summon failed: " + e.Message);
                return null;
            }
        }
    }
}
