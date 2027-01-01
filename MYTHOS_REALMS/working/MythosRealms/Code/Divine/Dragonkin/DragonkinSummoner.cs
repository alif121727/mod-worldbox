using System;
using System.Reflection;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Spawns the Dragonkin ranks and handles the two manual utility powers.</summary>
    public static class DragonkinSummoner
    {
        public static Actor Summon(string rankId, string elementId, WorldTile targetTile)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            if (rank == null || element == null || targetTile == null)
            {
                Main.LogWarning("Dragonkin summon skipped: unknown rank/element/tile");
                return null;
            }

            WorldTile tile = FindLand(targetTile);
            Kingdom kingdom = null;
            try
            {
                kingdom = DivineKingdomManager.EnsureKingdom(rank.KingdomId, "dragonkin_" + rank.Id, tile);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin kingdom ensure skipped for " + rank.Id + ": " + e.Message);
            }

            string species = rank.Id == DragonkinRanks.Half
                ? DragonkinManager.HybridSpeciesId
                : DragonkinManager.BaseSpeciesId;
            Actor actor = Spawn(species, tile);
            if (actor == null && rank.Id != DragonkinRanks.Half)
            {
                actor = Spawn("dragon", tile);
            }
            if (actor == null)
            {
                actor = Spawn("human", tile);
            }
            if (actor == null)
            {
                Main.LogError("Dragonkin spawn returned null for " + rank.Id + "/" + element.Id);
                return null;
            }

            AddTrait(actor, DragonkinManager.TraitId);
            AddTrait(actor, DragonkinTraits.RaceTraitId);
            AddTrait(actor, rank.TraitId(element.Id));
            AddTrait(actor, DragonkinTraits.FireproofTraitId);
            if (rank.Id == DragonkinRanks.God)
            {
                AddTrait(actor, DragonkinTraits.DragonGodDivineTraitId);
                AddTrait(actor, DragonkinTraits.DragonGodImmortalTraitId);
                AddTrait(actor, DragonkinTraits.DragonGodSkillsTraitId);
                AddTrait(actor, DragonkinTraits.DragonGodServantTraitId);
                AddTrait(actor, DragonkinTraits.DragonGodImmunityTraitId);
                AddTrait(actor, DragonkinTraits.DragonGodBalanceTraitId);
            }
            if (rank.Id != DragonkinRanks.Half)
            {
                AddTrait(actor, DragonkinTraits.WingsTraitId);
                AddTrait(actor, DragonkinTraits.ShapeshiftTraitId);
            }

            string uniqueName = DragonkinNames.GetUniqueName(element.Id, rank.Id, actor.id);
            try
            {
                actor.setActorScale(rank.Scale);
                actor.setName(uniqueName, false);
                Main.LogInfo("Dragonkin name assigned: " + uniqueName);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin name/scale skipped: " + e.Message);
            }

            if (kingdom != null)
            {
                try
                {
                    actor.joinKingdom(kingdom);
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin kingdom join skipped: " + e.Message);
                }
            }
            try
            {
                DivineLooks.ApplyDragonkin(actor, rank.Id);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin look skipped: " + e.Message);
            }
            DragonkinClan.Assign(actor);
            DivineAttributes.SetDragonkin(actor, rank.Id, element.Id);
            DragonkinAnimations.TriggerRoar(actor);
            DragonkinEvolution.Register(actor);
            DragonkinSuzerain.RegisterVassalKingdom(rank.KingdomId);
            if (rank.Id == DragonkinRanks.God || rank.Id == DragonkinRanks.King)
            {
                AddTrait(actor, "dragonkin_vassal_of_olympus");
            }

            if (rank.Id == DragonkinRanks.God)
            {
                DragonGodStats.Verify(actor);
                DragonGodVisual.ApplySummon(actor, element.Id);
                DivineEventManager.OnDragonGodSummoned();
            }
            else
            {
                DragonkinVisual.ApplySummonVisual(new Vector2(tile.pos.x, tile.pos.y), rank.Id, element.Id);
            }
            Main.LogInfo("Dragonkin spawned: " + uniqueName + " (rank=" + rank.Id
                + ", affinity=" + element.Id + ") at (" + tile.pos.x + "," + tile.pos.y
                + ") actor id=" + actor.id);
            return actor;
        }

        public static bool Shapeshift(WorldTile tile)
        {
            Actor actor = FindDragonkin(tile, 12f);
            if (actor == null)
            {
                Main.LogWarning("Dragonkin shapeshift skipped: no Dragonkin near the click");
                return false;
            }
            string[] forms = { "human", "elf", "dwarf", "orc", "dragon" };
            string form = forms[Randy.randomInt(0, forms.Length)];
            bool ok = DragonkinManager.ShiftTo(actor, form);
            if (ok)
            {
                AddTrait(actor, DragonkinTraits.RaceTraitId);
                AddTrait(actor, DragonkinTraits.ShapeshiftTraitId);
                Main.LogInfo("Dragonkin " + actor.id + " shapeshifted to " + form
                    + " (scale=" + DragonkinManager.ScaleForForm(form, DragonkinVisual.RankOf(actor)) + ")");
            }
            return ok;
        }

        public static bool Breed(WorldTile tile)
        {
            Actor first = FindDragonkin(tile, 12f);
            Actor second = FindDragonkin(tile, 12f, first);
            if (first == null || second == null)
            {
                Main.LogWarning("Dragonkin breeding skipped: two Dragonkin are required nearby");
                return false;
            }

            string elementId = ElementOf(first);
            if (string.IsNullOrEmpty(elementId))
            {
                elementId = "fire";
            }
            Actor child = Summon(DragonkinRanks.Half, elementId, tile);
            if (child == null)
            {
                return false;
            }
            AddTrait(child, DragonkinTraits.HybridTraitId);
            Main.LogInfo("Hybrid born: " + child.id + " (parents: " + first.id + ", " + second.id + ")");
            return true;
        }

        private static Actor Spawn(string species, WorldTile tile)
        {
            try
            {
                return World.world.units.spawnNewUnit(species, tile, true, true, 6f, null, true, true);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin species " + species + " failed: " + e.Message);
                return null;
            }
        }

        private static void AddTrait(Actor actor, string traitId)
        {
            try
            {
                if (actor != null && AssetManager.traits.get(traitId) != null)
                {
                    actor.addTrait(traitId);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin trait " + traitId + " skipped: " + e.Message);
            }
        }

        private static WorldTile FindLand(WorldTile tile)
        {
            if (tile == null)
            {
                return null;
            }
            if (tile.Type != null && tile.Type.ground)
            {
                return tile;
            }
            for (int radius = 1; radius <= 5; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        WorldTile candidate = World.world.GetTile(tile.pos.x + dx, tile.pos.y + dy);
                        if (candidate != null && candidate.Type != null && candidate.Type.ground)
                        {
                            return candidate;
                        }
                    }
                }
            }
            return tile;
        }

        private static Actor FindDragonkin(WorldTile tile, float radius, Actor skip = null)
        {
            if (tile == null)
            {
                return null;
            }
            try
            {
                foreach (Actor actor in Finder.getUnitsFromChunk(tile, 1, radius))
                {
                    if (actor == null || actor == skip || !actor.isAlive()
                        || !DragonkinManager.IsDragonkin(actor)
                        || actor.hasTrait(DivineData.TiamatTraitId))
                    {
                        continue;
                    }
                    return actor;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin search skipped: " + e.Message);
            }
            return null;
        }

        private static string ElementOf(Actor actor)
        {
            if (actor == null)
            {
                return null;
            }
            for (int r = 0; r < DragonkinRanks.All.Count; r++)
            {
                for (int i = 0; i < DragonkinElements.All.Count; i++)
                {
                    if (actor.hasTrait(DragonkinRanks.All[r].TraitId(DragonkinElements.All[i].Id)))
                    {
                        return DragonkinElements.All[i].Id;
                    }
                }
            }
            return null;
        }
    }
}
