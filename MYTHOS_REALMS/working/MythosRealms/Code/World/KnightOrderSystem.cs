using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ai.behaviours;

namespace MedievalFantasy
{
    /// <summary>A knightly order a kingdom can found.</summary>
    public sealed class KnightOrderDef
    {
        public string Id;
        public string Name;
        public string Motto;
        public string Description;
        public string Power;           // what its knights do in battle (tooltips)
        public string Crusade;         // what the order marches against
        public string Color;           // Chronicle colour
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public Func<Kingdom, bool> CanFound;
        public string TraitId { get { return "mfe_ko_" + Id; } }
        public string Icon { get { return "MedievalFantasy/Icons/Orders/" + Id; } }
        public KnightOrderDef S(string pStat, float pValue) { Stats[pStat] = pValue; return this; }
    }

    /// <summary>
    /// Knight orders (v2.4.0): knightly brotherhoods that are nations of their own (one per order in the world).
    ///
    ///   (v2.4.0 grimdark remake: same ids, new names, looks and art; nothing here is taken from other games.)
    ///   Order of the Ashen Pyre    zealot knights    found: a temple or a Temple Order in the capital
    ///                              in battle: double damage to the undead and demons, sets them burning, heals a little
    ///                              crusade: the undead and demons nearest the kingdom
    ///   The Monster Hunters        hired monster hunters (id "wyrmbane", was the Broken Lance, then the Silver Hunt)
    ///                              in battle: +60% damage to every monster, and their oiled blades poison it
    ///                              crusade: the most dangerous monster within reach
    ///   The Wild Hunt              storm riders of the old legend (id "silver_wolf", was the Grey Boar)
    ///                              in battle: chills and slows its foes, may freeze them; fast and sharp-eyed
    ///                              crusade: patrols that clear monsters from around the kingdom's cities
    ///   Order of the Iron Gauntlet the crown's enforcers  found: a kingdom at war, a Thieves Guild, or the Blood Knights
    ///                              in battle: drains life with every blow and curses its foes
    ///                              crusade: raids on the nearest enemy city
    ///
    /// Orders are founded only by a veteran (a warrior with more than 50 kills, see Veterans) or with a Grand Master
    /// from the spawn tab: the founder raises the order's base on open land as its own nation (kingdom data
    /// "mfe_order_nation"); CanFound is no longer used. The nation's king is the Grand Master; its knights, paladins, royal guards and fighting heroes join (order trait, up to
    /// 6 + 4 per city, +6 per Chapter House, +2 per 10 renown, max 60). Every so often the order musters its idle members
    /// and marches on its crusade; each crusade kill pays the knight from the capital's treasury and adds renown.
    /// </summary>
    public sealed class KnightOrderSystem : IWorldSystem
    {
        public const string KeyOrders = "mfe_korders";       // pre-nation saves (no longer read)
        public const string KeyNation = "mfe_order_nation";
        public const string KeyMember = "mfe_ko";
        public const string KeyMemberKingdom = "mfe_ko_k";
        public const string GrandMasterTrait = "mfe_ko_grandmaster";
        private const string KeyRenown = "mfe_ko_renown_";
        private const string KeyLastCrusade = "mfe_ko_crusade_";

        public string Id { get { return "knight_orders"; } }
        public float Interval { get { return 6f; } }
        public bool Enabled { get { return MfeConfig.Guilds; } }

        public static int Founded { get; private set; }
        public static int Crusades { get; private set; }

        private static readonly List<KnightOrderDef> _orders = new List<KnightOrderDef>();
        private static readonly Dictionary<string, KnightOrderDef> _byId = new Dictionary<string, KnightOrderDef>();
        private static readonly List<Actor> _monsters = new List<Actor>();
        private static bool _registered;

        public static IList<KnightOrderDef> Orders { get { return _orders; } }

        static KnightOrderSystem()
        {
            // v2.4.0: the Ashen Pyre was replaced by the Dragon Knights (same internal id "radiant", so saved orders carry over)
            O("radiant", "Order of the Dragon Knights", "Fire answers fire.",
                "Knights sworn by blood-oath to the old dragons, in crimson dragon-scale plate trimmed with gold and horned dragon helms, whose blades burn with dragonfire and who hunt the great beasts of the world.",
                "Every blow burns with dragonfire (+30% fire damage, may set the foe alight); great beasts take +50%; the knight shrugs off fire.",
                "the greatest beast near the kingdom, else the nearest enemy city", "#D84A2A",
                k => HasTempleCapital(k)).S("health", 30f).S("armor", 4f).S("damage", 4f);
            O("wyrmbane", "The Silver Wolves", "Every night has a hunter.",
                "Wandering monster hunters under the sign of the silver wolf, in black studded leather with long pale hair and two swords on their backs, one steel and one silver, who take coin to hunt what others flee: their blades are silvered and oiled with bane.",
                "+60% damage to every monster (dungeon creatures, beasts, the undead and demons), and the bane on their blades may poison it.",
                "the most dangerous monster within reach", "#B8C0CC",
                k => CastleSystem.KingdomTier(k) >= 2).S("damage", 6f).S("health", 25f).S("armor", 2f);
            O("silver_wolf", "The Wild Hunt", "Hear the horn, and run.",
                "The host of the Wild Hunt people, storm elves who ride out of the winter storm in black frost-rimed plate and spiked helms of ice, eyes burning cold, who come through a rift of frost and leave the land white behind them.",
                "Their blows carry the storm's cold: foes are slowed and may freeze; swift and sharp-eyed.",
                "any prey near the kingdom's cities", "#9CC8E0",
                k => k.capital != null && (k.capital.getSpecies() == RaceLibrary.WildHunt
                     || (k.capital.getSpecies() == "elf" && (GuildSystem.Level(k.capital, GuildLibrary.Hunter) >= 1 || k.countCities() >= 3))))
                .S("speed", 6f).S("accuracy", 0.1f).S("health", 35f).S("damage", 6f).S("armor", 3f);
            O("black_rose", "Order of the Iron Gauntlet", "The crown's will, by the iron fist.",
                "The crown's enforcers in blackened iron, who march on the realm's enemies and rule by fear.",
                "Each blow drains the foe's life to heal the knight, and may curse them.",
                "the nearest enemy city", "#B04A4A",
                k => k.hasEnemies() || (k.capital != null && GuildSystem.Level(k.capital, GuildLibrary.Thieves) >= 1)
                     || (k.capital != null && k.capital.getSpecies() == RaceLibrary.DarkKnight))
                .S("damage", 5f).S("critical_chance", 0.1f).S("health", 15f);
            // v2.4.0: one order of the dwarves and one of the orcs (original designs)
            O("deep_anvil", "Oath of the Deep Anvil", "Stone remembers.",
                "Dwarven hammer-knights sworn at the great anvil under the mountain, in heavy blue steel trimmed with gold and graven with glowing runes, who stand like the rock itself and break what comes against the hold.",
                "Their hammers land like falling stone: blows may stun, and great beasts and giants take +50% damage; very hard to wound.",
                "the greatest beast near the holds, else the nearest enemy city", "#D8A848",
                k => k.capital != null && k.capital.getSpecies() == "dwarf")
                .S("armor", 6f).S("health", 35f).S("damage", 3f);
            O("blood_tusk", "The Bloodtusk Warband", "The weak feed the strong.",
                "An orc war-host in rust-red spiked iron hung with bone trophies and tusked skull-helms, who follow the totem of the red tusk from war to war and grow wilder the more blood is spilt.",
                "Every blow may drive the warrior into a blood frenzy, and wounded foes (under half health) take +40% damage; each kill heals them.",
                "the nearest enemy city", "#A83820",
                k => k.capital != null && k.capital.getSpecies() == "orc")
                .S("damage", 7f).S("health", 20f).S("speed", 2f);
            O("blood_knight", "Order of the Blood Knights", "The blood is the oath.",
                "Vampire knights of the Blood Knight people in black plate and crimson capes, who take an oath sealed in blood, drink the life of their foes and keep gothic citadels of black stone lit blood-red.",
                "Each blow drinks the foe's blood (heals a quarter of the damage dealt) and may leave them weak and slowed; the living near their citadels are their prey.",
                "the nearest enemy city", "#8A1C2C",
                k => k.capital != null && k.capital.getSpecies() == RaceLibrary.DarkKnight)
                .S("health", 30f).S("damage", 5f).S("armor", 3f);
        }

        private static KnightOrderDef O(string pId, string pName, string pMotto, string pDesc, string pPower, string pCrusade, string pColor,
            Func<Kingdom, bool> pCanFound)
        {
            KnightOrderDef def = new KnightOrderDef
            {
                Id = pId, Name = pName, Motto = pMotto, Description = pDesc, Power = pPower, Crusade = pCrusade, Color = pColor, CanFound = pCanFound
            };
            _orders.Add(def);
            _byId[pId] = def;
            return def;
        }

