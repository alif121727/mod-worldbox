using System;
using System.IO;
using UnityEngine;

namespace DivineGodMod
{
    [Serializable]
    public sealed class DivineConfigData
    {
        public bool enable_evolution = true;
        public bool enable_dragonkin_names = true;
        public bool enable_visuals = true;
        public bool enable_persistence = true;
        public bool debug_mode = false;
        public int performance_budget_ms = 50;
        public int visual_lod_distance = 30;
        public string visual_level = "medium";
    }

    /// <summary>Loads the optional config.json from the mod folder, then from
    /// the persistent data folder. Missing fields keep their defaults.</summary>
    public static class DivineConfig
    {
        public static readonly DivineConfigData Data = new DivineConfigData();
        public static string LoadedFrom;

        public static void Load()
        {
            try
            {
                string assemblyDir = Path.GetDirectoryName(typeof(Main).Assembly.Location);
                string[] candidates =
                {
                    Path.Combine(assemblyDir ?? "", "config.json"),
                    Path.Combine(Application.streamingAssetsPath, "Mods/MYTHOS_REALMS/config.json"),
                    Path.Combine(Application.streamingAssetsPath, "Mods/MythosRealms/config.json"),
                    Path.Combine(Application.dataPath, "../Mods/MYTHOS_REALMS/config.json"),
                    Path.Combine(Application.dataPath, "../Mods/MythosRealms/config.json"),
                    Path.Combine(Application.persistentDataPath, "divine_god_mod_config.json")
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (string.IsNullOrEmpty(candidates[i]) || !File.Exists(candidates[i])) continue;
                    string json = File.ReadAllText(candidates[i]);
                    DivineConfigData loaded = JsonUtility.FromJson<DivineConfigData>(json);
                    if (loaded == null) continue;
                    Copy(loaded, Data);
                    LoadedFrom = candidates[i];
                    break;
                }
                Apply();
                Main.LogInfo("Config loaded: " + (LoadedFrom ?? "defaults")
                    + " (evolution=" + Data.enable_evolution
                    + ", names=" + Data.enable_dragonkin_names
                    + ", visuals=" + Data.enable_visuals
                    + ", persistence=" + Data.enable_persistence
                    + ", visual_level=" + Data.visual_level + ")");
            }
            catch (Exception e)
            {
                Main.LogWarning("Config load skipped: " + e.Message);
            }
        }

        public static void Apply()
        {
            DragonkinEvolution.Enabled = Data.enable_evolution;
            DragonkinNames.Enabled = Data.enable_dragonkin_names;
            DivinePersistence.Enabled = Data.enable_persistence;
            Main.DebugMode = Data.debug_mode;
            DivinePerformance.BudgetMs = Math.Max(5, Data.performance_budget_ms);
            DivinePerformance.LodDistance = Math.Max(8, Data.visual_lod_distance);
            DivinePerformance.VisualLevel = string.IsNullOrEmpty(Data.visual_level)
                ? "medium" : Data.visual_level.ToLowerInvariant();
            if (!Data.enable_visuals)
            {
                DivinePerformance.VisualLevel = "low";
            }
        }

        private static void Copy(DivineConfigData from, DivineConfigData to)
        {
            to.enable_evolution = from.enable_evolution;
            to.enable_dragonkin_names = from.enable_dragonkin_names;
            to.enable_visuals = from.enable_visuals;
            to.enable_persistence = from.enable_persistence;
            to.debug_mode = from.debug_mode;
            to.performance_budget_ms = from.performance_budget_ms;
            to.visual_lod_distance = from.visual_lod_distance;
            to.visual_level = from.visual_level;
        }
    }
}
