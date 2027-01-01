using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Worship points accumulate while mortals stand near a deity.
    /// They are intentionally global and persist for the session.</summary>
    public static class DivineWorship
    {
        public static readonly Dictionary<string, int> Points = new Dictionary<string, int>();
        private static float _next;

        public static void Reset()
        {
            Points.Clear();
            _next = 0f;
        }

        public static void Initialize()
        {
            Main.LogInfo("DivineWorship initialized. All deities are tracked.");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 60f;
            try
            {
                if (World.world == null) return;
                foreach (Actor deity in World.world.units.getSimpleList())
                {
                    if (deity == null || !deity.isAlive() || deity.current_tile == null) continue;
                    if (!deity.hasTrait("divine_core")) continue;
                    DeityDef def = DivineData.FindForActor(deity);
                    if (def == null) continue;
                    int followers = 0;
                    foreach (Actor mortal in Finder.getUnitsFromChunk(deity.current_tile, 1, 10f))
                    {
                        if (mortal != null && mortal.isAlive() && !mortal.hasTrait("divine_core")) followers++;
                    }
                    if (followers <= 0) continue;
                    int points;
                    Points.TryGetValue(def.DeityId, out points);
                    points += followers;
                    Points[def.DeityId] = points;
                    if (points >= 500)
                    {
                        foreach (Actor mortal in Finder.getUnitsFromChunk(deity.current_tile, 1, 10f))
                        {
                            if (mortal != null && mortal.isAlive() && !mortal.hasTrait("divine_core")
                                && !mortal.hasTrait("temple_keeper"))
                            {
                                mortal.addTrait("temple_keeper");
                            }
                        }
                    }
                    if (points % 100 < followers)
                    {
                        Main.LogInfo(def.DisplayName + " worship reached " + points + " points");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Worship tick skipped: " + e.Message);
            }
        }

        public static Dictionary<string, int> GetAllPoints()
        {
            return new Dictionary<string, int>(Points);
        }

        public static void SetAllPoints(Dictionary<string, int> points)
        {
            Points.Clear();
            if (points == null) return;
            foreach (KeyValuePair<string, int> pair in points)
            {
                if (!string.IsNullOrEmpty(pair.Key)) Points[pair.Key] = pair.Value;
            }
        }

        public static void Show()
        {
            foreach (KeyValuePair<string, int> pair in Points)
            {
                Main.LogInfo("Worship: " + pair.Key + " = " + pair.Value);
            }
        }
    }
}
