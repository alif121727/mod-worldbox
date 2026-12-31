using NeoModLoader.General;

namespace MedievalFantasy
{
    /// <summary>
    /// Registers generated display strings (trait names, item names, building names) in English.
    /// NML copies English keys into whatever language is active when a translation is missing, so the mod
    /// reads correctly in every language and can be translated later by adding Locales/&lt;lang&gt;.json.
    /// Hand-written strings (config labels, tooltips, window titles) live in Locales/en.json.
    /// </summary>
    public static class Locale
    {
        public static void Add(string pKey, string pValue)
        {
            if (string.IsNullOrEmpty(pKey) || pValue == null) return;
            LM.Add("en", pKey, pValue);
        }

        private static readonly System.Collections.Generic.Dictionary<string, string> _sticky = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>A text the game must always find (species names): added like Add, and also written straight into the
        /// game's text table whenever <see cref="ApplySticky"/> runs (after load, on every world load, before spawns).</summary>
        public static void Sticky(string pKey, string pValue)
        {
            if (string.IsNullOrEmpty(pKey) || pValue == null) return;
            Add(pKey, pValue);
            _sticky[pKey] = pValue;
            ApplySticky();
        }

        public static void ApplySticky()
        {
            try
            {
                LocalizedTextManager m = LocalizedTextManager.instance;
                if (m == null || m._localized_text == null) return;
                foreach (System.Collections.Generic.KeyValuePair<string, string> kv in _sticky)
                    if (!m._localized_text.ContainsKey(kv.Key)) m._localized_text[kv.Key] = kv.Value;
            }
            catch (System.Exception e) { MfeLog.Throttled("sticky texts", e); }
        }

        /// <summary>Strings that don't belong to a specific registry.</summary>
        public static void RegisterGenerated()
        {
            Add("trait_group_" + ProfessionLibrary.Group, "Profession");
            Add("trait_group_" + AdventurerLibrary.Group, "Adventurer Rank");
            Add("trait_group_" + MagicLibrary.Group, "Magic");
            Add("trait_group_" + DungeonSystem.Group, "Dungeon");
            Add("item_mat_arcane", "Arcanite");
            Add("item_mat_gold", "Gold");
            Add("item_mat_cloth", "Cloth");
            Add("mfe_tab", "Fantasy Realms");
            Add("mfe_tab_description", "Guilds, kingdoms, adventurers and dungeons");
            Add("mfe_tab_author", "Fantasy Realms");
        }
    }
}
