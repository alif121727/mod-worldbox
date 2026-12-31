using System;

namespace DivineGodMod
{
    /// <summary>Building APIs are not stable in WorldBox 0.51.x. The fallback
    /// is a temple keeper unit with the `temple_keeper` trait.</summary>
    public static class TempleSystem
    {
        private static float _next;

        public static void Reset()
        {
            _next = 0f;
        }

        public static void Initialize()
        {
            try
            {
                if (AssetManager.traits.get("temple_keeper") == null)
                {
                    ActorTrait keeper = new ActorTrait();
                    keeper.id = "temple_keeper";
                    keeper.name = "Temple Keeper";
                    keeper.type = TraitType.Positive;
                    keeper.base_stats["health"] = 500f;
                    keeper.base_stats["damage"] = 10f;
                    keeper.can_be_given = true;
                    AssetManager.traits.add(keeper);
                    Main.LogInfo("Registered trait: temple_keeper");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Temple keeper trait skipped: " + e.Message);
            }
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