        public static KnightOrderDef Get(string pId)
        {
            KnightOrderDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }

        private static bool HasTempleCapital(Kingdom pKingdom)
        {
            City c = pKingdom.capital;
            return c != null && (c.countBuildingsType("type_temple") > 0 || FantasyBuildings.Count(c, FantasyBuildings.GrandTemple) > 0
                                 || GuildSystem.Level(c, GuildLibrary.Priest) >= 1);
        }

        // ---- registration --------------------------------------------------------------------------------------
        public static void Register()
        {
            if (_registered) return;
            int priority = 40;
            foreach (KnightOrderDef def in _orders)
            {
                ActorTrait trait = TraitFactory.Create(def.TraitId, def.Icon, AdventurerLibrary.Group, priority--);
                trait.rarity = Rarity.R1_Rare;
                foreach (KeyValuePair<string, float> stat in def.Stats) trait.base_stats[stat.Key] = stat.Value;
                trait.action_attack_target = OrderAttack;
                TraitFactory.Add(trait, def.Name, def.Description + " " + def.Power + " Crusade: " + def.Crusade + ". Motto: \"" + def.Motto + "\"");
            }
            ActorTrait gm = TraitFactory.Create(GrandMasterTrait, "MedievalFantasy/Icons/Ranks/legendary", AdventurerLibrary.Group, priority--);
            gm.rarity = Rarity.R2_Epic;
            gm.base_stats["health"] = 60f; gm.base_stats["damage"] = 8f; gm.base_stats["armor"] = 3f;
            TraitFactory.Add(gm, "Grand Master", "Leader of a knight order. The order's knights fight harder at their side.");
            try { CreateOrderColors(); } catch (Exception e) { MfeLog.Throttled("order colours", e); }
            try { CreateOrderBuildings(); } catch (Exception e) { MfeLog.Throttled("order buildings", e); }
            _registered = true;
        }

        // ---- order nations ---------------------------------------------------------------------------------------
        /// <summary>The order a kingdom IS (its order nation), as a one-item list; empty for ordinary kingdoms.</summary>
        public static List<KnightOrderDef> OrdersOf(Kingdom pKingdom)
        {
            List<KnightOrderDef> result = new List<KnightOrderDef>();
            KnightOrderDef def = NationOrder(pKingdom);
            if (def != null) result.Add(def);
            return result;
        }

        public static KnightOrderDef NationOrder(Kingdom pKingdom)
        {
            if (!Mfe.IsAlive(pKingdom) || pKingdom.data == null) return null;
            string id;
            pKingdom.data.get(KeyNation, out id, null);
            return Get(id);
        }

        public static bool HasOrder(Kingdom pKingdom) { return NationOrder(pKingdom) != null; }

        /// <summary>The living kingdom that is this order's nation, or null.</summary>
        public static Kingdom NationOf(KnightOrderDef pOrder)
        {
            if (pOrder == null || World.world == null || World.world.kingdoms == null) return null;
            foreach (Kingdom k in World.world.kingdoms.list)
                if (Mfe.IsAlive(k) && k.isCiv() && NationOrder(k) == pOrder) return k;
            return null;
        }

        /// <summary>
        /// Found an order as its own nation (also used by the spawn menu). A city of the kingdom breaks away peacefully
        /// (one with a Chapter House if it has one, never the capital while there are others) with its best fighter as
        /// king and Grand Master; a kingdom of one city becomes the order itself. False if the order already has a nation.
        /// </summary>
        public static bool Found(Kingdom pKingdom, KnightOrderDef pOrder, bool pAnnounce = true, City pCity = null)
        {
            if (!Mfe.IsAlive(pKingdom) || pOrder == null || NationOf(pOrder) != null || HasOrder(pKingdom)) return false;
            Kingdom nation;
            if (pKingdom.countCities() <= 1)
                nation = pKingdom;
            else
            {
                City seat = pCity != null && pCity != pKingdom.capital && pCity.kingdom == pKingdom ? pCity : SeatFor(pKingdom);
                if (seat == null) return false;
                Actor master = Champion(seat);
                if (master == null) return false;
                nation = seat.makeOwnKingdom(master, false, false);
                if (!Mfe.IsAlive(nation)) return false;
            }
            nation.data.set(KeyNation, pOrder.Id);
            try { nation.setName(pOrder.Name, true); } catch (Exception e) { MfeLog.Throttled("order name", e); }
            Founded++;
            string text = The(pOrder.Name) + " rose as a nation of its own" + (nation == pKingdom ? "" : ", breaking away from " + Mfe.Name(pKingdom))
                          + ": \"" + pOrder.Motto + "\"";
            Chronicle.Add(text);
            if (pAnnounce) Mfe.Notify(text, pOrder.Color);
            return true;
        }

        public const int Retinue = 8;

        /// <summary>The Wild Hunt are their own race (storm elves), the Blood Knights theirs; the other orders are human.</summary>
        public static string SpeciesOf(KnightOrderDef pOrder)
        {
            string race = RaceOf(pOrder);
            return race != null && AssetManager.actor_library.get(race) != null ? race : "human";
        }

        /// <summary>The species an order belongs to (null = human orders, open to anyone): the Wild Hunt are the Wild Hunt
        /// race, the Deep Anvil dwarves, the Bloodtusk orcs and the Blood Knights the Blood Knight race.</summary>
        public static string RaceOf(KnightOrderDef pOrder)
        {
            if (pOrder == null) return null;
            switch (pOrder.Id)
            {
                case "silver_wolf": return RaceLibrary.WildHunt;
                case "deep_anvil": return "dwarf";
                case "blood_tusk": return "orc";
                case "blood_knight": return RaceLibrary.DarkKnight;
            }
            return null;
        }

        /// <summary>
        /// Spawn menu: place the order's Grand Master on empty land. The Grand Master founds the order's base right there
        /// (a new city and the order's own nation, named after the order and in its banner colours) with a retinue of
        /// sworn knights, and the base starts its Chapter House. One nation per order: false if it already stands.
        /// </summary>
        /// <summary>"The " before an order's name, unless the name already starts with it ("The Wild Hunt").</summary>
        private static string The(string pName)
        {
            return pName != null && pName.StartsWith("The ") ? pName : "The " + pName;
        }

        public static bool SpawnGrandMaster(WorldTile pTile, KnightOrderDef pOrder, out string pResult)
        {
            Locale.ApplySticky();
            pResult = null;
            if (pOrder == null || pTile == null || pTile.Type == null || pTile.Type.liquid) { pResult = "Click on land."; return false; }
            Kingdom existing = NationOf(pOrder);
            if (existing != null) { pResult = The(pOrder.Name) + " already stands (" + Mfe.Name(existing) + "). Remove it first."; return false; }
            if (pTile.zone != null && pTile.zone.city != null) { pResult = "Click on empty land, away from other cities."; return false; }
            Actor master = World.world.units.spawnNewUnit(SpeciesOf(pOrder), pTile, true, true, 0f, null, false, true);
            if (!Mfe.IsAlive(master)) { pResult = "Could not place the Grand Master here."; return false; }
            Knight(master);
            if (!master.buildCityAndStartCivilization() || master.city == null || !Mfe.IsAlive(master.kingdom))
            {
                pResult = "There is no room for the order's base here; try open land away from other cities.";
                return true;  // the Grand Master stays, alone
            }
            RaiseBase(master, pTile, pOrder, null);
            pResult = The(pOrder.Name) + " has raised its base.";
            return true;
        }

        /// <summary>
        /// The Grand Master has just built a new city: it becomes the order's nation (named after the order, in its banner
        /// colours), a retinue of sworn knights gathers, and the base starts its Chapter House free of cost.
        /// </summary>
        private static void RaiseBase(Actor master, WorldTile pTile, KnightOrderDef pOrder, string pStory)
        {
            Kingdom nation = master.kingdom;
            City seat = master.city;
            nation.data.set(KeyNation, pOrder.Id);
            try { nation.setName(pOrder.Name, true); } catch (Exception e) { MfeLog.Throttled("order name", e); }
            ApplyColors(nation, pOrder);
            Swear(master, pOrder, nation);
            master.addTrait(GrandMasterTrait);
            master.setStatsDirty();
            for (int i = 0; i < Retinue; i++)
            {
                WorldTile t = Mfe.Tile(pTile.x + Mfe.Rand(-3, 4), pTile.y + Mfe.Rand(-3, 4));
                if (t == null || t.Type == null || t.Type.liquid || !t.isSameIsland(pTile)) t = pTile;
                Actor knight = World.world.units.spawnNewUnit(SpeciesOf(pOrder), t, false, true, 0f, null, false, true);
                if (!Mfe.IsAlive(knight)) continue;
                knight.joinCity(seat);
                if (i < 5) Knight(knight);                 // five knights; the rest are serving brothers who build the base
                Swear(knight, pOrder, nation);
            }
            StartChapterHouse(seat, pOrder);                 // the base starts its Chapter House at once, free of cost
            Founded++;
            string text = pStory ?? (Mfe.Name(master) + ", Grand Master of the " + pOrder.Name + ", raised the order's base: \"" + pOrder.Motto + "\"");
            Chronicle.Add(text);
            Mfe.Notify(text, pOrder.Color);
        }

