using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;
using UnityEngine.UI;

namespace DivineGodMod
{
    /// <summary>
    /// Builds two main tabs first (good and evil), with one layout group per
    /// mythos inside each tab. If the grouped layout is unavailable, the
    /// fallback chain keeps every summon button reachable.
    /// </summary>
    public static class DivineTabs
    {
        private const string GoodKey = "good_default";
        private const string EvilKey = "evil_default";
        private const string DefaultGroup = "Default";

        private enum TabMode
        {
            None,
            Grouped,
            Flat,
            Single,
            Vanilla
        }

        private static readonly Dictionary<string, PowersTab> Tabs = new Dictionary<string, PowersTab>();
        private static readonly HashSet<PowersTab> CustomTabs = new HashSet<PowersTab>();
        private static readonly HashSet<string> AddedSeparators = new HashSet<string>();
        private static PowersTab _goodTab;
        private static PowersTab _evilTab;
        private static PowersTab _fallbackTab;
        private static TabMode _mode;
        private static bool _groupedLayout;
        private static bool _initialized;

        public static readonly string[] MythosOrder =
        {
            "Greek", "Norse", "Egyptian", "Japanese", "Chinese", "Hindu",
            "Cthulhu/Lovecraft", "Middle-earth", "Warhammer", "Warhammer 40k",
            "Roman", "Slavic", "Aztec", "Mesopotamian", "Chinese Fiction",
            "Vodou", "Star Wars", "Celtic", "Persian"
        };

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

            if (TryNestedTabs(fallbackIcon))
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
                if (goodGroups.Count == 0 || evilGroups.Count == 0)
                {
                    return false;
                }

                PowersTab good = TabManager.CreateTab(
                    "divine_good", "divine_good_tab", "divine_good_tab_desc", icon);
                PowersTab evil = TabManager.CreateTab(
                    "divine_evil", "divine_evil_tab", "divine_evil_tab_desc", icon);
                if (good == null || evil == null)
                {
                    return false;
                }

                _goodTab = good;
                _evilTab = evil;
                Tabs[GoodKey] = good;
                Tabs[EvilKey] = evil;
                CustomTabs.Add(good);
                CustomTabs.Add(evil);
                _fallbackTab = good;
                bool goodLayout = ApplyGroups(good, goodGroups);
                bool evilLayout = ApplyGroups(evil, evilGroups);
                _groupedLayout = goodLayout && evilLayout;
                if (!_groupedLayout)
                {
                    Main.LogWarning("Grouped layout unavailable; falling back to flat tabs");
                    Tabs.Remove(GoodKey);
                    Tabs.Remove(EvilKey);
                    CustomTabs.Remove(good);
                    CustomTabs.Remove(evil);
                    _goodTab = null;
                    _evilTab = null;
                    return false;
                }

                _mode = TabMode.Grouped;
                Main.LogInfo("Tab system: grouped visual (Opsi C)");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Grouped visual tabs failed: " + e.Message);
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
                for (int i = 0; i < DivineData.All.Count; i++)
                {
                    DeityDef deity = DivineData.All[i];
                    string key = Key(deity.Alignment, deity.Mythos);
                    if (Tabs.ContainsKey(key))
                    {
                        continue;
                    }

                    PowersTab tab = TabManager.CreateTab(
                        "divine_" + key,
                        "divine_tab_" + key,
                        "divine_tab_" + key + "_desc",
                        icon);
                    if (tab != null)
                    {
                        Tabs[key] = tab;
                        CustomTabs.Add(tab);
                    }
                }

                if (Tabs.Count == 0)
                {
                    return false;
                }

                foreach (KeyValuePair<string, PowersTab> pair in Tabs)
                {
                    _fallbackTab = pair.Value;
                    break;
                }

                _mode = TabMode.Flat;
                Main.LogInfo("Tab system: flat per (alignment, mythos), " + Tabs.Count + " tabs");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Flat tabs failed: " + e.Message);
                return false;
            }
        }

        private static bool TryNestedTabs(Sprite icon)
        {
            try
            {
                PowersTab tab = TabManager.CreateTab(
                    "divine_gods", "divine_gods_tab", "divine_gods_tab_desc", icon);
                if (tab == null)
                {
                    return false;
                }

                _fallbackTab = tab;
                _mode = TabMode.Single;
                _groupedLayout = ApplyGroups(tab, AllGroups());
                Main.LogInfo("Tab system: nested fallback (single tab)");
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Single Divine Gods tab failed: " + e.Message);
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
                return alignment == "good" ? _goodTab : _evilTab;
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

            if (_groupedLayout && (_mode == TabMode.Grouped || _mode == TabMode.Single))
            {
                return deity.Mythos;
            }

            return DefaultGroup;
        }

        public static bool IsCustom(PowersTab tab)
        {
            return tab != null && CustomTabs.Contains(tab);
        }

        public static bool UsingGroupedLayout
        {
            get { return _groupedLayout && (_mode == TabMode.Grouped || _mode == TabMode.Single); }
        }

        public static List<DeityDef> SortedDeities()
        {
            List<DeityDef> result = new List<DeityDef>(DivineData.All);
            result.Sort(delegate(DeityDef a, DeityDef b)
            {
                int ai = MythosIndex(a.Mythos);
                int bi = MythosIndex(b.Mythos);
                if (ai != bi)
                {
                    return ai.CompareTo(bi);
                }

                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.Ordinal);
            });
            return result;
        }

        public static void AddMythosSeparator(PowersTab tab, string group, string mythos)
        {
            if (!UsingGroupedLayout || tab == null || string.IsNullOrEmpty(group))
            {
                return;
            }

            string key = tab.name + "|" + group;
            if (!AddedSeparators.Add(key))
            {
                return;
            }

            try
            {
                GameObject go = new GameObject(
                    "DivineSeparator_" + Slug(group),
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Text));
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.SetParent(tab.transform, false);

                Text label = go.GetComponent<Text>();
                label.text = "— " + DisplayMythos(mythos) + " —";
                label.fontSize = 14;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.color = new Color(0.95f, 0.9f, 0.65f, 1f);
                label.font = LoadFont();
                rect.sizeDelta = new Vector2(Math.Max(64f, label.text.Length * 8f), 24f);
                tab.PutElement(group, rect, Vector2.zero, true);
            }
            catch (Exception e)
            {
                Main.LogWarning("Mythos separator failed for " + mythos + ": " + e.Message);
            }
        }

        public static void UpdateLayouts()
        {
            UpdateLayout(_goodTab);
            UpdateLayout(_evilTab);
            foreach (KeyValuePair<string, PowersTab> pair in Tabs)
            {
                UpdateLayout(pair.Value);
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

        private static List<string> GroupsFor(string alignment)
        {
            List<string> groups = new List<string>();
            for (int i = 0; i < MythosOrder.Length; i++)
            {
                if (DivineData.GetByAlignmentAndMythos(alignment, MythosOrder[i]).Count > 0)
                {
                    groups.Add(MythosOrder[i]);
                }
            }
            return groups;
        }

        private static List<string> AllGroups()
        {
            List<string> groups = new List<string>();
            for (int i = 0; i < MythosOrder.Length; i++)
            {
                if (DivineData.GetByMythos(MythosOrder[i]).Count > 0)
                {
                    groups.Add(MythosOrder[i]);
                }
            }
            return groups;
        }

        private static string DisplayMythos(string mythos)
        {
            if (mythos == "Warhammer")
            {
                return "Warhammer Fantasy";
            }

            return mythos;
        }

        private static Font LoadFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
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
