using System;

namespace DivineGodMod
{
    /// <summary>Feature switchboard for the fifty v3.1 extras. Core gameplay
    /// never depends on a feature being available.</summary>
    public static class DivineFeatureRegistry
    {
        public static readonly string[] Names =
        {
            "Screen Shake", "Hit Stop", "Damage Numbers", "Attack Trail", "Hit Spark",
            "Critical Hit", "Aura Pulse", "Clash", "Summon Portal", "Lightning Cascade",
            "Summon Shockwave", "Summon Sky Beam", "Summon Rune Circle", "Summon Audio",
            "Death Slow Motion", "Death Pillar", "Death Shockwave", "Death Rune", "Death Audio",
            "Divine Aura", "Weather Change", "Kingdom Banner", "Territory Aura", "Night Star",
            "Day Sun", "Attack Audio", "Summon Audio per Rank", "Death Audio per Rank",
            "Dragonkin Ambience", "Divine Ambience", "UI Click", "Victory Fanfare",
            "Tab Hover", "Button Hover", "Cooldown Indicator", "Deity Info Panel",
            "Search Bar", "Filter Button", "Cinematic Intro", "First Summon",
            "Pantheon Complete", "Evil Overthrow", "Dragon God Descension", "Zeus Throne",
            "Deity Greeting", "Deity Rivalry", "Dragonkin Roar", "Dragonkin Flight",
            "Half-Dragon Camouflage", "GodPower Combo"
        };

        public static bool Enabled = true;

        public static void Initialize()
        {
            if (!Enabled)
            {
                Main.LogInfo("50 visual/audio features disabled by configuration");
                return;
            }
            try
            {
                DivineScreenEffects.Initialize();
                DivineSummonEffects.Initialize();
                DivineAmbientEffects.Initialize();
                DivineAudioManager.Initialize();
                DivineUIEffects.Initialize();
                DivineInteractionEffects.Initialize();
                DivineEventManager.Initialize();
                Main.LogInfo("50 visual/audio features registered.");
            }
            catch (Exception e)
            {
                Main.LogError("Feature registry failed: " + e.Message);
            }
        }
    }
}
