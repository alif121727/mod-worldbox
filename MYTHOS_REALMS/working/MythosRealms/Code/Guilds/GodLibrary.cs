using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class GodDef
    {
        public string Id;
        public string Name;
        public string Title;
        public string Blessing;
        /// <summary>Hero classes the god's temple hires, with the guild level each needs.</summary>
        public object[] Classes;
        public Action<ActorTrait> Stats;
        /// <summary>The greater Divine God deity this local patron represents.</summary>
        public string DivineDeityId;
        public string TraitId { get { return "mfe_bless_" + Id; } }
    }

    /// <summary>
    /// Temples of the gods (Majesty-style). When a city's Temple Order is founded (or its Grand Temple stands), the city
    /// dedicates itself to one god, chosen by its people and land; the Blood Knight Order always serves the Blood God.
    /// The god decides which heroes the Grand Temple hires (<see cref="GuildSpawnerSystem"/>) and grants a blessing trait
    /// to those heroes and to fighters who pray at the city's temple or shrine (<see cref="TownLifeSystem"/>).
    ///   Valorn    God of War              warriors, berserkers, paladins        +damage, +armor
    ///   Lumina    Goddess of Light        healers, priests, paladins            +health, +armor
    ///   Mortis    God of Death            assassins, priests, wizards           +critical chance, +damage
    ///   Sylvara   Goddess of the Wild     rangers, archers, healers             +speed, +health
    ///   Sanguis   the Blood God (chaos)   berserkers, assassins, knights        +damage, +speed
    /// </summary>
    public static class GodLibrary
    {
        public const string KeyGod = "mfe_god";
        private static readonly List<GodDef> _all = new List<GodDef>();
        private static readonly Dictionary<string, GodDef> _byId = new Dictionary<string, GodDef>();
        public static IList<GodDef> All { get { return _all; } }

        static GodLibrary()
        {
            G("valorn", "Valorn", "God of War", "Blessing of Valorn: battle-hardened.", new object[] { "warrior", 1, "berserker", 1, "paladin", 2 },
                t => { t.base_stats["damage"] = 4f; t.base_stats["armor"] = 2f; });
            G("lumina", "Lumina", "Goddess of Light", "Blessing of Lumina: the light mends wounds.", new object[] { "healer", 1, "priest", 1, "paladin", 2 },
                t => { t.base_stats["health"] = 40f; t.base_stats["armor"] = 2f; });
            G("mortis", "Mortis", "God of Death", "Blessing of Mortis: death guides the blade.", new object[] { "assassin", 1, "priest", 1, "wizard", 2 },
                t => { t.base_stats["critical_chance"] = 0.06f; t.base_stats["damage"] = 3f; });
            G("sylvara", "Sylvara", "Goddess of the Wild", "Blessing of Sylvara: swift as the forest wind.", new object[] { "ranger", 1, "archer", 1, "druid", 2, "healer", 2 },
                t => { t.base_stats["speed"] = 4f; t.base_stats["health"] = 20f; });
            G("sanguis", "Sanguis", "the Blood God", "Blessing of Sanguis: blood calls for blood.", new object[] { "berserker", 1, "assassin", 1, "knight", 2 },
                t => { t.base_stats["damage"] = 6f; t.base_stats["speed"] = 2f; });
        }

        private static void G(string pId, string pName, string pTitle, string pBlessing, object[] pClasses, Action<ActorTrait> pStats)
        {
            GodDef def = new GodDef { Id = pId, Name = pName, Title = pTitle, Blessing = pBlessing, Classes = pClasses, Stats = pStats };
            def.DivineDeityId = DivineDeityFor(pId);
            _all.Add(def);
            _byId[pId] = def;
        }

        private static string DivineDeityFor(string pId)
        {
            switch (pId)
            {
                case "valorn": return "thor_asgard";
                case "lumina": return "amaterasu_shinto";
                case "mortis": return "anubis_egyptian";
                case "sylvara": return "artemis_greek";
                case "sanguis": return "khorne_chaos";
                default: return null;
            }
        }

        public static GodDef Get(string pId)
        {
            GodDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }

        public static void Register()
        {
            foreach (GodDef god in _all)
            {
                if (AssetManager.traits.get(god.TraitId) != null) continue;
                ActorTrait t = TraitFactory.Create(god.TraitId, "MedievalFantasy/Icons/Guilds/priest", AdventurerLibrary.Group, 60);
                god.Stats(t);
                TraitFactory.Add(t, "Blessed by " + god.Name, god.Blessing + " (" + god.Name + ", " + god.Title + ")");
            }
        }

        /// <summary>The city's god, chosen the first time it is asked (once the city has a Temple Order or a temple).</summary>
        public static GodDef Of(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return null;
            string id;
            pCity.data.get(KeyGod, out id, null);
            GodDef god = Get(id);
            if (god != null) return god;
            bool temple = GuildSystem.Level(pCity, GuildLibrary.Priest) > 0 || FantasyBuildings.Count(pCity, FantasyBuildings.GrandTemple) > 0
                          || FantasyBuildings.Count(pCity, FantasyBuildings.Temple) > 0;
            if (!temple) return null;
            god = Choose(pCity);
            pCity.data.set(KeyGod, god.Id);
            Chronicle.Add(Mfe.Name(pCity) + " dedicated its temple to " + god.Name + ", " + god.Title);
            MythosRealms.MythosDivineBridge.OnPatronChosen(pCity, god);
            return god;
        }

        private static GodDef Choose(City pCity)
        {
            ActorAsset species = pCity.getActorAsset();
            string race = species != null ? species.id : string.Empty;
            if (race == RaceLibrary.DarkKnight) return Get("sanguis");
            race = RaceLibrary.Kin(race) ?? string.Empty;                       // the Wild Hunt worship as elves
            List<GodDef> pool = new List<GodDef> { Get("valorn"), Get("lumina"), Get("mortis"), Get("sylvara") };
            if (race.Contains("elf")) { pool.Add(Get("sylvara")); pool.Add(Get("sylvara")); pool.Add(Get("lumina")); }
            else if (race.Contains("dwarf")) { pool.Add(Get("valorn")); pool.Add(Get("valorn")); }
            else if (race.Contains("orc")) { pool.Add(Get("valorn")); pool.Add(Get("mortis")); pool.Add(Get("sanguis")); }
            else { pool.Add(Get("lumina")); pool.Add(Get("valorn")); }
            switch (SpecializationSystem.Of(pCity))
            {
                case Specialization.Forest: pool.Add(Get("sylvara")); break;
                case Specialization.Mountain: pool.Add(Get("valorn")); break;
                case Specialization.Magical: pool.Add(Get("mortis")); pool.Add(Get("lumina")); break;
                case Specialization.Plains: pool.Add(Get("lumina")); break;
            }
            return Mfe.Pick(pool);
        }

        /// <summary>Give the city god's blessing to a hero or fighter.</summary>
        public static void Bless(Actor pActor, City pCity)
        {
            GodDef god = Of(pCity);
            if (god == null || !Mfe.IsAlive(pActor) || pActor.hasTrait(god.TraitId)) return;
            foreach (GodDef other in _all) if (other != god && pActor.hasTrait(other.TraitId)) pActor.removeTrait(other.TraitId);
            pActor.addTrait(god.TraitId);
        }
    }
}
