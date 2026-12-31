using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class MagicSchool
    {
        public string Id;
        public string Name;
        public string Icon;
        public string Description;
        /// <summary>Vanilla spell ids unlocked at each tier (index 0 = Novice).</summary>
        public string[][] Spells;
        /// <summary>On-hit effect per tier (null = none).</summary>
        public string[] Effects;
    }

    /// <summary>
    /// Seven schools of magic × three tiers (Novice, Adept, Archmage) = 21 traits in the "Magic" group.
    /// Each trait grants mana and spell skill, unlocks the game's own spells (fireball, lightning, cure,
    /// curse, summon skeletons, teleport...) and, from Adept, an on-hit effect. Ice has no vanilla spell,
    /// so ice mages freeze what they strike instead.
    /// </summary>
    public static class MagicLibrary
    {
        public const string Group = "mfe_magic";
        public const string Prefix = "mfe_magic_";
        public static readonly string[] TierNames = { "Novice", "Adept", "Archmage" };

        public const string Fire = "fire", Ice = "ice", Lightning = "lightning", Holy = "holy", Dark = "dark", Nature = "nature", Arcane = "arcane";

        private static readonly List<MagicSchool> _schools = new List<MagicSchool>();
        private static readonly Dictionary<string, MagicSchool> _byId = new Dictionary<string, MagicSchool>();
        private static bool _registered;

        public static IList<MagicSchool> Schools { get { return _schools; } }
        public static bool Registered { get { return _registered; } }

        static MagicLibrary()
        {
            S(Fire, "Fire Magic", "MedievalFantasy/Icons/Magic/fire", "Flames and fireballs.",
                new[] { new[] { "cast_fire" }, new[] { "cast_fire" }, new[] { "cast_fire", "summon_lightning" } },
                new[] { null, WeaponEffects.Burn, WeaponEffects.Burn });
            S(Ice, "Ice Magic", "MedievalFantasy/Icons/Magic/ice", "Frost that slows and freezes.",
                new[] { new string[0], new[] { "cast_silence" }, new[] { "cast_silence", "summon_tornado" } },
                new[] { WeaponEffects.Freeze, WeaponEffects.Freeze, WeaponEffects.Freeze });
            S(Lightning, "Lightning Magic", "MedievalFantasy/Icons/Magic/lightning", "Calls down the storm.",
                new[] { new string[0], new[] { "summon_lightning" }, new[] { "summon_lightning", "summon_tornado" } },
                new[] { WeaponEffects.Shock, WeaponEffects.Shock, WeaponEffects.Shock });
            S(Holy, "Holy Magic", "MedievalFantasy/Icons/Magic/holy", "Healing, shields and the bane of the undead.",
                new[] { new[] { "cast_cure" }, new[] { "cast_cure", "cast_shield" }, new[] { "cast_cure", "cast_shield" } },
                new[] { null, WeaponEffects.Holy, WeaponEffects.Holy });
            S(Dark, "Dark Magic", "MedievalFantasy/Icons/Magic/dark", "Curses, blood rain and the raising of the dead.",
                new[] { new[] { "cast_curse" }, new[] { "cast_curse", "spawn_skeleton" }, new[] { "cast_curse", "spawn_skeleton", "cast_blood_rain" } },
                new[] { null, WeaponEffects.Drain, WeaponEffects.Drain });
            S(Nature, "Nature Magic", "MedievalFantasy/Icons/Magic/nature", "Growth, healing and the wrath of storms.",
                new[] { new[] { "cast_grass_seeds" }, new[] { "spawn_vegetation", "cast_cure" }, new[] { "spawn_vegetation", "cast_cure", "summon_tornado" } },
                new[] { null, null, WeaponEffects.Crush });
            S(Arcane, "Arcane Magic", "MedievalFantasy/Icons/Magic/arcane", "Pure magic: wards, silence and teleportation.",
                new[] { new[] { "cast_shield" }, new[] { "cast_shield", "teleport", "cast_silence" }, new[] { "cast_shield", "teleport", "cast_silence" } },
                new[] { null, WeaponEffects.Arcane, WeaponEffects.Arcane });
        }

        private static void S(string pId, string pName, string pIcon, string pDesc, string[][] pSpells, string[] pEffects)
        {
            MagicSchool s = new MagicSchool { Id = pId, Name = pName, Icon = pIcon, Description = pDesc, Spells = pSpells, Effects = pEffects };
            _schools.Add(s);
            _byId[pId] = s;
        }

        public static MagicSchool Get(string pId)
        {
            MagicSchool s;
            return pId != null && _byId.TryGetValue(pId, out s) ? s : null;
        }

        public static string TraitId(string pSchool, int pTier) { return Prefix + pSchool + "_" + (pTier + 1); }

        public static void Register()
        {
            if (_registered) return;
            TraitFactory.AddGroup(Group, "#8A6CF0");
            float[] mana = { 30f, 80f, 180f };
            float[] skill = { 0.1f, 0.25f, 0.5f };
            float[] intel = { 2f, 5f, 10f };
            float[] health = { 0f, 30f, 120f };
            float[] damage = { 0f, 5f, 15f };
            Rarity[] rarity = { Rarity.R0_Normal, Rarity.R1_Rare, Rarity.R3_Legendary };
            int priority = 85;
            foreach (MagicSchool school in _schools)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    ActorTrait trait = TraitFactory.Create(TraitId(school.Id, tier), school.Icon, Group, priority--);
                    trait.rarity = rarity[tier];
                    trait.base_stats["mana"] = mana[tier];
                    trait.base_stats["skill_spell"] = skill[tier];
                    trait.base_stats["intelligence"] = intel[tier];
                    if (health[tier] > 0f) trait.base_stats["health"] = health[tier];
                    if (damage[tier] > 0f) trait.base_stats["damage"] = damage[tier];
                    foreach (string spell in school.Spells[tier])
                        if (AssetManager.spells.get(spell) != null) trait.addSpell(spell);
                    AttackAction effect = WeaponEffects.Get(school.Effects[tier]);
                    if (effect != null) trait.action_attack_target = effect;
                    TraitFactory.Add(trait, school.Name + " (" + TierNames[tier] + ")", school.Description + (tier == 2 ? " Mastery few ever reach." : ""));
                }
            }
            _registered = true;
        }
    }
}
