using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public static class DivineProphecy
    {
        private static readonly List<string> ActiveList = new List<string>();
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
            ActiveList.Clear();
        }

        public static List<string> GetActiveProphecies()
        {
            return new List<string>(ActiveList);
        }

        public static void SetActiveProphecies(List<string> prophecies)
        {
            ActiveList.Clear();
            if (prophecies == null) return;
            for (int i = 0; i < prophecies.Count; i++)
            {
                if (!string.IsNullOrEmpty(prophecies[i])) ActiveList.Add(prophecies[i]);
            }
            Active = ActiveList.Count > 0 ? ActiveList[ActiveList.Count - 1] : null;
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
                ActiveList.Add(chosen);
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
