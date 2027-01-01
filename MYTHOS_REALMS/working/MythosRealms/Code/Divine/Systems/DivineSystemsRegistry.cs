using System;

namespace DivineGodMod
{
    public static class DivineSystemsRegistry
    {
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            try { DragonkinEvolution.Initialize(); } catch (Exception e) { Main.LogWarning("Evolution init failed: " + e.Message); }
            try { DivineWorship.Initialize(); } catch (Exception e) { Main.LogWarning("Worship init failed: " + e.Message); }
            try { DivineBlessing.Initialize(); } catch (Exception e) { Main.LogWarning("Blessing init failed: " + e.Message); }
            try { TempleSystem.Initialize(); } catch (Exception e) { Main.LogWarning("Temple init failed: " + e.Message); }
            try { MythicEventManager.Initialize(); } catch (Exception e) { Main.LogWarning("Mythic event init failed: " + e.Message); }
            try { DivineArtifacts.Initialize(); } catch (Exception e) { Main.LogWarning("Artifact init failed: " + e.Message); }
            try { ArtifactPowers.Initialize(); } catch (Exception e) { Main.LogWarning("Artifact powers init failed: " + e.Message); }
            try { CosmicBalance.Initialize(); } catch (Exception e) { Main.LogWarning("Balance init failed: " + e.Message); }
            try { DivineAvatar.Initialize(); } catch (Exception e) { Main.LogWarning("Avatar init failed: " + e.Message); }
            try { DivineRealm.Initialize(); } catch (Exception e) { Main.LogWarning("Realm init failed: " + e.Message); }
            try { DivineProphecy.Initialize(); } catch (Exception e) { Main.LogWarning("Prophecy init failed: " + e.Message); }
            try { OuterGodManager.Initialize(); } catch (Exception e) { Main.LogWarning("Outer God init failed: " + e.Message); }
            try { DivinePersistence.Initialize(); } catch (Exception e) { Main.LogWarning("Persistence init failed: " + e.Message); }
            Main.LogInfo("v3.2 systems initialized: evolution, worship, events, artifacts, balance, avatar, outer god, realm, prophecy, persistence.");
        }

        public static void Reset()
        {
            try { DragonkinEvolution.Reset(); } catch (Exception) { }
            try { DragonkinAnimations.Reset(); } catch (Exception) { }
            try { DragonkinSkills.Reset(); } catch (Exception) { }
            try { DivineAttributes.Reset(); } catch (Exception) { }
            try { DivineWorship.Reset(); } catch (Exception) { }
            try { DivineBlessing.Reset(); } catch (Exception) { }
            try { TempleSystem.Reset(); } catch (Exception) { }
            try { MythicEventManager.Reset(); } catch (Exception) { }
            try { CosmicBalance.Reset(); } catch (Exception) { }
            try { DivineAvatar.Reset(); } catch (Exception) { }
            try { DivineProphecy.Reset(); } catch (Exception) { }
            try { OuterGodManager.Reset(); } catch (Exception) { }
            try { DragonGodSuzerain.Reset(); } catch (Exception) { }
            try { DragonkinMountManager.Reset(); } catch (Exception) { }
            try { DragonkinManager.Reset(); } catch (Exception) { }
            try { DivinePersistence.Reset(); } catch (Exception) { }
        }

        public static void Tick(float dt)
        {
            DivinePerformance.Run("divine systems", delegate { TickSystems(dt); });
        }

        private static void TickSystems(float dt)
        {
            try { DragonkinEvolution.Tick(dt); } catch (Exception) { }
            try { DivineWorship.Tick(dt); } catch (Exception) { }
            try { DivineBlessing.Tick(dt); } catch (Exception) { }
            try { TempleSystem.Tick(dt); } catch (Exception) { }
            try { MythicEventManager.Tick(dt); } catch (Exception) { }
            try { CosmicBalance.Tick(dt); } catch (Exception) { }
            try { DivineAvatar.Tick(dt); } catch (Exception) { }
            try { DivineProphecy.Tick(dt); } catch (Exception) { }
            try { DivinePersistence.Tick(dt); } catch (Exception) { }
        }
    }
}
