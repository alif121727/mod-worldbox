using System;
using DivineGodMod;
using MedievalFantasy;

namespace MythosRealms
{
    public static class MythosRuntime
    {
        private static bool _initialized;
        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            MedievalFantasy.WorldHooks.AddReadyHandler("mythos divine", OnWorldReady);
            try { DivineVisuals.Install(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Divine visuals install failed: " + e.Message); }
            try { DivineFeatureRegistry.Initialize(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Feature registry failed: " + e.Message); }
            try { DivineSystemsRegistry.Initialize(); } catch (Exception e) { DivineGodMod.Main.LogWarning("v3.2 systems failed: " + e.Message); }
            DivineGodMod.Main.LogInfo("Mythos Realms integration runtime ready");
        }
        public static void Reset()
        {
            try { DivineCombat.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Divine combat reset failed: " + e.Message); }
            try { DivineKingdomManager.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Divine kingdom reset failed: " + e.Message); }
            try { DragonkinManager.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Dragonkin reset failed: " + e.Message); }
            try { TiamatManager.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Tiamat reset failed: " + e.Message); }
            try { DivineVisuals.Clear(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Divine visuals reset failed: " + e.Message); }
            try { DivineScreenEffects.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Screen effects reset failed: " + e.Message); }
            try { DivineSystemsRegistry.Reset(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Systems reset failed: " + e.Message); }
        }
        public static void OnWorldReady()
        {
            try { DivineKingdomManager.RebuildFromWorld(); } catch (Exception e) { DivineGodMod.Main.LogWarning("Divine kingdom rebuild failed: " + e.Message); }
        }
    }
}
