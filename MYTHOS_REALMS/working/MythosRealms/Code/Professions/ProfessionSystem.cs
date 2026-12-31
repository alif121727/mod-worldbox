using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Gives every adult citizen a profession and keeps per-city head counts for the economy.
    ///
    ///  * Kings and city leaders are Nobles; guild masters, adventurers and thieves keep their special roles.
    ///  * Vanilla warriors become Soldiers, Guards, Archers, Warriors, Knights, Rangers, Paladins or Royal Guards
    ///    depending on their weapon, the city's guilds and whether the city is the capital.
    ///  * Everyone else takes the civilian job the city needs most right now (farmers first; miners in mountains,
    ///    fishermen on coasts, mages where a Mage Guild exists...), so the workforce follows the land and the guilds.
    ///  * v2.4.0: civilians take the profession of the job they really do (WorkSystem: vanilla jobs and the mod's working
    ///    jobs); only citizens without a job get a needs-based label, and never a crafting one (that needs the job).
    ///  * Skill (data "mfe_skill", 0-100) grows with time in the job and drives crafting quality and magic.
    /// </summary>
    public sealed class ProfessionSystem : IUnitVisitor
    {
        public const string KeySkill = "mfe_skill";
        private const string KeySince = "mfe_prof_since";

        public bool Enabled { get { return MfeConfig.Professions && ProfessionLibrary.Registered; } }

        private static Dictionary<long, Dictionary<string, int>> _counts = new Dictionary<long, Dictionary<string, int>>();
        private static Dictionary<long, Dictionary<string, int>> _building = new Dictionary<long, Dictionary<string, int>>();
        private static readonly Dictionary<long, int> _adults = new Dictionary<long, int>();

        public static int Count(City pCity, string pProfession)
        {
            if (pCity == null || pCity.data == null) return 0;
            Dictionary<string, int> counts;
            int n;
            if (_counts.TryGetValue(pCity.data.id, out counts) && counts.TryGetValue(pProfession, out n)) return n;
            return 0;
        }

        public static int Skill(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return 0;
            int skill;
            pActor.data.get(KeySkill, out skill, 0);
            return skill;
        }

        public void BeginPass()
        {
            _building = new Dictionary<long, Dictionary<string, int>>();
            _adults.Clear();
        }

        public void EndPass() { _counts = _building; }

        public void Visit(Actor pActor)
        {
            if (pActor.isBaby()) return;
            City city = pActor.city;
            long cityId = city.data.id;
            int adults;
            _adults.TryGetValue(cityId, out adults);
            _adults[cityId] = adults + 1;

            ProfessionDef current = ProfessionLibrary.Of(pActor);
            string wanted = Desired(pActor, city, current);
            if (wanted != null && (current == null || current.Id != wanted)) current = Assign(pActor, wanted);
            if (current == null) return;
            if (current.Id == ProfessionLibrary.GuildMaster && !pActor.hasTrait(current.TraitId)) pActor.addTrait(current.TraitId);
            UnitLooks.Refresh(pActor);

            Dictionary<string, int> counts;
            if (!_building.TryGetValue(cityId, out counts)) { counts = new Dictionary<string, int>(); _building[cityId] = counts; }
            int n;
            counts.TryGetValue(current.Id, out n);
            counts[current.Id] = n + 1;

            // Practice makes perfect: slow skill growth, faster in a city with the matching guild.
            if (Mfe.Chance(0.25f * MfeConfig.CitySpeed)) pActor.data.change(KeySkill, 1, 0, 100);
        }

        /// <summary>The profession this citizen should hold, or null to keep the current one.</summary>
        private static string Desired(Actor pActor, City pCity, ProfessionDef pCurrent)
        {
            if (pActor.data.hasFlag(Spawner.FlagManual) && pCurrent != null) return null; // placed by the player: keep their role
            if (pActor.isKing() || pActor.isCityLeader()) return ProfessionLibrary.Noble;
            if (pActor.data.hasFlag(GuildSystem.FlagGuildMaster) || AdventurerSystem.IsAdventurer(pActor)) return null;
            if (pActor.data.hasFlag(ThievesSystem.FlagThief)) return ProfessionLibrary.Assassin;

            if (pActor.isWarrior()) return Military(pActor, pCity, pCurrent);

            // v2.4.0: the profession follows the citizen's real job (WorkSystem): vanilla farmers are Farmers, the
            // mod's working jobs (blacksmith, tailor, merchant...) give their own profession.
            string real = WorkSystem.ProfessionForJob(pActor, pCurrent);
            if (real != null) return pCurrent != null && pCurrent.Id == real ? null : real;
            // a crafting profession is only held while doing that job
            if (pCurrent != null && WorkSystem.HasJobFor(pCurrent.Id)) return Civilian(pCity);
            if (pCurrent != null && (pCurrent.Category == ProfessionCategory.Military || pCurrent.Category == ProfessionCategory.Elite
                                     || pCurrent.Id == ProfessionLibrary.Noble || pCurrent.Id == ProfessionLibrary.Assassin))
                return Civilian(pCity); // left the army or lost a title
            if (pCurrent != null)
            {
                // Rarely retrain when the city badly needs other workers.
                return Mfe.Chance(0.01f) ? Civilian(pCity) : null;
            }
            return Civilian(pCity);
        }

        private static string Military(Actor pActor, City pCity, ProfessionDef pCurrent)
        {
            int warriorGuild = GuildSystem.Level(pCity, GuildLibrary.Warrior);
            int hunterGuild = GuildSystem.Level(pCity, GuildLibrary.Hunter);
            EquipmentAsset weapon = pActor.getWeaponAsset();
            bool ranged = weapon != null && weapon.attack_type == WeaponType.Range;
            int skill = Skill(pActor);
            int level = pActor.data.level;

            if (pCurrent != null && pCurrent.Category == ProfessionCategory.Elite) return null; // elites keep their rank
            if (pCity.isCapitalCity() && warriorGuild >= 3 && level >= 4 && Mfe.Chance(0.2f)) return ProfessionLibrary.RoyalGuard;
            if (warriorGuild >= 3 && pActor.hasReligion() && pCity.countBuildingsType("type_temple") > 0 && skill >= 40 && Mfe.Chance(0.15f)) return ProfessionLibrary.Paladin;
            if (ranged) return hunterGuild >= 2 && skill >= 30 ? ProfessionLibrary.Ranger : ProfessionLibrary.Archer;
            if (warriorGuild >= 2 && (skill >= 35 || level >= 5) && Mfe.Chance(0.3f)) return ProfessionLibrary.Knight;
            if (pCurrent != null && (pCurrent.Id == ProfessionLibrary.Warrior || pCurrent.Id == ProfessionLibrary.Guard || pCurrent.Id == ProfessionLibrary.Knight)) return null;
            if (warriorGuild >= 1) return ProfessionLibrary.Warrior;
            if (FantasyBuildings.Count(pCity, FantasyBuildings.GuardTower) > 0 && Mfe.Chance(0.4f)) return ProfessionLibrary.Guard;
            return pCurrent != null && pCurrent.Category == ProfessionCategory.Military ? null : ProfessionLibrary.Soldier;
        }

        private static readonly List<KeyValuePair<string, float>> _weights = new List<KeyValuePair<string, float>>();

        /// <summary>Pick the civilian job with the biggest gap between the city's need and its current workers.</summary>
        private static string Civilian(City pCity)
        {
            int adults = Math.Max(1, pCity.getPopulationPeople());
            Specialization spec = SpecializationSystem.Of(pCity);
            _weights.Clear();
            Need(pCity, ProfessionLibrary.Farmer, adults * 0.28f);
            Need(pCity, ProfessionLibrary.Woodcutter, adults * (spec == Specialization.Forest ? 0.1f : 0.06f));
            Need(pCity, ProfessionLibrary.Miner, adults * (spec == Specialization.Mountain ? 0.12f : 0.05f));
            if (SpecializationSystem.IsCoastal(pCity)) Need(pCity, ProfessionLibrary.Fisherman, adults * 0.08f);
            Need(pCity, ProfessionLibrary.Hunter, adults * (spec == Specialization.Forest ? 0.07f : 0.03f));
            Need(pCity, ProfessionLibrary.Herbalist, adults * (spec == Specialization.Magical || spec == Specialization.Forest ? 0.05f : 0.025f));
            Need(pCity, ProfessionLibrary.Builder, adults * 0.04f);
            Need(pCity, ProfessionLibrary.Mason, CityTiers.Of(pCity) >= CityTiers.Town ? adults * 0.025f : 0f);
            Need(pCity, ProfessionLibrary.Carpenter, adults * 0.025f);
            Need(pCity, ProfessionLibrary.Blacksmith, 1f + adults * 0.03f);
            Need(pCity, ProfessionLibrary.Armorer, GuildSystem.Level(pCity, GuildLibrary.Blacksmith) >= 1 ? 1f + adults * 0.015f : 0f);
            Need(pCity, ProfessionLibrary.Tailor, adults * 0.02f);
            Need(pCity, ProfessionLibrary.Merchant, adults * (pCity.countBuildingsType("type_market") > 0 ? 0.04f : 0.015f) * (1f + 0.3f * GuildSystem.Level(pCity, GuildLibrary.Merchant)));
            Need(pCity, ProfessionLibrary.Trader, GuildSystem.Level(pCity, GuildLibrary.Merchant) >= 1 ? adults * 0.015f : 0f);
            Need(pCity, ProfessionLibrary.Alchemist, GuildSystem.Level(pCity, GuildLibrary.Alchemist) >= 1 ? 1f + adults * 0.015f : 0f);
            Need(pCity, ProfessionLibrary.Healer, adults * 0.015f);
            Need(pCity, ProfessionLibrary.Priest, pCity.countBuildingsType("type_temple") > 0 || FantasyBuildings.Count(pCity, FantasyBuildings.Temple) > 0 ? 1f + adults * 0.01f : 0f);
            if (MfeConfig.Magic)
            {
                Need(pCity, ProfessionLibrary.Mage, GuildSystem.Level(pCity, GuildLibrary.Mage) * (1f + adults * 0.01f));
                Need(pCity, ProfessionLibrary.Wizard, GuildSystem.Level(pCity, GuildLibrary.Academy) * 0.8f);
            }

            string best = ProfessionLibrary.Farmer;
            float bestGap = float.MinValue;
            foreach (KeyValuePair<string, float> pair in _weights)
            {
                float gap = pair.Value - Count(pCity, pair.Key) + Mfe.Rand() * 0.8f;
                if (gap > bestGap) { bestGap = gap; best = pair.Key; }
            }
            return best;
        }

        private static void Need(City pCity, string pProfession, float pTarget)
        {
            // professions with a working job are only given to citizens who do that job (WorkSystem)
            if (pTarget > 0f && !WorkSystem.HasJobFor(pProfession)) _weights.Add(new KeyValuePair<string, float>(pProfession, pTarget));
        }

        /// <summary>Set a citizen's profession (also used by the spawn menu).</summary>
        public static ProfessionDef Assign(Actor pActor, string pProfession)
        {
            ProfessionDef def = ProfessionLibrary.Get(pProfession);
            if (def == null || !Mfe.IsAlive(pActor)) return null;
            foreach (ProfessionDef other in ProfessionLibrary.All)
                if (other != def && pActor.hasTrait(other.TraitId)) pActor.removeTrait(other.TraitId);
            pActor.data.set(ProfessionLibrary.Key, def.Id);
            pActor.data.set(KeySince, (float)Math.Max(0, Mfe.Now));
            if (!pActor.hasTrait(def.TraitId)) pActor.addTrait(def.TraitId);
            pActor.setStatsDirty();
            UnitLooks.Refresh(pActor);
            return def;
        }
    }
}
