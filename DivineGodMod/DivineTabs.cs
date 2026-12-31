using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Flat tabs per (alignment, mythos), with fallbacks that never drop the
    /// 75 summon buttons. NML has no stable nested-tab API, so this uses the
    /// documented flat tab creator first.
    /// </summary>
    public static class DivineTabs
    {
        private static readonly Dictionary<string, PowersTab> Tabs = new Dictionary<string, PowersTab>();
        private static readonly HashSet<PowersTab> CustomTabs = new HashSet<PowersTab>();
        private static PowersTab _fallbackTab;
        private static bool _fallbackIsCustom;
        private static bool _initialized;

        public static void Initialize(Sprite fallbackIcon)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            try
            {
                for (int i = 0; i < DivineData.All.Count; i++)
                {
                    DeityDef deity = DivineData.All[i];
                    string key = Key(deity.Alignment, deity.Mythos);
                    if (Tabs.ContainsKey(key))
                    {
                        continue;
                    }

                    try
                    {
                        PowersTab tab = TabManager.CreateTab(
                            "divine_" + key,
                            "divine_tab_" + key,
                            "divine_tab_" + key + "_desc",
                            fallbackIcon);
                        if (tab != null)
                        {
                            Tabs[key] = tab;
                            CustomTabs.Add(tab);
                        }
                    }
                    catch (Exception e)
                    {
                        Main.LogWarning("Tab creation failed for " + key + ": " + e.Message);
                    }
                }

                if (Tabs.Count > 0)
                {
                    foreach (KeyValuePair<string, PowersTab> pair in Tabs)
                    {
                        _fallbackTab = pair.Value;
                        _fallbackIsCustom = true;
                        break;
                    }

                    Main.LogInfo("Tab system: flat per (alignment, mythos), " + Tabs.Count + " tabs");
                    return;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Flat tab creation failed: " + e.Message);
            }

            try
            {
                _fallbackTab = TabManager.CreateTab(
                    "DivineGods", "divine_gods_tab", "divine_gods_tab_desc", fallbackIcon);
                _fallbackIsCustom = _fallbackTab != null;
                if (_fallbackTab != null)
                {
                    Main.LogInfo("Tab system: grouped visual (single Divine Gods tab)");
                    return;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Single Divine Gods tab failed: " + e.Message);
            }

            try
            {
                _fallbackTab = PowerButtonCreator.GetTab(PowerTabNames.Other);
                _fallbackIsCustom = false;
                if (_fallbackTab != null)
                {
                    Main.LogInfo("Tab system: fallback to vanilla Powers tab");
                    return;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Vanilla powers tab lookup failed: " + e.Message);
            }

            Main.LogWarning("No powers tab available; buttons skipped");
        }

        public static PowersTab GetTab(DeityDef deity)
        {
            if (deity == null)
            {
                return _fallbackTab;
            }

            PowersTab tab;
            if (Tabs.TryGetValue(Key(deity.Alignment, deity.Mythos), out tab))
            {
                return tab;
            }

            return _fallbackTab;
        }

        public static bool IsCustom(PowersTab tab)
        {
            return tab != null && (CustomTabs.Contains(tab) || (tab == _fallbackTab && _fallbackIsCustom));
        }

        public static string Key(string alignment, string mythos)
        {
            return (alignment + "_" + Slug(mythos)).ToLowerInvariant();
        }

        private static string Slug(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "unknown";
            }

            return value.ToLowerInvariant()
                .Replace(" ", "_")
                .Replace("/", "_")
                .Replace("-", "_")
                .Replace("'", "");
        }
    }
}
