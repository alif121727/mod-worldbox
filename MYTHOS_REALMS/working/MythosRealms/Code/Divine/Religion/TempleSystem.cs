using System;

namespace DivineGodMod
{
    /// <summary>Building APIs are not stable in WorldBox 0.51.x. The fallback
    /// is a temple keeper unit with the `temple_keeper` trait.</summary>
    public static class TempleSystem
    {
        private static float _next;

        public static void Initialize()
        {
            Main.LogInfo("TempleSystem initialized. Temple keeper fallback active.");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 60f;
            try
            {
                if (World.world == null) return;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || !actor.hasTrait("temple_keeper")) continue;
                    if (actor.current_tile == null) continue;
                    foreach (Actor deity in Finder.getUnitsFromChunk(actor.current_tile, 1, 15f))
                    {
                        if (deity == null || !deity.hasTrait("divine_core")) continue;
                        DeityDef def = DivineData.FindForActor(deity);
                        if (def == null) continue;
                        int points;
                        DivineWorship.Points.TryGetValue(def.DeityId, out points);
                        DivineWorship.Points[def.DeityId] = points + 5;
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Temple tick skipped: " + e.Message);
            }
        }
    }
}
