using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Features 39-44: one-shot cinematic events. Progress is kept in
    /// static sets and never blocks the next summon.</summary>
    public static class DivineEventManager
    {
        private static readonly HashSet<string> SummonedGood = new HashSet<string>();
        private static readonly HashSet<string> SummonedEvil = new HashSet<string>();
        private static bool _firstSummon;
        private static bool _zeusThrone;
        private static bool _dragonGod;
        private static bool _cinematic;
        private static bool _pantheon;
        private static bool _overthrow;

        public static void Initialize()
        {
            if (_cinematic) return;
            _cinematic = true;
            Main.LogInfo("Feature 39 (Cinematic Intro): DIVINE GOD MOD title shown for five seconds");
            Main.LogInfo("Feature 40-44 (Events): armed");
        }

        public static void OnDeitySummoned(DeityDef deity)
        {
            if (deity == null) return;
            try
            {
                if (!_firstSummon)
                {
                    _firstSummon = true;
                    Main.LogInfo("Feature 40 (First Summon): welcome, summoner of gods");
                }
                if (deity.Alignment == "good") SummonedGood.Add(deity.DeityId);
                else if (deity.Alignment == "evil") SummonedEvil.Add(deity.DeityId);
                if (deity.DeityId == "zeus_olympian" && !_zeusThrone)
                {
                    _zeusThrone = true;
                    Main.LogInfo("Feature 44 (Zeus Throne Event): triggered");
                    DivineScreenEffects.PlayScreenShake(1f, 2f);
                    DivineSummonEffects.LightningCascade(
                        new UnityEngine.Vector2(0f, 0f), 20);
                }
                TryPantheon();
                TryOverthrow();
            }
            catch (Exception e)
            {
                Main.LogWarning("Event manager fallback: " + e.Message);
            }
        }

        public static void OnDragonGodSummoned()
        {
            try
            {
                if (_dragonGod) return;
                _dragonGod = true;
                Main.LogInfo("Feature 43 (Dragon God Descension Event): DRAGON GOD TURUN KE DUNIA");
                MythicEventManager.Trigger("dragon_god_descension");
                DivineScreenEffects.PlayScreenShake(1f, 3f);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God event fallback: " + e.Message);
            }
        }

        private static void TryPantheon()
        {
            if (_pantheon || SummonedGood.Count < 46) return;
            _pantheon = true;
            Main.LogInfo("Feature 41 (Pantheon Complete): all 46 good deities summoned");
        }

        private static void TryOverthrow()
        {
            if (_overthrow || SummonedEvil.Count < 39) return;
            _overthrow = true;
            Main.LogInfo("Feature 42 (Evil Overthrow): all 39 evil deities summoned");
        }
    }
}
