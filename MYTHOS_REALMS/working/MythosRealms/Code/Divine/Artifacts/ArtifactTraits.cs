using System;

namespace DivineGodMod
{
    public static class ArtifactTraits
    {
        public static void Register()
        {
            for (int i = 0; i < DivineArtifacts.All.Count; i++)
            {
                ArtifactDef artifact = DivineArtifacts.All[i];
                try
                {
                    if (AssetManager.traits.get(artifact.TraitId) != null) continue;
                    ActorTrait trait = new ActorTrait();
                    trait.id = artifact.TraitId;
                    trait.name = artifact.DisplayName;
                    trait.type = TraitType.Positive;
                    trait.base_stats["health"] = artifact.Health;
                    trait.base_stats["damage"] = artifact.Damage;
                    trait.base_stats["armor"] = artifact.Defense;
                    trait.can_be_given = true;
                    AssetManager.traits.add(trait);
                    Main.LogInfo("Registered trait: " + artifact.TraitId);
                }
                catch (Exception e)
                {
                    Main.LogWarning("Artifact trait " + artifact.Id + " skipped: " + e.Message);
                }
            }
        }
    }
}
