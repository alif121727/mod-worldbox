using System;
using HarmonyLib;

namespace GrandKingdoms
{
    /// <summary>
    /// Grand Kingdoms, now part of Fantasy Realms: kingdoms build more, build denser and look more like a
    /// medieval-fantasy town: tighter building rules, more homes per district, faster building, tall townhouses,
    /// landmarks, street decorations, paved squares, racial roads and each race's own city look.
    ///
    /// Loaded by Fantasy Realms (MedievalFantasy.Main) after its races and buildings exist, so its build orders also
    /// reach the Blood Knight Order architectures. Its Harmony patch classes live in the same assembly and
    /// are applied by Fantasy Realms' patch pass. Every module registers inside its own try/catch: one failure is
    /// logged and only that module stays off.
    /// </summary>
    public static class Main
    {
        public const string Version = "1.2.3";
        public static bool Ready { get; private set; }

        /// <summary>The merged mod's NML instance (settings, logging).</summary>
        public static MedievalFantasy.Main Instance { get { return MedievalFantasy.Main.Instance; } }

        public static void Load()
        {
            GkLog.Info("Grand Kingdoms " + Version + " loading");
            Step("compatibility", Compat.Detect);
            Step("buildings", KingdomBuildings.Register);
            Step("decorations", DecorLibrary.Register);
            Step("roads", RoadLibrary.Register);
            // v2.4.0: the vanilla buildings of humans, elves, orcs and dwarves keep their own art (RaceLooks retired).
            Step("guilds and castles spawns", () => Compat.Patch(new Harmony(Gk.HarmonyId)));
            Step("systems", RegisterSystems);
            Step("ticker", Ticker.Install);
            Ready = true;
            GkLog.Info("Grand Kingdoms loaded");
        }

        private static void RegisterSystems()
        {
            Ticker.Register(new BuildPaceSystem());
            Ticker.Register(new DecorSystem());
            Ticker.Register(new PlazaSystem());
            Ticker.Register(new RoadSystem());
            Ticker.Register(new WallCleanup());
            Ticker.Register(new RetiredCleanup());
        }

        // logging through the merged mod (Player.log), tagged so Grand Kingdoms lines stay easy to find
        public static void LogInfo(string pMessage) { MedievalFantasy.Main.LogInfo("[Grand Kingdoms] " + pMessage); }
        public static void LogWarning(string pMessage) { MedievalFantasy.Main.LogWarning("[Grand Kingdoms] " + pMessage); }
        public static void LogError(string pMessage) { MedievalFantasy.Main.LogError("[Grand Kingdoms] " + pMessage); }

        private static void Step(string pName, Action pAction)
        {
            try
            {
                pAction();
            }
            catch (Exception e)
            {
                GkLog.Error("module '" + pName + "' failed to load and stays disabled: " + e);
            }
        }
    }
}
