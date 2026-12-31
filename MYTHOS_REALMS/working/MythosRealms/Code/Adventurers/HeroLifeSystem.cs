using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// The life of a hero between fights, as in Majesty:
    ///   rest     badly wounded heroes walk home to their guild hall (or their city) and heal there quickly;
    ///   gear     heroes with gold buy a better weapon or armor at the city Forge or Armory;
    ///   potions  heroes buy Healing Potions (up to 3) at the Alchemist Laboratory, Merchant Guildhall or Market,
    ///            and drink one when they are hurt in a fight;
    ///   carouse  now and then heroes spend a few coins at the Tavern or Inn and come out cheerful.
    /// The gold heroes spend (bounties, quests, loot) flows into their city's treasury, which pays for new hires:
    /// the Majesty economy loop. Errands are session state; heroes simply pick new ones after a load.
    /// </summary>
    public sealed class HeroLifeSystem : IWorldSystem
    {
        public const string KeyPotions = "mfe_potions";
        public const int MaxPotions = 3, PotionPrice = 15;

        public string Id { get { return "hero_life"; } }
        public float Interval { get { return 3f; } }
        public bool Enabled { get { return MfeConfig.Adventurers; } }

        public static int GoldSpent { get; private set; }

        private enum Kind { Rest, Gear, Potions, Carouse }

        private sealed class Errand
        {
            public Kind Kind;
            public Building Place;
            public WorldTile Tile;
            public double GiveUp;
        }

        private static readonly Dictionary<long, Errand> _errands = new Dictionary<long, Errand>();
        private readonly List<Actor> _heroes = new List<Actor>();

        public void OnWorldReset() { _errands.Clear(); }

        /// <summary>On an errand (resting, shopping): bounties and adventures leave the hero alone meanwhile.</summary>
        public static bool IsBusy(Actor pHero)
        {
            return pHero != null && pHero.data != null && _errands.ContainsKey(pHero.data.id);
        }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _heroes.Clear();
            _heroes.AddRange(AdventurerSystem.All);
            double now = Mfe.Now;
            foreach (Actor hero in _heroes)
            {
                try
                {
                    if (!Mfe.IsAlive(hero) || hero.current_tile == null) { Forget(hero); continue; }
                    DrinkIfHurt(hero);
                    Errand errand;
                    if (_errands.TryGetValue(hero.data.id, out errand)) { Continue(hero, errand, now); continue; }
                    if (hero.isFighting() || hero.isInsideSomething() || !hero.hasCity() || TownLifeSystem.IsBusy(hero)) continue;
                    Plan(hero, now);
                }
                catch (Exception e) { MfeLog.Throttled("hero life", e); }
            }
        }

        // ---- choosing an errand ------------------------------------------------------------------------
        private static void Plan(Actor pHero, double pNow)
        {
            int max = pHero.getMaxHealth();
            bool onBounty = BountySystem.IsOnBounty(pHero);
            float health = max > 0 ? pHero.getHealth() / (float)max : 1f;
            if (health < (onBounty ? 0.3f : 0.45f)) { Start(pHero, Kind.Rest, Home(pHero), pNow); return; }
            if (onBounty || PartySystem.InParty(pHero) || pHero.isTask(AdventureSystem.TaskId)) return; // shopping waits until the job is done
            City city = pHero.city;
            int money = pHero.money;
            int rank = AdventurerLibrary.RankIndex(AdventurerSystem.Level(pHero));
            if (money >= GearPrice(rank) && Mfe.Chance(0.15f))
            {
                Building forge = Shop(city, FantasyBuildings.Forge, FantasyBuildings.Armory);
                if (forge != null) { Start(pHero, Kind.Gear, forge, pNow); return; }
            }
            int potions;
            pHero.data.get(KeyPotions, out potions, 0);
            if (potions < MaxPotions && money >= PotionPrice && Mfe.Chance(0.12f))
            {
                Building shop = Shop(city, FantasyBuildings.AlchemistLab, FantasyBuildings.MerchantGuild, FantasyBuildings.MarketSquare);
                if (shop != null) { Start(pHero, Kind.Potions, shop, pNow); return; }
            }
            if (money >= 10 && Mfe.Chance(0.03f))
            {
                Building tavern = Shop(city, FantasyBuildings.Tavern, FantasyBuildings.Inn);
                if (tavern != null) Start(pHero, Kind.Carouse, tavern, pNow);
            }
        }

        public static int GearPrice(int pRank) { return 30 + 18 * pRank; }

        /// <summary>The hall that hired the hero, else their city's Adventurer Guild, else none (rest in the city centre).</summary>
        private static Building Home(Actor pHero)
        {
            long hallId;
            pHero.data.get(GuildSpawnerSystem.KeySpawner, out hallId, -1L);
            if (hallId >= 0)
            {
                Building hall = World.world.buildings.get(hallId);
                if (hall != null && hall.isAlive() && !hall.isRuin()) return hall;
            }
            return pHero.hasCity() ? Shop(pHero.city, FantasyBuildings.AdventurerGuild, FantasyBuildings.Inn, FantasyBuildings.Tavern) : null;
        }

        private static Building Shop(City pCity, params string[] pKeys)
        {
            if (!Mfe.IsAlive(pCity)) return null;
            foreach (string key in pKeys)
            {
                FantasyBuildingDef def = FantasyBuildings.Get(key);
                if (def == null) continue;
                Building b = pCity.getBuildingOfType(def.Type, false, false, false, null);
                if (b != null && b.isAlive() && !b.isRuin() && !b.isUnderConstruction()) return b;
            }
            return null;
        }

        private static void Start(Actor pHero, Kind pKind, Building pPlace, double pNow)
        {
            WorldTile tile = pPlace != null ? (pPlace.door_tile ?? pPlace.current_tile) : (pHero.hasCity() ? pHero.city.getTile(false) : null);
            if (tile == null || !tile.isSameIsland(pHero.current_tile)) return;
            _errands[pHero.data.id] = new Errand { Kind = pKind, Place = pPlace, Tile = tile, GiveUp = pNow + 90.0 };
            AdventureSystem.Go(pHero, tile);
        }

        // ---- carrying it out --------------------------------------------------------------------------
        private static void Continue(Actor pHero, Errand pErrand, double pNow)
        {
            if (pNow > pErrand.GiveUp || (pErrand.Place != null && (!pErrand.Place.isAlive() || pErrand.Place.isRuin())))
            {
                Forget(pHero);
                return;
            }
            if (Mfe.Distance(pHero.current_tile, pErrand.Tile) > 4f)
            {
                if (!pHero.isFighting() && !pHero.isTask(AdventureSystem.TaskId) && !pHero.isInsideSomething()) AdventureSystem.Go(pHero, pErrand.Tile);
                return;
            }
            City city = pHero.city;
            switch (pErrand.Kind)
            {
                case Kind.Rest:
                    // the guild's beds and healers: much faster than resting in the field
                    float rest = pErrand.Place != null ? 0.15f : 0.08f;
                    if (pErrand.Place != null && CompoundLibrary.Active(city, CompoundLibrary.HeroBarracks)) rest = 0.25f;  // the barracks' bunks
                    pHero.restoreHealthPercent(rest);
                    pErrand.GiveUp = pNow + 30.0;
                    if (pHero.getHealth() >= pHero.getMaxHealth() * 0.9f) Forget(pHero);
                    return;
                case Kind.Gear:
                    BuyGear(pHero, city);
                    break;
                case Kind.Potions:
                    BuyPotions(pHero, city);
                    break;
                case Kind.Carouse:
                    int spend = Math.Min(pHero.money, Mfe.Rand(5, 16));
                    if (spend > 0) { Pay(pHero, city, spend); pHero.setHappiness(pHero.getHappiness() + 15, true); pHero.restoreHealthPercent(0.1f); }
                    break;
            }
            Forget(pHero);
        }

        private static void BuyGear(Actor pHero, City pCity)
        {
            int rank = AdventurerLibrary.RankIndex(AdventurerSystem.Level(pHero));
            int price = GearPrice(rank);
            if (pHero.money < price || !Mfe.IsAlive(pCity)) return;
            int rarity = rank >= 5 ? RarityTiers.Legendary : (rank >= 4 ? RarityTiers.Epic : (rank >= 2 ? RarityTiers.Rare : RarityTiers.Uncommon));
            bool equipped = SmithingSystem.Commission(pHero, pCity, rarity);
            if (!equipped) return; // the smiths had nothing better (or no materials): no sale
            Pay(pHero, pCity, price);
            if (rank >= 3) Chronicle.Add(Mfe.Name(pHero) + " bought new gear in " + Mfe.Name(pCity) + " for " + price + " gold");
        }

        private static void BuyPotions(Actor pHero, City pCity)
        {
            int potions;
            pHero.data.get(KeyPotions, out potions, 0);
            while (potions < MaxPotions && pHero.money >= PotionPrice)
            {
                // From the alchemists' stock when there is one; a brewing guild can always sell a draught.
                bool stock = Ledger.Take(pCity, Goods.HealingPotion, 1);
                if (!stock && GuildSystem.Level(pCity, GuildLibrary.Alchemist) <= 0) break;
                Pay(pHero, pCity, PotionPrice);
                potions++;
            }
            pHero.data.set(KeyPotions, potions);
        }

        private static void Pay(Actor pHero, City pCity, int pGold)
        {
            pHero.spendMoney(pGold);
            if (Mfe.IsAlive(pCity)) Ledger.Add(pCity, Goods.Gold, pGold);
            GoldSpent += pGold;
        }

        /// <summary>Drink a carried Healing Potion when badly hurt in a fight.</summary>
        private static void DrinkIfHurt(Actor pHero)
        {
            int max = pHero.getMaxHealth();
            if (max <= 0 || pHero.getHealth() >= max * 0.35f || !pHero.isFighting()) return;
            int potions;
            pHero.data.get(KeyPotions, out potions, 0);
            if (potions <= 0) return;
            pHero.data.set(KeyPotions, potions - 1);
            pHero.restoreHealthPercent(0.5f);
        }

        private static void Forget(Actor pHero)
        {
            if (pHero != null && pHero.data != null) _errands.Remove(pHero.data.id);
        }
    }
}