        // ---- veterans found orders -----------------------------------------------------------------------------------
        /// <summary>A warrior needs MORE than this many kills before they may ride off and found one of the orders.</summary>
        public const int VeteranKills = 50;
        private const string KeyQuest = "mfe_ko_quest";          // the order a veteran rides off to found
        private const string KeyQuestX = "mfe_ko_quest_x";
        private const string KeyQuestY = "mfe_ko_quest_y";
        private const string KeyQuestT = "mfe_ko_quest_t";       // order ticks spent on the road
        private const int QuestPatience = 15;                     // ticks (about a year and a half) before a new spot is sought
        private const int QuestGiveUp = 60;                       // ticks before the quest is abandoned

        /// <summary>
        /// A warrior of any civilised kingdom with more than 50 kills, who is not a king and not already sworn to an order,
        /// takes up the quest to found an order that has no nation yet (one veteran per order at a time). They leave home,
        /// walk to open land and there found the order's base as its Grand Master, exactly like the spawn menu.
        /// </summary>
        private static void Veterans()
        {
            var questing = new Dictionary<string, Actor>();
            var candidates = new List<Actor>();
            foreach (Actor a in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(a) || a.data == null) continue;
                string quest;
                a.data.get(KeyQuest, out quest, null);
                if (!string.IsNullOrEmpty(quest)) { if (!questing.ContainsKey(quest)) questing[quest] = a; else EndQuest(a); continue; }
                if (a.data.kills > VeteranKills && CanQuest(a)) candidates.Add(a);
            }
            foreach (var kv in questing) Quest(kv.Value, Get(kv.Key));
            foreach (Actor v in candidates)
            {
                KnightOrderDef order = PickOrder(v, questing);
                if (order == null) return;                               // every order stands or has its founder on the road
                WorldTile spot = FindBaseSpot(v);
                if (spot == null) continue;
                v.data.set(KeyQuest, order.Id);
                v.data.set(KeyQuestX, spot.x);
                v.data.set(KeyQuestY, spot.y);
                v.data.set(KeyQuestT, 0);
                questing[order.Id] = v;
                string text = Mfe.Name(v) + ", veteran of " + v.data.kills + " kills, left " + Mfe.Name(v.kingdom) + " to found the " + order.Name;
                Chronicle.Add(text);
                Mfe.Notify(text, order.Color);
                v.goTo(spot);
            }
        }

        private static bool CanQuest(Actor a)
        {
            if (a.isBaby() || a.isKing() || a.kingdom == null || !a.kingdom.isCiv() || HasOrder(a.kingdom) || OrderOf(a) != null) return false;
            if (a.kingdom.asset != null && a.kingdom.asset.is_forced_by_trait) return false;
            KingdomAsset civ = a.asset == null ? null : AssetManager.kingdoms.get(a.asset.kingdom_id_civilization);
            return civ != null && civ.civ;
        }

        /// <summary>An order with no nation and no founder on the road; a veteran's own people's order first (elves count as
        /// kin of the Wild Hunt), the rest is chance among the human orders.</summary>
        private static KnightOrderDef PickOrder(Actor v, Dictionary<string, Actor> pQuesting)
        {
            var free = new List<KnightOrderDef>();
            foreach (KnightOrderDef o in _orders)
                if (NationOf(o) == null && !pQuesting.ContainsKey(o.Id)) free.Add(o);
            if (free.Count == 0) return null;
            string species = v.asset != null ? v.asset.id : null;
            foreach (KnightOrderDef o in free) if (RaceOf(o) != null && RaceOf(o) == species) return o;   // their own people's order first
            // Kin: elves found the Wild Hunt. Humans are NOT kin of the Blood Knights (that race is only built on the human
            // body), so human veterans no longer always found the Blood Knights (v2.4.2).
            foreach (KnightOrderDef o in free)
                if (RaceOf(o) != null && species != "human" && RaceLibrary.Kin(RaceOf(o)) == species) return o;
            free.RemoveAll(o => RaceOf(o) != null);                                                       // the race orders take only their own
            if (free.Count == 0) return null;
            return free[Mfe.Rand(0, free.Count)];
        }

        /// <summary>Open land on the veteran's island, 15 to 45 tiles away, with no city in or next to its zone.</summary>
        private static WorldTile FindBaseSpot(Actor v)
        {
            WorldTile from = v.current_tile;
            if (from == null) return null;
            if (GoodForBase(from, v)) return from;
            for (int i = 0; i < 60; i++)
            {
                float ang = Mfe.Rand() * 6.2832f, r = 15f + Mfe.Rand() * 30f;
                WorldTile t = Mfe.Tile(from.x + (int)(Math.Cos(ang) * r), from.y + (int)(Math.Sin(ang) * r));
                if (t != null && t.isSameIsland(from) && GoodForBase(t, v)) return t;
            }
            return null;
        }

        private static bool GoodForBase(WorldTile t, Actor v)
        {
            if (t == null || t.Type == null || t.Type.liquid || t.zone == null || t.zone.hasCity()) return false;
            if (t.zone.neighbours != null)
                foreach (TileZone z in t.zone.neighbours) if (z != null && z.hasCity()) return false;
            try { return t.zone.isGoodForNewCity(v); } catch { return t.zone.isGoodForNewCity(); }
        }

        /// <summary>One step of a veteran's quest: keep walking; once on open land, found the order there.</summary>
        private static void Quest(Actor v, KnightOrderDef order)
        {
            if (order == null || NationOf(order) != null || v.isKing() || OrderOf(v) != null) { EndQuest(v); return; }
            int t, x, y;
            v.data.get(KeyQuestT, out t, 0);
            v.data.get(KeyQuestX, out x, 0);
            v.data.get(KeyQuestY, out y, 0);
            t++;
            v.data.set(KeyQuestT, t);
            WorldTile spot = Mfe.Tile(x, y);
            WorldTile here = v.current_tile;
            bool arrived = spot != null && here != null && Mfe.Distance(here, spot) <= 4f;
            if ((arrived || t % QuestPatience == 0) && GoodForBase(here, v))
            {
                FoundAsVeteran(v, order);
                return;
            }
            if (t >= QuestGiveUp) { Chronicle.Add(Mfe.Name(v) + " gave up the quest to found the " + order.Name); EndQuest(v); return; }
            if (spot == null || arrived || t % QuestPatience == 0 || !GoodForBase(spot, v))
            {
                spot = FindBaseSpot(v);
                if (spot == null) return;
                v.data.set(KeyQuestX, spot.x);
                v.data.set(KeyQuestY, spot.y);
            }
            if (!v.isFighting()) v.goTo(spot);
        }

        private static void EndQuest(Actor v)
        {
            v.data.removeString(KeyQuest);
            v.data.removeInt(KeyQuestX);
            v.data.removeInt(KeyQuestY);
            v.data.removeInt(KeyQuestT);
        }

        /// <summary>The veteran leaves their kingdom and city, builds a new city where they stand and raises the order's base.</summary>
        private static void FoundAsVeteran(Actor v, KnightOrderDef order)
        {
            string home = Mfe.Name(v.kingdom);
            EndQuest(v);
            v.stopMovement();
            v.removeFromPreviousFaction();
            v.setDefaultKingdom();
            if (!v.buildCityAndStartCivilization() || v.city == null || !Mfe.IsAlive(v.kingdom)) return;
            Knight(v);
            RaiseBase(v, v.current_tile, order, Mfe.Name(v) + ", veteran of " + v.data.kills + " kills from " + home
                + ", founded the " + order.Name + " and became its Grand Master: \"" + order.Motto + "\"");
        }

        // ---- the order nation's own kingdom banner (v2.4.0) ----------------------------------------------------------
        /// <summary>Banner shape and emblem per order (Tools/art/kingdom_banners.py), in place of a random vanilla one;
        /// the game still tints them with the kingdom's colours.</summary>
        private static readonly Dictionary<string, Sprite> _bannerParts = new Dictionary<string, Sprite>();

        private static Sprite BannerPart(Kingdom pKingdom, string pPart)
        {
            KnightOrderDef order = pKingdom == null || pKingdom.data == null ? null : NationOrder(pKingdom);
            if (order == null) return null;
            string key = order.Id + "_" + pPart;
            Sprite sprite;
            if (!_bannerParts.TryGetValue(key, out sprite))
            {
                try { sprite = SpriteTextureLoader.getSprite("MedievalFantasy/Banners/" + key); } catch { sprite = null; }
                _bannerParts[key] = sprite;
            }
            return sprite;
        }

