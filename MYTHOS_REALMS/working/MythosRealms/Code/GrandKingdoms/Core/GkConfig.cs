using System.Collections.Generic;
using NeoModLoader.api;
using UnityEngine;

namespace GrandKingdoms
{
    /// <summary>
    /// Typed access to the NML settings (default_config.json + the player's saved copy), re-read at most once a
    /// second. Labels and tooltips come from Locales/en.json ("&lt;id&gt;" and "&lt;id&gt; Description").
    /// </summary>
    public static class GkConfig
    {
        public const string GroupCity = "gk_city";
        public const string GroupFantasy = "gk_fantasy";

        public const string IdDensity = "gk.density";
        public const string IdHousing = "gk.housing";
        public const string IdBuildPace = "gk.build_pace";
        public const string IdConstruction = "gk.construction_speed";
        public const string IdTownhouses = "gk.townhouses";
        public const string IdLandmarks = "gk.landmarks";
        public const string IdDecorations = "gk.decorations";
        public const string IdPlazas = "gk.plazas";
        public const string IdRoads = "gk.roads";

        private static float _cacheTime = -10f;
        private static readonly Dictionary<string, bool> _bools = new Dictionary<string, bool>();
        private static readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        /// <summary>0 vanilla spacing, 1 cozy, 2 dense, 3 packed.</summary>
        public static int Density { get { return Mathf.Clamp(I(IdDensity, 2), 0, 3); } }
        /// <summary>
        /// Free tiles kept beside a building (left/right). Never 0: buildings that touch become one long wall, the
        /// sprite edges of the big halls are drawn over their neighbours, and there is no alley to walk down.
        /// </summary>
        public static int GapX { get { return Density >= 2 ? 1 : 2; } }
        /// <summary>Free tiles kept in front of and behind a building (rows need more room than columns).</summary>
        public static int GapY { get { return Density >= 3 ? 1 : 2; } }
        /// <summary>Multiplier of the vanilla house limit (one house per city district).</summary>
        public static float Housing { get { return I(IdHousing, 250) / 100f; } }
        /// <summary>How often cities start a new building (1 = vanilla).</summary>
        public static float BuildPace { get { return I(IdBuildPace, 300) / 100f; } }
        /// <summary>How fast builders raise a building (1 = vanilla).</summary>
        public static float ConstructionSpeed { get { return I(IdConstruction, 300) / 100f; } }

        // v2.5: kingdoms build more and faster at any setting: these boosts apply on top of the sliders
        public const float PaceBoost = 1.75f, ConstructionBoost = 2f, HousingBoost = 1.3f;
        /// <summary>Building pace as used: the setting times the built-in boost.</summary>
        public static float BuildPaceUsed { get { return System.Math.Max(1f, BuildPace) * PaceBoost; } }
        public static float ConstructionUsed { get { return System.Math.Max(1f, ConstructionSpeed) * ConstructionBoost; } }
        public static float HousingUsed { get { return System.Math.Max(1f, Housing) * HousingBoost; } }
        public static bool Townhouses { get { return B(IdTownhouses, true); } }
        public static bool Landmarks { get { return B(IdLandmarks, true); } }
        /// <summary>Street decorations per city building (1 = default amount, 0 = none).</summary>
        public static float Decorations { get { return I(IdDecorations, 100) / 100f; } }
        public static bool Plazas { get { return B(IdPlazas, true); } }
        public static bool Roads { get { return B(IdRoads, true); } }
        /// <summary>Redraw the vanilla race buildings in each race's city style (read at game start).</summary>

        private static void Refresh()
        {
            if (Time.unscaledTime - _cacheTime < 1f) return;
            _cacheTime = Time.unscaledTime;
            _bools.Clear();
            _ints.Clear();
            ModConfig config = Main.Instance != null ? Main.Instance.GetConfig() : null;
            if (config == null) return;
            Read(config, GroupCity);
            Read(config, GroupFantasy);
        }

        private static void Read(ModConfig pConfig, string pGroup)
        {
            Dictionary<string, ModConfigItem> group;
            try { group = pConfig[pGroup]; }
            catch (KeyNotFoundException) { return; }
            if (group == null) return;
            foreach (KeyValuePair<string, ModConfigItem> pair in group)
            {
                ModConfigItem item = pair.Value;
                if (item == null) continue;
                if (item.Type == ConfigItemType.SWITCH) _bools[pair.Key] = item.BoolVal;
                else if (item.Type == ConfigItemType.INT_SLIDER) _ints[pair.Key] = item.IntVal;
                else if (item.Type == ConfigItemType.SLIDER) _ints[pair.Key] = Mathf.RoundToInt(item.FloatVal);
            }
        }

        private static bool B(string pId, bool pDefault)
        {
            Refresh();
            bool value;
            return _bools.TryGetValue(pId, out value) ? value : pDefault;
        }

        private static int I(string pId, int pDefault)
        {
            Refresh();
            int value;
            return _ints.TryGetValue(pId, out value) ? value : pDefault;
        }

        // NML calls these through the "Callback" field of default_config.json.
        public static void OnSwitchChanged(bool pValue) { _cacheTime = -10f; }
        public static void OnSliderChanged(int pValue) { _cacheTime = -10f; }
    }
}
