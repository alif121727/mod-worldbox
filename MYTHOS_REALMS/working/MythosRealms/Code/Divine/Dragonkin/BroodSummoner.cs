using System;
using UnityEngine;

namespace DivineGodMod
{
    public static class BroodSummoner
    {
        public static Actor Summon(string broodId, WorldTile targetTile)
        {
            BroodDef brood = Broods.Get(broodId);
            if (brood == null || targetTile == null)
            {
                Main.LogWarning("Brood summon skipped: unknown brood or tile");
                return null;
            }
            return SpawnBrood(broodId, brood.Affinity,
                new Vector2(targetTile.pos.x, targetTile.pos.y), false);
        }

        public static Actor SpawnBrood(string broodId, string affinity, Vector2 position, bool guardian)
        {
            BroodDef brood = Broods.Get(broodId);
            DragonkinElementDef element = DragonkinElements.Get(string.IsNullOrEmpty(affinity)
                ? (brood != null ? brood.Affinity : "void")
                : affinity);
            if (brood == null || element == null || World.world == null)
            {
                Main.LogWarning("Brood spawn skipped: unknown brood/affinity");
                return null;
            }

            WorldTile tile = World.world.GetTile((int)position.x, (int)position.y);
            if (tile == null)
            {
                Main.LogWarning("Brood spawn skipped: no tile at " + position.x + "," + position.y);
                return null;
            }
            try
            {
                Actor actor = World.world.units.spawnNewUnit("dragonkin", tile, true, true, 6f, null, true, true);
                if (actor == null)
                {
                    actor = World.world.units.spawnNewUnit("human", tile, true, true, 6f, null, true, true);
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
                    actor.addTrait(adult.TraitId(element.Id));
                }
                actor.addTrait(DragonkinTraits.FireproofTraitId);
                if (guardian)
                {
                    actor.addTrait(DragonkinTraits.DragonGodServantTraitId);
                }
                actor.setActorScale(brood.Scale);
                actor.setName(brood.DisplayName, false);
                DivineLooks.ApplyDragonkin(actor, DragonkinRanks.Adult);
                DivineAttributes.SetDragonkin(actor, DragonkinRanks.Adult, element.Id);
                DragonkinVisual.ApplySummonVisual(position, DragonkinRanks.Adult, element.Id);
                Main.LogInfo("Brood summoned: " + brood.DisplayName + " (" + element.DisplayName
                    + ") id=" + actor.id + (guardian ? " guardian" : ""));
                return actor;
            }
            catch (Exception e)
            {
                Main.LogWarning("Brood spawn failed: " + e.Message);
                return null;
            }
        }
    }
}
