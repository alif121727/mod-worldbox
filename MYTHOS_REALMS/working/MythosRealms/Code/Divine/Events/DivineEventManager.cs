using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Ten mythological events. The event checks are intentionally
    /// conservative because actor and kingdom APIs vary between builds.</summary>
    public static class MythicEventManager
    {
        public static readonly string[] EventIds =
        {
            "ragnarok", "titanomachy", "fall_of_olympus", "tiamat_awakening",
            "dragon_god_descension", "outer_god_awakening", "norse_apocalypse",
            "holy_war", "pantheon_complete", "cosmic_balance"
        };
        private static readonly Dictionary<string, float> Triggered = new Dictionary<string, float>();
        private static float _next;

        public static void Reset()
        {
            Triggered.Clear();
            _next = 0f;
        }

        public static void Initialize()
        {
            Main.LogInfo("DivineEventManager initialized. 10 events registered.");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 60f;
            try
            {
                if (World.world == null) return;
                int norse = 0, outer = 0, greekGood = 0, greekEvil = 0, kronos = 0, dragonkin = 0;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || !actor.hasTrait("divine_core")) continue;
                    DeityDef def = DivineData.FindForActor(actor);
                    if (def == null) continue;
                    if (def.Mythos == "Norse") norse++;
                    if (def.DeityId == "azathoth_outer" || def.DeityId == "cthulhu_lovecraft" || def.DeityId == "nyarlathotep_outer") outer++;
                    if (def.Mythos == "Greek" && def.Alignment == "good") greekGood++;
                    if (def.Mythos == "Greek" && def.Alignment == "evil") greekEvil++;
                    if (def.DeityId == "kronos_greek") kronos++;
                    if (def.DeityId == "tiamat_mesopotamian") dragonkin++;
                }
                if (norse >= 2) Trigger("ragnarok");
                if (greekGood >= 1 && kronos >= 1) Trigger("titanomachy");
                if (dragonkin >= 1) Trigger("tiamat_awakening");
                if (outer >= 2) Trigger("outer_god_awakening");
                if (greekGood == 0 && greekEvil > 0) Trigger("fall_of_olympus");
                if (outer == 3) Trigger("pantheon_complete");
            }
            catch (Exception e)
            {
                Main.LogWarning("Mythic event tick skipped: " + e.Message);
            }
        }

        public static List<string> GetTriggeredEvents()
        {
            return new List<string>(Triggered.Keys);
        }

        public static void SetTriggeredEvents(List<string> eventIds)
        {
            Triggered.Clear();
            if (eventIds == null) return;
            for (int i = 0; i < eventIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(eventIds[i])) Triggered[eventIds[i]] = UnityEngine.Time.unscaledTime;
            }
        }

        public static void Trigger(string eventId)
        {
            if (string.IsNullOrEmpty(eventId)) return;
            float now = UnityEngine.Time.unscaledTime;
            float last;
            if (Triggered.TryGetValue(eventId, out last) && now - last < 600f) return;
            Triggered[eventId] = now;
            Main.LogInfo("Event triggered: " + eventId + ". The world trembles.");
            MythicEventEffects.Apply(eventId);
        }
    }
}
