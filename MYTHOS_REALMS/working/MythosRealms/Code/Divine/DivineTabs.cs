using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Builds three clearly separated tabs: good, evil, and neutral. Buttons
    /// are grouped by divine rank inside each tab so power levels are visible
    /// without a wall of pantheon labels.
    /// </summary>
    public static class DivineTabs
    {
        private const string GoodKey = "good_default";
        private const string EvilKey = "evil_default";
        private const string NeutralKey = "neutral_default";
        private const string DefaultGroup = "Default";

        private static readonly string[] RankGroups =
        {
            "Supreme God", "Elder God", "Greater God", "Lesser God", "Demigod"
        };

        private static readonly string[] AlignmentOrder = { "good", "evil", "neutral" };

        public static readonly string[] MythosOrder =
        {
            "Greek", "Norse", "Egyptian", "Japanese", "Chinese", "Hindu",
            "Cthulhu/Lovecraft", "Middle-earth", "Warhammer", "Warhammer 40k",
            "Roman", "Slavic", "Aztec", "Mesopotamian", "Chinese Fiction",
            "Vodou", "Star Wars", "Celtic", "Persian"
        };

        private enum TabMode
        {
            Grouped,
            Flat,
            Vanilla
        }

        private static readonly Dictionary<string, PowersTab> Tabs = new Dictionary<string, PowersTab>();
        private static readonly HashSet<PowersTab> CustomTabs = new HashSet<PowersTab>();
        private static PowersTab _goodTab;
        private static PowersTab _evilTab;
        private static PowersTab _neutralTab;
        private static PowersTab _fallbackTab;
        private static TabMode _mode;
        private static bool _groupedLayout;
        private static bool _initialized;

        public static void Initialize(Sprite fallbackIcon)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            if (TryGroupedVisualTabs(fallbackIcon))
            {
                return;
            }

            if (TryFlatTabs(fallbackIcon))
            {
                return;
            }

            FallbackToVanillaTab();
        }

        private static bool TryGroupedVisualTabs(Sprite icon)
        {
            try
            {
                List<string> goodGroups = GroupsFor("good");
                List<string> evilGroups = GroupsFor("evil");
                List<string> neutralGroups = GroupsFor("neutral");
                if (goodGroups.Count == 0 || evilGroups.Count == 0)
                {
                    return false;
                }

                PowersTab good = TabManager.CreateTab(
                    "divine_good", "divine_good_tab", "divine_good_tab_desc", icon);
                PowersTab evil = TabManager.CreateTab(
                    "divine_evil", "divine_evil_tab", "divine_evil_tab_desc", icon);
                PowersTab neutral = neutralGroups.Count > 0
                    ? TabManager.CreateTab("divine_neutral", "divine_neutral_tab", "divine_neutral_tab_desc", icon)
                    : null;
                if (good == null || evil == null)
                {
                    Main.LogWarning("Divine tabs could not be created");
                    return false;
                }

                _goodTab = good;
                _evilTab = evil;
                _neutralTab = neutral;
                Tabs[GoodKey] = good;
                Tabs[EvilKey] = evil;
                if (neutral != null)
                {
                    Tabs[NeutralKey] = neutral;
                }
                CustomTabs.Add(good);
                CustomTabs.Add(evil);
                if (neutral != null)
                {
                    CustomTabs.Add(neutral);
                }
                _fallbackTab = good;

                bool goodLayout = ApplyGroups(good, goodGroups);
                bool evilLayout = ApplyGroups(evil, evilGroups);
                bool neutralLayout = neutral == null || ApplyGroups(neutral, neutralGroups);
                _groupedLayout = goodLayout && evilLayout && neutralLayout;
                _mode = _groupedLayout ? TabMode.Grouped : TabMode.Flat;
                Main.LogInfo("Tab system: " + (_groupedLayout ? "good/evil/neutral rank groups" : "alignment tabs without rank groups"));
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine tab creation failed: " + e.Message);
                return false;
            }
        }

        private static bool ApplyGroups(PowersTab tab, List<string> groups)
        {
            try
            {
                tab.SetLayout(groups);
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("SetLayout failed for " + tab.name + ": " + e.Message);
                return false;
            }
        }

        private static bool TryFlatTabs(Sprite icon)
        {
            try
            {
                PowersTab good = TabManager.CreateTab(
                    "divine_good", "divine_good_tab", "divine_good_tab_desc", icon);
                PowersTab evil = TabManager.CreateTab(
                    "divine_evil", "divine_evil_tab", "divine_evil_tab_desc", icon);
                PowersTab neutral = TabManager.CreateTab(
                    "divine_neutral", "divine_neutral_tab", "divine_neutral_tab_desc", icon);
                if (good == null || evil == null || neutral == null)
                {
                    return false;
                }

                _goodTab = good;
                _evilTab = evil;
                _neutralTab = neutral;
                Tabs[GoodKey] = good;
                Tabs[EvilKey] = evil;
                Tabs[NeutralKey] = neutral;
                CustomTabs.Add(good);
                CustomTabs.Add(evil);
                CustomTabs.Add(neutral);
                _fallbackTab = good;

                List<string> single = new List<string> { DefaultGroup };
                _groupedLayout = ApplyGroups(good, single) && ApplyGroups(evil, single) && ApplyGroups(neutral, single);
                _mode = TabMode.Flat;
                Main.LogInfo("Tab system: flat good/evil/neutral tabs");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Flat divine tabs failed: " + e.Message);
                return false;
            }
        }

        private static void FallbackToVanillaTab()
        {
            try
            {
                _fallbackTab = PowerButtonCreator.GetTab(PowerTabNames.Other);
                _mode = TabMode.Vanilla;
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

            return GetTab(deity.Alignment + "_default", deity.Alignment, deity.Mythos);
        }

        public static PowersTab GetTab(string key)
        {
            PowersTab tab;
            if (!string.IsNullOrEmpty(key) && Tabs.TryGetValue(key, out tab))
            {
                return tab;
            }

            return null;
        }

        private static PowersTab GetTab(string key, string alignment, string mythos)
        {
            if (_mode == TabMode.Grouped)
            {
                if (alignment == "good") return _goodTab;
                if (alignment == "evil") return _evilTab;
                if (alignment == "neutral") return _neutralTab;
                return _fallbackTab;
            }

            PowersTab tab;
            if (Tabs.TryGetValue(key, out tab))
            {
                return tab;
            }

            if (Tabs.TryGetValue(Key(alignment, mythos), out tab))
            {
                return tab;
            }

            return _fallbackTab;
        }

        public static string GetGroup(DeityDef deity)
        {
            if (deity == null)
            {
                return DefaultGroup;
            }

            if (_groupedLayout)
            {
                return _mode == TabMode.Grouped
                    ? DivineCombat.RankName(DivineCombat.RankOf(deity))
                    : DefaultGroup;
            }

            return DefaultGroup;
        }

        public static bool IsCustom(PowersTab tab)
        {
            return tab != null && CustomTabs.Contains(tab);
        }

        public static bool UsingGroupedLayout
        {
            get { return _groupedLayout; }
        }

        public static List<DeityDef> SortedDeities()
        {
            List<DeityDef> result = new List<DeityDef>(DivineData.All);
            result.Sort(delegate(DeityDef a, DeityDef b)
            {
                int aa = AlignmentIndex(a.Alignment);
                int ba = AlignmentIndex(b.Alignment);
                if (aa != ba)
                {
                    return aa.CompareTo(ba);
                }

                int ar = (int)DivineCombat.RankOf(a);
                int br = (int)DivineCombat.RankOf(b);
                if (ar != br)
                {
                    return br.CompareTo(ar);
                }

                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.Ordinal);
            });
            return result;
        }

        public static void UpdateLayouts()
        {
            HashSet<PowersTab> seen = new HashSet<PowersTab>();
            foreach (KeyValuePair<string, PowersTab> pair in Tabs)
            {
                if (pair.Value != null && seen.Add(pair.Value))
                {
                    UpdateLayout(pair.Value);
                }
            }
        }

        private static void UpdateLayout(PowersTab tab)
        {
            if (tab == null)
            {
                return;
            }

            try
            {
                tab.UpdateLayout();
            }
            catch (Exception e)
            {
                Main.LogWarning("Tab layout update failed for " + tab.name + ": " + e.Message);
            }
        }

        public static string Key(string alignment, string mythos)
        {
            return (alignment + "_" + Slug(mythos)).ToLowerInvariant();
        }

        public static int MythosIndex(string mythos)
        {
            for (int i = 0; i < MythosOrder.Length; i++)
            {
                if (string.Equals(MythosOrder[i], mythos, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return MythosOrder.Length;
        }

        private static int AlignmentIndex(string alignment)
        {
            for (int i = 0; i < AlignmentOrder.Length; i++)
            {
                if (string.Equals(AlignmentOrder[i], alignment, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return AlignmentOrder.Length;
        }

        private static List<string> GroupsFor(string alignment)
        {
            List<string> groups = new List<string>();
            for (int i = 0; i < RankGroups.Length; i++)
            {
                for (int j = 0; j < DivineData.All.Count; j++)
                {
                    DeityDef deity = DivineData.All[j];
                    if (string.Equals(deity.Alignment, alignment, StringComparison.OrdinalIgnoreCase)
                        && DivineCombat.RankName(DivineCombat.RankOf(deity)) == RankGroups[i])
                    {
                        groups.Add(RankGroups[i]);
                        break;
                    }
                }
            }
            return groups;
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
