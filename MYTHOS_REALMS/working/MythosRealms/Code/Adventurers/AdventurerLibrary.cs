using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class AdventurerClass
    {
        public string Id;
        public string Name;
        public string Icon;
        public string Description;
        /// <summary>Party role shown in the class tooltip (fighter, tank, ranged, caster, support...).</summary>
        public string Role;
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public string[] CombatActions;
        /// <summary>Guild that trains this class (its presence makes the class likelier).</summary>
        public string Guild;
        public bool Caster;
        /// <summary>Always-on class ability (ClassPassiveSystem).</summary>
        public string PassiveName, PassiveText;

        /// <summary>The advanced class the hero becomes at <see cref="AdventurerLibrary.PromotionLevel"/>.</summary>
        public string PromoName, PromoText;
        public Dictionary<string, float> PromoStats = new Dictionary<string, float>();

        public AdventurerClass S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
        public AdventurerClass P(string pStat, float pValue) { PromoStats[pStat] = pValue; return this; }
        public AdventurerClass Passive(string pName, string pText) { PassiveName = pName; PassiveText = pText; return this; }
        public AdventurerClass Promo(string pName, string pText) { PromoName = pName; PromoText = pText; return this; }
        public string TraitId { get { return AdventurerLibrary.ClassPrefix + Id; } }
        public string PromoTraitId { get { return AdventurerLibrary.ClassPrefix + Id + "_p"; } }
        public string PromoIcon { get { return Icon + "_p"; } }
    }

    public sealed class AdventurerRank
    {
        public string Id;
        public string Name;
        public int MinLevel;
        public string Icon;
        public Rarity Rarity;
        /// <summary>Stat bonuses per rank (replace, not stack: one rank trait at a time).</summary>
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public string TraitId { get { return AdventurerLibrary.RankPrefix + Id; } }
        public AdventurerRank S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
    }

    /// <summary>
    /// Isekai-style adventurer progression (classes remade in v2.4.0). Every adventurer has one class trait and one
    /// rank trait (both in the "Adventurer" trait group). Ranks follow the level bands:
    /// 1-10 Beginner, 11-20 Intermediate, 21-30 Advanced, 31-40 Expert, 41-50 Master, 51+ Legendary.
    /// Level is this mod's own counter (data "mfe_alvl"), independent of vanilla levels, so it works
    /// alongside other RPG mods.
    ///
    /// Thirteen classes, each with a kit of three abilities:
    ///   passive   always on (auras and triggers, <see cref="ClassPassiveSystem"/>)
    ///   active    the class skill, three tiers by rank (<see cref="SkillSystem"/>)
    ///   ultimate  unlocked by the PROMOTION every hero earns at level 31 (Expert): the hero becomes the advanced
    ///             class (Champion, Archmage, Nightblade...), gains its trait (stats), a new look and the ultimate.
    /// Class ids never change (they are saved on heroes); promotion is the extra trait "mfe_class_&lt;id&gt;_p".
    /// </summary>
    public static class AdventurerLibrary
    {
        public const string Group = "mfe_adventurer";
        public const string ClassPrefix = "mfe_class_";
        public const string RankPrefix = "mfe_rank_";
        /// <summary>Level at which every hero is promoted to the advanced class (the Expert rank).</summary>
        public const int PromotionLevel = 31;
        private const string Icons = "MedievalFantasy/Icons/Classes/";

        private static readonly List<AdventurerClass> _classes = new List<AdventurerClass>();
        private static readonly Dictionary<string, AdventurerClass> _classById = new Dictionary<string, AdventurerClass>();
        private static readonly List<AdventurerRank> _ranks = new List<AdventurerRank>();
        private static bool _registered;

        public static IList<AdventurerClass> Classes { get { return _classes; } }
        public static IList<AdventurerRank> Ranks { get { return _ranks; } }
        public static bool Registered { get { return _registered; } }

        static AdventurerLibrary()
        {
            C("warrior", "Warrior", "fighter", "Sword and shield, the backbone of every party.", GuildLibrary.Warrior, false, "combat_block", "combat_dash")
                .S("health", 35f).S("damage", 5f).S("armor", 2f)
                .Passive("Battle Hardened", "When badly hurt in a fight, raises a protective shield (once in a while).")
                .Promo("Champion", "A veteran of a hundred battles who challenges the strongest foe on the field.")
                .P("health", 60f).P("damage", 8f).P("armor", 3f).P("critical_chance", 0.05f);
            C("knight", "Knight", "tank", "Heavily armoured protector who stands between the party and harm.", GuildLibrary.Warrior, false, "combat_block", "combat_deflect_projectile")
                .S("health", 50f).S("armor", 6f).S("speed", -1f)
                .Passive("Protector", "Allies fighting close by are covered by the knight's shield.")
                .Promo("Knight Commander", "Leads from the front; the whole line holds where the commander stands.")
                .P("health", 90f).P("armor", 6f).P("damage", 4f);
            C("archer", "Archer", "ranged", "Steady bow from the back line.", GuildLibrary.Hunter, false, "combat_backstep")
                .S("accuracy", 0.12f).S("range", 1.5f).S("damage", 2f)
                .Passive("Hawk Eye", "Shoots from further away and rarely misses.")
                .Promo("Marksman", "Can split an arrow at a hundred paces, and does, to win bets.")
                .P("accuracy", 0.1f).P("range", 1.5f).P("critical_chance", 0.1f).P("damage", 6f);
            C("ranger", "Ranger", "skirmisher", "Tracker of the wilds who pins the prey down.", GuildLibrary.Hunter, false, "combat_dodge", "combat_backstep")
                .S("accuracy", 0.12f).S("speed", 4f).S("critical_chance", 0.05f)
                .Passive("Snare", "Enemies that come close to the ranger are slowed.")
                .Promo("Warden", "Guardian of the deep forest, as patient as the trees.")
                .P("speed", 4f).P("critical_chance", 0.06f).P("damage", 6f).P("health", 40f);
            C("mage", "Mage", "caster", "Elemental spellcaster of one school of magic.", GuildLibrary.Mage, true)
                .S("mana", 60f).S("intelligence", 5f).S("skill_spell", 0.2f)
                .Passive("Mana Surge", "In battle the mage's spells grow stronger.")
                .Promo("Battlemage", "A mage who learned to fight in armour and casts in the thick of battle.")
                .P("mana", 60f).P("health", 60f).P("armor", 3f).P("skill_spell", 0.15f);
            C("wizard", "Wizard", "caster", "Scholar of arcane secrets who calls fire from the sky.", GuildLibrary.Academy, true)
                .S("mana", 90f).S("intelligence", 8f).S("skill_spell", 0.3f)
                .Passive("Counterspell", "Silences enemy spellcasters close by.")
                .Promo("Archmage", "Master of the high arcane, whispered about in every academy.")
                .P("mana", 120f).P("intelligence", 8f).P("skill_spell", 0.25f);
            C("healer", "Healer", "support", "Keeps the party alive.", GuildLibrary.Alchemist, true)
                .S("mana", 50f).S("health", 20f)
                .Passive("Soothing Presence", "Allies near the healer slowly recover their wounds.")
                .Promo("Lifebinder", "So skilled that death itself waits politely at the door.")
                .P("mana", 60f).P("health", 50f).P("armor", 2f);
            C("priest", "Priest", "support", "Divine caster, bane of the undead.", null, true)
                .S("mana", 50f).S("intelligence", 3f).S("skill_spell", 0.15f)
                .Passive("Hallowed Ground", "The undead and the unholy burn when they come near the priest.")
                .Promo("High Priest", "Speaks with the voice of the gods, and the gods listen.")
                .P("mana", 70f).P("intelligence", 5f).P("skill_spell", 0.2f).P("health", 40f);
            C("paladin", "Paladin", "holy tank", "Holy warrior sworn to protect the weak.", GuildLibrary.Warrior, false, "combat_block")
                .S("health", 45f).S("armor", 5f).S("mana", 30f).S("damage", 3f)
                .Passive("Aura of Devotion", "Allies near the paladin heal and shake off curses.")
                .Promo("Crusader", "A living saint in shining plate, followed by banners and hymns.")
                .P("health", 80f).P("armor", 5f).P("damage", 6f).P("mana", 30f);
            C("assassin", "Assassin", "striker", "Strikes from the shadows.", GuildLibrary.Thieves, false, "combat_dodge", "combat_dash")
                .S("critical_chance", 0.15f).S("speed", 5f).S("damage", 5f)
                .Passive("Vanish", "When badly hurt, slips away into the shadows behind the enemy.")
                .Promo("Nightblade", "A whisper in the dark; most targets never learn the name.")
                .P("critical_chance", 0.12f).P("damage", 10f).P("speed", 3f);
            C("berserker", "Berserker", "bruiser", "Fights harder the more it hurts.", GuildLibrary.Warrior, false, "combat_dash")
                .S("damage", 9f).S("attack_speed", 0.2f).S("armor", -2f).S("health", 25f)
                .Passive("Bloodlust", "Below half health the berserker flies into a rage on its own.")
                .Promo("Ravager", "A storm of axes and fury that does not stop until nothing stands.")
                .P("damage", 12f).P("attack_speed", 0.2f).P("health", 70f);
            C("bard", "Bard", "support", "Wandering minstrel whose songs give heart to the party and dread to its foes.", GuildLibrary.Adventurer, false, "combat_dodge")
                .S("health", 15f).S("speed", 3f).S("mana", 30f).S("critical_chance", 0.04f)
                .Passive("Inspiring Song", "Allies fighting near the bard are filled with battle fury (casters with power).")
                .Promo("Skald", "The saga-singer whose verses are sung over the graves of kings.")
                .P("health", 50f).P("speed", 2f).P("damage", 5f).P("mana", 40f);
            C("druid", "Druid", "caster", "Keeper of the old groves who speaks with roots and storms.", GuildLibrary.Hunter, true)
                .S("mana", 60f).S("health", 20f).S("intelligence", 4f).S("skill_spell", 0.15f)
                .Passive("Wild Growth", "Allies close by recover and enemies are tangled in roots.")
                .Promo("Archdruid", "The forest itself rises when the archdruid calls.")
                .P("mana", 70f).P("health", 60f).P("skill_spell", 0.2f).P("armor", 2f);

            R("beginner", "Beginner Adventurer", 1, "MedievalFantasy/Icons/Ranks/beginner", Rarity.R0_Normal).S("health", 10f);
            R("intermediate", "Intermediate Adventurer", 11, "MedievalFantasy/Icons/Ranks/intermediate", Rarity.R0_Normal).S("health", 40f).S("damage", 4f).S("armor", 1f);
            R("advanced", "Advanced Adventurer", 21, "MedievalFantasy/Icons/Ranks/advanced", Rarity.R1_Rare).S("health", 90f).S("damage", 9f).S("armor", 3f).S("critical_chance", 0.03f);
            R("expert", "Expert Adventurer", 31, "MedievalFantasy/Icons/Ranks/expert", Rarity.R1_Rare).S("health", 160f).S("damage", 15f).S("armor", 5f).S("critical_chance", 0.05f).S("speed", 2f);
            R("master", "Master Adventurer", 41, "MedievalFantasy/Icons/Ranks/master", Rarity.R2_Epic).S("health", 260f).S("damage", 24f).S("armor", 8f).S("critical_chance", 0.08f).S("speed", 3f).S("mana", 50f);
            R("legendary", "Legendary Hero", 51, "MedievalFantasy/Icons/Ranks/legendary", Rarity.R3_Legendary).S("health", 420f).S("damage", 36f).S("armor", 12f).S("critical_chance", 0.12f).S("speed", 4f).S("mana", 100f).S("lifespan", 30f);
        }

        private static AdventurerClass C(string pId, string pName, string pRole, string pDesc, string pGuild, bool pCaster, params string[] pCombat)
        {
            AdventurerClass c = new AdventurerClass { Id = pId, Name = pName, Role = pRole, Icon = Icons + pId, Description = pDesc, Guild = pGuild, Caster = pCaster, CombatActions = pCombat };
            _classes.Add(c);
            _classById[pId] = c;
            return c;
        }

        private static AdventurerRank R(string pId, string pName, int pMinLevel, string pIcon, Rarity pRarity)
        {
            AdventurerRank r = new AdventurerRank { Id = pId, Name = pName, MinLevel = pMinLevel, Icon = pIcon, Rarity = pRarity };
            _ranks.Add(r);
            return r;
        }

        public static AdventurerClass GetClass(string pId)
        {
            AdventurerClass c;
            return pId != null && _classById.TryGetValue(pId, out c) ? c : null;
        }

        public static AdventurerClass ClassOf(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return null;
            string cls;
            pActor.data.get(AdventurerSystem.KeyClass, out cls, null);
            return GetClass(cls);
        }

        /// <summary>Promoted heroes have reached the promotion level (the promotion trait follows the level).</summary>
        public static bool IsPromoted(Actor pActor)
        {
            return AdventurerSystem.IsAdventurer(pActor) && AdventurerSystem.Level(pActor) >= PromotionLevel;
        }

        /// <summary>The hero's class name: the advanced class once promoted.</summary>
        public static string ClassName(Actor pActor)
        {
            AdventurerClass c = ClassOf(pActor);
            if (c == null) return "Adventurer";
            return IsPromoted(pActor) ? c.PromoName : c.Name;
        }

        public static AdventurerRank RankFor(int pLevel)
        {
            AdventurerRank result = _ranks[0];
            foreach (AdventurerRank rank in _ranks)
                if (pLevel >= rank.MinLevel) result = rank;
            return result;
        }

        public static int RankIndex(int pLevel)
        {
            int index = 0;
            for (int i = 0; i < _ranks.Count; i++)
                if (pLevel >= _ranks[i].MinLevel) index = i;
            return index;
        }

        private static string RankSkillText(string pClass, int pSlot, int pLevel)
        {
            SkillDef s = SkillSystem.RankSkill(pClass, pSlot);
            return s != null ? " Level " + pLevel + " - " + s.NameAt(0) + ": " + s.Description : string.Empty;
        }

        public static void Register()
        {
            if (_registered) return;
            TraitFactory.AddGroup(Group, "#E8C34A");
            int priority = 70;
            foreach (AdventurerRank rank in _ranks)
            {
                ActorTrait trait = TraitFactory.Create(rank.TraitId, rank.Icon, Group, priority--);
                trait.rarity = rank.Rarity;
                foreach (KeyValuePair<string, float> stat in rank.Stats) trait.base_stats[stat.Key] = stat.Value;
                TraitFactory.Add(trait, rank.Name, "Adventurer of level " + rank.MinLevel + "+. Gains strength with every quest and monster slain.");
            }
            foreach (AdventurerClass c in _classes)
            {
                ActorTrait trait = TraitFactory.Create(c.TraitId, c.Icon, Group, priority--);
                foreach (KeyValuePair<string, float> stat in c.Stats) trait.base_stats[stat.Key] = stat.Value;
                if (c.CombatActions != null)
                    foreach (string action in c.CombatActions)
                    {
                        CombatActionAsset asset = AssetManager.combat_action_library.get(action);
                        if (asset != null && asset.pools != null && asset.pools.Length > 0) trait.addCombatAction(action);
                    }
                SkillDef skill = SkillSystem.ClassSkill(c.Id);
                TraitFactory.Add(trait, c.Name + " (class)", c.Description + " Role: " + c.Role + ". Passive - " + c.PassiveName + ": " + c.PassiveText
                                 + (skill != null ? " Skill - " + skill.NameAt(0) + ": " + skill.Description : string.Empty)
                                 + RankSkillText(c.Id, 2, SkillSystem.Skill2Level) + RankSkillText(c.Id, 3, SkillSystem.Skill3Level)
                                 + (MagicSystem.ClassSchool(c.Id) != null ? " Level " + SkillSystem.Skill2Level + ": awakens " + MagicSystem.ClassSchool(c.Id) + " magic." : string.Empty)
                                 + (ClassPassiveSystem.CompanionOf(c.Id) != null ? " Level " + SkillSystem.Skill2Level + ": gains a " + ClassPassiveSystem.CompanionOf(c.Id) + " companion." : string.Empty)
                                 + " Promoted at level " + PromotionLevel + " to " + c.PromoName + ".");

                ActorTrait promo = TraitFactory.Create(c.PromoTraitId, c.PromoIcon, Group, priority--);
                promo.rarity = Rarity.R2_Epic;
                foreach (KeyValuePair<string, float> stat in c.PromoStats) promo.base_stats[stat.Key] = stat.Value;
                SkillDef ult = SkillSystem.Ultimate(c.Id);
                TraitFactory.Add(promo, c.PromoName + " (advanced " + c.Name.ToLowerInvariant() + ")", c.PromoText
                                 + (ult != null ? " Ultimate - " + ult.NameAt(0) + ": " + ult.Description : string.Empty));
            }
            _registered = true;
        }
    }
}