        [HarmonyPatch(typeof(Kingdom), "getElementBackground")]
        internal static class OrderBannerBackgroundPatch
        {
            private static void Postfix(Kingdom __instance, ref Sprite __result)
            {
                try { Sprite s = BannerPart(__instance, "bg"); if (s != null) __result = s; }
                catch (Exception e) { MfeLog.Throttled("order banner", e); }
            }
        }

        [HarmonyPatch(typeof(Kingdom), "getElementIcon")]
        internal static class OrderBannerIconPatch
        {
            private static void Postfix(Kingdom __instance, ref Sprite __result)
            {
                try { Sprite s = BannerPart(__instance, "icon"); if (s != null) __result = s; }
                catch (Exception e) { MfeLog.Throttled("order banner", e); }
            }
        }

        // ---- the order nation's colours match its banner ------------------------------------------------------------
        /// <summary>Banner colours per order: main (the cloth) and second (the border), as in Tools/art/towns.py.</summary>
        private static readonly Dictionary<string, Color32[]> BannerColors = new Dictionary<string, Color32[]>
        {
            { "radiant", new[] { new Color32(200, 52, 34, 255), new Color32(242, 176, 64, 255) } },      // dragon red and gold
            { "blood_knight", new[] { new Color32(28, 20, 26, 255), new Color32(170, 22, 42, 255) } },    // black and blood crimson
            { "wyrmbane", new[] { new Color32(200, 206, 216, 255), new Color32(52, 54, 64, 255) } },     // silver, with charcoal
            { "silver_wolf", new[] { new Color32(36, 42, 58, 255), new Color32(143, 240, 255, 255) } },  // black iron and ice
            { "black_rose", new[] { new Color32(176, 36, 32, 255), new Color32(113, 118, 126, 255) } },  // crimson and iron
            { "deep_anvil", new[] { new Color32(216, 168, 72, 255), new Color32(44, 58, 86, 255) } },     // gold, with deep blue
            { "blood_tusk", new[] { new Color32(150, 44, 28, 255), new Color32(222, 206, 170, 255) } },   // rust red and bone
        };
        private static readonly Dictionary<string, ColorAsset> _colorFor = new Dictionary<string, ColorAsset>();

        private static float Dist(Color32 a, Color32 b)
        {
            float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return dr * dr * 0.3f + dg * dg * 0.59f + db * db * 0.11f;
        }

        private static Color32 Parse(string pHex)
        {
            if (string.IsNullOrEmpty(pHex)) return new Color32(128, 128, 128, 255);
            Color c;
            return ColorUtility.TryParseHtmlString(pHex.StartsWith("#") ? pHex : "#" + pHex, out c) ? (Color32)c : new Color32(128, 128, 128, 255);
        }

