using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Recruits adventurers into cities that have an Adventurer Guild, levels them up and keeps
    /// per-city rosters (rebuilt every unit pass, so dead units fall out automatically).
    ///
    /// Adventurer data (all on the actor):
    ///   flag mfe_adv      is an adventurer          mfe_aclass  class id
    ///   mfe_alvl          adventurer level          mfe_axp     experience toward next level
    ///   mfe_aquests       quests completed          mfe_akills  monsters slain
    ///
    /// At level 31 (Expert) a hero is promoted to its advanced class (AdventurerLibrary.PromotionLevel).
    /// Experience comes from kills (Harmony postfix on Actor.newKillAction), quests, exploration and
    /// dungeon bosses. Each level-up heals the hero; reaching a new rank swaps the rank trait and lets
    /// the hero commission better equipment from the city's smiths.
    /// </summary>
    public sealed class AdventurerSystem : IUnitVisitor
    {
        public const string Flag = "mfe_adv";
        public const string KeyClass = "mfe_aclass";
        public const string KeyLevel = "mfe_alvl";
        public const string KeyXp = "mfe_axp";
        public const string KeyQuests = "mfe_aquests";
        public const string KeyKills = "mfe_akills";

        public bool Enabled { get { return MfeConfig.Adventurers && AdventurerLibrary.Registered; } }

        private static Dictionary<long, List<Actor>> _rosters = new Dictionary<long, List<Actor>>();
        private static Dictionary<long, List<Actor>> _building = new Dictionary<long, List<Actor>>();
        private static readonly List<Actor> _all = new List<Actor>();
        private static readonly List<Actor> _allBuilding = new List<Actor>();
        private readonly Dictionary<long, int> _adults = new Dictionary<long, int>();

        public static IList<Actor> All { get { return _all; } }

        public static bool IsAdventurer(Actor pActor)
        {
            return pActor != null && pActor.data != null && pActor.data.hasFlag(Flag);
        }

        public static int Level(Actor pActor)
        {
            int level;
            pActor.data.get(KeyLevel, out level, 1);
            return level;
        }

        public static int CountIn(City pCity)
        {
            List<Actor> list;
            return pCity != null && pCity.data != null && _rosters.TryGetValue(pCity.data.id, out list) ? list.Count : 0;
        }

        public static IList<Actor> RosterOf(City pCity)
        {
            List<Actor> list;
            if (pCity != null && pCity.data != null && _rosters.TryGetValue(pCity.data.id, out list)) return list;
            return new List<Actor>();
        }

        public static int XpToNext(int pLevel) { return 30 + pLevel * 15 + pLevel * pLevel * 3 / 5; }

        public void BeginPass()
        {
            _building = new Dictionary<long, List<Actor>>();
            _allBuilding.Clear();
            _adults.Clear();
        }

        public void EndPass()
        {
            _rosters = _building;
            _all.Clear();
            _all.AddRange(_allBuilding);
        }

        public void Visit(Actor pActor)
        {
            if (pActor.isBaby()) return;
            City city = pActor.city;
            long cityId = city.data.id;
            int adults;
            _adults.TryGetValue(cityId, out adults);
            _adults[cityId] = adults + 1;

            if (IsAdventurer(pActor))
            {
                List<Actor> roster;
                if (!_building.TryGetValue(cityId, out roster)) { roster = new List<Actor>(); _building[cityId] = roster; }
                roster.Add(pActor);
                _allBuilding.Add(pActor);
                EnsureTraits(pActor);
                return;
            }
            TryRecruit(pActor, city);
        }

        private void TryRecruit(Actor pActor, City pCity)
        {
            int guild = GuildSystem.Level(pCity, GuildLibrary.Adventurer);
            if (guild <= 0) return;
            if (pActor.isKing() || pActor.isCityLeader() || pActor.hasArmy() || pActor.data.hasFlag(GuildSystem.FlagGuildMaster)
                || pActor.data.hasFlag(ThievesSystem.FlagThief)) return;
            if (!pActor.understandsHowToUseItems()) return;
            int adults = Math.Max(1, pActor.city.getPopulationPeople() - pActor.city.countPopulationChildren());
            int cap = Math.Max(1, adults * MfeConfig.AdventurerShare / 100 + guild);
            int current = CountIn(pCity);
            List<Actor> pending;
            if (_building.TryGetValue(pCity.data.id, out pending)) current = Math.Max(current, pending.Count);
            if (current >= cap) return;
            if (!Mfe.Chance(0.02f * guild * MfeConfig.CitySpeed)) return;
            Recruit(pActor, pCity);
            // v2.4.0: a new adventurer is kitted out for its class by the guild (spawned heroes already are)
            AdventurerClass cls = AdventurerLibrary.ClassOf(pActor);
            if (cls != null)
            {
                try { Spawner.Outfit(pActor, Spawner.ClassProfession(cls), pCity, guild >= 3 ? RarityTiers.Rare : RarityTiers.Uncommon); }
                catch (Exception e) { MfeLog.Throttled("adventurer outfit", e); }
            }
        }

        public static void Recruit(Actor pActor, City pCity)
        {
            AdventurerClass c = ChooseClass(pActor, pCity);
            pActor.data.addFlag(Flag);
            pActor.data.set(KeyClass, c.Id);
            pActor.data.set(KeyLevel, 1);
            pActor.data.set(KeyXp, 0);
            pActor.addTrait(c.TraitId);
            pActor.addTrait(AdventurerLibrary.RankFor(1).TraitId);
            pActor.setStatsDirty();
            Chronicle.Add(Mfe.Name(pActor) + " registered at the Adventurer Guild of " + Mfe.Name(pCity) + " as " + Mfe.A(c.Name));
        }

        /// <summary>Change an adventurer's class (spawn menu).</summary>
        public static void SetClass(Actor pActor, AdventurerClass pClass)
        {
            if (!IsAdventurer(pActor) || pClass == null) return;
            foreach (AdventurerClass other in AdventurerLibrary.Classes)
            {
                if (other == pClass) continue;
                if (pActor.hasTrait(other.TraitId)) pActor.removeTrait(other.TraitId);
                if (pActor.hasTrait(other.PromoTraitId)) pActor.removeTrait(other.PromoTraitId);
            }
            pActor.data.set(KeyClass, pClass.Id);
            if (!pActor.hasTrait(pClass.TraitId)) pActor.addTrait(pClass.TraitId);
            EnsureTraits(pActor);
            pActor.setStatsDirty();
            UnitLooks.Refresh(pActor);
        }

        /// <summary>Set an adventurer's level and matching rank (spawn menu).</summary>
        public static void SetLevel(Actor pActor, int pLevel)
        {
            if (!IsAdventurer(pActor)) return;
            pActor.data.set(KeyLevel, Mfe.Clamp(pLevel, 1, 99));
            pActor.data.set(KeyXp, 0);
            EnsureTraits(pActor);
            pActor.setStatsDirty();
            pActor.restoreHealthPercent(1f);
            UnitLooks.Refresh(pActor);
        }

        private static AdventurerClass ChooseClass(Actor pActor, City pCity)
        {
            List<AdventurerClass> weighted = new List<AdventurerClass>();
            foreach (AdventurerClass c in AdventurerLibrary.Classes)
            {
                if (c.Caster && !MfeConfig.Magic) continue;
                int weight = 2;
                if (c.Guild != null && GuildSystem.Level(pCity, c.Guild) > 0) weight += 3 + GuildSystem.Level(pCity, c.Guild);
                if (c.Guild == GuildLibrary.Thieves && GuildSystem.Level(pCity, GuildLibrary.Thieves) == 0) weight = 1;
                if (c.Guild == GuildLibrary.Academy && GuildSystem.Level(pCity, GuildLibrary.Academy) == 0) weight = 0;
                if ((c.Id == "priest" || c.Id == "paladin") && !pActor.hasReligion()) weight = 1;
                if (c.Id == "druid")
                {
                    // druids come from the wild places: forest cities, elves and alchemists' herb lore
                    if (SpecializationSystem.Of(pCity) == Specialization.Forest) weight += 3;
                    if (pActor.asset != null && RaceLibrary.Kin(pActor.asset.id) == "elf") weight += 2;
                    if (GuildSystem.Level(pCity, GuildLibrary.Alchemist) > 0) weight += 1;
                }
                if (c.Id == "bard" && FantasyBuildings.Count(pCity, FantasyBuildings.Tavern) + FantasyBuildings.Count(pCity, FantasyBuildings.Inn) > 0) weight += 2;
                EquipmentAsset weapon = pActor.getWeaponAsset();
                if (weapon != null && weapon.attack_type == WeaponType.Range && (c.Id == "archer" || c.Id == "ranger")) weight += 4;
                for (int i = 0; i < weight; i++) weighted.Add(c);
            }
            return Mfe.Pick(weighted) ?? AdventurerLibrary.Classes[0];
        }

        /// <summary>Repair traits if the player removed them in the editor or another mod cleared them.</summary>
        private static void EnsureTraits(Actor pActor)
        {
            string classId;
            pActor.data.get(KeyClass, out classId, null);
            AdventurerClass c = AdventurerLibrary.GetClass(classId);
            if (c != null && !pActor.hasTrait(c.TraitId)) pActor.addTrait(c.TraitId);
            // promotion trait follows the level (heroes saved before v2.4.0 are promoted on load)
            bool promoted = Level(pActor) >= AdventurerLibrary.PromotionLevel;
            if (c != null && promoted != pActor.hasTrait(c.PromoTraitId))
            {
                if (promoted) pActor.addTrait(c.PromoTraitId);
                else pActor.removeTrait(c.PromoTraitId);
                pActor.setStatsDirty();
                UnitLooks.Refresh(pActor);
            }
            if (promoted) MythosRealms.MythosDivineBridge.TryElevate(pActor);
            AdventurerRank rank = AdventurerLibrary.RankFor(Level(pActor));
            if (!pActor.hasTrait(rank.TraitId))
            {
                foreach (AdventurerRank other in AdventurerLibrary.Ranks)
                    if (other != rank && pActor.hasTrait(other.TraitId)) pActor.removeTrait(other.TraitId);
                pActor.addTrait(rank.TraitId);
            }
        }

        // ---- experience ----------------------------------------------------------------------
        public static void GrantXp(Actor pActor, int pAmount, string pReason)
        {
            if (!IsAdventurer(pActor) || pAmount <= 0 || !Mfe.IsAlive(pActor)) return;
            int xp, level;
            pActor.data.get(KeyXp, out xp, 0);
            pActor.data.get(KeyLevel, out level, 1);
            xp += (int)Math.Max(1, pAmount * MfeConfig.CitySpeed);
            int oldRank = AdventurerLibrary.RankIndex(level);
            bool leveled = false;
            while (xp >= XpToNext(level) && level < 99)
            {
                xp -= XpToNext(level);
                level++;
                leveled = true;
            }
            pActor.data.set(KeyXp, xp);
            pActor.data.set(KeyLevel, level);
            if (!leveled) return;

            pActor.restoreHealthPercent(1f);
            pActor.addRenown(level);
            int newRank = AdventurerLibrary.RankIndex(level);
            if (newRank != oldRank)
            {
                bool wasPromoted = pActor.hasTrait(AdventurerLibrary.ClassOf(pActor) != null ? AdventurerLibrary.ClassOf(pActor).PromoTraitId : string.Empty);
                EnsureTraits(pActor);
                AdventurerClass cls = AdventurerLibrary.ClassOf(pActor);
                if (!wasPromoted && cls != null && pActor.hasTrait(cls.PromoTraitId))
                    Mfe.Notify(Mfe.Name(pActor) + " the " + cls.Name + " was promoted to " + cls.PromoName + "!", "#FFD27A");
                pActor.setStatsDirty();
                AdventurerRank rank = AdventurerLibrary.Ranks[newRank];
                if (newRank >= 3)
                    Mfe.Notify(Mfe.Name(pActor) + " has become " + Mfe.A(rank.Name) + "!", newRank >= 5 ? "#FFB040" : "#E8C34A");
                else
                    Chronicle.Add(Mfe.Name(pActor) + " reached the rank of " + rank.Name);
                // Better gear for the new rank: Rare at Advanced, Epic at Master, Legendary for Legendary heroes.
                if (pActor.hasCity())
                    SmithingSystem.Commission(pActor, pActor.city, newRank >= 5 ? RarityTiers.Legendary : (newRank >= 4 ? RarityTiers.Epic : (newRank >= 2 ? RarityTiers.Rare : RarityTiers.Uncommon)));
            }
        }

        /// <summary>XP value of a kill, by how dangerous the victim was.</summary>
        public static int KillValue(Actor pDead)
        {
            if (pDead == null || pDead.asset == null) return 1;
            int value = 4 + pDead.data.level * 2;
            if (pDead.data.hasFlag(DungeonSystem.FlagBoss)) value += 120;
            else if (pDead.data.hasFlag(DungeonSystem.FlagMinion)) value += 12;
            if (IsAdventurer(pDead)) value += Level(pDead) * 3;
            if (!pDead.isSapient()) value = Math.Max(2, value / 2); // animals
            if (pDead.asset.id == "dragon" || pDead.asset.id == "zombie_dragon") value += 200;
            return value;
        }

        [HarmonyPatch(typeof(Actor), "newKillAction")]
        internal static class KillPatch
        {
            private static void Postfix(Actor __instance, Actor pDeadUnit)
            {
                try
                {
                    if (!Main.ContentReady || __instance == null || pDeadUnit == null || pDeadUnit.data == null) return;
                    if (IsAdventurer(__instance))
                    {
                        __instance.data.change(KeyKills, 1, 0, int.MaxValue);
                        GrantXp(__instance, KillValue(pDeadUnit), "kill");
                    }
                    QuestSystem.OnKill(__instance, pDeadUnit);
                    PartySystem.OnKill(__instance, pDeadUnit);
                    BountySystem.OnKill(__instance, pDeadUnit);
                    RaceLibrary.OnKill(__instance, pDeadUnit);
                    DungeonSystem.OnKill(__instance, pDeadUnit);
                    MagicSystem.OnKill(__instance, pDeadUnit);
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("kill hook", e);
                }
            }
        }
    }
}
