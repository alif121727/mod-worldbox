using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;

namespace MedievalFantasy
{
    /// <summary>
    /// NeoModLoader entry point. Registers content (traits, items, buildings, tasks), patches the game
    /// with Harmony, and installs the scheduler. Every module is registered inside its own try/catch so
    /// one failing module (for example after a game update renames something) does not take the whole
    /// mod down; the failure is logged and that module simply stays inactive.
    /// </summary>
    public class Main : BasicMod<Main>
    {
        public const string Version = "2.5.0";
        public static bool ContentReady { get; private set; }

        protected override void OnModLoad()
        {
            MfeLog.Info("Fantasy Realms " + Version + " loading");

            Step("building snapshot", SnapshotBuildings);   // which building kinds this mod adds (for the cheaper costs)
            Step("locales", Locale.RegisterGenerated);
            Step("professions", ProfessionLibrary.Register);
            Step("adventurer ranks", AdventurerLibrary.Register);
            Step("magic", MagicLibrary.Register);
            Step("equipment", EquipmentRegistry.Register);
            Step("races", RaceLibrary.Register);
            Step("buildings", FantasyBuildings.Register);
            Step("working jobs", WorkSystem.Register);
            Step("farm crops", FarmCrops.Register);
            Step("roads", RoadLibrary.Register);
            Step("castles", CastleLibrary.Register);
            Step("dungeons", DungeonSystem.RegisterContent);
            Step("skills", SkillSystem.Register);
            Step("knight orders", KnightOrderSystem.Register);
            Step("quest task", QuestTasks.Register);
            Step("adventure task", AdventureSystem.RegisterTask);
            Step("bounties", BountySystem.RegisterContent);
            Step("ferries", FerrySystem.RegisterContent);
            Step("town life", TownLifeSystem.RegisterContent);
            Step("gods", GodLibrary.Register);
            Step("divine god", DivineGodMod.Main.Load);
            Step("mythos runtime", MythosRealms.MythosRuntime.Initialize);
            Step("hall of heroes", HallOfHeroes.RegisterContent);
            Step("sieges", SiegeSystem.RegisterContent);
            Step("blood moon", BloodMoonSystem.RegisterContent);
            // Grand Kingdoms (denser cities, townhouses, landmarks, decorations, racial roads and city looks) loads
            // after the races and buildings above exist; its patch classes are applied by the pass below.
            Step("grand kingdoms", GrandKingdoms.Main.Load);
            Step("cheaper buildings", CheaperBuildings);

            Step("harmony", ApplyPatches);

            Step("systems", RegisterSystems);
            Step("scheduler", Scheduler.Install);
            Step("ui", MfeTab.Install);
            Step("apply locales", () => { LM.ApplyLocale(false); Locale.ApplySticky(); });

            ContentReady = true;
            MfeLog.Info("Mythos Realms loaded: Fantasy Realms + Divine God");
        }

        /// <summary>Share of their first cost that this mod's buildings cost to build.</summary>
        public const float BuildCostShare = 0.5f;

        private static HashSet<string> _vanillaBuildings;

        /// <summary>The game's own building kinds, before this mod adds any.</summary>
        private static void SnapshotBuildings()
        {
            _vanillaBuildings = new HashSet<string>();
            foreach (BuildingAsset a in AssetManager.buildings.list) if (a != null && a.id != null) _vanillaBuildings.Add(a.id);
        }

        /// <summary>Every building this mod adds costs half what it did to build (wood, stone, metal and gold; at least
        /// 1 of anything it needs). Towns, guild halls and annexes, castles and the rest all read this cost.</summary>
        private static void CheaperBuildings()
        {
            if (_vanillaBuildings == null) return;
            int n = 0;
            foreach (BuildingAsset a in AssetManager.buildings.list)
            {
                if (a == null || a.id == null || a.cost == null || _vanillaBuildings.Contains(a.id)) continue;
                ConstructionCost c = a.cost;
                a.cost = new ConstructionCost(Less(c.wood), Less(c.stone), Less(c.common_metals), Less(c.gold));
                n++;
            }
            MfeLog.Info("buildings: " + n + " of this mod's building kinds cost " + (int)(BuildCostShare * 100f) + "% to build");
        }

