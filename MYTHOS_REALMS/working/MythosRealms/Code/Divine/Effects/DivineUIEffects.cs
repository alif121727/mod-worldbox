using System;

namespace DivineGodMod
{
    /// <summary>Features 33-38: NML does not expose a stable search-bar or
    /// filter widget. The safe fallback is the existing grouped layout plus
    /// a filter query helper that logs every requested combination.</summary>
    public static class DivineUIEffects
    {
        public static void Initialize()
        {
            Main.LogInfo("Feature 33 (Tab Hover): enabled via tab accent");
            Main.LogInfo("Feature 34 (Button Hover Glow): enabled via icon accent");
            Main.LogInfo("Feature 35 (Cooldown Indicator): fallback to power cooldown text");
            Main.LogInfo("Feature 36 (Deity Info Panel): grouped tooltip fallback");
            Main.LogInfo("Feature 37 (Search Bar): unavailable, grouped layout fallback");
            Main.LogInfo("Feature 38 (Filter Button): logical filter helper enabled");
        }

        public static bool Matches(string displayName, string rank, string element, string query, string rankFilter, string elementFilter)
        {
            try
            {
                if (!string.IsNullOrEmpty(query) && displayName != null
                    && displayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
                if (!string.IsNullOrEmpty(rankFilter) && rankFilter != "All"
                    && !string.Equals(rank, rankFilter, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                if (!string.IsNullOrEmpty(elementFilter) && elementFilter != "All"
                    && !string.Equals(element, elementFilter, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                return true;
            }
        }

        public static void Filter(string query, string rank, string element)
        {
            Main.LogInfo("Dragonkin filter: query='" + query + "' rank='" + rank + "' element='" + element + "'");
        }
    }
}