        /// <summary>The game's kingdom colour closest to the order's banner (cloth first, border second).</summary>
        private static string Hex(Color32 c) { return "#" + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2"); }

        /// <summary>Adds each order's exact banner colours to the kingdom colour library at startup (so the index saved
        /// with a world stays the same each session). They are added after the library's free lists are built, so ordinary
        /// kingdoms never pick them.</summary>
        private static void CreateOrderColors()
        {
            ColorLibrary lib = AssetManager.kingdom_colors_library;
            if (lib == null || lib.list == null) return;
            foreach (KeyValuePair<string, Color32[]> kv in BannerColors)
            {
                string id = "mfe_order_" + kv.Key;
                try
                {
                    ColorAsset c = lib.get(id);
                    if (c == null)
                    {
                        string main = Hex(kv.Value[0]);
                        if (ColorAsset.isColorAssetExists(main)) continue;
                        c = new ColorAsset();
                        c.id = id;
                        c.setMainHexColors(main, Hex(kv.Value[1]), main);
                        c.index_id = ColorAsset._create_last_index_id++;
                        lib.add(c);
                    }
                    c.initColor();                    // added after the library's own init: without this the name text is invisible
                    _exactColor[kv.Key] = c;
                }
                catch (Exception e) { MfeLog.Throttled("order colour " + kv.Key, e); }
            }
        }

        private static readonly Dictionary<string, ColorAsset> _exactColor = new Dictionary<string, ColorAsset>();

        private static ColorAsset ColorFor(Kingdom pNation, KnightOrderDef pOrder)
        {
            ColorAsset best;
            if (_exactColor.TryGetValue(pOrder.Id, out best) && best != null && pNation.getColorLibrary() == AssetManager.kingdom_colors_library) return best;
            if (_colorFor.TryGetValue(pOrder.Id, out best) && best != null) return best;
            Color32[] want;
            if (!BannerColors.TryGetValue(pOrder.Id, out want)) return null;
            ColorLibrary lib = pNation.getColorLibrary();
            if (lib == null || lib.list == null) return null;
            float bestScore = float.MaxValue;
            foreach (ColorAsset c in lib.list)
            {
                if (c == null) continue;
                float score = Dist(Parse(c.color_main), want[0]) + 0.6f * Dist(Parse(c.color_main_2), want[1]);
                if (score < bestScore) { bestScore = score; best = c; }
            }
            if (best != null) _colorFor[pOrder.Id] = best;
            return best;
        }

        public static void ApplyColors(Kingdom pNation, KnightOrderDef pOrder)
        {
            try
            {
                ColorAsset color = ColorFor(pNation, pOrder);
                if (color != null) color.initColor();                               // no-op once done
                if (color != null && pNation.getColor() != color) pNation.updateColor(color);
            }
            catch (Exception e) { MfeLog.Throttled("order colours", e); }
        }

        private static void Knight(Actor pActor)
        {
            pActor.setProfession(UnitProfession.Warrior, true);
            try { ProfessionSystem.Assign(pActor, ProfessionLibrary.Knight); } catch (Exception e) { MfeLog.Throttled("order knight", e); }
        }

        // ---- the order's own armor set (v2.4.0) ----------------------------------------------------------------------
        private static readonly EquipmentType[] SetSlots = { EquipmentType.Armor, EquipmentType.Helmet, EquipmentType.Boots };

        /// <summary>Every knight (and the Grand Master) of the order wears its own armor, helm and boots, given by the order
        /// free of cost; what they wore before goes to the city's storage. A few knights per pass.</summary>
        private void Outfit(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            int given = 0;
            foreach (Actor a in Members(pKingdom, pOrder))
            {
                if (given >= 6) return;
                if (!Mfe.IsAlive(a) || a.isBaby() || !a.hasEquipment()) continue;
                ProfessionDef prof = ProfessionLibrary.Of(a);
                bool knight = a.hasTrait(GrandMasterTrait) || (prof != null && prof.Id == ProfessionLibrary.Knight) || a.isKing();
                if (!knight) continue;
                foreach (EquipmentType slot in SetSlots)
                {
                    ArmorDef piece = ArmorLibrary.OrderPiece(pOrder.Id, slot);
                    if (piece == null) continue;
                    EquipmentAsset asset = EquipmentRegistry.Armor(piece.Id, piece.MaterialList[0]);
                    if (asset == null) continue;
                    ActorEquipmentSlot worn = a.equipment.getSlot(slot);
                    if (worn == null || (!worn.isEmpty() && worn.getItem().getAsset() == asset)) continue;
                    Item item = Forge.Create(asset, a.city, null, a.hasTrait(GrandMasterTrait) ? RarityTiers.Legendary : RarityTiers.Rare);
                    if (item != null && !Forge.Equip(a, item) && a.city != null) a.city.tryToPutItem(item);
                    given++;
                }
            }
        }

        private static void Swear(Actor pActor, KnightOrderDef pOrder, Kingdom pNation)
        {
            pActor.data.set(KeyMember, pOrder.Id);
            pActor.data.set(KeyMemberKingdom, pNation.data.id);
            pActor.addTrait(pOrder.TraitId);
            pActor.setStatsDirty();
        }

        /// <summary>The base pitches a War Tent when its knights run out of room (houses are not built there), and raises
        /// up to four barracks (free of cost) once the first tent stands.</summary>
        private static void RaiseCamp(Kingdom pNation)
        {
            if (!Mfe.Chance(0.4f)) return;
            FantasyBuildingDef tent = FantasyBuildings.Get(FantasyBuildings.WarTent);
            foreach (City c in pNation.getCities())
            {
                if (!Mfe.IsAlive(c) || c.under_construction_building != null || c.isInDanger() || c.status == null) continue;
                int tents = tent != null ? c.countBuildingsType(tent.Type, true) : 0;
                int barracks = c.countBuildingsType("type_barracks", true);
                bool wantBarracks = barracks < BaseBarracks && tents >= 1 && (barracks == 0 || Mfe.Chance(0.5f));
                Building built = null;
                if (wantBarracks)
                {
                    string race = c.getActorAsset() != null ? c.getActorAsset().id : "human";
                    BuildingAsset b = AssetManager.buildings.get("barracks_" + race) ?? AssetManager.buildings.get("barracks_human");
                    b = OrderVariant(c, b);                                         // the order's own barracks
                    if (b != null) built = FreeBuild(c, b, "order barracks");        // the order's own barracks cost nothing
                }
                if (built == null && tent != null && c.status.housing_free <= 2 && FantasyBuildings.CanBuild(tent, c))
                {
                    BuildingAsset t = AssetManager.buildings.get(FantasyBuildings.AssetFor(tent, c));
                    if (t != null) built = CityBehBuild.tryToBuild(c, t);
                }
                if (built != null && Mfe.Chance(0.3f))
                    Chronicle.Add(Mfe.Name(c) + (built.asset != null && built.asset.type == "type_barracks" ? " raised barracks" : " pitched a war tent"));
            }
        }

        /// <summary>Starts a building in the city without spending resources (the vanilla build call checks and spends the
        /// asset's cost, so the cost is swapped for nothing while it runs).</summary>
        private static Building FreeBuild(City pCity, BuildingAsset pAsset, string pWhat)
        {
            Building built = null;
            ConstructionCost cost = pAsset.cost;
            pAsset.cost = FreeCost;
            try { built = CityBehBuild.tryToBuild(pCity, pAsset); }
            catch (Exception e) { MfeLog.Throttled(pWhat, e); }
            finally { pAsset.cost = cost; }
            return built;
        }

        /// <summary>An order base without a Chapter House starts one as soon as it can (no town size needed).</summary>
        private static void RaiseChapterHouse(Kingdom pNation)
        {
            if (!Mfe.Chance(0.3f)) return;
            KnightOrderDef order = NationOrder(pNation);
            foreach (City c in pNation.getCities())
            {
                if (!Mfe.IsAlive(c) || c.isInDanger()) continue;
                StartChapterHouse(c, order);
            }
        }

        /// <summary>Order nations founded before an order was renamed take the new name.</summary>
        private static readonly HashSet<string> LegacyNames = new HashSet<string> { "Order of the Ashen Pyre", "Brotherhood of the Broken Lance", "Order of the Grey Boar", "The Silver Hunt", "The Monster Hunters" };

        private static void RenameLegacy(Kingdom pNation, KnightOrderDef pOrder)
        {
            string name = pNation.data != null ? pNation.data.name : null;
            if (name != null && LegacyNames.Contains(name))
            {
                try { pNation.setName(pOrder.Name, true); } catch (Exception e) { MfeLog.Throttled("order rename", e); }
            }
        }

        private static readonly ConstructionCost FreeCost = new ConstructionCost(0, 0, 0, 0);

        /// <summary>
        /// Lays the foundations of the order's Chapter House in the city at no cost (the vanilla build call checks and
        /// spends the asset's cost, so the cost is swapped for nothing while it runs). Null if one already stands or is
        /// going up, or there is no room yet.
        /// </summary>
        private static Building StartChapterHouse(City pCity, KnightOrderDef pOrder)
        {
            if (!Mfe.IsAlive(pCity) || pCity.under_construction_building != null) return null;
            FantasyBuildingDef def = FantasyBuildings.Get(FantasyBuildings.ChapterHouse);
            if (def == null || pCity.countBuildingsType(def.Type, true) > 0) return null;
            BuildingAsset asset = AssetManager.buildings.get(FantasyBuildings.AssetFor(def, pCity));
            if (asset == null) return null;
            Building built = FreeBuild(pCity, asset, "free chapter house");
            if (built != null && pOrder != null) Chronicle.Add(Mfe.Name(pCity) + " began raising the " + pOrder.Name + "'s Chapter House");
            return built;
        }

        /// <summary>The city that becomes the order's seat: one with a Chapter House, else the biggest that is not the capital.</summary>
        private static City SeatFor(Kingdom pKingdom)
        {
            City best = null;
            int bestScore = -1;
            foreach (City c in pKingdom.getCities())
            {
                if (!Mfe.IsAlive(c) || c == pKingdom.capital) continue;
                int score = c.getPopulationPeople() + 1000 * FantasyBuildings.Count(c, FantasyBuildings.ChapterHouse);
                if (score > bestScore) { best = c; bestScore = score; }
            }
            return best;
        }

        /// <summary>The city's strongest knight or fighter (or its leader, or any grown-up) to lead the order.</summary>
        private static Actor Champion(City pCity)
        {
            Actor best = null;
            foreach (Actor a in pCity.units)
            {
                if (!Mfe.IsAlive(a) || a.isBaby() || a.isKing()) continue;
                if (!Eligible(a) && a != pCity.leader) continue;
                if (best == null || Strength(a) > Strength(best)) best = a;
            }
            if (best != null) return best;
            if (Mfe.IsAlive(pCity.leader)) return pCity.leader;
            foreach (Actor a in pCity.units) if (Mfe.IsAlive(a) && !a.isBaby() && !a.isKing()) return a;
            return null;
        }

        /// <summary>The order gives up its nationhood: the kingdom goes on as an ordinary kingdom, the knights leave.</summary>
        public static void Disband(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            if (NationOrder(pKingdom) != pOrder) return;
            pKingdom.data.removeString(KeyNation);
        }

        public static int Renown(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            int r;
            pKingdom.data.get(KeyRenown + pOrder.Id, out r, 0);
            return r;
        }

        /// <summary>No longer limits membership (everyone in an order nation is in the order); kept for the UI.</summary>
        public static int Cap(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            int houses = 0;
            foreach (City c in pKingdom.getCities()) houses += FantasyBuildings.Count(c, FantasyBuildings.ChapterHouse);
            return Math.Min(60, 6 + 4 * pKingdom.countCities() + 6 * houses + 2 * (Renown(pKingdom, pOrder) / 10));
        }

        public static KnightOrderDef OrderOf(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return null;
            string id;
            pActor.data.get(KeyMember, out id, null);
            return Get(id);
        }

        // ---- the pass ------------------------------------------------------------------------------------------
        private readonly Dictionary<Kingdom, Dictionary<KnightOrderDef, List<Actor>>> _members = new Dictionary<Kingdom, Dictionary<KnightOrderDef, List<Actor>>>();
        private readonly List<Actor> _candidates = new List<Actor>();

        public void OnWorldReset() { _members.Clear(); _candidates.Clear(); Founded = 0; Crusades = 0; }

        public void Tick()
        {
            if (!Main.ContentReady || !_registered) return;
            try { Tally(); } catch (Exception e) { MfeLog.Throttled("knight order tally", e); }
            CollectMonsters();
            try { Veterans(); } catch (Exception e) { MfeLog.Throttled("order veterans", e); }
            foreach (Kingdom k in World.world.kingdoms.list)
            {
                if (!Mfe.IsAlive(k) || !k.isCiv() || !k.hasCapital()) continue;
                try
                {
                    foreach (KnightOrderDef order in OrdersOf(k))          // only order nations (spawned with their Grand Master)
                    {
                        Recruit(k, order);
                        GrandMaster(k, order);
                        Chapter(k, order);
                        MaybeCrusade(k, order);
                        RaiseChapterHouse(k);
                        RaiseCamp(k);
                        ApplyColors(k, order);
                        RenameLegacy(k, order);
                        ConvertBuildings(k);
                        Outfit(k, order);
                    }
                    FlyBanners(k);
                }
                catch (Exception e) { MfeLog.Throttled("knight order", e); }
            }
        }

        /// <summary>Current members per kingdom and order; members who left their kingdom leave the order.</summary>
        private void Tally()
        {
            _members.Clear();
            foreach (Actor a in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(a)) continue;
                KnightOrderDef order = OrderOf(a);
                if (order == null) continue;
                long kid;
                a.data.get(KeyMemberKingdom, out kid, -1L);
                if (a.kingdom == null || a.kingdom.data == null || a.kingdom.data.id != kid || !OrdersOf(a.kingdom).Contains(order))
                {
                    Leave(a, order);
                    continue;
                }
                Dictionary<KnightOrderDef, List<Actor>> byOrder;
                if (!_members.TryGetValue(a.kingdom, out byOrder)) { byOrder = new Dictionary<KnightOrderDef, List<Actor>>(); _members[a.kingdom] = byOrder; }
                List<Actor> list;
                if (!byOrder.TryGetValue(order, out list)) { list = new List<Actor>(); byOrder[order] = list; }
                list.Add(a);
            }
        }

        private List<Actor> Members(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            Dictionary<KnightOrderDef, List<Actor>> byOrder;
            List<Actor> list;
            if (_members.TryGetValue(pKingdom, out byOrder) && byOrder.TryGetValue(pOrder, out list)) return list;
            return new List<Actor>();
        }

