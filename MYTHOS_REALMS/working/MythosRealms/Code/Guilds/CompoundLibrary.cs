using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>One annex building of a guild compound.</summary>
    public sealed class AnnexDef
    {
        public string Key;
        public string Guild;
        /// <summary>Guild level the annex needs (2 = Established, 3 = Advanced).</summary>
        public int GuildLevel;
        public string Name;
        public string Description;
        /// <summary>What the annex does for its guild and city (shown in tooltips).</summary>
        public string Effect;
        public string Lore;
        /// <summary>Vanilla buildings whose behaviour is copied, best first.</summary>
        public string[] Templates;
        public ConstructionCost Cost;
        public bool Tower;
        public string Projectile;
        public float HealthMultiplier = 1f;
    }

    /// <summary>
    /// Guild compounds (v2.4). A guild hall (levels 1-3, unchanged) is the heart of a compound. When the guild grows
    /// to Established (level 2) and Advanced (level 3) it raises an <b>annex</b> next to its hall - a second building
    /// with its own art and its own job. Every guild has two annexes:
    ///
    ///   Adventurer  Quest Board Pavilion (more open quests, bounties twice a year) · Heroes' Barracks (+2 heroes, faster rest)
    ///   Warrior     Drill Yard (double drill) · Sparring Ring (recruits start 2 levels higher)
    ///   Mage        Arcane Library (lessons for the city's casters) · Ley Obelisk (fireball tower)
    ///   Blacksmith  Anvil Yard (mends twice as much, half price) · Charcoal Kiln (timber into coal)
    ///   Hunter      Hound Kennels (patrols reach further, one more hunter) · Tannery (leather)
    ///   Merchant    Counting House (gold income) · Caravan Yard (twice the caravans)
    ///   Alchemist   Herb Garden (herbs, mana herbs) · Distillery (herbs into Healing Potions)
    ///   Thieves     Fence's Pawnshop (+50% loot) · Smugglers' Safehouse (half the risk of exposure)
    ///   Academy     Star Observatory (double lessons) · Crystal Spire (frost tower)
    ///   Temple      Infirmary (tends twice as many wounded) · Reliquary Cloister (cures sickness, blesses holy heroes)
    ///
    /// Every working annex also speeds up its guild's growth (+15% each) and houses one more hero at a hiring hall.
    /// An annex only works while its guild's hall stands and the guild is at the annex's level; otherwise it is
    /// dormant until the guild recovers. Annexes are raised by <see cref="GuildHallSystem"/> on a free plot as close to
    /// the hall as possible, paid from the guild's coffer first, and never by vanilla city growth.
    /// </summary>
    public static class CompoundLibrary
    {
        public const string QuestBoard = "adv_quest_board", HeroBarracks = "adv_hero_barracks",
            DrillYard = "war_drill_yard", SparringRing = "war_sparring_ring",
            ArcaneLibrary = "mage_arcane_library", LeyObelisk = "mage_ley_obelisk",
            AnvilYard = "smith_anvil_yard", CharcoalKiln = "smith_charcoal_kiln",
            Kennels = "hunt_kennels", Tannery = "hunt_tannery",
            CountingHouse = "merch_counting_house", CaravanYard = "merch_caravan_yard",
            HerbGarden = "alch_herb_garden", Distillery = "alch_distillery",
            FenceShop = "thief_fence", Safehouse = "thief_safehouse",
            Observatory = "acad_observatory", CrystalSpire = "acad_crystal_spire",
            Infirmary = "temple_infirmary", Reliquary = "temple_reliquary";

        /// <summary>Guild growth bonus per working annex.</summary>
        public const float GrowthPerAnnex = 0.15f;

        private static readonly List<AnnexDef> _all = new List<AnnexDef>();
        private static readonly Dictionary<string, AnnexDef> _byKey = new Dictionary<string, AnnexDef>();

        public static IList<AnnexDef> All { get { return _all; } }

        static CompoundLibrary()
        {
            // ---- Adventurer Guild ------------------------------------------------------------------
            A(QuestBoard, GuildLibrary.Adventurer, 2, "Quest Board Pavilion", new ConstructionCost(14, 4, 0, 8),
                "An open timber pavilion hung with lanterns, its great board covered in notices, wanted posters and maps.",
                "The Adventurer Guild keeps one more quest open and posts monster bounties twice a year instead of once.",
                "Half the notices are years old. The other half are lies. Adventurers read them all.", "barracks_human");
            A(HeroBarracks, GuildLibrary.Adventurer, 3, "Heroes' Barracks", new ConstructionCost(22, 14, 2, 10),
                "A long bunkhouse of stone and timber where the guild's heroes sleep between quests, with a mess hall and an armour rack.",
                "The hall keeps two more heroes, and its heroes heal much faster when they rest at home.",
                "Nobody snores louder than a dragon-slayer.", "barracks_human");

            // ---- Warrior Guild ---------------------------------------------------------------------
            A(DrillYard, GuildLibrary.Warrior, 2, "Drill Yard", new ConstructionCost(16, 6, 1, 4),
                "A fenced, sanded yard of straw dummies, weapon racks and a sergeant's platform.",
                "The Warrior Guild drills twice as many soldiers, guards and knights, twice as hard.",
                "Left foot. Right foot. Shield up. Again.", "training_dummy", "barracks_human");
            A(SparringRing, GuildLibrary.Warrior, 3, "Sparring Ring", new ConstructionCost(14, 20, 2, 8),
                "A round stone ring with banners on every post, where veterans test recruits blade against blade.",
                "Heroes hired by the Warrior Guild's halls start two levels higher.",
                "Every scar in the ring is a lesson somebody learned the hard way.", "training_dummy", "barracks_human");

            // ---- Mage Guild ------------------------------------------------------------------------
            A(ArcaneLibrary, GuildLibrary.Mage, 2, "Arcane Library", new ConstructionCost(12, 22, 2, 16),
                "A domed reading house of spellbooks and star charts, its windows lit violet late into the night.",
                "The city's caster heroes take lessons here (experience), even without a Magic Academy.",
                "Silence in the library. The books are listening.", "library_human", "barracks_human");
            A(LeyObelisk, GuildLibrary.Mage, 3, "Ley Obelisk", new ConstructionCost(4, 26, 4, 20),
                "A black obelisk carved with runes, raised on a ley line. A crystal turns slowly at its tip.",
                "Hurls fireballs at enemies of the city.",
                "Birds will not land on it. Wise birds.", "watch_tower_human");
            _byKey[LeyObelisk].Tower = true;
            _byKey[LeyObelisk].Projectile = "fireball";
            _byKey[LeyObelisk].HealthMultiplier = 1.5f;

            // ---- Blacksmith Guild ------------------------------------------------------------------
            A(AnvilYard, GuildLibrary.Blacksmith, 2, "Anvil Yard", new ConstructionCost(10, 14, 4, 4),
                "An open-sided smithy under a slate roof, ringing with hammers on three anvils around a quenching trough.",
                "The Blacksmith Guild mends twice as much hero gear, at half the price.",
                "The apprentices count the hammer blows in their sleep.", "barracks_human", "hall_human_0");
            A(CharcoalKiln, GuildLibrary.Blacksmith, 3, "Charcoal Kiln", new ConstructionCost(16, 16, 1, 4),
                "Smouldering earth-covered kilns beside stacks of split logs, breathing grey smoke day and night.",
                "Burns the city's timber into coal for the forges (the Blacksmith Guild's upkeep).",
                "A good collier can smell a kiln going wrong from a mile away.", "barracks_human");

            // ---- Hunter Guild ----------------------------------------------------------------------
            A(Kennels, GuildLibrary.Hunter, 2, "Hound Kennels", new ConstructionCost(14, 2, 0, 3),
                "Low log kennels and a fenced run, full of baying hunting hounds and their handlers.",
                "The Hunter Guild's patrols range much further and send one more hunter after each beast.",
                "The hounds know the scent of every wolf in the valley.", "barracks_human", "house_human_3");
            A(Tannery, GuildLibrary.Hunter, 3, "Tannery", new ConstructionCost(14, 6, 0, 4),
                "Stretched hides on drying frames, steaming vats and a thatched workshop downwind of everything else.",
                "Tans leather for the city every season.",
                "Tanners are welcome at every feast, as long as they sit by the door.", "barracks_human", "house_human_3");

            // ---- Merchant Guild --------------------------------------------------------------------
            A(CountingHouse, GuildLibrary.Merchant, 2, "Counting House", new ConstructionCost(12, 18, 2, 20),
                "A narrow stone bank with barred windows, a gilded scale over the door and a vault below.",
                "Lends and invests: the city earns gold every season, and the Merchant Guild's coffer grows.",
                "Coin breeds coin, the bankers say. Nobody has ever seen the coins doing it.", "market_human", "barracks_human");
            A(CaravanYard, GuildLibrary.Merchant, 3, "Caravan Yard", new ConstructionCost(18, 6, 1, 10),
                "Stables, wagon sheds and a loading yard stacked with crates and bales for the trade roads.",
                "Caravans leave the city twice as often (it counts as a market).",
                "Every road in the kingdom starts in a yard like this one.", "barracks_human");

            // ---- Alchemist Guild -------------------------------------------------------------------
            A(HerbGarden, GuildLibrary.Alchemist, 2, "Herb Garden", new ConstructionCost(8, 4, 0, 4),
                "Walled beds of strange herbs, glowing mushrooms and a greenhouse of green glass.",
                "Grows herbs every season, and mana herbs once the guild is Advanced.",
                "Do not eat anything in the third bed. Do not touch anything in the fourth.", "barracks_human", "house_human_1");
            A(Distillery, GuildLibrary.Alchemist, 3, "Distillery", new ConstructionCost(10, 14, 3, 12),
                "Copper stills and coiled pipes in a stone house, bubbling red with healing draughts.",
                "Distils the city's herbs into Healing Potions for its heroes.",
                "The fumes alone cure a cold. And most other feelings.", "library_human", "barracks_human");

            // ---- Thieves Guild ---------------------------------------------------------------------
            A(FenceShop, GuildLibrary.Thieves, 2, "Fence's Pawnshop", new ConstructionCost(8, 4, 0, 6),
                "A cluttered pawnshop with a crooked sign. Everything has a price, and nothing has a history.",
                "The Thieves Guild carries off half as much loot again from every heist.",
                "Bought honestly. Sold honestly. In between, don't ask.", "house_human_2", "tent_human");
            A(Safehouse, GuildLibrary.Thieves, 3, "Smugglers' Safehouse", new ConstructionCost(10, 8, 1, 8),
                "A shuttered warehouse with a false wall, a tunnel to the cellars and lookouts on the roof.",
                "The Thieves Guild is exposed half as often.",
                "The front door has been nailed shut for years. Business is good.", "house_human_2", "barracks_human");

            // ---- Magic Academy ---------------------------------------------------------------------
            A(Observatory, GuildLibrary.Academy, 2, "Star Observatory", new ConstructionCost(8, 28, 4, 24),
                "A white tower with a brass-domed roof that opens to the night sky and a great telescope.",
                "The Academy's lessons give the city's caster heroes twice as much experience.",
                "The stars are a spellbook written very, very far away.", "library_human", "watch_tower_human");
            A(CrystalSpire, GuildLibrary.Academy, 3, "Crystal Spire", new ConstructionCost(4, 30, 6, 30),
                "A slender spire of white stone grown through with blue crystal that hums when enemies come near.",
                "Freezes enemies of the city with frost orbs.",
                "It rings like a bell when a dragon flies over.", "watch_tower_human");
            _byKey[CrystalSpire].Tower = true;
            _byKey[CrystalSpire].Projectile = "freeze_orb";
            _byKey[CrystalSpire].HealthMultiplier = 1.5f;

            // ---- Temple Order ----------------------------------------------------------------------
            A(Infirmary, GuildLibrary.Priest, 2, "Infirmary", new ConstructionCost(14, 18, 1, 12),
                "A long white hall of clean beds and herb-scented air, tended by priests in grey.",
                "The Temple Order tends twice as many wounded citizens each season.",
                "Nobody leaves the infirmary without a blessing, and a stern talk.", "temple_human", "barracks_human");
            A(Reliquary, GuildLibrary.Priest, 3, "Reliquary Cloister", new ConstructionCost(10, 26, 2, 24),
                "A cloister garden around a golden shrine of holy relics, lit by everlasting candles.",
                "Cures coughs and fevers in the city and blesses its priests, healers and paladins (experience).",
                "The relic is a saint's finger bone. Or a chicken's. Faith does the rest.", "temple_human", "statue");
        }

        private static void A(string pKey, string pGuild, int pLevel, string pName, ConstructionCost pCost, string pDesc, string pEffect,
            string pLore, params string[] pTemplates)
        {
            AnnexDef def = new AnnexDef
            {
                Key = pKey, Guild = pGuild, GuildLevel = pLevel, Name = pName, Cost = pCost, Description = pDesc, Effect = pEffect,
                Lore = pLore, Templates = pTemplates
            };
            _all.Add(def);
            _byKey[pKey] = def;
        }

        public static AnnexDef Get(string pKey)
        {
            AnnexDef def;
            return pKey != null && _byKey.TryGetValue(pKey, out def) ? def : null;
        }

        // ---- queries ----------------------------------------------------------------------------------
        /// <summary>The annex stands in the city and works: its guild has the level for it and its hall stands.</summary>
        public static bool Active(City pCity, string pKey)
        {
            if (!MfeConfig.Buildings || !MfeConfig.Guilds || !Mfe.IsAlive(pCity)) return false;
            AnnexDef def = Get(pKey);
            if (def == null || GuildSystem.Level(pCity, def.Guild) < def.GuildLevel) return false;
            if (FantasyBuildings.Count(pCity, def.Key) <= 0) return false;
            GuildDef guild = GuildLibrary.Get(def.Guild);
            return guild != null && GuildSystem.HasHall(pCity, guild);
        }

        /// <summary>Working annexes of a guild in a city.</summary>
        public static int CountActive(City pCity, string pGuild)
        {
            if (!Mfe.IsAlive(pCity) || pGuild == null) return 0;
            int n = 0;
            foreach (AnnexDef def in _all)
                if (def.Guild == pGuild && Active(pCity, def.Key)) n++;
            return n;
        }

        /// <summary>Extra heroes a hiring hall of this guild keeps: one per working annex, two more with Heroes' Barracks.</summary>
        public static int RosterBonus(City pCity, string pGuild)
        {
            int bonus = CountActive(pCity, pGuild);
            if (pGuild == GuildLibrary.Adventurer && Active(pCity, HeroBarracks)) bonus += 1;
            return bonus;
        }

        /// <summary>The next annex this guild may raise in the city (lowest level first), or null.</summary>
        public static AnnexDef NextFor(City pCity, string pGuild, int pGuildLevel)
        {
            foreach (AnnexDef def in _all)
            {
                if (def.Guild != pGuild || def.GuildLevel > pGuildLevel) continue;
                if (FantasyBuildings.Count(pCity, def.Key) > 0) continue;
                return def;
            }
            return null;
        }
    }
}
