using System;

namespace DivineGodMod
{
    /// <summary>
    /// Single spawn path for every deity. A deity is a normal WorldBox actor;
    /// divinity is expressed through traits and a one-shot summon effect.
    /// </summary>
    public static class DivineSummoner
    {
        public static void Summon(string deityId, WorldTile tile)
        {
            DeityDef deity = DivineData.Get(deityId);
            if (deity == null)
            {
                Main.LogWarning("Unknown deity id: " + deityId);
                return;
            }

            if (tile == null)
            {
                Main.LogWarning("Summon " + deityId + " skipped: no target tile");
                return;
            }

            WorldTile spawnTile = FindLandTile(tile);
            Actor actor = null;
            try
            {
                actor = World.world.units.spawnNewUnit(
                    deity.SpeciesId, spawnTile, true, true, 6f, null, true, true);
            }
            catch (Exception e)
            {
                Main.LogError("Spawn failed for " + deityId + ": " + e.Message);
                return;
            }

            if (actor == null)
            {
                Main.LogError("Spawn returned null for " + deityId);
                return;
            }

            try
            {
                actor.addTrait(DivineData.CoreTraitId);
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to add " + DivineData.CoreTraitId + " to " + deityId + ": " + e.Message);
            }

            for (int i = 0; i < deity.TraitIds.Count; i++)
            {
                try
                {
                    actor.addTrait(deity.TraitIds[i]);
                }
                catch (Exception e)
                {
                    Main.LogWarning("Failed to add trait " + deity.TraitIds[i] + " to " + deityId + ": " + e.Message);
                }
            }

            try
            {
                actor.setName(deity.DisplayName, false);
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to name " + deityId + ": " + e.Message);
            }

            try
            {
                ApplySummonEffect(deity, actor, spawnTile);
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon effect skipped for " + deityId + ": " + e.Message);
            }

            Main.LogInfo("Summoned " + deity.DeityId + " at (" + spawnTile.pos.x + ", " + spawnTile.pos.y + ") actor id=" + actor.id);
        }

        private static WorldTile FindLandTile(WorldTile tile)
        {
            if (tile == null)
            {
                return null;
            }

            if (tile.Type != null && tile.Type.ground)
            {
                return tile;
            }

            for (int radius = 1; radius <= 6; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                        {
                            continue;
                        }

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

        private static void ApplySummonEffect(DeityDef deity, Actor actor, WorldTile tile)
        {
            switch (deity.SummonEffect)
            {
                case DivineSummonEffect.Lightning:
                    StrikeLightning(actor, tile);
                    break;
                case DivineSummonEffect.Vegetation:
                    ActionLibrary.castSpawnFertilizer(actor, null, tile);
                    ActionLibrary.tryToGrowTree(actor, tile);
                    break;
                case DivineSummonEffect.Undead:
                    ActionLibrary.castSpawnSkeleton(actor, null, tile);
                    SpawnExtra("skeleton", tile);
                    break;
                case DivineSummonEffect.Humans:
                    SpawnExtra("human", tile);
                    SpawnExtra("human", tile);
                    break;
                case DivineSummonEffect.Terrain:
                    CreateLand(tile);
                    break;
                case DivineSummonEffect.Teleport:
                    ActionLibrary.teleportRandom(actor, actor, null);
                    break;
                case DivineSummonEffect.Madness:
                    MadnessBurst(actor, tile);
                    break;
            }
        }

        private static void StrikeLightning(Actor actor, WorldTile tile)
        {
            ActionLibrary.castLightning(actor, null, tile);

            int[] offsets = new int[] { -2, 0, 2 };
            for (int i = 0; i < offsets.Length; i++)
            {
                WorldTile nearby = World.world.GetTile(tile.pos.x + offsets[i], tile.pos.y + offsets[(i + 1) % offsets.Length]);
                if (nearby != null)
                {
                    ActionLibrary.castLightning(actor, null, nearby);
                }
            }
        }

        private static void SpawnExtra(string speciesId, WorldTile tile)
        {
            try
            {
                WorldTile spawnTile = FindLandTile(tile);
                if (spawnTile == null)
                {
                    return;
                }

                World.world.units.spawnNewUnit(speciesId, spawnTile, false, true, 6f, null, true, true);
            }
            catch (Exception e)
            {
                Main.LogWarning("Extra spawn " + speciesId + " skipped: " + e.Message);
            }
        }

        private static void CreateLand(WorldTile center)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    WorldTile tile = World.world.GetTile(center.pos.x + dx, center.pos.y + dy);
                    if (tile == null || tile.Type == null || tile.Type.ground)
                    {
                        continue;
                    }

                    try
                    {
                        tile.setTileType("soil_low");
                    }
                    catch (Exception e)
                    {
                        Main.LogWarning("Terrain change skipped at (" + tile.pos.x + ", " + tile.pos.y + "): " + e.Message);
                    }
                }
            }
        }

        private static void MadnessBurst(Actor actor, WorldTile tile)
        {
            try
            {
                foreach (Actor other in Finder.getUnitsFromChunk(tile, 1, 7f))
                {
                    if (other == null || other == actor || !other.isAlive())
                    {
                        continue;
                    }

                    if (other.hasTrait(DivineData.CoreTraitId))
                    {
                        continue;
                    }

                    if (Randy.randomChance(0.5f))
                    {
                        other.addTrait("madness");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Madness burst skipped: " + e.Message);
            }
        }
    }
}