        private static void Leave(Actor pActor, KnightOrderDef pOrder)
        {
            pActor.data.removeString(KeyMember);
            if (pActor.hasTrait(pOrder.TraitId)) pActor.removeTrait(pOrder.TraitId);
            if (pActor.hasTrait(GrandMasterTrait)) pActor.removeTrait(GrandMasterTrait);
            pActor.setStatsDirty();
        }

        private static bool Eligible(Actor pActor)
        {
            if (!Mfe.IsAlive(pActor) || pActor.isBaby() || pActor.isKing() || pActor.isCityLeader()) return false;
            if (OrderOf(pActor) != null) return false;
            if (AdventurerSystem.IsAdventurer(pActor))
            {
                AdventurerClass c = AdventurerLibrary.ClassOf(pActor);
                return c != null && !c.Caster;
            }
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            return prof != null && (prof.Id == ProfessionLibrary.Knight || prof.Id == ProfessionLibrary.Paladin || prof.Id == ProfessionLibrary.RoyalGuard
                                    || prof.Id == ProfessionLibrary.Warrior || prof.Id == ProfessionLibrary.Ranger);
        }

        /// <summary>Everyone in an order nation belongs to the order: every grown unit of its cities (newcomers and
        /// children who come of age too) swears the oath and wears the order's colours. About two in three serve as
        /// knights, the rest as serving brothers who build and gather. The ruler is the Grand Master.</summary>
        private void Recruit(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            List<Actor> members = Members(pKingdom, pOrder);
            _candidates.Clear();
            foreach (City city in pKingdom.getCities())
                foreach (Actor a in city.units)
                    if (Mfe.IsAlive(a) && !a.isBaby() && OrderOf(a) == null && (a.asset == null || !a.asset.is_boat)) _candidates.Add(a);
            if (_candidates.Count == 0) return;
            int knights = 0;
            foreach (Actor m in members) if (Mfe.IsAlive(m) && m.isWarrior()) knights++;
            foreach (Actor a in _candidates)
            {
                Swear(a, pOrder, pKingdom);
                members.Add(a);
                // about two in three take up arms; the rest serve the order as brothers who build, farm and gather
                if (a.isKing() || a.isCityLeader() || knights >= (members.Count * 2 + 2) / 3) continue;
                Knight(a);
                knights++;
            }
        }

        private static int Strength(Actor pActor)
        {
            return AdventurerSystem.IsAdventurer(pActor) ? AdventurerSystem.Level(pActor) * 2 : pActor.data.level * 3 + ProfessionSystem.Skill(pActor) / 10;
        }

        private void GrandMaster(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            List<Actor> members = Members(pKingdom, pOrder);
            Actor king = pKingdom.king;
            if (Mfe.IsAlive(king) && OrderOf(king) == null)
            {
                // the nation's ruler is the Grand Master and wears the order's oath
                king.data.set(KeyMember, pOrder.Id);
                king.data.set(KeyMemberKingdom, pKingdom.data.id);
                king.addTrait(pOrder.TraitId);
                king.setStatsDirty();
                members.Add(king);
            }
            if (members.Count == 0) return;
            Actor best = null;
            if (Mfe.IsAlive(king) && members.Contains(king)) best = king;
            else foreach (Actor a in members) if (best == null || Strength(a) > Strength(best)) best = a;
            foreach (Actor a in members)
            {
                bool should = a == best;
                if (should == a.hasTrait(GrandMasterTrait)) continue;
                if (should)
                {
                    a.addTrait(GrandMasterTrait);
                    Chronicle.Add(Mfe.Name(a) + " became Grand Master of the " + pOrder.Name + " of " + Mfe.Name(pKingdom));
                }
                else a.removeTrait(GrandMasterTrait);
                a.setStatsDirty();
            }
        }

        /// <summary>Members near a Chapter House of their kingdom rest and heal there.</summary>
        private void Chapter(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            foreach (Actor a in Members(pKingdom, pOrder))
            {
                if (a.isFighting() || a.city == null || a.current_tile == null) continue;
                if (a.getHealth() >= a.getMaxHealth()) continue;
                Building house = a.city.getBuildingOfType("type_mfe_" + FantasyBuildings.ChapterHouse, true, false, false, null);
                if (house != null && house.current_tile != null && Mfe.Distance(house.current_tile, a.current_tile) <= 10f)
                    a.restoreHealthPercent(0.05f);
            }
        }

        // ---- order banners (v2.4.0) ------------------------------------------------------------------------------
        /// <summary>Chapter House looks: 0 flies the kingdom colour, 1-4 the banner of each order (Tools/art/towns.py
        /// ORDER_BANNERS, same order). A kingdom with two orders shares its houses between them by position.</summary>
        private static readonly string[] BannerOrder = { "radiant", "wyrmbane", "silver_wolf", "black_rose", "deep_anvil", "blood_tusk", "blood_knight" };

        public static int BannerLook(Building pHouse)
        {
            if (pHouse == null || pHouse.current_tile == null) return 0;
            List<KnightOrderDef> orders = OrdersOf(pHouse.kingdom);
            if (orders.Count == 0) return 0;
            KnightOrderDef order = orders[Math.Abs(pHouse.current_tile.x + pHouse.current_tile.y) % orders.Count];
            return Array.IndexOf(BannerOrder, order.Id) + 1;
        }

