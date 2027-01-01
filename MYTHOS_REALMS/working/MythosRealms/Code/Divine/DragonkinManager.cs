using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Dragonkin are the dragon race's own people. Every dragon-race unit gets
    /// the Dragonkin core trait, and the trait lets the unit change its body
    /// into another WorldBox species while its logical race stays dragon.
    /// </summary>
    public static class DragonkinManager
    {
        public const string TraitId = "dragonkin_core";
        public const string HybridTraitId = "dragonkin_hybrid";
        public const string LineageTraitId = "dragonkin_tiamat_lineage";
        public const string BaseSpeciesId = "dragonkin";
        public const string HybridSpeciesId = "dragonkin_hybrid";

        private const double ShiftCooldown = 45.0;
        private static readonly Dictionary<long, double> LastShift = new Dictionary<long, double>();

        public static void SetNeutralDiplomacy()
        {
            Main.LogInfo("Dragonkin diplomacy: neutral to all, allied to good races and good gods; vassal of Olympus");
        }

        public static void Reset()
        {
            LastShift.Clear();
        }

        public static void Initialize()
        {
            try
            {
                if (AssetManager.actor_library == null)
                {
                    Main.LogWarning("Dragonkin initialization skipped: actor library unavailable");
                    return;
                }

                ActorAsset dragon = AssetManager.actor_library.get("dragon");
                if (dragon != null)
                {
                    AddTrait(dragon, TraitId);
                    AddTrait(dragon, LineageTraitId);
                }
                AdoptDragonAssets();

                EnsureSpecies(BaseSpeciesId, "dragon");
                EnsureSpecies(HybridSpeciesId, ReptileSourceId());
                EnsureSpecies(FormId("human"), "human");
                EnsureSpecies(FormId("elf"), "elf");
                EnsureSpecies(FormId("orc"), "orc");
                EnsureSpecies(FormId("dwarf"), "dwarf");
                EnsureSpecies(FormId("snake"), "snake");
                AdoptExistingDragons();

                Main.LogInfo("Dragonkin race ready: dragons are immortal, highly intelligent shapeshifters");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin initialization skipped: " + e.Message);
            }
        }

        public static bool Tick(BaseSimObject target, WorldTile tile)
        {
            try
            {
                Actor actor = target as Actor;
                if (actor == null || !actor.isAlive() || !actor.hasTrait(TraitId))
                {
                    return false;
                }

                // Tiamat has her own terrain-driven transformation cycle.
                if (actor.hasTrait(DivineData.TiamatTraitId))
                {
                    return false;
                }

                string elementId = DragonkinVisual.ElementOf(actor);
                if (!string.IsNullOrEmpty(elementId))
                {
                    Color aura = DragonkinVisual.GetAuraColor(elementId);
                    DragonkinClan.Assign(actor);
                    DragonkinClanDef clan = DragonkinClan.Of(actor);
                    if (clan != null)
                    {
                        aura = Color.Lerp(aura, clan.Tint(), 0.25f);
                    }
                    string rank = DragonkinVisual.RankOf(actor);
                    if (rank == DragonkinRanks.God)
                    {
                        aura = Color.Lerp(aura, Color.white, 0.45f);
                    }
                    else if (rank == DragonkinRanks.King)
                    {
                        aura = Color.Lerp(aura, Color.white, 0.2f);
                    }
                    DivineScreenEffects.AuraPulse(actor, aura);
                }

                WorldTile current = actor.current_tile != null ? actor.current_tile : tile;
                if (current == null || World.world == null)
                {
                    return false;
                }

                double now = World.world.getCurWorldTime();
                double last;
                if (LastShift.TryGetValue(actor.id, out last) && now - last < ShiftCooldown)
                {
                    return false;
                }
                LastShift[actor.id] = now;

                string source = ChooseForm(actor, current);
                if (string.IsNullOrEmpty(source))
                {
                    return false;
                }

                string formId = FormId(source);
                if (actor.asset != null && actor.asset.id == formId)
                {
                    return false;
                }

                return ShiftTo(actor, source);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin shift skipped: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Changes the actor's body to a Dragonkin form cloned from sourceId.
        /// The clone always keeps race = dragon, so the unit remains Dragonkin.
        /// </summary>
        public static bool ShiftTo(Actor actor, string sourceId)
        {
            if (actor == null || string.IsNullOrEmpty(sourceId))
            {
                return false;
            }

            try
            {
                string formId = FormId(sourceId);
                ActorAsset form = EnsureSpecies(formId, sourceId);
                if (form == null)
                {
                    return false;
                }

                actor.setAsset(form);
                actor.addTrait(TraitId);
                actor.addTrait(LineageTraitId);
                float formScale = ScaleForForm(sourceId, DragonkinVisual.RankOf(actor));
                try
                {
                    actor.setActorScale(formScale);
                }
                catch (Exception scaleError)
                {
                    Main.LogWarning("Dragonkin form scale skipped: " + scaleError.Message);
                }
                try
                {
                    string rankId = DragonkinVisual.RankOf(actor);
                    if (!string.IsNullOrEmpty(rankId))
                    {
                        DivineLooks.ApplyDragonkin(actor, rankId);
                    }
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin shifted look skipped: " + e.Message);
                }
                TransformFx(actor);
                Main.LogInfo("Dragonkin shifted: " + actor.getName() + " -> " + formId
                    + " (scale=" + formScale + ", source=" + sourceId + ", race=dragon)");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin shift to " + sourceId + " failed: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Tiamat's true dragon form uses the native dragon asset instead of
        /// the humanoid dragonkin base, so she keeps her dragon silhouette.
        /// </summary>
        public static bool ShiftToDragon(Actor actor)
        {
            if (actor == null || AssetManager.actor_library == null)
            {
                return false;
            }

            try
            {
                ActorAsset dragon = AssetManager.actor_library.get("dragon");
                if (dragon == null)
                {
                    return false;
                }

                actor.setAsset(dragon);
                actor.addTrait(TraitId);
                actor.addTrait(LineageTraitId);
                float dragonScale = ScaleForForm("dragon", DragonkinVisual.RankOf(actor));
                try
                {
                    actor.setActorScale(dragonScale);
                }
                catch (Exception scaleError)
                {
                    Main.LogWarning("Dragonkin dragon scale skipped: " + scaleError.Message);
                }
                try
                {
                    string rankId = DragonkinVisual.RankOf(actor);
                    if (!string.IsNullOrEmpty(rankId))
                    {
                        DivineLooks.ApplyDragonkin(actor, rankId);
                    }
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragon shift look skipped: " + e.Message);
                }
                TransformFx(actor);
                Main.LogInfo("Dragonkin shifted: " + actor.getName() + " -> dragon (scale=" + dragonScale + ", native body)");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin shift to native dragon failed: " + e.Message);
                return false;
            }
        }

        private static void TransformFx(Actor actor)
        {
            try
            {
                DragonkinAnimations.TriggerEvolve(actor);
                if (actor != null && actor.current_tile != null)
                {
                    string element = DragonkinVisual.ElementOf(actor);
                    DivineVisuals.DragonkinHit(new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y),
                        DragonkinVisual.GetBreathColor(element));
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon transform visual skipped: " + e.Message);
            }
        }

        public static float ScaleForForm(string sourceId, string rankId)
        {
            string form = (sourceId ?? string.Empty).ToLowerInvariant();
            if (form == "human" || form == "elf" || form == "dwarf" || form == "orc"
                || form == "snake" || form == HybridSpeciesId || form == "dragonkin_hybrid")
            {
                return 1f;
            }
            if (form == "demon")
            {
                return 1.2f;
            }
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            return rank != null ? rank.Scale : 1f;
        }

        public static float ScaleForCurrentForm(Actor actor, string rankId)
        {
            if (actor == null || actor.asset == null)
            {
                return ScaleForForm("dragon", rankId);
            }
            string id = actor.asset.id;
            if (id == FormId("human") || id == FormId("elf") || id == FormId("orc")
                || id == FormId("dwarf") || id == FormId("snake") || id == HybridSpeciesId)
            {
                return 1f;
            }
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            return rank != null ? rank.Scale : 1f;
        }

        public static string FormId(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId) || sourceId == "dragon")
            {
                return BaseSpeciesId;
            }
            if (sourceId == BaseSpeciesId || sourceId == HybridSpeciesId
                || sourceId.StartsWith("dragonkin_", StringComparison.Ordinal))
            {
                return sourceId;
            }

            if (sourceId.StartsWith("unit_", StringComparison.Ordinal))
            {
                sourceId = sourceId.Substring(5);
            }
            if (sourceId == "human")
            {
                return "dragonkin_human";
            }

            string clean = sourceId.Replace(".", "_").Replace("/", "_").Replace(" ", "_");
            return "dragonkin_" + clean;
        }

        public static bool IsDragonkin(Actor actor)
        {
            return actor != null
                && (actor.hasTrait(TraitId) || actor.hasTrait(DragonkinTraits.RaceTraitId));
        }

        public static bool IsHumanForm(Actor actor)
        {
            if (actor == null || actor.asset == null)
            {
                return false;
            }
            return actor.asset.id == FormId("human")
                || actor.asset.id == HybridSpeciesId;
        }

        private static void AdoptDragonAssets()
        {
            if (AssetManager.actor_library == null || AssetManager.actor_library.list == null)
            {
                return;
            }

            for (int i = 0; i < AssetManager.actor_library.list.Count; i++)
            {
                ActorAsset asset = AssetManager.actor_library.list[i];
                if (asset == null)
                {
                    continue;
                }
                if (IsDragonAsset(asset))
                {
                    AddTrait(asset, TraitId);
                    AddTrait(asset, LineageTraitId);
                }
            }
        }

        private static void AdoptExistingDragons()
        {
            if (World.world == null || World.world.units == null)
            {
                return;
            }

            foreach (Actor actor in World.world.units)
            {
                if (actor == null || !actor.isAlive() || actor.asset == null)
                {
                    continue;
                }
                if (IsDragonAsset(actor.asset))
                {
                    actor.addTrait(TraitId);
                    actor.addTrait(LineageTraitId);
                }
            }
        }

        private static string ChooseForm(Actor actor, WorldTile tile)
        {
            float max = actor.getMaxHealth();
            if (max > 0f && actor.getHealth() / max <= 0.35f)
            {
                return "dragon";
            }
            if (max > 0f && actor.getHealth() / max <= 0.70f)
            {
                return HybridSpeciesId;
            }

            if (tile.Type == null)
            {
                return "dragon";
            }

            if (tile.Type.liquid)
            {
                return "snake";
            }

            if (tile.Type.mountains || tile.Type.rocks)
            {
                return "dwarf";
            }

            if (tile.zone != null && tile.zone.city != null)
            {
                if (Randy.randomChance(0.35f))
                {
                    return HybridSpeciesId;
                }
                return Pick("human", "elf", "orc", "dwarf");
            }

            if (tile.Type.grass)
            {
                return Randy.randomChance(0.25f) ? HybridSpeciesId : Pick("human", "elf");
            }

            return "dragon";
        }

        private static string Pick(params string[] ids)
        {
            if (ids == null || ids.Length == 0)
            {
                return "human";
            }
            int index = Randy.randomInt(0, ids.Length);
            if (index < 0 || index >= ids.Length)
            {
                index = 0;
            }
            return ids[index];
        }

        private static string ReptileSourceId()
        {
            if (AssetManager.actor_library.get("reptiloid") != null)
            {
                return "reptiloid";
            }
            if (AssetManager.actor_library.get("snake") != null)
            {
                return "snake";
            }
            return "human";
        }

        private static ActorAsset EnsureSpecies(string formId, string sourceId)
        {
            if (string.IsNullOrEmpty(formId) || string.IsNullOrEmpty(sourceId))
            {
                return null;
            }

            ActorAsset existing = AssetManager.actor_library.get(formId);
            if (existing != null)
            {
                Configure(existing, formId);
                return existing;
            }

            string resolvedSource = ResolveSpeciesId(sourceId);
            ActorAsset source = AssetManager.actor_library.get(resolvedSource);
            if (source == null)
            {
                Main.LogWarning("Dragonkin source species missing: " + sourceId);
                return null;
            }

            ActorAsset form;
            try
            {
                form = AssetManager.actor_library.clone(formId, resolvedSource);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin clone failed for " + sourceId + ": " + e.Message);
                return null;
            }
            if (form == null)
            {
                Main.LogWarning("Dragonkin clone returned null: " + sourceId + " -> " + formId);
                return null;
            }

            form.id = formId;
            Configure(form, formId);
            if (AssetManager.actor_library.get(formId) == null)
            {
                AssetManager.actor_library.add(form);
            }
            return form;
        }

        private static string ResolveSpeciesId(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId))
            {
                return speciesId;
            }
            if (AssetManager.actor_library.get(speciesId) != null)
            {
                return speciesId;
            }

            string prefixed = speciesId.StartsWith("unit_", StringComparison.Ordinal)
                ? speciesId.Substring(5)
                : "unit_" + speciesId;
            if (AssetManager.actor_library.get(prefixed) != null)
            {
                return prefixed;
            }
            return speciesId;
        }

        private static void Configure(ActorAsset form, string formId)
        {
            SetRace(form, "dragon");
            form.name_locale = formId == HybridSpeciesId ? HybridSpeciesId : BaseSpeciesId;
            AddTrait(form, TraitId);
            AddTrait(form, LineageTraitId);
            if (formId == HybridSpeciesId)
            {
                AddTrait(form, HybridTraitId);
            }
        }

        /// <summary>
        /// WorldBox 0.51.2 removed ActorAsset.race in favour of taxonomy. Keep
        /// compatibility with older games through reflection, and fall back to
        /// the species id when the member does not exist.
        /// </summary>
        private static bool IsDragonAsset(ActorAsset asset)
        {
            if (asset == null || string.IsNullOrEmpty(asset.id)) return false;
            if (asset.id == "dragon" || asset.id.StartsWith("dragonkin", StringComparison.Ordinal))
            {
                return true;
            }
            object race = ReadMember(asset, "race");
            return race is string && string.Equals((string)race, "dragon", StringComparison.OrdinalIgnoreCase);
        }

        private static bool _raceUnavailableLogged;

        private static void SetRace(ActorAsset asset, string race)
        {
            if (asset == null) return;
            Type type = asset.GetType();
            FieldInfo field = type.GetField("race", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(string))
            {
                field.SetValue(asset, race);
                return;
            }
            PropertyInfo property = type.GetProperty("race", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (property != null && property.CanWrite && property.PropertyType == typeof(string))
            {
                property.SetValue(asset, race, null);
                return;
            }
            object taxonomicSpecies = ReadMember(asset, "name_taxonomic_species");
            if (taxonomicSpecies is string && string.IsNullOrEmpty((string)taxonomicSpecies))
            {
                FieldInfo taxonomyField = type.GetField("name_taxonomic_species", BindingFlags.Public | BindingFlags.Instance);
                if (taxonomyField != null && taxonomyField.FieldType == typeof(string))
                {
                    taxonomyField.SetValue(asset, race);
                }
            }
            if (!_raceUnavailableLogged)
            {
                _raceUnavailableLogged = true;
                Main.LogInfo("ActorAsset.race is unavailable; dragonkin forms keep their cloned taxonomy");
            }
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null) return null;
            Type type = instance.GetType();
            FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) return field.GetValue(instance);
            PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return property != null ? property.GetValue(instance, null) : null;
        }

        private static void AddTrait(ActorAsset asset, string traitId)
        {
            if (asset.traits == null)
            {
                asset.traits = new List<string>();
            }
            if (!asset.traits.Contains(traitId))
            {
                asset.traits.Add(traitId);
            }
        }
    }
}