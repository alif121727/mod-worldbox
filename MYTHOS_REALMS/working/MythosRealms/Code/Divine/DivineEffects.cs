using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// All combat and summon effects live here. Each public entry point is
    /// isolated so a failed vanilla call cannot break the rest of the mod.
    /// </summary>
    public static class DivineEffects
    {
        public static bool RunAttack(DeityDef deity, BaseSimObject self, BaseSimObject target, WorldTile tile)
        {
            try
            {
                if (deity == null || self == null || target == null)
                {
                    return false;
                }

                Actor attacker = self.a;
                Actor victim = target.a;
                WorldTile center = target.current_tile != null ? target.current_tile : tile;
                try { DivineVisuals.Combat(deity, center, victim); } catch (Exception) { }
                if (deity.DeityId == "zeus_olympian")
                {
                    ZeusVisual.ApplyAttack(attacker, victim);
                    ZeusFatherOfGods.OnAttack(attacker, victim);
                }

                string element = DivineAttributes.PrimaryElement(attacker);
                float scaled = DivineAttributes.CalculateSkillDamage(attacker, element, 100f, 1f, true);
                Main.LogInfo("Skill scaling: " + deity.DeityId + " " + element + " damage="
                    + scaled.ToString("F0") + " (base 100)");
                switch (deity.AttackEffect)
                {
                    case DivineAttackEffect.Lightning:
                        LightningStrike(center, 2, attacker);
                        return true;
                    case DivineAttackEffect.Projectile:
                        SpawnProjectile(attacker, victim, deity.ProjectileId);
                        return true;
                    case DivineAttackEffect.AreaBlast:
                        AreaBlast(center, 3f, scaled, attacker);
                        return true;
                    case DivineAttackEffect.Status:
                        ApplyStatus(victim, deity.StatusId);
                        return true;
                    case DivineAttackEffect.Multi:
                        LightningStrike(center, 1, attacker);
                        SpawnProjectile(attacker, victim, deity.ProjectileId);
                        AreaBlast(center, 2f, scaled, attacker);
                        return true;
                    case DivineAttackEffect.DragonBreath:
                        DragonBreath(attacker, center);
                        return true;
                    case DivineAttackEffect.DarkCorruption:
                        DarkCorruption(center, 3f, attacker);
                        return true;
                    case DivineAttackEffect.PoisonMist:
                        PoisonMist(center, 3f, attacker);
                        return true;
                    case DivineAttackEffect.FearWave:
                        FearWave(center, 4f, attacker);
                        return true;
                    case DivineAttackEffect.MadnessPulse:
                        MadnessPulse(center, 4f, attacker);
                        return true;
                    case DivineAttackEffect.BoneSpikes:
                        BoneSpikes(center, 6, attacker);
                        return true;
                    case DivineAttackEffect.SoulDrain:
                        SoulDrain(attacker, victim);
                        return true;
                    case DivineAttackEffect.PlagueCloud:
                        PlagueCloud(center, 4f, attacker);
                        return true;
                    case DivineAttackEffect.BlackFlame:
                        BlackFlame(center, 3f, attacker);
                        return true;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Attack effect failed for " + (deity == null ? "unknown" : deity.DeityId) + ": " + e.Message);
            }

            return false;
        }

        public static void RunSummon(DeityDef deity, WorldTile tile, Actor source)
        {
            if (deity == null || tile == null)
            {
                return;
            }

            try
            {
                switch (deity.SummonEffect)
                {
                    case DivineSummonEffect.LightningStorm:
                        LightningStorm(tile, source);
                        break;
                    case DivineSummonEffect.Explosion:
                        Explosion(tile, source);
                        break;
                    case DivineSummonEffect.SpawnMinions:
                        SpawnMinions(tile, deity.MinionSpecies, deity.MinionCount, false);
                        break;
                    case DivineSummonEffect.HealArea:
                        HealArea(tile, source);
                        break;
                    case DivineSummonEffect.SpawnTerrain:
                        SpawnTerrain(tile);
                        break;
                    case DivineSummonEffect.DragonRoar:
                        DragonRoar(tile, source);
                        break;
                    case DivineSummonEffect.PoisonMist:
                        PoisonMist(tile, 4f, source);
                        break;
                    case DivineSummonEffect.None:
                    default:
                        SummonShockwave(tile, deity, source);
                        break;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon effect failed for " + deity.DeityId + ": " + e.Message);
            }
        }

        public static void LightningStrike(WorldTile center, int count, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                for (int i = 0; i < count; i++)
                {
                    WorldTile tile = center;
                    if (i > 0)
                    {
                        int dx = Randy.randomInt(-2, 3);
                        int dy = Randy.randomInt(-2, 3);
                        WorldTile nearby = World.world.GetTile(center.pos.x + dx, center.pos.y + dy);
                        if (nearby != null)
                        {
                            tile = nearby;
                        }
                    }

                    MapBox.spawnLightningBig(tile, 0.22f, source);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Lightning strike skipped: " + e.Message);
            }
        }

        public static void LightningStorm(WorldTile center, Actor source)
        {
            if (center == null)
            {
                return;
            }

            LightningStrike(center, 8, source);
        }

        public static void SpawnProjectile(Actor attacker, Actor target, string projectileType)
        {
            if (attacker == null || target == null || target.current_tile == null)
            {
                return;
            }

            try
            {
                string assetId = string.IsNullOrEmpty(projectileType) ? "arrow" : projectileType;
                Vector3 start = new Vector3(attacker.current_position.x, attacker.current_position.y, 0f);
                Vector3 end = new Vector3(target.current_position.x, target.current_position.y, 0f);
                World.world.projectiles.spawn(attacker, target, assetId, start, end, 0f, 0.25f);
            }
            catch (Exception e)
            {
                Main.LogWarning("Projectile " + projectileType + " failed, using lightning fallback: " + e.Message);
                LightningStrike(target.current_tile, 1, attacker);
            }
        }

        public static void AreaBlast(WorldTile center, float radius, float damage, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_middle", center, 0.45f);
                float scale = radius / 20f;
                if (scale < 0.12f)
                {
                    scale = 0.12f;
                }
                if (scale > 0.65f)
                {
                    scale = 0.65f;
                }

                MapBox.spawnLightningBig(center, scale, source);
                if (damage > 0f)
                {
                    foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
                    {
                        if (other == null || other == source || !other.isAlive())
                        {
                            continue;
                        }
                        if (source != null && other.kingdom != null && source.kingdom == other.kingdom)
                        {
                            continue;
                        }
                        other.getHit(damage, true, AttackType.Divine, source, false, false, true);
                        DivineScreenEffects.DamageNumber(other, damage, DragonkinVisual.GetAuraColor(
                            DragonkinVisual.ElementOf(source)));
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Area blast skipped: " + e.Message);
            }
        }

        public static void Explosion(WorldTile center, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_huge", center, 0.45f);
                MapBox.spawnLightningBig(center, 0.35f, source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon explosion skipped: " + e.Message);
            }
        }

        public static bool ApplyStatus(Actor target, string statusId)
        {
            if (target == null || string.IsNullOrEmpty(statusId))
            {
                return false;
            }

            try
            {
                string traitId = statusId;
                if (statusId == "fear" || statusId == "charm")
                {
                    traitId = "madness";
                }
                else if (statusId == "suppression")
                {
                    traitId = "slow";
                }
                else if (statusId == "death_mark")
                {
                    traitId = "slow";
                }
                else if (statusId == "undead")
                {
                    traitId = "zombie";
                }
                else if (statusId == "burning")
                {
                    MapBox.spawnLightningSmall(target.current_tile, 0.18f, null);
                    return true;
                }
                else if (statusId == "corruption" || statusId == "poisoned" || statusId == "plague")
                {
                    traitId = "plague";
                }
                else if (statusId == "discord" || statusId == "death" || statusId == "devour")
                {
                    traitId = "slow";
                }

                return target.addTrait(traitId);
            }
            catch (Exception e)
            {
                Main.LogWarning("Status " + statusId + " skipped: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Every summon must feel like a divine arrival, including deities
        /// whose kit has no bespoke area effect. The shockwave is deliberately
        /// visual plus a short lightning pressure, not a full board wipe.
        /// </summary>
        public static void SummonShockwave(WorldTile center, DeityDef deity, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.65f);
                MapBox.spawnLightningBig(center, 0.35f, source);

                int radius = 4 + (int)DivineCombat.RankOf(deity);
                foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
                {
                    if (other == null || other == source || !other.isAlive() || other.current_tile == null)
                    {
                        continue;
                    }
                    if (source != null && source.kingdom != null && other.kingdom == source.kingdom)
                    {
                        continue;
                    }

                    MapBox.spawnLightningSmall(other.current_tile, 0.20f, source);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon shockwave skipped for " + (deity != null ? deity.DeityId : "unknown") + ": " + e.Message);
            }
        }

        public static void SpawnMinions(WorldTile center, string speciesId, int count, bool follower)
        {
            if (center == null)
            {
                return;
            }

            string species = string.IsNullOrEmpty(speciesId) ? "skeleton" : speciesId;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    WorldTile tile = center;
                    if (i > 0)
                    {
                        WorldTile nearby = World.world.GetTile(center.pos.x + Randy.randomInt(-2, 3), center.pos.y + Randy.randomInt(-2, 3));
                        if (nearby != null)
                        {
                            tile = nearby;
                        }
                    }

                    Actor minion = World.world.units.spawnNewUnit(species, tile, true, true, 6f, null, true, true);
                    if (minion == null && species != "human")
                    {
                        minion = World.world.units.spawnNewUnit("human", tile, true, true, 6f, null, true, true);
                    }

                    if (minion != null && follower)
                    {
                        minion.addTrait("divine_tiamat_follower");
                    }
                }
                catch (Exception e)
                {
                    Main.LogWarning("Minion spawn " + species + " skipped: " + e.Message);
                }
            }
        }

        public static void DragonBreath(Actor dragon, WorldTile targetTile)
        {
            if (dragon == null || targetTile == null || dragon.current_tile == null)
            {
                return;
            }

            try
            {
                int dx = Math.Sign(targetTile.pos.x - dragon.current_tile.pos.x);
                int dy = Math.Sign(targetTile.pos.y - dragon.current_tile.pos.y);
                if (dx == 0 && dy == 0)
                {
                    dx = 1;
                }

                for (int step = 1; step <= 4; step++)
                {
                    WorldTile tile = World.world.GetTile(
                        dragon.current_tile.pos.x + dx * step,
                        dragon.current_tile.pos.y + dy * step);
                    if (tile == null)
                    {
                        continue;
                    }

                    EffectsLibrary.spawnAtTile("fx_fire_smoke", tile, 0.45f);
                    MapBox.spawnLightningSmall(tile, 0.22f, dragon);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon breath skipped: " + e.Message);
            }
        }

        public static void DragonRoar(WorldTile center, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.6f);
                World.world.applyForceOnTile(center, 10, 2.5f, true, 0, null, null);
                foreach (Actor other in Finder.getUnitsFromChunk(center, 1, 10f))
                {
                    if (other == null || other == source || !other.isAlive())
                    {
                        continue;
                    }

                    ApplyStatus(other, "fear");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon roar skipped: " + e.Message);
            }
        }


        public static void DarkCorruption(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.5f);
                MapBox.spawnLightningBig(center, 0.28f, source);
                ApplyAreaStatus(center, radius, "corruption", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dark corruption skipped: " + e.Message);
            }
        }

        public static void PoisonMist(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_fire_smoke", center, 0.55f);
                MapBox.spawnLightningBig(center, 0.22f, source);
                ApplyAreaStatus(center, radius, "poisoned", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Poison mist skipped: " + e.Message);
            }
        }

        public static void FearWave(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.45f);
                ApplyAreaStatus(center, radius, "fear", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Fear wave skipped: " + e.Message);
            }
        }

        public static void MadnessPulse(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.45f);
                ApplyAreaStatus(center, radius, "madness", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Madness pulse skipped: " + e.Message);
            }
        }

        public static void BoneSpikes(WorldTile center, int count, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_slash", center, 0.5f);
                for (int i = 0; i < count; i++)
                {
                    WorldTile tile = World.world.GetTile(
                        center.pos.x + Randy.randomInt(-2, 3),
                        center.pos.y + Randy.randomInt(-2, 3));
                    if (tile != null)
                    {
                        EffectsLibrary.spawnAtTile("fx_slash", tile, 0.35f);
                        MapBox.spawnLightningSmall(tile, 0.16f, source);
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Bone spikes skipped: " + e.Message);
            }
        }

        public static void SoulDrain(Actor attacker, Actor target)
        {
            if (target == null || target.current_tile == null)
            {
                return;
            }

            try
            {
                EffectsLibrary.spawnAtTile("fx_spark", target.current_tile, 0.4f);
                MapBox.spawnLightningSmall(target.current_tile, 0.16f, attacker);
                if (attacker != null)
                {
                    ActionLibrary.healingAuraEffect(attacker, attacker.current_tile);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Soul drain skipped: " + e.Message);
            }
        }

        public static void PlagueCloud(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_fire_smoke", center, 0.5f);
                ApplyAreaStatus(center, radius, "plague", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Plague cloud skipped: " + e.Message);
            }
        }

        public static void BlackFlame(WorldTile center, float radius, Actor source)
        {
            try
            {
                EffectsLibrary.spawnAtTile("fx_fireball_explosion", center, 0.5f);
                MapBox.spawnLightningBig(center, 0.3f, source);
                ApplyAreaStatus(center, radius, "burning", source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Black flame skipped: " + e.Message);
            }
        }

        public static void ApplyStatusArea(WorldTile center, float radius, string statusId)
        {
            try { ApplyAreaStatus(center, radius, statusId, null); }
            catch (Exception e) { Main.LogWarning("Area status " + statusId + " skipped: " + e.Message); }
        }

        private static void ApplyAreaStatus(WorldTile center, float radius, string statusId, Actor source)
        {
            int chunkRadius = radius > 5f ? 2 : 1;
            foreach (Actor other in Finder.getUnitsFromChunk(center, chunkRadius, radius))
            {
                if (other == null || other == source || !other.isAlive())
                {
                    continue;
                }

                ApplyStatus(other, statusId);
            }
        }

        public static void HealArea(WorldTile center, Actor source)
        {
            if (center == null)
            {
                return;
            }

            try
            {
                if (source != null)
                {
                    ActionLibrary.healingAuraEffect(source, center);
                }

                foreach (Actor other in Finder.getUnitsFromChunk(center, 1, 8f))
                {
                    if (other != null && other.isAlive())
                    {
                        ActionLibrary.healingAuraEffect(other, other.current_tile);
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Heal area skipped: " + e.Message);
            }
        }

        public static void SpawnTerrain(WorldTile center)
        {
            if (center == null)
            {
                return;
            }

            try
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

                        tile.setTileType("soil_low");
                    }
                }

                ActionLibrary.tryToGrowTree(null, center);
            }
            catch (Exception e)
            {
                Main.LogWarning("Terrain spawn skipped: " + e.Message);
            }
        }
    }
}