        public static bool IsChapterHouse(Building pBuilding)
        {
            if (pBuilding == null || pBuilding.asset == null) return false;
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pBuilding.asset.id);
            return def != null && (def.Key == FantasyBuildings.ChapterHouse || def.Key == FantasyBuildings.WarTent);
        }

        public static void ApplyBanner(Building pHouse)
        {
            if (pHouse == null || !pHouse.isAlive() || pHouse.asset == null || pHouse.isUnderConstruction() || pHouse.asset.building_sprites == null) return;
            int look = BannerLook(pHouse);
            if (look < pHouse.asset.building_sprites.animation_data.Count && pHouse.animData_index != look) pHouse.setAnimData(look);
        }

        /// <summary>Keeps every Chapter House of the kingdom flying the right banner (orders founded or lost later).</summary>
        private static void FlyBanners(Kingdom pKingdom)
        {
            foreach (string key in new[] { FantasyBuildings.ChapterHouse, FantasyBuildings.WarTent })
            {
                FantasyBuildingDef def = FantasyBuildings.Get(key);
                if (def == null) continue;
                foreach (City c in pKingdom.getCities())
                {
                    List<Building> list;
                    if (c.buildings_dict_type == null || !c.buildings_dict_type.TryGetValue(def.Type, out list)) continue;
                    foreach (Building b in list) ApplyBanner(b);
                }
            }
        }

        [HarmonyPatch(typeof(Building), "initAnimationData")]
        internal static class BannerPatch
        {
            private static void Postfix(Building __instance)
            {
                if (!Main.ContentReady || !_registered) return;
                try { if (IsChapterHouse(__instance)) ApplyBanner(__instance); }
                catch (Exception e) { MfeLog.Throttled("order banner", e); }
            }
        }

        // ---- the order's base (v2.4.0) ---------------------------------------------------------------------------
        /// <summary>An order's base grows like any other city (houses, zones and every building; the old 12-house /
        /// 28-zone military-only cap was lifted at the user's request). Its hall, barracks, towers and the rest still take
        /// the order's own design, it raises War Tents and barracks for its knights, and it founds no further cities.</summary>
        public const int BaseBarracks = 4;

        public static bool IsOrderCity(City pCity) { return pCity != null && pCity.kingdom != null && HasOrder(pCity.kingdom); }

        // ---- each order's own base buildings (Tools/art/order_buildings.py) -----------------------------------------
        private static readonly string[] OrderBuildingIds =
        {
            "hall_human_0", "hall_human_1", "hall_human_2", "barracks_human", "watch_tower_human", "windmill_human_0", "windmill_human_1",
            "stockpile", "well", "bonfire", "training_dummy", "tent_human",
            "mfe_knight_academy", "mfe_archery_range", "mfe_armory", "mfe_military_camp",
            "mfe_guard_tower", "mfe_palisade_tower", "mfe_wall_tower", "mfe_gatehouse",
        };

        /// <summary>hall_human_0 -> hall_radiant_0; ids without "human" get the order appended (mirrors order_buildings.order_id).</summary>
        private static string OrderBuildingId(string pHumanId, string pOrder)
        {
            return pHumanId.Contains("human") ? pHumanId.Replace("human", pOrder) : pHumanId + "_" + pOrder;
        }
        private static readonly Dictionary<string, Dictionary<string, string>> _orderBuildings = new Dictionary<string, Dictionary<string, string>>();

        private static string OrderBuildingLabel(KnightOrderDef pOrder, string pHumanId)
        {
            string level = pHumanId.EndsWith("_1") ? " 2" : (pHumanId.EndsWith("_2") ? " 3" : string.Empty);
            if (pHumanId.StartsWith("hall")) return pOrder.Name + " Hall" + level;
            if (pHumanId.StartsWith("barracks")) return pOrder.Name + " Barracks";
            if (pHumanId.StartsWith("watch_tower")) return pOrder.Name + " Watch Tower";
            if (!pHumanId.StartsWith("windmill"))
            {
                string plain = pHumanId.Replace("mfe_", string.Empty).Replace("_human", string.Empty).Replace('_', ' ');
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (string w in plain.Split(' ')) if (w.Length > 0) sb.Append(sb.Length > 0 ? " " : string.Empty).Append(char.ToUpperInvariant(w[0])).Append(w.Substring(1));
                return pOrder.Name + " " + sb;
            }
            switch (pOrder.Id)
            {
                case "radiant": return "Dragon Roost" + level;
                case "blood_knight": return "Blood Font" + level;
                case "wyrmbane": return "Bane Still" + level;
                case "silver_wolf": return "Frost Rift" + level;
                case "deep_anvil": return "Rune Forge" + level;
                case "blood_tusk": return "Bone Totem" + level;
                default: return "Order Smithy" + level;
            }
        }

        /// <summary>Clones the human hall, barracks, watch tower and windmill for every order with the order's own art.</summary>
        private static void CreateOrderBuildings()
        {
            foreach (KnightOrderDef def in _orders)
            {
                Dictionary<string, string> map = new Dictionary<string, string>();
                foreach (string hid in OrderBuildingIds)
                {
                    BuildingAsset src = AssetManager.buildings.get(hid);
                    if (src == null) continue;
                    string newId = OrderBuildingId(hid, def.Id);
                    string path = "MedievalFantasy/Buildings/Orders/" + def.Id + "/" + newId;
                    Sprite[] own = null;
                    try { own = SpriteTextureLoader.getSpriteList(path, true); } catch { own = null; }
                    if (own == null || own.Length == 0) continue;
                    if (AssetManager.buildings.get(newId) == null)
                    {
                        BuildingAsset b = new BuildingAsset();
                        RaceLibrary.CopyFields(src, b);
                        b.id = newId;
                        b.buildings = new HashSet<Building>();
                        b.base_stats = src.base_stats != null ? (BaseStats)src.base_stats.Clone() : new BaseStats();
                        b.sprites_are_initiated = false;
                        b.building_sprites = null;
                        b.sprite_path = path;
                        AssetManager.buildings.add(b);
                        string label = OrderBuildingLabel(def, hid);
                        Locale.Add("building_" + newId, label);
                        Locale.Add(newId, label);
                    }
                    map[hid] = newId;
                }
                foreach (KeyValuePair<string, string> kv in map)                     // upgrades stay inside the order
                {
                    BuildingAsset b = AssetManager.buildings.get(kv.Value);
                    string next;
                    if (b != null && !string.IsNullOrEmpty(b.upgrade_to) && map.TryGetValue(b.upgrade_to, out next)) b.upgrade_to = next;
                    if (b != null && !string.IsNullOrEmpty(b.upgraded_from) && map.TryGetValue(b.upgraded_from, out next)) b.upgraded_from = next;
                }
                _orderBuildings[def.Id] = map;
            }
        }

        /// <summary>Buildings already standing in an order base take the order's own design, swapped in place the way the
        /// game upgrades a building (same footprint), a few per pass.</summary>
        private static void ConvertBuildings(Kingdom pNation)
        {
            int done = 0;
            foreach (City c in pNation.getCities())
            {
                if (!Mfe.IsAlive(c)) continue;
                foreach (Building b in c.buildings.ToArray())
                {
                    if (done >= 4) return;
                    if (b == null || !b.isAlive() || b.asset == null || b.isUnderConstruction()) continue;
                    BuildingAsset to = OrderVariant(c, b.asset);
                    if (to == null || to == b.asset) continue;
                    try
                    {
                        b.asset.buildings.Remove(b);
                        b.makeZoneDirty();
                        b.setTemplate(to);
                        b.initAnimationData();
                        b.updateStats();
                        done++;
                    }
                    catch (Exception e) { MfeLog.Throttled("order building swap", e); }
                }
            }
        }

        /// <summary>In an order base, the order's own version of a human building (else the building itself).</summary>
        public static BuildingAsset OrderVariant(City pCity, BuildingAsset pAsset)
        {
            if (pAsset == null || pCity == null || !IsOrderCity(pCity)) return pAsset;
            KnightOrderDef order = NationOrder(pCity.kingdom);
            Dictionary<string, string> map;
            string id;
            if (order == null || !_orderBuildings.TryGetValue(order.Id, out map)) return pAsset;
            string key = pAsset.id;
            if (!map.ContainsKey(key))                                             // elf / orc / dwarf base: hall_elf_0 -> hall_human_0
            {
                string species = pCity.getSpecies();
                RaceDef race = RaceLibrary.Get(species);
                if (race != null) key = key.Replace(race.Short, "human");                            // hall_dark_knight_0 -> hall_human_0
                else if (!string.IsNullOrEmpty(species) && species != "human") key = key.Replace(species, "human");
            }
            if (!map.TryGetValue(key, out id)) return pAsset;
            return AssetManager.buildings.get(id) ?? pAsset;
        }

        [HarmonyPatch(typeof(BuildOrder), "getBuildingAsset")]
        internal static class OrderBuildingPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(City pCity, ref BuildingAsset __result)
            {
                if (!Main.ContentReady || __result == null) return;
                try { __result = OrderVariant(pCity, __result); }
                catch (Exception e) { MfeLog.Throttled("order building", e); }
            }
        }

        /// <summary>Order nations found no new cities: the order is a base, not a realm.</summary>
        [HarmonyPatch(typeof(Actor), "canBuildNewCity")]
        internal static class BaseNoNewCityPatch
        {
            private static void Postfix(Actor __instance, ref bool __result)
            {
                if (!__result || !Main.ContentReady || __instance == null) return;
                try { if (__instance.kingdom != null && HasOrder(__instance.kingdom)) __result = false; }
                catch (Exception e) { MfeLog.Throttled("order base city", e); }
            }
        }

        [HarmonyPatch(typeof(BehKingCheckNewCityFoundation), "execute")]
        internal static class BaseNoFoundationPatch
        {
            private static bool Prefix(Actor pActor, ref BehResult __result)
            {
                if (!Main.ContentReady || pActor == null || pActor.kingdom == null || !HasOrder(pActor.kingdom)) return true;
                __result = BehResult.Continue;
                return false;
            }
        }

        // ---- crusades ----------------------------------------------------------------------------------------------
        private static void CollectMonsters()
        {
            _monsters.Clear();
            foreach (Actor unit in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(unit) || unit.kingdom == null || unit.current_tile == null) continue;
                if (unit.kingdom.isCiv() || unit.kingdom.isNomads()) continue;
                if (unit.asset == null || unit.asset.is_boat || unit.isInsideSomething()) continue;
                _monsters.Add(unit);
            }
        }

        private void MaybeCrusade(Kingdom pKingdom, KnightOrderDef pOrder)
        {
            float last;
            pKingdom.data.get(KeyLastCrusade + pOrder.Id, out last, -9999f);
            float every = pOrder.Id == "silver_wolf" ? 20f : 45f;               // the wardens patrol more often
            if (Mfe.Now - last < every || !Mfe.Chance(0.5f)) return;
            WorldTile from = pKingdom.capital.getTile(false);
            if (from == null) return;
            Actor target = null;
            WorldTile goal = null;
            switch (pOrder.Id)
            {
                case "radiant":
                    target = Nearest(from, 90f, IsGreatBeast);
                    if (target == null) goal = EnemyCity(pKingdom, from);
                    break;
                case "blood_knight": goal = EnemyCity(pKingdom, from); break;
                case "wyrmbane": target = Mightiest(from, 90f); break;
                case "silver_wolf":
                    foreach (City c in pKingdom.getCities())
                    {
                        WorldTile t = c.getTile(false);
                        target = t != null ? Nearest(t, 25f, null) : null;
                        if (target != null) break;
                    }
                    break;
                case "black_rose":
                case "blood_tusk":
                    goal = EnemyCity(pKingdom, from);
                    break;
                case "deep_anvil":
                    target = Nearest(from, 80f, IsGreatBeast);
                    if (target == null) goal = EnemyCity(pKingdom, from);
                    break;
            }
            if (target != null) goal = target.current_tile;
            if (goal == null) return;
            int sent = 0;
            foreach (Actor a in Members(pKingdom, pOrder))
            {
                if (sent >= 8) break;
                if (!AdventureSystem.Idle(a, false) || !goal.isSameIsland(a.current_tile)) continue;
                AdventureSystem.Go(a, goal);
                if (target != null) AdventureSystem.Engage(a, target);
                sent++;
            }
            if (sent == 0) return;
            pKingdom.data.set(KeyLastCrusade + pOrder.Id, (float)Mfe.Now);
            Crusades++;
            string what = target != null ? Mfe.Name(target) : "the enemy";
            Chronicle.Add(The(pOrder.Name) + " of " + Mfe.Name(pKingdom) + " rode out against " + what + " (" + sent + " knights)");
        }

        private static Actor Nearest(WorldTile pFrom, float pMax, Func<Actor, bool> pWhich)
        {
            Actor best = null;
            float bestDist = pMax;
            foreach (Actor m in _monsters)
            {
                if (!Mfe.IsAlive(m) || m.current_tile == null || (pWhich != null && !pWhich(m))) continue;
                float d = Mfe.Distance(m.current_tile, pFrom);
                if (d < bestDist) { best = m; bestDist = d; }
            }
            return best;
        }

        private static Actor Mightiest(WorldTile pFrom, float pMax)
        {
            Actor best = null;
            foreach (Actor m in _monsters)
            {
                if (!Mfe.IsAlive(m) || m.current_tile == null || Mfe.Distance(m.current_tile, pFrom) > pMax) continue;
                if (best == null || m.getMaxHealth() > best.getMaxHealth()) best = m;
            }
            return best != null && (IsGreatBeast(best) || best.getMaxHealth() >= 150) ? best : null;
        }

        private static WorldTile EnemyCity(Kingdom pKingdom, WorldTile pFrom)
        {
            if (!pKingdom.hasEnemies()) return null;
            WorldTile best = null;
            float bestDist = 120f;
            foreach (Kingdom enemy in pKingdom.getEnemiesKingdoms())
            {
                if (!Mfe.IsAlive(enemy)) continue;
                foreach (City c in enemy.getCities())
                {
                    WorldTile t = c.getTile(false);
                    if (t == null || !t.isSameIsland(pFrom)) continue;
                    float d = Mfe.Distance(t, pFrom);
                    if (d < bestDist) { best = t; bestDist = d; }
                }
            }
            return best;
        }

        public static bool IsUnholy(Actor pActor)
        {
            if (pActor == null || pActor.asset == null) return false;
            string id = pActor.asset.id ?? string.Empty;
            return RaceLibrary.IsDarkKnight(pActor) || pActor.hasTrait("undead") || id.Contains("skeleton") || id.Contains("zombie") || id.Contains("ghost")
                   || id.Contains("demon") || id.Contains("lich") || id.Contains("ghoul") || id.Contains("wraith") || id.Contains("bone")
                   || id.Contains("draugr") || id.Contains("fiend") || id.Contains("imp") || id.Contains("forgotten") || id.Contains("shadowflame");
        }

        /// <summary>Any monster: dungeon creatures and wild beasts (not of a civilised kingdom), the undead, demons, great beasts.</summary>
        public static bool IsMonster(Actor pActor)
        {
            if (pActor == null || pActor.asset == null) return false;
            if (IsUnholy(pActor) || IsGreatBeast(pActor)) return true;
            if (pActor.data.hasFlag(DungeonSystem.FlagMinion)) return true;
            if ((pActor.asset.id ?? string.Empty).StartsWith(MonsterLibrary.Prefix)) return true;
            return pActor.kingdom != null && !pActor.kingdom.isCiv();
        }

        public static bool IsGreatBeast(Actor pActor)
        {
            if (pActor == null || pActor.asset == null) return false;
            if (pActor.data.hasFlag(DungeonSystem.FlagBoss)) return true;
            string id = pActor.asset.id ?? string.Empty;
            return id.Contains("dragon") || id.Contains("wyrm") || id.Contains("wyvern") || id.Contains("giant") || id.Contains("troll")
                   || id.Contains("serpent") || id.Contains("kraken") || id.Contains("minotaur");
        }

        // ---- the knights' powers in battle ----------------------------------------------------------------------------
        private static bool OrderAttack(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (!Main.ContentReady || pSelf == null || !pSelf.isActor() || pTarget == null || !pTarget.isActor()) return false;
            Actor knight = pSelf.a, foe = pTarget.a;
            if (!Mfe.IsAlive(knight) || !Mfe.IsAlive(foe)) return false;
            KnightOrderDef order = OrderOf(knight);
            if (order == null) return false;
            float dmg = Math.Max(4f, knight.stats != null ? knight.stats["damage"] : 10f);
            bool master = knight.hasTrait(GrandMasterTrait);
            if (master) dmg *= 1.2f;
            try { SkillSystem.TryOrderSkill(knight, foe, order.Id, master); }
            catch (Exception e) { MfeLog.Throttled("order skill", e); }
            switch (order.Id)
            {
                case "radiant":                                                 // dragonfire
                    foe.getHit(dmg * (IsGreatBeast(foe) ? 0.8f : 0.3f), true, AttackType.Fire, knight, false, false, true);
                    if (Mfe.Chance(0.3f)) foe.addStatusEffect("burning", 3f, true);
                    if (knight.hasStatus("burning")) knight.finishStatusEffect("burning");
                    return true;
                case "blood_knight":                                            // the blood oath: drink the foe's life
                    knight.restoreHealth(Math.Max(1, (int)(dmg * 0.25f)));
                    if (Mfe.Chance(0.2f)) foe.addStatusEffect("slowness", 3f, true);
                    return true;
                case "wyrmbane":                                                // the Monster Hunters: silvered, bane-oiled blades
                    if (IsMonster(foe))
                    {
                        foe.getHit(dmg * 0.6f, true, AttackType.Weapon, knight, false, false, true);
                        if (Mfe.Chance(0.25f)) foe.addStatusEffect("poisoned", 4f, true);
                    }
                    return true;
                case "silver_wolf":                                             // the Wild Hunt: the storm's cold
                    if (Mfe.Chance(0.4f)) foe.addStatusEffect("slowness", 3f, true);
                    if (Mfe.Chance(0.08f)) foe.addStatusEffect("frozen", 1.5f, true);
                    return true;
                case "black_rose":
                    knight.restoreHealth(Math.Max(1, (int)(dmg * 0.15f)));
                    if (Mfe.Chance(0.25f)) foe.addStatusEffect("cursed", 4f, true);
                    return true;
                case "deep_anvil":                                              // the hammer of the deep
                    if (IsGreatBeast(foe)) foe.getHit(dmg * 0.5f, true, AttackType.Weapon, knight, false, false, true);
                    if (Mfe.Chance(0.2f)) foe.addStatusEffect("stunned", 1.2f, true);
                    return true;
                case "blood_tusk":                                              // blood frenzy
                    if (foe.getHealth() < foe.getMaxHealth() / 2) foe.getHit(dmg * 0.4f, true, AttackType.Weapon, knight, false, false, true);
                    if (Mfe.Chance(0.2f)) knight.addStatusEffect("rage", 4f, true);
                    return true;
            }
            return false;
        }

        /// <summary>Crusade kills pay the knight from the capital and add to the order's renown.</summary>
        [HarmonyPatch(typeof(Actor), "newKillAction")]
        internal static class CrusadeKillPatch
        {
            private static void Postfix(Actor __instance, Actor pDeadUnit)
            {
                try
                {
                    if (!Main.ContentReady || __instance == null || pDeadUnit == null || pDeadUnit.data == null) return;
                    KnightOrderDef order = OrderOf(__instance);
                    if (order == null || __instance.kingdom == null) return;
                    bool counts;
                    switch (order.Id)
                    {
                        case "radiant": counts = IsGreatBeast(pDeadUnit) || (pDeadUnit.kingdom != null && __instance.kingdom.isEnemy(pDeadUnit.kingdom)); break;
                        case "wyrmbane": counts = IsMonster(pDeadUnit); break;
                        case "silver_wolf": counts = pDeadUnit.kingdom != null && !pDeadUnit.kingdom.isCiv(); break;
                        case "deep_anvil": counts = IsGreatBeast(pDeadUnit) || (pDeadUnit.kingdom != null && __instance.kingdom.isEnemy(pDeadUnit.kingdom)); break;
                        default: counts = pDeadUnit.kingdom != null && __instance.kingdom.isEnemy(pDeadUnit.kingdom); break;
                    }
                    if (!counts) return;
                    Kingdom k = __instance.kingdom;
                    int renown = Renown(k, order) + 1;
                    k.data.set(KeyRenown + order.Id, renown);
                    int pay = IsGreatBeast(pDeadUnit) ? 40 : 8;
                    if (k.capital != null && Ledger.Take(k.capital, Goods.Gold, pay / 2)) __instance.addMoney(pay);
                    if (IsGreatBeast(pDeadUnit))
                        Mfe.Notify(Mfe.Name(__instance) + " of the " + order.Name + " slew " + Mfe.Name(pDeadUnit) + "!", order.Color);
                    else if (renown % 25 == 0)
                        Chronicle.Add(The(order.Name) + " of " + Mfe.Name(k) + " is renowned across the land (" + renown + " deeds)");
                }
                catch (Exception e) { MfeLog.Throttled("crusade kill", e); }
            }
        }
    }
}
