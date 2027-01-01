using System;
using System.Reflection;

namespace DivineGodMod
{
    /// <summary>
    /// Single spawn path for every deity. The actor is a normal WorldBox unit,
    /// so vanilla movement, combat, reproduction, and kingdom AI still apply.
    /// </summary>
    public static class DivineSummoner
    {
        public static Actor Summon(string deityId, WorldTile targetTile)
        {
            DeityDef deity = DivineData.Get(deityId);
            if (deity == null)
            {
                Main.LogWarning("Unknown deity id: " + deityId);
                return null;
            }

            if (targetTile == null)
            {
                Main.LogWarning("Summon " + deityId + " skipped: no target tile");
                return null;
            }

            WorldTile spawnTile = FindLandTile(targetTile);
            try
            {
                DivineKingdomManager.EnsureKingdom(deity.KingdomId, deity.DeityId, spawnTile);
            }
            catch (Exception e)
            {
                Main.LogWarning("Kingdom ensure skipped for " + deityId + ": " + e.Message);
            }

            string spawnSpecies = DivineForms.SpeciesFor(deity);
            Actor actor = TrySpawn(spawnSpecies, spawnTile);
            bool usedFallback = false;
            bool traitsOk = actor != null && AddTrait(actor, DivineData.CoreTraitId, deityId);

            if (actor != null && !traitsOk)
            {
                Main.LogWarning("Species " + spawnSpecies + " did not accept divine traits, fallback to human with scale " + deity.Scale);
                try
                {
                    actor.dieAndDestroy(AttackType.Other);
                }
                catch (Exception e)
                {
                    Main.LogWarning("Could not remove failed " + spawnSpecies + " spawn: " + e.Message);
                }

                actor = null;
            }

            if (actor == null || !traitsOk)
            {
                string fallbackSpecies = deity.DeityId == DivineData.TiamatId ? "dragon" : "human";
                if (actor == null || spawnSpecies != fallbackSpecies)
                {
                    Main.LogWarning("Species " + spawnSpecies + " unsupported, fallback to " + fallbackSpecies + " with scale " + deity.Scale);
                }

                actor = TrySpawn(fallbackSpecies, spawnTile);
                usedFallback = true;
                traitsOk = actor != null && AddTrait(actor, DivineData.CoreTraitId, deityId);
            }

            if (actor == null)
            {
                Main.LogError("Spawn returned null for " + deityId);
                return null;
            }

            ApplyScale(actor, deity.Scale * DivineVisuals.RankScale(deity.GodRank), deityId);

            for (int i = 0; i < deity.TraitIds.Count; i++)
            {
                AddTrait(actor, deity.TraitIds[i], deityId);
            }

            if (!string.IsNullOrEmpty(deity.VisualFormTrait) && (!deity.VisualFormOnlyOnFallback || usedFallback))
            {
                AddTrait(actor, deity.VisualFormTrait, deityId);
            }

            try
            {
                DivineAttributes.SetAttributes(actor, deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Attribute setup skipped for " + deityId + ": " + e.Message);
            }

            CombatGodsBridge.Apply(actor, deity);

            try
            {
                DivineCombat.OnSummon(actor, deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine combat setup skipped for " + deityId + ": " + e.Message);
            }

            try
            {
                GodHierarchyManager.OnSummon(actor, deity);
                if (deity.DeityId == "zeus_olympian")
                {
                    ZeusVisual.ApplySummon(actor);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine hierarchy setup skipped for " + deityId + ": " + e.Message);
            }

            try
            {
                DivineKingdomManager.JoinKingdom(actor, deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Kingdom join skipped for " + deityId + ": " + e.Message);
            }

            SetGender(actor, deity.Gender, deityId);

            try
            {
                DivineLooks.Apply(actor, deity);
                DivineOverlay.Attach(actor, deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine look skipped for " + deityId + ": " + e.Message);
            }

            try
            {
                actor.setName(deity.DisplayName, false);
                Main.LogInfo("Summoned " + deityId + " at (" + spawnTile.pos.x + ", " + spawnTile.pos.y
                    + ") actor id=" + actor.id);
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to name " + deityId + ": " + e.Message);
            }

            try
            {
                if (deity.DeityId == DivineData.TiamatId)
                {
                    TiamatManager.Register(actor);
                    TiamatManager.OnTiamatSummoned(new UnityEngine.Vector2(spawnTile.pos.x, spawnTile.pos.y));
                }
                if (deity.DeityId == "zeus_olympian")
                {
                    DragonkinSuzerain.OnZeusSummoned();
                }
                if (deity.DeityId == "poseidon_olympian")
                {
                    DivineArtifacts.Grant(actor, "poseidon_trident");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon side effects skipped for " + deityId + ": " + e.Message);
            }

            try
            {
                DivineKingdomManager.EnforceAlignmentHostility();
            }
            catch (Exception e)
            {
                Main.LogWarning("Hostility enforcement skipped for " + deityId + ": " + e.Message);
            }

            string actualSpecies = actor.asset != null ? actor.asset.id : "unknown";
            try
            {
                DivineVisuals.Summon(deity, spawnTile, actor);
                DivineEventManager.OnDeitySummoned(deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon visuals skipped for " + deityId + ": " + e.Message);
            }

            Main.LogInfo("Summoned " + deity.DeityId + " as species=" + actualSpecies
                + ", scale=" + deity.Scale + ", gender=" + deity.Gender
                + " at (" + spawnTile.pos.x + ", " + spawnTile.pos.y + ") actor id=" + actor.id);
            Main.LogDebug("Spawn detail: deity=" + deity.DeityId + " traits=" + deity.TraitIds.Count
                + " healthBonus=" + deity.HealthBonus + " damageBonus=" + deity.DamageBonus
                + " fallback=" + usedFallback);

            return actor;
        }

        private static Actor TrySpawn(string speciesId, WorldTile tile)
        {
            try
            {
                return World.world.units.spawnNewUnit(
                    speciesId, tile, true, true, 6f, null, true, true);
            }
            catch (Exception e)
            {
                Main.LogWarning("spawnNewUnit failed for " + speciesId + ": " + e.Message);
                return null;
            }
        }

        private static void ApplyScale(Actor actor, float scale, string deityId)
        {
            if (actor == null || scale <= 0f)
            {
                return;
            }

            try
            {
                actor.setActorScale(scale);
                FieldInfo target = typeof(Actor).GetField(
                    "target_scale", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (target != null)
                {
                    target.SetValue(actor, scale);
                }

                Main.LogInfo("Applied scale=" + scale + " for " + deityId);
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to scale " + deityId + ": " + e.Message);
            }
        }

        private static bool AddTrait(Actor actor, string traitId, string deityId)
        {
            try
            {
                return actor.addTrait(traitId);
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to add trait " + traitId + " to " + deityId + ": " + e.Message);
                return false;
            }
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

        private static void SetGender(Actor actor, string gender, string deityId)
        {
            if (actor == null || string.IsNullOrEmpty(gender))
            {
                return;
            }

            string enumName = gender == "female" ? "Female" : "Male";
            try
            {
                // Verified vanilla layout: Actor.data is internal, ActorData.sex is ActorSex.
                FieldInfo dataField = typeof(Actor).GetField(
                    "data", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (dataField != null)
                {
                    object data = dataField.GetValue(actor);
                    if (data != null)
                    {
                        PropertyInfo sexProperty = data.GetType().GetProperty(
                            "sex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (sexProperty != null && sexProperty.CanWrite)
                        {
                            object value = sexProperty.PropertyType.IsEnum
                                ? Enum.Parse(sexProperty.PropertyType, enumName, true)
                                : (object)(gender == "female" ? 1 : 0);
                            sexProperty.SetValue(data, value, null);
                            Main.LogInfo("Set gender=" + gender + " for " + deityId + " via ActorData.sex");
                            return;
                        }
                    }
                }

                FieldInfo sexField = typeof(Actor).GetField(
                    "sex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (sexField != null)
                {
                    object value = sexField.FieldType.IsEnum
                        ? Enum.Parse(sexField.FieldType, enumName, true)
                        : (object)(gender == "female" ? 1 : 0);
                    sexField.SetValue(actor, value);
                    Main.LogInfo("Set gender=" + gender + " for " + deityId + " via field 'sex'");
                    return;
                }

                MethodInfo setGender = typeof(Actor).GetMethod(
                    "setGender", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (setGender != null)
                {
                    setGender.Invoke(actor, new object[] { gender });
                    Main.LogInfo("Set gender=" + gender + " for " + deityId + " via method 'setGender'");
                    return;
                }

                Main.LogWarning("Could not set gender=" + gender + " for " + deityId + " — no known API found.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to set gender for " + deityId + ": " + e.Message);
            }
        }
    }
}
