using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public sealed class ArtifactDef
    {
        public string Id;
        public string DisplayName;
        public string OwnerDeityId;
        public float Health;
        public float Damage;
        public float Defense;
        public ArtifactDef(string id, string displayName, string owner, float health, float damage, float defense)
        {
            Id = id;
            DisplayName = displayName;
            OwnerDeityId = owner;
            Health = health;
            Damage = damage;
            Defense = defense;
        }
        public string TraitId { get { return "artifact_" + Id; } }
    }

    public static class DivineArtifacts
    {
        public static readonly List<ArtifactDef> All = new List<ArtifactDef>
        {
            new ArtifactDef("master_bolt", "Master Bolt", "zeus_olympian", 0f, 150f, 0f),
            new ArtifactDef("mjolnir", "Mjolnir", "thor_asgard", 0f, 100f, 20f),
            new ArtifactDef("gungnir", "Gungnir", "odin_asgard", 0f, 80f, 10f),
            new ArtifactDef("trishula", "Trishula", "shiva_hindu", 0f, 120f, 0f),
            new ArtifactDef("sudarshana_chakra", "Sudarshana Chakra", "vishnu_hindu", 0f, 90f, 10f),
            new ArtifactDef("aegis", "Aegis", "athena_olympian", 1000f, 0f, 80f),
            new ArtifactDef("hades_helm", "Hades' Helm", "hades_olympian", 500f, 20f, 30f),
            new ArtifactDef("poseidon_trident", "Poseidon's Trident", "poseidon_olympian", 0f, 70f, 10f),
            new ArtifactDef("dragon_god_heart", "Dragon God's Heart", "dragon_god", 5000f, 150f, 50f),
            new ArtifactDef("tiamat_scale", "Tiamat's Scale", "tiamat_mesopotamian", 2000f, 50f, 60f),
            new ArtifactDef("black_dragon_void", "Black Dragon's Void", "dragon_king", 0f, 120f, -20f),
            new ArtifactDef("phoenix_feather", "Phoenix Feather", null, 1000f, 0f, 10f),
            new ArtifactDef("excalibur", "Excalibur", null, 0f, 90f, 30f)
        };

        public static void Initialize()
        {
            ArtifactTraits.Register();
            Main.LogInfo("DivineArtifacts initialized. 13 artifacts registered.");
        }

        public static ArtifactDef Get(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase)) return All[i];
            }
            return null;
        }

        public static void DropFor(Actor owner)
        {
            if (owner == null) return;
            DeityDef deity = DivineData.FindForActor(owner);
            string ownerId = deity != null ? deity.DeityId : DragonkinVisual.RankOf(owner);
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].OwnerDeityId != ownerId) continue;
                float dropChance = All[i].Id == "poseidon_trident" ? 0.20f : 0.15f;
                if (UnityEngine.Random.value > dropChance) continue;
                Grant(owner, All[i].Id);
                Main.LogInfo("Artifact dropped: " + All[i].DisplayName + " from " + owner.getName());
                return;
            }
        }

        public static bool Grant(Actor actor, string artifactId)
        {
            ArtifactDef artifact = Get(artifactId);
            if (actor == null || artifact == null) return false;
            try
            {
                actor.addTrait(artifact.TraitId);
                Main.LogInfo("Artifact granted: " + artifact.DisplayName + " to " + actor.getName());
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Artifact grant skipped: " + e.Message);
                return false;
            }
        }
    }
}
