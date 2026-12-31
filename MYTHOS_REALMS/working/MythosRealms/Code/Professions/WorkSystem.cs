using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>One working job: a citizen job the game hands out like its own (farmer, builder...).</summary>
    public sealed class WorkJob
    {
        public string Id;              // citizen job id = unit (AI) job id, e.g. "mfe_job_blacksmith"
        public string Profession;      // the profession its workers hold
        public string Name;
        public string TaskText;        // shown on the unit while working ("Forging")
        public string Tool;            // vanilla hand tool: hammer, basket, bucket, book, notebook, axe, pickaxe, hoe
        public string Sound;           // FMOD event played on each work swing (null for none)
        public string[] Workplaces;    // building types (vanilla type_* or a fantasy building key); null = the shore
        public Func<City, int> Wanted; // how many of these jobs the city offers
        public Action<Actor, City> Produce;
        public string TaskId { get { return "mfe_task_" + Id.Substring(8); } }
    }

    /// <summary>
    /// Working jobs (v2.4.0). The mod's professions used to be labels: what a citizen actually did came from the game's
    /// own job (a "Miner" could be ploughing as a vanilla farmer) and the goods came from a head count. Now:
    ///
    ///  * Professions follow the real job: vanilla farmers are Farmers, woodcutters Woodcutters, miners Miners, hunters
    ///    Hunters, herb / berry / honey gatherers Herbalists, builders Builders (or Masons and Carpenters).
    ///  * The crafts are real citizen jobs added to the game's job system (CitizenJobAsset + ActorJob + BehaviourTask):
    ///    the city offers them when it has the workplace, an idle citizen takes the job, walks to the workplace, works
    ///    there with a tool and sound like a vanilla worker, and every finished shift produces goods for the city.
    ///      Blacksmith  Forge / Anvil Yard / Smelter / Armory      hammer    smelts ore into copper, iron and steel
    ///      Armorer     Armory / Forge                              hammer    smelting, steel first
    ///      Tailor      Tailor's Shop / Warehouse                   basket    cloth from cotton or flax
    ///      Alchemist   Alchemist Lab / Herb Garden / Distillery    bucket    healing and mana potions
    ///      Merchant    Market / Market Square / Guildhall / Bank   notebook  gold
    ///      Fisherman   the shore                                   basket    fish
    ///      Healer      Temple / Shrine / Infirmary                 book      heals wounded citizens
    ///      Priest      Temple / Grand Temple / Shrine              book      blesses citizens (mood, a little healing)
    ///      Mage        Mage Tower / Academy / Enchanter / Library  book      studies (skill), now and then a mana herb
    ///  * ProductionSystem no longer produces these goods from head counts (only buildings and the guilds' services add
    ///    to it), so each good comes from the work that is actually done.
    /// </summary>
    public static class WorkSystem
    {
        private static readonly List<WorkJob> _jobs = new List<WorkJob>();
        private static readonly Dictionary<string, WorkJob> _byId = new Dictionary<string, WorkJob>();
        private static readonly Dictionary<string, CitizenJobAsset> _assets = new Dictionary<string, CitizenJobAsset>();
        public static bool Registered { get; private set; }
        public static int Shifts { get; private set; }

        public static IList<WorkJob> Jobs { get { return _jobs; } }

        static WorkSystem()
        {
            J("blacksmith", ProfessionLibrary.Blacksmith, "Blacksmith", "Forging", "hammer", "event:/SFX/CIVILIZATIONS/MiningMineral",
                new[] { K(FantasyBuildings.Forge), K(CompoundLibrary.AnvilYard), K(FantasyBuildings.Smelter), K(FantasyBuildings.Armory) },
                c => 1 + Adults(c) * 3 / 100, (a, c) => Smelt(c, 1 + Skill(a) / 50, false));
            J("armorer", ProfessionLibrary.Armorer, "Armorer", "Forging armour", "hammer", "event:/SFX/CIVILIZATIONS/MiningMineral",
                new[] { K(FantasyBuildings.Armory), K(FantasyBuildings.Forge) },
                c => GuildSystem.Level(c, GuildLibrary.Blacksmith) >= 1 ? 1 + Adults(c) / 70 : 0, (a, c) => Smelt(c, 1 + Skill(a) / 50, true));
            J("tailor", ProfessionLibrary.Tailor, "Tailor", "Weaving", "basket", "event:/SFX/CIVILIZATIONS/CollectHerbs",
                new[] { K(FantasyBuildings.TailorShop), K(FantasyBuildings.Warehouse) },
                c => 1 + Adults(c) / 50, (a, c) => ProductionSystem.Weave(c, 1 + Skill(a) / 50));
            J("alchemist", ProfessionLibrary.Alchemist, "Alchemist", "Brewing", "bucket", "event:/SFX/CIVILIZATIONS/CollectHerbs",
                new[] { K(FantasyBuildings.AlchemistLab), K(CompoundLibrary.HerbGarden), K(CompoundLibrary.Distillery) },
                c => 1 + Adults(c) / 70, (a, c) => ProductionSystem.Brew(c, 1 + Skill(a) / 50));
            J("merchant", ProfessionLibrary.Merchant, "Merchant", "Trading", "notebook", null,
                new[] { "type_market", K(FantasyBuildings.MarketSquare), K(FantasyBuildings.MerchantGuild), K(CompoundLibrary.CountingHouse) },
                c => 1 + (int)(Adults(c) * 0.04f * (1f + 0.3f * GuildSystem.Level(c, GuildLibrary.Merchant))), Trade);
            J("fisherman", ProfessionLibrary.Fisherman, "Fisherman", "Fishing", "basket", "event:/SFX/CIVILIZATIONS/CollectFruits",
                null, c => SpecializationSystem.IsCoastal(c) ? 1 + Adults(c) * 6 / 100 : 0, Fish);
            J("healer", ProfessionLibrary.Healer, "Healer", "Tending the sick", "book", null,
                new[] { "type_temple", K(FantasyBuildings.Temple), K(CompoundLibrary.Infirmary), K(FantasyBuildings.GrandTemple) },
                c => 1 + Adults(c) / 70, Heal);
            J("priest", ProfessionLibrary.Priest, "Priest", "Praying", "book", null,
                new[] { "type_temple", K(FantasyBuildings.GrandTemple), K(FantasyBuildings.Temple) },
                c => 1 + Adults(c) / 100, Bless);
            J("mage", ProfessionLibrary.Mage, "Mage", "Studying magic", "book", null,
                new[] { K(FantasyBuildings.MageTower), K(FantasyBuildings.MagicAcademy), K(FantasyBuildings.EnchanterTower), "type_library" },
                c => MfeConfig.Magic ? GuildSystem.Level(c, GuildLibrary.Mage) * (1 + Adults(c) / 100) : 0, Study);
        }

        private static string K(string pFantasyKey) { return "type_mfe_" + pFantasyKey; }

        private static void J(string pKey, string pProfession, string pName, string pTask, string pTool, string pSound, string[] pWorkplaces,
            Func<City, int> pWanted, Action<Actor, City> pProduce)
        {
            WorkJob job = new WorkJob
            {
                Id = "mfe_job_" + pKey, Profession = pProfession, Name = pName, TaskText = pTask, Tool = pTool, Sound = pSound,
                Workplaces = pWorkplaces, Wanted = pWanted, Produce = pProduce
            };
            _jobs.Add(job);
            _byId[job.Id] = job;
        }

        public static WorkJob Get(string pId)
        {
            WorkJob job;
            return pId != null && _byId.TryGetValue(pId, out job) ? job : null;
        }

        /// <summary>A profession whose workers only come from its working job (never handed out as a bare label).</summary>
        public static bool HasJobFor(string pProfession)
        {
            if (!Registered) return false;
            foreach (WorkJob j in _jobs) if (j.Profession == pProfession) return true;
            return false;
        }

        // ---- registration ----------------------------------------------------------------------------------------
        public static void Register()
        {
            if (Registered) return;
            foreach (WorkJob job in _jobs)
            {
                // the task: find the workplace (or the shore), walk there, work, finish the shift
                BehaviourTaskActor task = new BehaviourTaskActor();
                task.id = job.TaskId;
                task.locale_key = job.TaskId;
                task.force_hand_tool = job.Tool;
                task.cancellable_by_reproduction = true;
                AssetManager.tasks_actor.add(task);
                task.cached_hand_tool_asset = AssetManager.unit_hand_tools.get(job.Tool);
                task.setIcon(IconFor(job));
                if (job.Workplaces == null)
                {
                    task.addBeh(new BehFindTileBeach());
                    task.addBeh(new BehGoToTileTarget());
                    for (int i = 0; i < 4; i++) task.addBeh(new BehResourceGatheringAnimation(1f, job.Sound, true));
                }
                else
                {
                    task.addBeh(new BehMfeFindWorkplace(job.Id));
                    task.addBeh(new BehGoToBuildingTarget(false));
                    for (int i = 0; i < 4; i++) task.addBeh(new BehAngleAnimation(AngleAnimationTarget.Building, job.Sound, 1f, 40f, true, true));
                }
                task.addBeh(new BehMfeFinishShift(job.Id));
                task.addBeh(new BehRandomWait(1f, 3f, false));
                Locale.Add(job.TaskId, job.TaskText);
                Locale.Add("task_" + job.TaskId, job.TaskText);

                // the unit job: work shifts until the city reassigns the citizen
                ActorJob unitJob = new ActorJob();
                unitJob.id = job.Id;
                AssetManager.job_actor.add(unitJob);
                unitJob.addTask(job.TaskId);
                unitJob.addTask(job.TaskId);
                unitJob.addTask("end_job");

                // the citizen job the city hands out
                CitizenJobAsset asset = new CitizenJobAsset();
                asset.id = job.Id;
                asset.path_icon = IconFor(job);
                asset.unit_job_default = job.Id;
                asset.ok_for_king = false;
                asset.ok_for_leader = false;
                AssetManager.citizen_job_library.add(asset);
                if (AssetManager.citizen_job_library.list_priority_normal != null) AssetManager.citizen_job_library.list_priority_normal.Add(asset);
                _assets[job.Id] = asset;
                Locale.Add(job.Id, job.Name);
                Locale.Add("citizen_job_" + job.Id, job.Name);
            }
            Registered = true;
            MfeLog.Info("working jobs: " + _jobs.Count + " citizen jobs registered");
        }

        private static string IconFor(WorkJob pJob)
        {
            return "MedievalFantasy/Icons/Professions/" + pJob.Profession;
        }

        /// <summary>Put a citizen straight into the working job of its profession (staff spawned by a craft hall).</summary>
        public static bool AssignJob(Actor pActor, string pProfession)
        {
            if (!Registered || !Mfe.IsAlive(pActor)) return false;
            foreach (WorkJob job in _jobs)
            {
                CitizenJobAsset asset;
                if (job.Profession != pProfession || !_assets.TryGetValue(job.Id, out asset)) continue;
                pActor.setCitizenJob(asset);
                return true;
            }
            return false;
        }

        // ---- which profession a citizen's real job means -----------------------------------------------------------
        /// <summary>The profession for a citizen's current job (null when the job says nothing about it).</summary>
        public static string ProfessionForJob(Actor pActor, ProfessionDef pCurrent)
        {
            CitizenJobAsset job = pActor.citizen_job;
            if (job == null) return null;
            WorkJob ours = Get(job.id);
            if (ours != null) return ours.Profession;
            switch (job.id)
            {
                case "farmer": return ProfessionLibrary.Farmer;
                case "woodcutter": return ProfessionLibrary.Woodcutter;
                case "miner": case "miner_deposit": return ProfessionLibrary.Miner;
                case "hunter": return ProfessionLibrary.Hunter;
                case "gatherer_herbs": case "gatherer_bushes": case "gatherer_honey": return ProfessionLibrary.Herbalist;
                case "builder": case "road_builder":
                    // builders, masons and carpenters all really build; keep a mason or carpenter what they are
                    if (pCurrent != null && (pCurrent.Id == ProfessionLibrary.Mason || pCurrent.Id == ProfessionLibrary.Carpenter || pCurrent.Id == ProfessionLibrary.Builder)) return pCurrent.Id;
                    int roll = Mfe.Rand(0, 10);
                    return roll < 2 ? ProfessionLibrary.Mason : (roll < 4 ? ProfessionLibrary.Carpenter : ProfessionLibrary.Builder);
                default: return null;
            }
        }

        // ---- the city offers the jobs it has workplaces for ------------------------------------------------------------
        [HarmonyPatch(typeof(CityBehCheckCitizenTasks), "execute")]
        internal static class OfferJobsPatch
        {
            private static void Postfix(CityBehCheckCitizenTasks __instance, City pCity)
            {
                if (!Registered || !MfeConfig.Professions || !Main.ContentReady || pCity == null || pCity.jobs == null) return;
                try
                {
                    foreach (WorkJob job in _jobs)
                    {
                        int wanted = Math.Max(0, Math.Min(12, job.Wanted(pCity)));
                        if (wanted == 0 || !HasWorkplace(pCity, job)) continue;
                        __instance.addToJob(_assets[job.Id], pCity.jobs, wanted, wanted, 0);
                    }
                }
                catch (Exception e) { MfeLog.Throttled("working jobs", e); }
            }
        }

        public static bool HasWorkplace(City pCity, WorkJob pJob)
        {
            if (pJob.Workplaces == null) return true;
            foreach (string type in pJob.Workplaces)
                if (pCity.hasBuildingType(type, true, null)) return true;
            return false;
        }

        public static Building Workplace(Actor pActor, WorkJob pJob)
        {
            City city = pActor.city;
            if (city == null || pJob.Workplaces == null) return null;
            foreach (string type in pJob.Workplaces)
            {
                Building b = city.getBuildingOfType(type, true, true, false, null);
                if (b != null && b.isAlive()) return b;
            }
            return null;
        }

        // ---- what a finished shift produces ---------------------------------------------------------------------------
        public static void FinishShift(Actor pActor, string pJobId)
        {
            WorkJob job = Get(pJobId);
            City city = pActor.city;
            if (job == null || !Mfe.IsAlive(city)) return;
            job.Produce(pActor, city);
            pActor.data.change(ProfessionSystem.KeySkill, 1, 0, 100);         // practice makes perfect
            Shifts++;
        }

        private static int Adults(City pCity) { return Math.Max(1, pCity.getPopulationPeople()); }
        private static int Skill(Actor pActor) { return ProfessionSystem.Skill(pActor); }

        private static void Smelt(City pCity, int pBatches, bool pSteelFirst) { ProductionSystem.Smelt(pCity, pBatches, pSteelFirst); }

        private static void Trade(Actor pActor, City pCity)
        {
            float income = 1f + Skill(pActor) / 50f;
            if (pCity.countBuildingsType("type_market") > 0) income *= 1.5f;
            income *= 1f + 0.25f * GuildSystem.Level(pCity, GuildLibrary.Merchant);
            if (SpecializationSystem.Of(pCity) == Specialization.Desert) income *= 1.3f;
            Ledger.Add(pCity, Goods.Gold, ProductionSystem.Roll(income * MfeConfig.ResourceRate));
        }

        private static void Fish(Actor pActor, City pCity)
        {
            if (!Ledger.VanillaExists("fish") || !pCity.hasStockpiles() || pCity.getResourcesAmount("fish") >= FarmingSystem.StorageCap(pCity)) return;
            pCity.addResourcesToRandomStockpile("fish", ProductionSystem.Roll((1.2f + Skill(pActor) / 60f) * MfeConfig.ResourceRate));
        }

        private static void Heal(Actor pActor, City pCity)
        {
            int left = 3;
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count && left > 0; i++)
            {
                Actor a = units[i];
                if (!Mfe.IsAlive(a) || a.isFighting()) continue;
                int max = a.getMaxHealth();
                if (max <= 0 || a.getHealth() >= max) continue;
                a.restoreHealth(Math.Max(2, (int)(max * 0.15f)));
                if (a.hasStatus("cough")) a.finishStatusEffect("cough");
                left--;
            }
        }

        private static void Bless(Actor pActor, City pCity)
        {
            List<Actor> units = pCity.units;
            for (int i = 0; i < 4 && units.Count > 0; i++)
            {
                Actor a = units[Mfe.Rand(0, units.Count)];
                if (!Mfe.IsAlive(a)) continue;
                a.setHappiness(a.getHappiness() + 5, true);
                a.restoreHealth(Math.Max(1, a.getMaxHealth() / 20));
            }
        }

        private static void Study(Actor pActor, City pCity)
        {
            pActor.data.change(ProfessionSystem.KeySkill, 1, 0, 100);
            if (Mfe.Chance(0.15f * MfeConfig.RareRate)) Ledger.Add(pCity, Goods.ManaHerb, 1);
        }
    }

    /// <summary>Find the citizen's workplace in its city and make it the building target.</summary>
    public sealed class BehMfeFindWorkplace : BehaviourActionActor
    {
        private readonly string _job;
        public BehMfeFindWorkplace(string pJob) { _job = pJob; }

        public override BehResult execute(Actor pActor)
        {
            WorkJob job = WorkSystem.Get(_job);
            Building place = job != null ? WorkSystem.Workplace(pActor, job) : null;
            if (place == null) return BehResult.Stop;
            pActor.beh_building_target = place;
            return BehResult.Continue;
        }
    }

    /// <summary>The end of a work shift: the goods (or service) of the job.</summary>
    public sealed class BehMfeFinishShift : BehaviourActionActor
    {
        private readonly string _job;
        public BehMfeFinishShift(string pJob) { _job = pJob; }

        public override BehResult execute(Actor pActor)
        {
            try { WorkSystem.FinishShift(pActor, _job); }
            catch (Exception e) { MfeLog.Throttled("work shift", e); }
            return BehResult.Continue;
        }
    }
}
