using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Artifact creation/use is exposed as helper API, not extra
    /// buttons, so the 176-button layout stays intact.</summary>
    public static class ArtifactPowers
    {
        public static readonly List<string> PowerIds = new List<string>();

        public static void Initialize()
        {
            PowerIds.Clear();
            for (int i = 0; i < DivineArtifacts.All.Count; i++)
            {
                PowerIds.Add("create_" + DivineArtifacts.All[i].Id);
                PowerIds.Add("use_artifact_" + DivineArtifacts.All[i].Id);
            }
            Main.LogInfo("Artifact powers prepared: " + PowerIds.Count + " helper powers");
        }

        public static bool Create(string artifactId, Actor target)
        {
            return DivineArtifacts.Grant(target, artifactId);
        }
    }
}
