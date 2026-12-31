using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum ProfessionCategory { Labor, Craft, Trade, Military, Elite, Magic, Faith, Noble, Shadow, Adventure }

    public sealed class ProfessionDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Lore;
        public ProfessionCategory Category;
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public string TraitId { get { return ProfessionLibrary.TraitPrefix + Id; } }
        public string Icon { get { return "MedievalFantasy/Icons/Professions/" + Id; } }
        public ProfessionDef S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
    }

    /// <summary>
    /// The citizen professions of a medieval-fantasy city. A citizen holds one profession at a time
    /// (data "mfe_prof"), shown as a trait in the "Profession" group with a small stat bonus.
    /// </summary>
    public static class ProfessionLibrary
    {
        public const string Group = "mfe_profession";
        public const string TraitPrefix = "mfe_prof_";
        public const string Key = "mfe_prof";

        public const string Farmer = "farmer", Woodcutter = "woodcutter", Miner = "miner", Fisherman = "fisherman", Hunter = "hunter",
            Herbalist = "herbalist", Builder = "builder", Mason = "mason", Carpenter = "carpenter", Blacksmith = "blacksmith",
            Armorer = "armorer", Tailor = "tailor", Alchemist = "alchemist", Merchant = "merchant", Trader = "trader",
            Soldier = "soldier", Guard = "guard", Warrior = "warrior", Knight = "knight", Archer = "archer", Ranger = "ranger",
            Paladin = "paladin", RoyalGuard = "royal_guard", Mage = "mage", Wizard = "wizard", Priest = "priest", Healer = "healer",
            Noble = "noble", Assassin = "assassin", Adventurer = "adventurer", GuildMaster = "guild_master";

        private static readonly List<ProfessionDef> _all = new List<ProfessionDef>();
        private static readonly Dictionary<string, ProfessionDef> _byId = new Dictionary<string, ProfessionDef>();
        private static bool _registered;

        public static IList<ProfessionDef> All { get { return _all; } }
        public static bool Registered { get { return _registered; } }

        static ProfessionLibrary()
        {
            P(Farmer, "Farmer", ProfessionCategory.Labor, "Tends the fields and orchards that feed the city.", "Kingdoms march on their stomachs, and farmers fill them.").S("stamina", 10f);
            P(Woodcutter, "Woodcutter", ProfessionCategory.Labor, "Fells timber and burns charcoal for the forges.", "The axe that clears the forest builds the city.").S("health", 5f);
            P(Miner, "Miner", ProfessionCategory.Labor, "Digs ore, coal and the occasional legendary vein from the mountains.", "Miners sing in the dark so the mountain knows they are friends.").S("health", 10f);
            P(Fisherman, "Fisherman", ProfessionCategory.Labor, "Brings in fish from rivers and coasts.", "A good fisherman reads the sea like a priest reads scripture.");
            P(Hunter, "Hunter", ProfessionCategory.Labor, "Tracks game for meat and leather. The Hunter Guild's backbone.", "Hunters know every trail within three days' walk of home.").S("accuracy", 0.05f).S("speed", 1f);
            P(Herbalist, "Herbalist", ProfessionCategory.Labor, "Gathers medicinal herbs, and mana herbs on ley lines.", "Herbalists can name a thousand plants and cure half of what ails you.");
            P(Builder, "Builder", ProfessionCategory.Craft, "Raises houses and halls faster than the common folk.", "Builders see the finished hall in an empty field.").S("stamina", 10f);
            P(Mason, "Mason", ProfessionCategory.Craft, "Shapes stone for walls, towers and castles.", "Masons mark every stone they cut; some marks are a thousand years old.").S("health", 5f);
            P(Carpenter, "Carpenter", ProfessionCategory.Craft, "Joins timber for roofs, scaffolds and siege engines.", null);
            P(Blacksmith, "Blacksmith", ProfessionCategory.Craft, "Smelts metal and forges weapons for the city.", "The ring of the anvil is the heartbeat of a kingdom at war.").S("health", 10f).S("damage", 1f);
            P(Armorer, "Armorer", ProfessionCategory.Craft, "Forges mail and plate armor.", "An armorer's best work is never seen: it is worn under a surcoat.").S("health", 10f);
            P(Tailor, "Tailor", ProfessionCategory.Craft, "Weaves cloth, robes, banners and leather armor.", null);
            P(Alchemist, "Alchemist", ProfessionCategory.Magic, "Brews healing and mana potions from herbs and reagents.", "Alchemists are easy to find: follow the smell and the small explosions.").S("intelligence", 2f);
            P(Merchant, "Merchant", ProfessionCategory.Trade, "Buys and sells in the market, earning gold for the city.", "A merchant's purse is heavier than a knight's sword.").S("diplomacy", 2f);
            P(Trader, "Caravan Trader", ProfessionCategory.Trade, "Leads caravans between cities and kingdoms.", "Traders carry news faster than any royal messenger.").S("speed", 1f);
            P(Soldier, "Soldier", ProfessionCategory.Military, "A trained member of the city's army.", null).S("health", 10f);
            P(Guard, "City Guard", ProfessionCategory.Military, "Watches the walls and catches thieves.", "Every guard has a story about the one that got away.").S("health", 15f).S("armor", 1f);
            P(Warrior, "Warrior", ProfessionCategory.Military, "A seasoned fighter trained by the Warrior Guild.", null).S("health", 20f).S("damage", 2f);
            P(Knight, "Knight", ProfessionCategory.Elite, "An armoured noble warrior sworn to the crown.", "A knight's oath outlives the knight.").S("health", 35f).S("armor", 3f).S("damage", 3f);
            P(Archer, "Archer", ProfessionCategory.Military, "A bowman of the city's army.", null).S("accuracy", 0.08f);
            P(Ranger, "Ranger", ProfessionCategory.Elite, "A wilderness scout and deadly archer of the Hunter Guild.", "Rangers walk where roads end.").S("accuracy", 0.12f).S("speed", 3f);
            P(Paladin, "Paladin", ProfessionCategory.Elite, "A holy knight who fights with sword and prayer.", "Paladins fear nothing but losing their faith.").S("health", 40f).S("armor", 3f).S("mana", 30f);
            P(RoyalGuard, "Royal Guard", ProfessionCategory.Elite, "An elite protector of the king and the capital.", "Royal guards are chosen for loyalty first and strength second.").S("health", 45f).S("armor", 4f).S("damage", 4f);
            P(Mage, "Mage", ProfessionCategory.Magic, "A spellcaster trained by the Mage Guild.", "Mages argue for hours over the correct pronunciation of 'fireball'.").S("mana", 40f).S("intelligence", 4f);
            P(Wizard, "Wizard", ProfessionCategory.Magic, "A master of arcane lore from the Magic Academy.", "Wizards do not grow old; they grow wise and slightly confused.").S("mana", 70f).S("intelligence", 7f);
            P(Priest, "Priest", ProfessionCategory.Faith, "Tends the temple, blesses the faithful and heals the sick.", "The temple bell rings for births, weddings, funerals and wars.").S("mana", 30f).S("diplomacy", 2f);
            P(Healer, "Healer", ProfessionCategory.Faith, "Cures wounds and sickness with herbs and holy magic.", null).S("mana", 25f);
            P(Noble, "Noble", ProfessionCategory.Noble, "A lord or lady of the realm.", "Nobles own the land, the castle and very often the problem.").S("diplomacy", 4f).S("stewardship", 3f);
            P(Assassin, "Assassin", ProfessionCategory.Shadow, "A secret agent of the Thieves Guild.", "If you have heard of an assassin, they are not very good at it.").S("critical_chance", 0.1f).S("speed", 3f);
            P(Adventurer, "Adventurer", ProfessionCategory.Adventure, "A registered member of the Adventurer Guild who takes quests for gold and glory.", "Adventurers are paid in gold, songs and scars.");
            P(GuildMaster, "Guild Master", ProfessionCategory.Noble, "Leader of a guild. Guides its members and its growth.", "A guild master's word is law within the guild hall.").S("diplomacy", 3f).S("intelligence", 3f).S("health", 20f);
        }

        private static ProfessionDef P(string pId, string pName, ProfessionCategory pCategory, string pDesc, string pLore)
        {
            ProfessionDef def = new ProfessionDef { Id = pId, Name = pName, Category = pCategory, Description = pDesc, Lore = pLore };
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        public static ProfessionDef Get(string pId)
        {
            ProfessionDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }

        /// <summary>The profession this citizen currently holds (null if none).</summary>
        public static ProfessionDef Of(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return null;
            if (pActor.data.hasFlag(GuildSystem.FlagGuildMaster)) return Get(GuildMaster);
            if (AdventurerSystem.IsAdventurer(pActor)) return Get(Adventurer);
            string id;
            pActor.data.get(Key, out id, null);
            return Get(id);
        }

        public static bool Is(Actor pActor, string pProfession)
        {
            ProfessionDef def = Of(pActor);
            return def != null && def.Id == pProfession;
        }

        public static void Register()
        {
            if (_registered) return;
            TraitFactory.AddGroup(Group, "#C9A86A");
            int priority = 50;
            foreach (ProfessionDef def in _all)
            {
                ActorTrait trait = TraitFactory.Create(def.TraitId, def.Icon, Group, priority--);
                foreach (KeyValuePair<string, float> stat in def.Stats) trait.base_stats[stat.Key] = stat.Value;
                TraitFactory.Add(trait, def.Name, def.Description);
            }
            _registered = true;
        }
    }
}
