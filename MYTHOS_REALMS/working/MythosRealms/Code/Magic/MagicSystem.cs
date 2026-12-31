using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Gives casters a school of magic and advances them Novice → Adept → Archmage.
    ///
    ///   Novice   – on joining a caster profession or class
    ///   Adept    – skill 45+ (or adventurer level 18+) and a Mage Guild level 2+ (temple for holy magic)
    ///   Archmage – skill 90+ (or adventurer level 40+), a Magic Academy level 2+, and a world-wide cap of
    ///              roughly one archmage per three kingdoms. Very powerful magic stays rare.
    ///
    /// School choice follows the land and the people: desert cities lean to fire, coasts to ice and
    /// lightning, forests to nature, ley lines to arcane, corrupted lands to dark; priests, healers and
    /// paladins study holy magic.
    /// </summary>
    public sealed class MagicSystem : IUnitVisitor
    {
        public const string KeySchool = "mfe_school";
        public const string KeyTier = "mfe_school_tier";

        public bool Enabled { get { return MfeConfig.Magic && MagicLibrary.Registered; } }

        private static int _archmages;
        private static int _archmagesBuilding;
        public static int Archmages { get { return _archmages; } }

        private static int _kingdoms = 1;

        public void BeginPass()
        {
            _archmagesBuilding = 0;
            _kingdoms = 0;
            foreach (Kingdom k in World.world.kingdoms.list) if (Mfe.IsAlive(k)) _kingdoms++;
        }
        public void EndPass() { _archmages = _archmagesBuilding; }

        public void Visit(Actor pActor)
        {
            if (pActor.isBaby()) return;
            bool caster = IsCaster(pActor);
            string school;
            pActor.data.get(KeySchool, out school, null);
            if (!caster)
            {
                if (!string.IsNullOrEmpty(school)) Forget(pActor, school);
                return;
            }
            if (string.IsNullOrEmpty(school) || MagicLibrary.Get(school) == null)
            {
                school = Choose(pActor);
                pActor.data.set(KeySchool, school);
                pActor.data.set(KeyTier, 0);
            }
            int tier;
            pActor.data.get(KeyTier, out tier, 0);
            int target = Promotion(pActor, school, tier);
            if (target > tier)
            {
                tier = target;
                pActor.data.set(KeyTier, tier);
                if (tier == 2)
                    Mfe.Notify(Mfe.Name(pActor) + " of " + Mfe.Name(pActor.city) + " has become an Archmage of " + MagicLibrary.Get(school).Name + "!", "#B48CFF");
                else
                    Chronicle.Add(Mfe.Name(pActor) + " became an Adept of " + MagicLibrary.Get(school).Name);
            }
            if (tier == 2) _archmagesBuilding++;
            Apply(pActor, school, tier);

            // Mage guilds occasionally empower their members.
            if (GuildSystem.Level(pActor.city, GuildLibrary.Mage) >= 2 && Mfe.Chance(0.03f)) pActor.addStatusEffect("spell_boost");
        }

        /// <summary>Give a caster a school and a tier right away (spawn menu).</summary>
        public static void Awaken(Actor pActor, int pTier)
        {
            if (!MfeConfig.Magic || !Mfe.IsAlive(pActor)) return;
            string school;
            pActor.data.get(KeySchool, out school, null);
            if (string.IsNullOrEmpty(school) || MagicLibrary.Get(school) == null)
            {
                school = Choose(pActor);
                pActor.data.set(KeySchool, school);
            }
            int tier = Mfe.Clamp(pTier, 0, 2);
            pActor.data.set(KeyTier, tier);
            Apply(pActor, school, tier);
        }

        public static bool IsCaster(Actor pActor)
        {
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            if (prof != null && (prof.Category == ProfessionCategory.Magic || prof.Id == ProfessionLibrary.Priest
                                 || prof.Id == ProfessionLibrary.Healer || prof.Id == ProfessionLibrary.Paladin)) return true;
            if (AdventurerSystem.IsAdventurer(pActor))
            {
                string cls;
                pActor.data.get(AdventurerSystem.KeyClass, out cls, null);
                AdventurerClass c = AdventurerLibrary.GetClass(cls);
                if (c != null && (c.Caster || c.Id == "paladin")) return true;
                // v2.4.0: every hero awakens a spell school of its class at level 11 (ClassSchool)
                if (c != null && AdventurerSystem.Level(pActor) >= SkillSystem.Skill2Level) return true;
            }
            return false;
        }

        /// <summary>The spell school a fighting class learns at level 11 (casters choose theirs as before).</summary>
        public static string ClassSchool(string pClass)
        {
            switch (pClass)
            {
                case "warrior": case "berserker": return MagicLibrary.Fire;
                case "knight": case "paladin": return MagicLibrary.Holy;
                case "archer": return MagicLibrary.Lightning;
                case "ranger": case "druid": return MagicLibrary.Nature;
                case "assassin": return MagicLibrary.Dark;
                case "bard": return MagicLibrary.Arcane;
                default: return null;
            }
        }

        private static string Choose(Actor pActor)
        {
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            string cls;
            pActor.data.get(AdventurerSystem.KeyClass, out cls, null);
            bool holy = (prof != null && (prof.Id == ProfessionLibrary.Priest || prof.Id == ProfessionLibrary.Paladin))
                        || cls == "priest" || cls == "paladin";
            if (holy) return MagicLibrary.Holy;
            string bySchool = ClassSchool(cls);
            if (bySchool != null && AdventurerSystem.IsAdventurer(pActor)) return bySchool;
            if (cls == "druid") return MagicLibrary.Nature;      // druids are bound to the wild
            if ((prof != null && prof.Id == ProfessionLibrary.Healer) || cls == "healer")
                return Mfe.Chance(0.7f) ? MagicLibrary.Holy : MagicLibrary.Nature;

            List<string> pool = new List<string> { MagicLibrary.Fire, MagicLibrary.Ice, MagicLibrary.Lightning, MagicLibrary.Arcane, MagicLibrary.Nature };
            switch (pActor.hasCity() ? SpecializationSystem.Of(pActor.city) : Specialization.None)
            {
                case Specialization.Desert: pool.Add(MagicLibrary.Fire); pool.Add(MagicLibrary.Fire); break;
                case Specialization.Coastal: pool.Add(MagicLibrary.Ice); pool.Add(MagicLibrary.Lightning); break;
                case Specialization.Forest: pool.Add(MagicLibrary.Nature); pool.Add(MagicLibrary.Nature); break;
                case Specialization.Mountain: pool.Add(MagicLibrary.Lightning); pool.Add(MagicLibrary.Fire); break;
                case Specialization.Magical: pool.Add(MagicLibrary.Arcane); pool.Add(MagicLibrary.Arcane); pool.Add(MagicLibrary.Dark); break;
            }
            string species = pActor.asset != null ? RaceLibrary.Kin(pActor.asset.id) ?? string.Empty : string.Empty;
            if (pActor.asset != null && pActor.asset.id == RaceLibrary.WildHunt) { pool.Add(MagicLibrary.Ice); pool.Add(MagicLibrary.Ice); }
            if (species == "elf") { pool.Add(MagicLibrary.Nature); pool.Add(MagicLibrary.Arcane); }
            if (species == "orc") { pool.Add(MagicLibrary.Fire); pool.Add(MagicLibrary.Dark); }
            if (species == "dwarf") { pool.Add(MagicLibrary.Fire); pool.Add(MagicLibrary.Lightning); }
            WorldTile tile = pActor.current_tile;
            if (tile != null && tile.Type != null && (tile.Type.biome_id == "biome_corrupted" || tile.Type.biome_id == "biome_infernal"))
                pool.Add(MagicLibrary.Dark);
            if (Mfe.Chance(0.05f)) pool.Add(MagicLibrary.Dark);
            return Mfe.Pick(pool);
        }

        private static int Promotion(Actor pActor, string pSchool, int pTier)
        {
            if (pTier >= 2) return pTier;
            int skill = ProfessionSystem.Skill(pActor);
            int advLevel = AdventurerSystem.IsAdventurer(pActor) ? AdventurerSystem.Level(pActor) : 0;
            City city = pActor.city;
            if (pTier == 0)
            {
                bool school = GuildSystem.Level(city, GuildLibrary.Mage) >= 2 || GuildSystem.Level(city, GuildLibrary.Academy) >= 1
                              || (pSchool == MagicLibrary.Holy && city.countBuildingsType("type_temple") > 0);
                if (school && (skill >= 45 || advLevel >= 18)) return 1;
                return 0;
            }
            int cap = Math.Max(1, _kingdoms / 3);
            if (_archmages + _archmagesBuilding >= cap) return 1;
            if (GuildSystem.Level(city, GuildLibrary.Academy) < 2) return 1;
            if ((skill >= 90 || advLevel >= 40) && Mfe.Chance(0.05f)) return 2;
            return 1;
        }

        private static void Apply(Actor pActor, string pSchool, int pTier)
        {
            string wanted = MagicLibrary.TraitId(pSchool, pTier);
            if (pActor.hasTrait(wanted)) return;
            foreach (MagicSchool s in MagicLibrary.Schools)
                for (int t = 0; t < 3; t++)
                {
                    string id = MagicLibrary.TraitId(s.Id, t);
                    if (id != wanted && pActor.hasTrait(id)) pActor.removeTrait(id);
                }
            pActor.addTrait(wanted);
            pActor.setStatsDirty();
        }

        private static void Forget(Actor pActor, string pSchool)
        {
            for (int t = 0; t < 3; t++)
            {
                string id = MagicLibrary.TraitId(pSchool, t);
                if (pActor.hasTrait(id)) pActor.removeTrait(id);
            }
            pActor.data.set(KeySchool, string.Empty);
            pActor.data.set(KeyTier, 0);
        }

        /// <summary>Casters learn from combat.</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (!MfeConfig.Magic) return;
            string school;
            pKiller.data.get(KeySchool, out school, null);
            if (!string.IsNullOrEmpty(school) && Mfe.Chance(0.3f)) pKiller.data.change(ProfessionSystem.KeySkill, 1, 0, 100);
        }
    }
}
