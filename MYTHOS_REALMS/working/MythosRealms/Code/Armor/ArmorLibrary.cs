using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// A wearable archetype (body armor, helmet, boots, ring or amulet). Becomes item assets "mfe_a_&lt;type&gt;_&lt;material&gt;"
    /// in its equipment slot.
    /// Defense, speed and health come from stats; magic resistance is applied by the damage patch.
    /// </summary>
    public sealed class ArmorDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string[] MaterialList;
        /// <summary>Multiplier on the vanilla armor value of the material's template.</summary>
        public float ArmorMult = 1f;
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        /// <summary>Fraction of magic/fire/divine damage ignored (0..0.6).</summary>
        public float MagicResist;
        public int MinGuildLevel;
        public string[] PreferredBy;
        /// <summary>Armor made by tailors instead of armorers.</summary>
        public bool Tailored;
        /// <summary>Race (actor asset id) that prefers this style, e.g. dwarven armor for dwarves.</summary>
        public string Culture;
        /// <summary>Equipment slot (body armor by default).</summary>
        public EquipmentType Slot = EquipmentType.Armor;
        /// <summary>Vanilla item family the asset is cloned from ("armor", "helmet", "boots", "ring", "amulet").</summary>
        public string Group
        {
            get
            {
                switch (Slot)
                {
                    case EquipmentType.Helmet: return "helmet";
                    case EquipmentType.Boots: return "boots";
                    case EquipmentType.Ring: return "ring";
                    case EquipmentType.Amulet: return "amulet";
                    default: return "armor";
                }
            }
        }

        public ArmorDef S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
        public ArmorDef On(EquipmentType pSlot) { Slot = pSlot; return this; }
        public ArmorDef By(params string[] pProfessions) { PreferredBy = pProfessions; return this; }
        public ArmorDef For(string pCulture) { Culture = pCulture; return this; }
        public ArmorDef Guild(int pLevel) { MinGuildLevel = pLevel; return this; }
        public ArmorDef Tailor() { Tailored = true; return this; }
        public ArmorDef Resist(float pValue) { MagicResist = pValue; return this; }
        /// <summary>Knight order set piece (v2.4.0): never crafted or handed out, only worn by that order's knights.</summary>
        public string Order;
        public ArmorDef Sworn(string pOrder) { Order = pOrder; return this; }
    }

    public static class ArmorLibrary
    {
        private static readonly List<ArmorDef> _all = new List<ArmorDef>();
        private static readonly Dictionary<string, ArmorDef> _byId = new Dictionary<string, ArmorDef>();
        public static IList<ArmorDef> All { get { return _all; } }

        static ArmorLibrary()
        {
            A("cloth_armor", "Cloth Armor", "A quilted gambeson with a rope belt. Cheap and light.", new[] { Materials.Cloth }, 0.6f).S("speed", 2f).S("stamina", 10f).Tailored = true;
            A("leather_armor", "Leather Armor", "Studded boiled leather with shoulder straps, favoured by hunters.", new[] { Materials.Leather }, 1f).S("speed", 1f).Tailored = true;
            A("chainmail", "Chainmail", "A mail hauberk with a coif hood.", new[] { Materials.Copper, Materials.Bronze, Materials.Iron, Materials.Steel }, 1.1f).S("health", 10f);
            A("iron_armor", "Iron Armor", "An iron cuirass with layered pauldrons over mail.", new[] { Materials.Iron }, 1.25f).S("health", 15f).S("speed", -1f);
            A("steel_armor", "Steel Armor", "Tempered steel plate with a ridged breastplate.", new[] { Materials.Steel }, 1.3f).S("health", 20f).S("speed", -1f).MinGuildLevel = 2;
            A("knight_armor", "Knight Armor", "Full harness of a sworn knight under a heraldic tabard.", new[] { Materials.Steel, Materials.Mythril }, 1.5f).S("health", 40f).S("speed", -2f).MinGuildLevel = 2;
            _byId["knight_armor"].PreferredBy = new[] { ProfessionLibrary.Knight, ProfessionLibrary.RoyalGuard };
            A("heavy_armor", "Heavy Armor", "Layered plate with great spiked pauldrons. Nearly impenetrable, painfully slow.", new[] { Materials.Steel, Materials.Adamantine }, 1.9f).S("health", 60f).S("speed", -4f).MinGuildLevel = 3;
            A("mage_robes", "Mage Robes", "High-collared robes embroidered with stars and warding sigils.", new[] { Materials.Cloth }, 0.4f).S("mana", 40f).S("intelligence", 3f).MagicResist = 0.3f;
            _byId["mage_robes"].Tailored = true;
            _byId["mage_robes"].PreferredBy = new[] { ProfessionLibrary.Mage, ProfessionLibrary.Wizard, ProfessionLibrary.Priest };
            A("ranger_armor", "Ranger Armor", "Leathers under a hooded forest cloak, for woodland stalking.", new[] { Materials.Leather }, 1.1f).S("speed", 3f).S("accuracy", 0.06f).Tailored = true;
            _byId["ranger_armor"].PreferredBy = new[] { ProfessionLibrary.Ranger, ProfessionLibrary.Hunter, ProfessionLibrary.Archer };
            A("paladin_armor", "Paladin Armor", "Blessed silver plate with winged pauldrons and a golden sun.", new[] { Materials.Silver, Materials.Mythril }, 1.5f).S("health", 50f).S("mana", 30f).MagicResist = 0.25f;
            _byId["paladin_armor"].PreferredBy = new[] { ProfessionLibrary.Paladin };
            _byId["paladin_armor"].MinGuildLevel = 3;
            A("assassin_armor", "Assassin Armor", "Hooded dark leathers with a face mask and hidden knives.", new[] { Materials.Leather }, 0.9f).S("speed", 4f).S("critical_chance", 0.08f).Tailored = true;
            _byId["assassin_armor"].PreferredBy = new[] { ProfessionLibrary.Assassin };
            A("royal_armor", "Royal Armor", "Gilded plate with an ermine-trimmed royal cape, fit for a monarch.", new[] { Materials.Gold }, 1.4f).S("health", 40f).S("diplomacy", 3f).MinGuildLevel = 3;
            _byId["royal_armor"].PreferredBy = new[] { ProfessionLibrary.Noble, ProfessionLibrary.RoyalGuard };
            A("dwarven_armor", "Dwarven Armor", "Squat rune-banded plate, superbly riveted, over a mail skirt.", new[] { Materials.Iron, Materials.Steel, Materials.Mythril, Materials.Adamantine }, 1.6f).S("health", 35f).S("speed", -2f).Culture = "dwarf";
            A("elven_armor", "Elven Armor", "Leaf-scale plate with curved leaf pauldrons, light as silk.", new[] { Materials.Silver, Materials.Mythril }, 1.25f).S("speed", 3f).S("accuracy", 0.05f).Culture = "elf";
            A("demon_armor", "Demon Armor", "Black horned plate veined with hellfire. It still feels warm.", new[] { Materials.Adamantine }, 1.8f).S("damage", 8f).S("health", 40f).MagicResist = 0.2f;
            _byId["demon_armor"].MinGuildLevel = 4;
            A("holy_armor", "Holy Armor", "Radiant plate with angel-wing pauldrons, consecrated by priests.", new[] { Materials.Mythril, Materials.Arcane }, 1.7f).S("health", 60f).S("mana", 30f).MagicResist = 0.4f;
            _byId["holy_armor"].MinGuildLevel = 4;

            // ---- helmets ----------------------------------------------------------------------------
            const EquipmentType H = EquipmentType.Helmet, B = EquipmentType.Boots, R = EquipmentType.Ring, N = EquipmentType.Amulet;
            A("great_helm", "Great Helm", "A knight's barrel helm with a cross-shaped visor and a crest plume.", new[] { Materials.Iron, Materials.Steel, Materials.Mythril }, 1.3f)
                .On(H).S("health", 10f).By(ProfessionLibrary.Knight, ProfessionLibrary.RoyalGuard);
            A("horned_helm", "Horned Helm", "A rounded war helm with great curving horns and a nose guard.", new[] { Materials.Copper, Materials.Bronze, Materials.Iron, Materials.Steel }, 1.1f)
                .On(H).S("damage", 2f).By(ProfessionLibrary.Warrior);
            A("winged_helm", "Winged Helm", "A shining helm with white wings on its sides, worn by holy warriors.", new[] { Materials.Silver, Materials.Mythril }, 1.3f)
                .On(H).S("health", 15f).Resist(0.1f).By(ProfessionLibrary.Paladin).Guild(3);
            A("ranger_hood", "Ranger Hood", "A deep forest-green hood that hides the face in shadow.", new[] { Materials.Leather }, 0.6f)
                .On(H).S("accuracy", 0.04f).Tailor().By(ProfessionLibrary.Ranger, ProfessionLibrary.Archer, ProfessionLibrary.Hunter);
            A("wizard_hat", "Wizard Hat", "A tall pointed hat embroidered with stars and moons.", new[] { Materials.Cloth }, 0.3f)
                .On(H).S("mana", 20f).S("intelligence", 2f).Tailor().By(ProfessionLibrary.Mage, ProfessionLibrary.Wizard);
            A("elven_circlet", "Elven Circlet", "A delicate crown of silver leaves with a single moonstone.", new[] { Materials.Silver, Materials.Mythril }, 0.7f)
                .On(H).S("accuracy", 0.05f).S("mana", 15f).For("elf");
            A("dwarven_helm", "Dwarven Helm", "A heavy face-guarded helm riveted with runes, braids of the beard showing below.", new[] { Materials.Iron, Materials.Steel, Materials.Mythril, Materials.Adamantine }, 1.5f)
                .On(H).S("health", 15f).For("dwarf");
            A("skull_helm", "Skull Helm", "The skull of a great beast worn as a helm, tusks and all.", new[] { Materials.Iron, Materials.Steel }, 1.2f)
                .On(H).S("damage", 3f).For("orc");
            A("demon_helm", "Demon Helm", "A black horned helm with burning red eye slits.", new[] { Materials.Adamantine }, 1.6f)
                .On(H).S("damage", 4f).S("health", 20f).Resist(0.1f).Guild(4);
            A("royal_crown", "Royal Crown", "A jewelled golden crown fit for a monarch.", new[] { Materials.Gold }, 0.5f)
                .On(H).S("diplomacy", 4f).By(ProfessionLibrary.Noble);

            // ---- boots ------------------------------------------------------------------------------
            A("leather_boots", "Travel Boots", "Soft leather boots with a buckled cuff, made for long roads.", new[] { Materials.Leather }, 0.8f)
                .On(B).S("speed", 2f).Tailor();
            A("sabatons", "Plate Sabatons", "Articulated plate boots with pointed toes and a knee guard.", new[] { Materials.Iron, Materials.Steel, Materials.Mythril, Materials.Adamantine }, 1.3f)
                .On(B).S("health", 10f).By(ProfessionLibrary.Knight, ProfessionLibrary.RoyalGuard, ProfessionLibrary.Paladin);
            A("elven_boots", "Elven Boots", "Curled-toe boots of soft leaf-green leather. Their wearer leaves no tracks.", new[] { Materials.Leather }, 0.8f)
                .On(B).S("speed", 4f).Tailor().For("elf");
            A("winged_boots", "Winged Boots", "Silver boots with small white wings at the heels. They make the wearer fleet.", new[] { Materials.Silver, Materials.Mythril }, 1f)
                .On(B).S("speed", 6f).Guild(3);
            A("dwarven_boots", "Iron-shod Boots", "Squat boots with iron toe caps and rune studs.", new[] { Materials.Iron, Materials.Steel }, 1.4f)
                .On(B).S("health", 12f).For("dwarf");

            // ---- rings ------------------------------------------------------------------------------
            A("signet_ring", "Signet Ring", "A heavy ring carved with a noble house's seal.", new[] { Materials.Silver, Materials.Gold }, 1f)
                .On(R).S("diplomacy", 2f).By(ProfessionLibrary.Noble, ProfessionLibrary.Merchant);
            A("ruby_ring", "Ring of Embers", "A ruby that glows like a coal, set in a ring of flames.", new[] { Materials.Gold, Materials.Mythril }, 1f)
                .On(R).S("damage", 3f);
            A("sapphire_ring", "Ring of Wisdom", "A deep blue sapphire that clears the mind.", new[] { Materials.Silver, Materials.Mythril }, 1f)
                .On(R).S("mana", 25f).S("intelligence", 2f);
            A("emerald_ring", "Ring of Vigor", "An emerald ring that hums with the strength of the forest.", new[] { Materials.Silver, Materials.Gold }, 1f)
                .On(R).S("health", 20f);
            A("shadow_ring", "Ring of Shadows", "A black onyx ring trailing violet smoke.", new[] { Materials.Steel, Materials.Adamantine }, 1f)
                .On(R).S("critical_chance", 0.06f).S("speed", 2f).By(ProfessionLibrary.Assassin);
            A("band_of_power", "Band of Power", "A plain gold band. Fiery runes appear on it only in the heat of battle.", new[] { Materials.Gold }, 1f)
                .On(R).S("damage", 5f).S("health", 15f).Guild(4);

            // ---- amulets ----------------------------------------------------------------------------
            A("holy_symbol", "Holy Symbol", "A golden sun pendant blessed at the Grand Temple.", new[] { Materials.Silver, Materials.Gold }, 1f)
                .On(N).S("mana", 15f).Resist(0.1f).By(ProfessionLibrary.Priest, ProfessionLibrary.Healer, ProfessionLibrary.Paladin);
            A("fang_necklace", "Fang Necklace", "Great beast fangs strung on a leather cord. A hunter's trophy.", new[] { Materials.Copper, Materials.Bronze, Materials.Iron }, 1f)
                .On(N).S("damage", 2f).By(ProfessionLibrary.Hunter, ProfessionLibrary.Warrior);
            A("moon_pendant", "Moon Pendant", "A silver crescent holding a moonstone that glows at night.", new[] { Materials.Silver, Materials.Mythril }, 1f)
                .On(N).S("mana", 30f).For("elf");
            A("seer_amulet", "Eye of the Seer", "An all-seeing eye of crystal in a golden frame.", new[] { Materials.Gold, Materials.Mythril }, 1f)
                .On(N).S("intelligence", 3f).S("accuracy", 0.06f).By(ProfessionLibrary.Wizard, ProfessionLibrary.Mage);
            A("blood_vial", "Blood Vial", "A vial of a vampire lord's blood on a black chain. It is always warm.", new[] { Materials.Silver, Materials.Adamantine }, 1f)
                .On(N).S("health", 25f).For(RaceLibrary.DarkKnight);
            A("dragon_heart", "Dragonheart Amulet", "A burning ember gem clutched in a golden dragon claw.", new[] { Materials.Gold, Materials.Adamantine }, 1f)
                .On(N).S("damage", 4f).S("health", 15f).Guild(3);
            // ---- knight order sets (v2.4.0): one unique armor, helm and boots per order, worn only by its sworn knights ----
            const EquipmentType OA = EquipmentType.Armor;
            A("order_radiant_armor", "Dragonscale Plate", "Crimson plate overlapped like dragon scales, gold-trimmed, a golden dragon's head on the breast. It does not burn.", new[] { Materials.Adamantine }, 1.8f)
                .On(OA).S("health", 50f).S("damage", 4f).Resist(0.3f).Sworn("radiant");
            A("order_radiant_helm", "Dragon Helm", "A crimson helm shaped as a dragon's skull, with swept-back golden horns.", new[] { Materials.Adamantine }, 1.5f)
                .On(H).S("health", 15f).S("damage", 3f).Resist(0.1f).Sworn("radiant");
            A("order_radiant_boots", "Dragonscale Sabatons", "Scaled crimson sabatons with clawed gold toes.", new[] { Materials.Adamantine }, 1.4f)
                .On(B).S("health", 12f).S("speed", 1f).Sworn("radiant");
            A("order_wyrmbane_armor", "Wolf-Hunter's Leathers", "Black studded leather with a silver wolf's head on the breast and two sword baldrics across the back.", new[] { Materials.Leather }, 1.3f)
                .On(OA).S("speed", 4f).S("critical_chance", 0.08f).S("health", 20f).Sworn("wyrmbane");
            A("order_wyrmbane_helm", "Grey Wolf-Pelt Hood", "The head and pelt of a great grey wolf, worn as a hood.", new[] { Materials.Leather }, 0.9f)
                .On(H).S("accuracy", 0.06f).S("health", 8f).Sworn("wyrmbane");
            A("order_wyrmbane_boots", "Hunter's Boots", "Soft black boots with silver buckles, made for silent stalking.", new[] { Materials.Leather }, 0.9f)
                .On(B).S("speed", 4f).Sworn("wyrmbane");
            A("order_silver_wolf_armor", "Rimeplate", "Black elven plate furred with frost that never melts, ice shards on the pauldrons.", new[] { Materials.Mythril }, 1.6f)
                .On(OA).S("speed", 3f).S("health", 35f).S("accuracy", 0.05f).Sworn("silver_wolf");
            A("order_silver_wolf_helm", "Ice-Crowned Helm", "A black spiked helm crowned with ice, cold light burning in its visor.", new[] { Materials.Mythril }, 1.4f)
                .On(H).S("health", 12f).S("accuracy", 0.04f).Sworn("silver_wolf");
            A("order_silver_wolf_boots", "Frostwalker Sabatons", "Black sabatons that leave frost in every footprint.", new[] { Materials.Mythril }, 1.2f)
                .On(B).S("speed", 5f).Sworn("silver_wolf");
            A("order_black_rose_armor", "Iron Gauntlet Plate", "Polished steel plate under a crimson tabard bearing the iron fist.", new[] { Materials.Steel }, 1.7f)
                .On(OA).S("health", 45f).S("critical_chance", 0.05f).Sworn("black_rose");
            A("order_black_rose_helm", "Gauntlet Great Helm", "A polished great helm with a crimson plume and a gold-edged visor.", new[] { Materials.Steel }, 1.5f)
                .On(H).S("health", 15f).Sworn("black_rose");
            A("order_black_rose_boots", "Ironshod Sabatons", "Heavy steel sabatons that ring on the march.", new[] { Materials.Steel }, 1.4f)
                .On(B).S("health", 12f).Sworn("black_rose");
            A("order_deep_anvil_armor", "Runeforged Plate", "Squat blue dwarven plate graven with glowing runes and banded in gold.", new[] { Materials.Adamantine }, 2.0f)
                .On(OA).S("health", 60f).S("speed", -2f).Resist(0.15f).Sworn("deep_anvil");
            A("order_deep_anvil_helm", "Rune Helm", "A blue steel face-guard helm with a gold crest and a single glowing rune.", new[] { Materials.Adamantine }, 1.7f)
                .On(H).S("health", 20f).Sworn("deep_anvil");
            A("order_deep_anvil_boots", "Anvil Boots", "Iron-shod dwarven boots, heavy as the anvil they are named for.", new[] { Materials.Adamantine }, 1.6f)
                .On(B).S("health", 15f).S("speed", -1f).Sworn("deep_anvil");
            A("order_blood_tusk_armor", "Bloodtusk War Iron", "Rust-red spiked iron hung with bone trophies and a tusked skull.", new[] { Materials.Iron }, 1.6f)
                .On(OA).S("damage", 8f).S("health", 30f).Sworn("blood_tusk");
            A("order_blood_tusk_helm", "Tusked Skull Helm", "The skull of a great tusked beast with bone horns, worn as a war helm.", new[] { Materials.Iron }, 1.3f)
                .On(H).S("damage", 4f).S("health", 10f).Sworn("blood_tusk");
            A("order_blood_tusk_boots", "Spiked War Boots", "Hide boots with rusted iron spikes on the shins.", new[] { Materials.Iron }, 1.1f)
                .On(B).S("speed", 2f).S("damage", 2f).Sworn("blood_tusk");
            A("order_blood_knight_armor", "Blood-Oath Plate", "Black gothic plate with a crimson cape and bat-wing pauldrons. Blood beads on it and vanishes.", new[] { Materials.Adamantine }, 1.8f)
                .On(OA).S("health", 45f).S("damage", 5f).Sworn("blood_knight");
            A("order_blood_knight_helm", "Bat-Winged Helm", "A black helm with bat wings swept back from its temples and red eye slits.", new[] { Materials.Adamantine }, 1.5f)
                .On(H).S("health", 15f).S("damage", 2f).Sworn("blood_knight");
            A("order_blood_knight_boots", "Crimson Sabatons", "Black sabatons edged in crimson, silent as a shadow.", new[] { Materials.Adamantine }, 1.3f)
                .On(B).S("speed", 3f).S("health", 10f).Sworn("blood_knight");
        }


        /// <summary>The wearables of one slot.</summary>
        public static List<ArmorDef> OfSlot(EquipmentType pSlot)
        {
            List<ArmorDef> list = new List<ArmorDef>();
            foreach (ArmorDef def in _all) if (def.Slot == pSlot && def.Order == null) list.Add(def);   // order sets are not handed out
            return list;
        }

        public static readonly EquipmentType[] WearSlots = { EquipmentType.Armor, EquipmentType.Helmet, EquipmentType.Boots, EquipmentType.Ring, EquipmentType.Amulet };

        private static ArmorDef A(string pId, string pName, string pDesc, string[] pMaterials, float pArmorMult)
        {
            ArmorDef def = new ArmorDef { Id = pId, Name = pName, Description = pDesc, MaterialList = pMaterials, ArmorMult = pArmorMult };
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        /// <summary>The order's own set piece for a slot (armor, helmet or boots), or null.</summary>
        public static ArmorDef OrderPiece(string pOrder, EquipmentType pSlot)
        {
            foreach (ArmorDef def in _all) if (def.Order == pOrder && def.Slot == pSlot) return def;
            return null;
        }

        public static ArmorDef Get(string pId)
        {
            ArmorDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }
    }
}
