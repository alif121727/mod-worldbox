using System;
using System.Diagnostics;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Shared frame budget and distance LOD for the visual layer.
    /// The game is not modified: expensive one-shots simply log and skip.</summary>
    public static class DivinePerformance
    {
        public static int BudgetMs = 50;
        public static int LodDistance = 30;
        public static string VisualLevel = "medium";

        private static float _nextBudgetLog;
        private static readonly Stopwatch Watch = new Stopwatch();

        public static void Run(string subsystem, Action action)
        {
            if (action == null) return;
            Watch.Reset();
            Watch.Start();
            try
            {
                action();
            }
            finally
            {
                Watch.Stop();
                long elapsed = Watch.ElapsedMilliseconds;
                if (elapsed > BudgetMs && Time.unscaledTime >= _nextBudgetLog)
                {
                    _nextBudgetLog = Time.unscaledTime + 30f;
                    Main.LogWarning("Performance budget exceeded in " + subsystem + ": "
                        + elapsed + "ms > " + BudgetMs + "ms; visual work was reduced");
                }
            }
        }

        public static bool AllowParticle(Vector2 at)
        {
            if (VisualLevel == "low") return false;
            if (VisualLevel == "high") return true;
            Camera camera = Camera.main;
            if (camera == null) return true;
            float dx = camera.transform.position.x - at.x;
            float dy = camera.transform.position.y - at.y;
            return dx * dx + dy * dy <= LodDistance * LodDistance;
        }
    }
}
