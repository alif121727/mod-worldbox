using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum GoodCategory { Basic, Metal, Precious, Magical, Crop, Material, Potion, Treasure }

    /// <summary>
    /// A tradeable good. Goods that WorldBox already has (gold, wood, stone, silver, mythril...) are stored in the
    /// city's real stockpiles under their vanilla id; the rest (ore, coal, steel, potions...) are kept on the city's
    /// save data by <see cref="Ledger"/>.
    /// </summary>
    public sealed class Good
    {
        public string Id;
        public string Name;
        public string Description;
        public string Lore;
        public GoodCategory Category;
        /// <summary>Trade value of one unit in gold.</summary>
        public int Value;
        public bool Rare;
        /// <summary>Vanilla resource id this good maps to, or null for a mod-only good.</summary>
        public string VanillaId;
        public string Icon { get { return "MedievalFantasy/Icons/Resources/" + Id; } }
    }

    /// <summary>Every good the mod's economy knows about.</summary>
    public static class Goods
    {
        public const string Gold = "gold", Wood = "wood", Stone = "stone", Ore = "ore", Coal = "coal", Copper = "copper",
            Iron = "iron", Steel = "steel", Silver = "silver", Mythril = "mythril", Adamantine = "adamantine", Arcanite = "arcanite",
            Gems = "gems", Leather = "leather", Cloth = "cloth", Cotton = "cotton", Flax = "flax", Herbs = "herbs", ManaHerb = "mana_herb",
            Mushrooms = "mushrooms", Wheat = "wheat", Corn = "corn", Rice = "rice", Vegetables = "vegetables", Fruit = "fruit",
            Grapes = "grapes", HealingPotion = "healing_potion", ManaPotion = "mana_potion", DragonScale = "dragon_scale",
            Moonstone = "moonstone", PhoenixFeather = "phoenix_feather", Starmetal = "starmetal";

        private static readonly List<Good> _all = new List<Good>();
        private static readonly Dictionary<string, Good> _byId = new Dictionary<string, Good>();

        public static IList<Good> All { get { return _all; } }

        static Goods()
        {
            G(Gold, "Gold", GoodCategory.Precious, 1, false, "gold",
                "The coin of every realm. Pays guild upkeep, buys commissions and fills royal treasuries.",
                "Kings come and go; the weight of a gold crown stays the same.");
            G(Wood, "Timber", GoodCategory.Basic, 1, false, "wood",
                "Felled logs for houses, palisades, bows and fuel.",
                "Every great city began as a clearing in the forest.");
            G(Stone, "Cut Stone", GoodCategory.Basic, 1, false, "stone",
                "Quarried blocks for walls, towers and fortresses.",
                "Masons say a castle is only as strong as its smallest stone.");
            G(Ore, "Raw Ore", GoodCategory.Metal, 2, false, null,
                "Unrefined metal-bearing rock dug by miners. Smelted into copper and iron.",
                "Dwarves claim they can taste the difference between good ore and bad. Nobody has asked them to prove it.");
            G(Coal, "Coal", GoodCategory.Metal, 2, false, null,
                "Black fuel for furnaces and forges. Iron and steel cannot be made without it.",
                "The forge-fires of the great smithies burn day and night on mountains of coal.");
            G(Copper, "Copper Ingot", GoodCategory.Metal, 4, false, null,
                "Soft reddish metal, the first metal any young smithy learns to work.",
                "Copper blades dull quickly, but they won the first wars of the ancient kingdoms.");
            G(Iron, "Iron Ingot", GoodCategory.Metal, 8, false, "common_metals",
                "Hard grey metal smelted from ore and coal. The backbone of every army's arsenal.",
                "An iron sword in every hand turned villages into kingdoms.");
            G(Steel, "Steel Ingot", GoodCategory.Metal, 24, false, null,
                "Iron refined with coal in a hot furnace. Stronger and lighter; needs an Established Blacksmith Guild.",
                "The secret of steel was guarded by smith guilds for generations.");
            G(Silver, "Silver", GoodCategory.Precious, 18, true, "silver",
                "Bright precious metal prized for jewellery, coin and blades that bite the undead.",
                "Silver burns the touch of ghouls, or so every village elder insists.");
            G(Mythril, "Mithril", GoodCategory.Precious, 45, true, "mythril",
                "A legendary silvery metal, light as cloth and harder than steel. Found only in the deepest veins.",
                "Mithril does not tarnish, does not rust, and does not forget the smith who forged it.");
            G(Adamantine, "Adamantite", GoodCategory.Precious, 60, true, "adamantine",
                "The hardest metal known. Weapons and armor of adamantite shrug off almost any blow.",
                "It is said adamantite fell from the sky when the world was young.");
            G(Arcanite, "Arcanite Crystal", GoodCategory.Magical, 80, true, null,
                "A crystal saturated with raw mana, found on ley lines. Used for enchanting and archmage staves.",
                "Arcanite hums softly at night, as if remembering the spell that made it.");
            G(Gems, "Gemstones", GoodCategory.Precious, 25, true, "gems",
                "Rubies, sapphires and emeralds for crowns, trade and enchantments.",
                "A merchant guild once bought a city with a single sapphire.");
            G(Leather, "Leather", GoodCategory.Material, 3, false, "leather",
                "Tanned hides from hunters. Becomes leather armor, quivers and saddles.",
                "Hunters waste nothing of their prey: meat for the table, hide for the tanner.");
            G(Cloth, "Woven Cloth", GoodCategory.Material, 6, false, null,
                "Linen and cotton cloth woven by tailors. Needed for robes, padding and banners.",
                "A kingdom's wealth can be read in the colour of its banners.");
            G(Cotton, "Cotton", GoodCategory.Crop, 2, false, null,
                "Soft fibre from warm fields. Woven into cloth by tailors.", null);
            G(Flax, "Flax", GoodCategory.Crop, 2, false, null,
                "Tough fibre spun into linen for clothing and sails.", null);
            G(Herbs, "Herbs", GoodCategory.Crop, 3, false, "herbs",
                "Medicinal plants gathered by herbalists. Alchemists brew them into healing potions.",
                "Every healer carries a pouch of dried sage, just in case.");
            G(ManaHerb, "Mana Herb", GoodCategory.Magical, 20, true, null,
                "Glowing blue leaves that only grow on ley lines. Feed mage guilds and mana potions.",
                "Mana herbs bloom only under starlight, and wilt if a liar touches them.");
            G(Mushrooms, "Mushrooms", GoodCategory.Crop, 2, false, "mushrooms",
                "Cellar-grown fungi for stews and strange alchemical recipes.", null);
            G(Wheat, "Wheat", GoodCategory.Crop, 1, false, "wheat",
                "The staple grain of every kingdom. Feeds the city directly.", null);
            G(Corn, "Corn", GoodCategory.Crop, 1, false, null,
                "Hearty grain milled into bread by the city's kitchens.", null);
            G(Rice, "Rice", GoodCategory.Crop, 1, false, null,
                "Paddy grain; together with fish it becomes sushi.", null);
            G(Vegetables, "Vegetables", GoodCategory.Crop, 1, false, null,
                "Carrots, potatoes and greens baked into pies.", null);
            G(Fruit, "Fruit", GoodCategory.Crop, 2, false, null,
                "Orchard apples, pears and plums cooked into jam.", null);
            G(Grapes, "Grapes", GoodCategory.Crop, 3, false, null,
                "Vineyard grapes pressed into wine and cider. Valuable for trade.", null);
            G(HealingPotion, "Healing Potion", GoodCategory.Potion, 15, false, null,
                "A red draught that closes wounds in moments. Brewed by alchemists from herbs.",
                "Adventurers count their potions before their coins.");
            G(ManaPotion, "Mana Potion", GoodCategory.Potion, 30, true, null,
                "A shimmering blue elixir that restores a caster's magic. Needs mana herbs.",
                "Tastes of mint, thunder and regret.");
            G(DragonScale, "Dragon Scale", GoodCategory.Treasure, 120, true, "dragon_scales",
                "A scale shed by a great dragon. Nearly fireproof; the finest armor material in the world.",
                "Only those who have looked into a dragon's eye may wear its scales without fear.");
            G(Moonstone, "Moonstone", GoodCategory.Treasure, 90, true, null,
                "A pale stone that glows under the moon. Found in ancient ruins; prized by priests and enchanters.",
                "Temples are built where moonstones are found, never the other way round.");
            G(PhoenixFeather, "Phoenix Feather", GoodCategory.Treasure, 150, true, null,
                "A feather that never stops smouldering. Legendary reagent for flame weapons and resurrection elixirs.",
                "A phoenix sheds a feather once a century, and only for the worthy.");
            G(Starmetal, "Starmetal", GoodCategory.Treasure, 200, true, null,
                "Metal from a fallen star. Smiths of Grand Guilds use it for mythic weapons.",
                "The night it fell, every forge in the kingdom lit itself.");
        }

        private static void G(string pId, string pName, GoodCategory pCategory, int pValue, bool pRare, string pVanilla, string pDescription, string pLore)
        {
            Good good = new Good
            {
                Id = pId, Name = pName, Category = pCategory, Value = pValue, Rare = pRare, VanillaId = pVanilla,
                Description = pDescription, Lore = pLore
            };
            _all.Add(good);
            _byId[pId] = good;
        }

        public static Good Get(string pId)
        {
            Good good;
            return pId != null && _byId.TryGetValue(pId, out good) ? good : null;
        }

        public static string NameOf(string pId)
        {
            Good good = Get(pId);
            return good != null ? good.Name : pId;
        }
    }
}
