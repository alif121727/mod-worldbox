using System;

namespace DivineGodMod
{
    public static class DivineProphecy
    {
        public static readonly string[] Prophecies =
        {
            "zeus_betrayal", "dragon_god_revival", "tiamat_awakening", "ragnarok_coming",
            "darkness_victory", "light_victory", "dragonkin_dominion", "zeus_death",
            "outer_god_awakening", "balance_collapse"
        };
        public static string Active;
        private static float _next = 300f;

        public static void Reset()
        {
            Active = null;
            _next = 300f;
        }

        public static void Initialize()
        {
            Main.LogInfo("DivineProphecy initialized. 10 prophecies registered.");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 300f;
            try
            {
                string chosen = Prophecies[UnityEngine.Random.Range(0, Prophecies.Length)];
                Active = chosen;
                Main.LogInfo("Prophecy: " + chosen);
                ProphecyEffects.Apply(chosen);
            }
            catch (Exception e)
            {
                Main.LogWarning("Prophecy tick skipped: " + e.Message);
            }
        }
    }
}
