using System;

namespace DivineGodMod
{
    public static class CosmicBalance
    {
        public static float Value;
        private static float _next;

        public static void Reset()
        {
            Value = 0f;
            _next = 0f;
        }

        public static void Initialize()
        {
            Main.LogInfo("CosmicBalance initialized. Value: 0 (Neutral).");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 60f;
            try
            {
                if (World.world == null) return;
                int good = 0, evil = 0;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || !actor.hasTrait("divine_core")) continue;
                    DeityDef def = DivineData.FindForActor(actor);
                    if (def == null) continue;
                    if (def.Alignment == "good") good++;
                    else if (def.Alignment == "evil") evil++;
                }
                Value += (good - evil) * 2f;
                Value = Math.Max(-100f, Math.Min(100f, Value));
                string status = Value >= 80f ? "Golden Age" : Value >= 40f ? "Good Dominance"
                    : Value <= -80f ? "Dark Age" : Value <= -40f ? "Evil Dominance" : "Neutral";
                Main.LogInfo("Cosmic Balance: " + Value.ToString("0") + " (" + status + ")");
            }
            catch (Exception e)
            {
                Main.LogWarning("Cosmic balance tick skipped: " + e.Message);
            }
        }

        public static void Show()
        {
            Main.LogInfo("Cosmic Balance: " + Value.ToString("0"));
        }
    }
}