        private static int Less(int pAmount) { return pAmount <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(pAmount * BuildCostShare)); }

        private static void RegisterSystems()
        {
            // Second chance for item sprites (the Harmony postfix on ItemLibrary.loadSprites is the first).
            WorldHooks.AddReadyHandler("equipment sprites", () => EquipmentRegistry.LinkSprites());
            WorldHooks.AddReadyHandler("texts", Locale.ApplySticky);
            WorldHooks.AddReadyHandler("unit looks", () => { UnitLooks.Clear(); UnitLooks.Build(); });

            // City-level systems (cheap, interval based).
            Scheduler.Register(new CityTierSystem());
            Scheduler.Register(new CastleSystem());
            Scheduler.Register(new MineSystem());
            Scheduler.Register(new GuildSpawnerSystem());
            Scheduler.Register(new GuildSystem());
            Scheduler.Register(new GuildServicesSystem());
            Scheduler.Register(new FarmingSystem());
            Scheduler.Register(new ProductionSystem());
            Scheduler.Register(new SmithingSystem());
            Scheduler.Register(new SpecializationSystem());
            Scheduler.Register(new TradeSystem());
            Scheduler.Register(new ThievesSystem());
            Scheduler.Register(new QuestSystem());
            Scheduler.Register(new DungeonSystem());
            Scheduler.Register(new CityPlannerSystem());
            Scheduler.Register(new GuildHallSystem());
            Scheduler.Register(new TownLifeSystem());
            Scheduler.Register(new PartySystem());
            Scheduler.Register(new HallOfHeroes());
            Scheduler.Register(new SiegeSystem());
            Scheduler.Register(new BloodMoonSystem());
            Scheduler.Register(new AdventureSystem());
            Scheduler.Register(new BountySystem());
            Scheduler.Register(new FerrySystem());
            Scheduler.Register(new GuildBountySystem());
            Scheduler.Register(new HeroLifeSystem());
            Scheduler.Register(new ClassPassiveSystem());
            // world & wonders
            Scheduler.Register(new CavalrySystem());
            Scheduler.Register(new CaravanSystem());
            Scheduler.Register(new TournamentSystem());
            Scheduler.Register(new KnightOrderSystem());
            Scheduler.Register(new RoyalSystem());
            Scheduler.Register(new KingdomRepairSystem());
            Scheduler.Register(new EpicQuestSystem());
            Scheduler.Register(new HeistSystem());
            Scheduler.Register(new SeaThreatSystem());
            Scheduler.Register(new WildlifeSystem());

            // Per-citizen work, done in one shared incremental pass.
            Scheduler.Register(new ProfessionSystem());
            Scheduler.Register(new AdventurerSystem());
            Scheduler.Register(new MagicSystem());
            Scheduler.Register(new WellbeingSystem());
        }

        /// <summary>Apply each Harmony patch class on its own so one incompatible patch can't block the others.</summary>
        private static void ApplyPatches()
        {
            Harmony harmony = new Harmony(Mfe.HarmonyId);
            int ok = 0, failed = 0;
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    failed++;
                    MfeLog.Error("patch " + type.FullName + " failed (that feature stays off): " + e.Message);
                }
            }
            MfeLog.Info("harmony patches applied: " + ok + (failed > 0 ? ", failed: " + failed : ""));
        }

        private static void Step(string pName, Action pAction)
        {
            try
            {
                pAction();
            }
            catch (Exception e)
            {
                MfeLog.Error("module '" + pName + "' failed to load and stays disabled: " + e);
            }
        }
    }
}
