using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum WeaponClass { Sword, Dagger, Axe, Hammer, Spear, Polearm, Bow, Crossbow, Staff }

    /// <summary>
    /// A weapon archetype. Becomes one item asset per material: "mfe_w_&lt;type&gt;_&lt;material&gt;".
    /// Fantasy weapons have a single material and an on-hit effect; they come from Grand forges, legendary
    /// rolls and dungeon treasure.
    /// </summary>
    public sealed class WeaponDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Lore;
        public WeaponClass Class;
        /// <summary>Vanilla item family cloned for animation, projectile and sounds ("sword", "bow"...).</summary>
        public string BaseGroup;
        public string[] MaterialList;
        public float DamageMult = 1f;
        public float DurabilityMult = 1f;
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public bool Fantasy;
        /// <summary><see cref="WeaponEffects"/> id applied on hit (fantasy weapons).</summary>
        public string Effect;
        public float MagicResist;
        /// <summary>Profession ids that ask smiths for this weapon.</summary>
        public string[] PreferredBy;

        public WeaponDef S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
        public WeaponDef By(params string[] pProfessions) { PreferredBy = pProfessions; return this; }
    }

    public static class WeaponLibrary
    {
        private static readonly List<WeaponDef> _all = new List<WeaponDef>();
        private static readonly Dictionary<string, WeaponDef> _byId = new Dictionary<string, WeaponDef>();
        public static IList<WeaponDef> All { get { return _all; } }

        private static readonly string[] Metals = { Materials.Copper, Materials.Bronze, Materials.Iron, Materials.Steel, Materials.Silver, Materials.Gold, Materials.Mythril, Materials.Adamantine };
        private static readonly string[] AllMelee = { Materials.Wood, Materials.Stone, Materials.Copper, Materials.Bronze, Materials.Iron, Materials.Steel, Materials.Silver, Materials.Gold, Materials.Mythril, Materials.Adamantine };
        private static readonly string[] Bows = { Materials.Wood, Materials.Copper, Materials.Bronze, Materials.Iron, Materials.Steel, Materials.Silver, Materials.Mythril, Materials.Adamantine };

        static WeaponLibrary()
        {
            // ---- mundane weapons ---------------------------------------------------------------
            W("short_sword", "Short Sword", WeaponClass.Sword, "sword", AllMelee, 0.9f,
                "A short, quick blade for militia and travellers. Easy to make and easy to wield.",
                "Every adventurer's first sword is a short sword, and most remember it fondly.").S("attack_speed", 0.1f)
                .By(ProfessionLibrary.Guard, ProfessionLibrary.Soldier);
            W("long_sword", "Long Sword", WeaponClass.Sword, "sword", Metals, 1.15f,
                "A balanced knightly blade, equally good for cutting and thrusting.",
                "A knight's long sword is passed from father to son, nicked by every battle it has seen.")
                .By(ProfessionLibrary.Knight, ProfessionLibrary.Warrior, ProfessionLibrary.Paladin, ProfessionLibrary.RoyalGuard);
            W("great_sword", "Great Sword", WeaponClass.Sword, "sword", new[] { Materials.Iron, Materials.Steel, Materials.Mythril, Materials.Adamantine }, 1.5f,
                "A massive two-handed blade. Slow, but each swing can cleave through shields.",
                "Only the strongest warriors can swing a great sword for a whole battle.").S("attack_speed", -0.15f)
                .By(ProfessionLibrary.Warrior);
            W("rapier", "Rapier", WeaponClass.Sword, "sword", new[] { Materials.Steel, Materials.Silver, Materials.Gold, Materials.Mythril }, 0.95f,
                "A slender duelling blade favoured by nobles and swashbucklers.",
                "Courtiers settle their quarrels at dawn, rapier in hand.").S("critical_chance", 0.08f).S("attack_speed", 0.15f)
                .By(ProfessionLibrary.Noble);
            W("dagger", "Dagger", WeaponClass.Dagger, "sword", new[] { Materials.Copper, Materials.Iron, Materials.Steel, Materials.Silver, Materials.Mythril }, 0.6f,
                "A short stabbing blade. Weak against armor, deadly from the shadows.",
                "The thieves' guild teaches that a dagger is a key that opens every door.").S("critical_chance", 0.15f).S("attack_speed", 0.3f)
                .By(ProfessionLibrary.Assassin);
            W("battle_axe", "Battle Axe", WeaponClass.Axe, "axe", AllMelee, 1.25f,
                "A broad axe made for war rather than timber. Bites deep into armor.",
                "Dwarven clans name their battle axes and bury them with their owners.")
                .By(ProfessionLibrary.Warrior);
            W("war_hammer", "War Hammer", WeaponClass.Hammer, "hammer", AllMelee, 1.3f,
                "A heavy hammer that crushes plate and bone alike.",
                "Where swords glance off steel, the war hammer simply caves it in.").S("attack_speed", -0.1f)
                .By(ProfessionLibrary.Paladin, ProfessionLibrary.Blacksmith);
            W("mace", "Mace", WeaponClass.Hammer, "hammer", Metals, 1.1f,
                "A flanged club of metal, the favourite of priests who must not shed blood.",
                "Temple guards carry maces: a holy blow leaves bruises, not wounds.")
                .By(ProfessionLibrary.Priest, ProfessionLibrary.Healer);
            W("spear", "Spear", WeaponClass.Spear, "spear", AllMelee, 1f,
                "A long shaft with a metal head. Cheap, reliable and deadly in formation.",
                "Ten peasants with spears can hold a bridge against a knight.").S("range", 1f)
                .By(ProfessionLibrary.Soldier, ProfessionLibrary.Guard, ProfessionLibrary.Hunter);
            W("halberd", "Halberd", WeaponClass.Polearm, "spear", new[] { Materials.Iron, Materials.Steel, Materials.Mythril, Materials.Adamantine }, 1.35f,
                "An axe blade, hook and spike on a long pole. The weapon of royal guards.",
                "Palace halberdiers are chosen for height, loyalty and silence.").S("range", 1.5f).S("attack_speed", -0.1f)
                .By(ProfessionLibrary.RoyalGuard, ProfessionLibrary.Guard);
            W("short_bow", "Short Bow", WeaponClass.Bow, "bow", Bows, 0.9f,
                "A light bow for hunting and skirmishing.",
                "Village children learn the short bow before they learn to read.").S("attack_speed", 0.1f)
                .By(ProfessionLibrary.Hunter, ProfessionLibrary.Archer);
            W("long_bow", "Long Bow", WeaponClass.Bow, "bow", Bows, 1.2f,
                "A tall war bow with tremendous range. Needs years of training.",
                "A line of longbowmen can darken the sky with arrows.").S("range", 2f)
                .By(ProfessionLibrary.Archer, ProfessionLibrary.Ranger);
            W("crossbow", "Crossbow", WeaponClass.Crossbow, "bow", new[] { Materials.Wood, Materials.Iron, Materials.Steel, Materials.Mythril }, 1.3f,
                "A mechanical bow that punches through armor. Slow to reload.",
                "Knights call the crossbow a coward's weapon, usually just before one hits them.").S("attack_speed", -0.2f).S("accuracy", 0.1f)
                .By(ProfessionLibrary.Guard, ProfessionLibrary.Soldier);
            W("mage_staff", "Mage Staff", WeaponClass.Staff, "stick", new[] { Materials.Wood }, 0.8f,
                "A carved staff that focuses a caster's mana.",
                "The first spell every apprentice learns is how not to set their own staff on fire.").S("mana", 30f).S("intelligence", 2f)
                .By(ProfessionLibrary.Mage, ProfessionLibrary.Wizard);

            // ---- legendary weapons (each has its own signature art, Tools/art/items.py) --------------
            F("flame_sword", "Emberfang", WeaponClass.Sword, "sword", Materials.Mythril, 1.6f, WeaponEffects.Burn,
                "A wavy flamberge whose edges never stop burning. Every strike sets the target ablaze.",
                "Forged in a volcano's heart by a fire-mage smith. The blade still remembers the lava.");
            F("ice_sword", "Frostbrand", WeaponClass.Sword, "sword", Materials.Mythril, 1.5f, WeaponEffects.Freeze,
                "A broad runeblade with a skull crossguard. Its runes drink warmth and freeze whatever it cuts.",
                "Whoever carries it feels colder every year. Some say the blade is collecting souls.");
            F("storm_blade", "Stormcaller", WeaponClass.Sword, "sword", Materials.Adamantine, 1.6f, WeaponEffects.Shock,
                "A blade shaped like a frozen lightning bolt. Thunder follows every swing.",
                "It was quenched in the sea during a thunderstorm, and the storm never forgave it.");
            F("dragon_sword", "Wyrmslayer", WeaponClass.Sword, "sword", Materials.Adamantine, 2.1f, WeaponEffects.Burn,
                "A slab of dark iron too big to be called a sword, its guard a roaring dragon's head. Burns with dragonfire.",
                "Forged to kill a dragon. It did, and the dragon's kin still hunt the blade.").S("health", 30f);
            F("holy_hammer", "Hammer of Dawn", WeaponClass.Hammer, "hammer", Materials.Mythril, 1.7f, WeaponEffects.Holy,
                "A golden winged hammer bearing the sun. It smites the undead and wards its bearer from dark magic.",
                "Blessed by a hundred priests over a hundred days.").MagicResist = 0.15f;
            F("demon_axe", "Hellreaver", WeaponClass.Axe, "axe", Materials.Adamantine, 1.9f, WeaponEffects.Drain,
                "A jagged black axe with a burning eye in its blade. It drinks the life of its victims to heal its wielder.",
                "Its blade whispers names at night. Nobody knows whose.");
            F("shadow_dagger", "Shadowfang", WeaponClass.Dagger, "sword", Materials.Mythril, 1.1f, WeaponEffects.Drain,
                "A curved dagger of living darkness that leaves violet smoke in the air, beloved by master assassins.",
                "You never see Shadowfang. You only feel it.").S("critical_chance", 0.25f).S("attack_speed", 0.3f);
            F("elven_bow", "Moonwhisper", WeaponClass.Bow, "bow", Materials.Mythril, 1.6f, WeaponEffects.Arcane,
                "A silver elven longbow with leaf-carved limbs. Its moonlit string looses arrows that pierce wards.",
                "Elves sing to the tree for a hundred years before they cut a single branch.").S("range", 3f).S("accuracy", 0.15f);
            F("thunder_hammer", "Earthshaker", WeaponClass.Hammer, "hammer", Materials.Adamantine, 1.9f, WeaponEffects.Crush,
                "A dwarven rune hammer. Its glowing runes strike with the force of a landslide.",
                "Dwarven runes on its head read: 'Knock first.'");
            F("archmage_staff", "Staff of the Archmage", WeaponClass.Staff, "stick", Materials.Arcane, 1.3f, WeaponEffects.Arcane,
                "A twisted staff crowned with a golden crescent cradling a floating star. It amplifies every spell.",
                "Only seven exist, and each remembers every archmage who held it.").S("mana", 120f).S("intelligence", 10f);
            F("moon_blade", "Moonblade", WeaponClass.Sword, "sword", Materials.Mythril, 1.5f, WeaponEffects.Arcane,
                "A curved elven scimitar that shines like the crescent moon. Its arcane edge cuts through wards.",
                "A moonblade chooses its bearer. The unworthy find it will not leave its scabbard.").S("attack_speed", 0.2f).S("critical_chance", 0.1f);
            F("blood_reaver", "Bloodthirst", WeaponClass.Sword, "sword", Materials.Adamantine, 1.9f, WeaponEffects.Drain,
                "A crimson greatsword with a bat-winged guard. Its channel fills with its victims' blood and heals the wielder.",
                "The Blood Knight Order forged it from a vampire lord's armour. It is never satisfied.").S("health", 20f);
            F("sun_spear", "Sunlance", WeaponClass.Spear, "spear", Materials.Gold, 1.6f, WeaponEffects.Holy,
                "A golden spear framed by a blazing sun disc. The undead burn at its touch.",
                "Carried by the first paladin into the dark, it has never once dimmed.").S("range", 1.5f);
            F("void_staff", "Staff of the Void", WeaponClass.Staff, "stick", Materials.Adamantine, 1.4f, WeaponEffects.Drain,
                "A black claw staff clutching a dark star. It drains life to fuel its master's spells.",
                "Necromancers fight over it. The staff does not care who wins.").S("mana", 80f).S("intelligence", 6f);
            F("rune_axe", "Runecleaver", WeaponClass.Axe, "axe", Materials.Mythril, 1.8f, WeaponEffects.Crush,
                "A dwarven double-bitted axe carved with glowing runes of breaking.",
                "Each rune is the name of a fortress gate it has split.");
            F("wyrmbone_bow", "Wyrmbone Bow", WeaponClass.Bow, "bow", Materials.Mythril, 1.6f, WeaponEffects.Burn,
                "A bow carved from a dragon's rib. Its arrows burst into flame in flight.",
                "The dragon was dead before the bow was made. Mostly.").S("range", 2.5f);
        }

        private static WeaponDef W(string pId, string pName, WeaponClass pClass, string pGroup, string[] pMaterials, float pDamage, string pDesc, string pLore)
        {
            WeaponDef def = new WeaponDef
            {
                Id = pId, Name = pName, Class = pClass, BaseGroup = pGroup, MaterialList = pMaterials, DamageMult = pDamage,
                Description = pDesc, Lore = pLore
            };
            _all.Add(def);
            _byId[pId] = def;
            return def;
        }

        private static WeaponDef F(string pId, string pName, WeaponClass pClass, string pGroup, string pMaterial, float pDamage, string pEffect, string pDesc, string pLore)
        {
            WeaponDef def = W(pId, pName, pClass, pGroup, new[] { pMaterial }, pDamage, pDesc, pLore);
            def.Fantasy = true;
            def.Effect = pEffect;
            def.DurabilityMult = 3f;
            return def;
        }

        public static WeaponDef Get(string pId)
        {
            WeaponDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }
    }
}
