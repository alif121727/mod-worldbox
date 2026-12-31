using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// What a guild does for its city, every few months, scaled by its level (Majesty-style services):
    ///   Tithe            heroes give a tenth of their purse to their class's guild in their home city.
    ///   Temple Order     priests tend the wounded: injured citizens and heroes recover health.
    ///   Alchemist Guild  a badly wounded hero drinks one of the city's healing potions.
    ///   Blacksmith Guild the smiths mend the gear of the city's heroes (paid from the guild's coffer).
    ///   Warrior Guild    drills the city's soldiers, guards and knights (experience).
    ///   Hunter Guild     its rangers, archers and hunters ride out against beasts prowling near the city.
    ///   Mage Guild       when the city is in danger its casters are filled with power (spell boost).
    ///   Magic Academy    lessons: the city's caster heroes gain experience.
    ///   Adventurer Guild posts a bounty, paid from its coffer, on monsters threatening the city.
    /// Guild compound annexes (<see cref="CompoundLibrary"/>) strengthen these services or add new ones: Infirmary,
    /// Reliquary Cloister, Anvil Yard, Charcoal Kiln, Drill Yard, Hound Kennels, Tannery, Counting House, Arcane
    /// Library, Star Observatory, Herb Garden, Distillery and the Quest Board Pavilion.
    /// </summary>
    public sealed class GuildServicesSystem : IWorldSystem
    {
        private const string KeyLastBounty = "mfe_gbounty_t";
        private const string KeyLastTithe = "mfe_tithe_t";
        /// <summary>World seconds between two tithes from the same hero (the guild calls in its dues twice a year).</summary>
        private const float TitheInterval = 30f;

        public string Id { get { return "guild_services"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.Guilds; } }

        private readonly List<Actor> _monsters = new List<Actor>();
        private readonly List<City> _cities = new List<City>();

        public void OnWorldReset() { _monsters.Clear(); _cities.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            try { Tithe(); } catch (Exception e) { MfeLog.Throttled("guild tithe", e); }
            CollectMonsters();
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city)) continue;
                try { Serve(city); }
                catch (Exception e) { MfeLog.Throttled("guild services", e); }
            }
        }

        // ---- tithe ---------------------------------------------------------------------------------------
        private static void Tithe()
        {
            foreach (Actor hero in AdventurerSystem.All)
            {
                if (!Mfe.IsAlive(hero) || !hero.hasCity() || hero.data.money < 40) continue;
                double now = Mfe.Now;
                float last;
                hero.data.get(KeyLastTithe, out last, -9999f);
                if (now - last < TitheInterval) continue;
                string guild = GuildOf(hero);
                if (GuildSystem.Level(hero.city, guild) <= 0) guild = GuildLibrary.Adventurer;
                if (GuildSystem.Level(hero.city, guild) <= 0) continue;
                int tithe = hero.data.money / 10;
                hero.spendMoney(tithe);
                GuildSystem.Deposit(hero.city, guild, tithe);
                hero.data.set(KeyLastTithe, (float)now);
            }
        }

        private static string GuildOf(Actor pHero)
        {
            string cls;
            pHero.data.get(AdventurerSystem.KeyClass, out cls, null);
            AdventurerClass c = AdventurerLibrary.GetClass(cls);
            return c != null && c.Guild != null ? c.Guild : GuildLibrary.Adventurer;
        }

        // ---- services ------------------------------------------------------------------------------------
        private void Serve(City pCity)
        {
            int temple = GuildSystem.Level(pCity, GuildLibrary.Priest);
            if (temple > 0) Heal(pCity, temple, CompoundLibrary.Active(pCity, CompoundLibrary.Infirmary) ? 2 : 1);
            if (temple > 0 && CompoundLibrary.Active(pCity, CompoundLibrary.Reliquary)) Bless(pCity, temple);
            int alchemy = GuildSystem.Level(pCity, GuildLibrary.Alchemist);
            if (alchemy > 0) Potions(pCity);
            if (alchemy > 0) Brew(pCity, alchemy);
            int smiths = GuildSystem.Level(pCity, GuildLibrary.Blacksmith);
            if (smiths > 0)
            {
                bool yard = CompoundLibrary.Active(pCity, CompoundLibrary.AnvilYard);
                Mend(pCity, smiths * (yard ? 2 : 1), yard ? 1 : 2);
                if (CompoundLibrary.Active(pCity, CompoundLibrary.CharcoalKiln) && Ledger.Take(pCity, Goods.Wood, 2)) Ledger.Add(pCity, Goods.Coal, 1 + smiths / 2);
            }
            int warriors = GuildSystem.Level(pCity, GuildLibrary.Warrior);
            if (warriors > 0) Drill(pCity, warriors * (CompoundLibrary.Active(pCity, CompoundLibrary.DrillYard) ? 2 : 1));
            int hunters = GuildSystem.Level(pCity, GuildLibrary.Hunter);
            if (hunters > 0)
            {
                bool kennels = CompoundLibrary.Active(pCity, CompoundLibrary.Kennels);
                Patrol(pCity, hunters + (kennels ? 1 : 0), kennels ? 34f : 22f);
                if (CompoundLibrary.Active(pCity, CompoundLibrary.Tannery)) Ledger.Add(pCity, Goods.Leather, hunters);
            }
            int merchants = GuildSystem.Level(pCity, GuildLibrary.Merchant);
            if (merchants > 0 && CompoundLibrary.Active(pCity, CompoundLibrary.CountingHouse))
            {
                Ledger.Add(pCity, Goods.Gold, merchants);
                GuildSystem.Deposit(pCity, GuildLibrary.Merchant, 1);
            }
            int mages = GuildSystem.Level(pCity, GuildLibrary.Mage);
            if (mages > 0 && pCity.isInDanger()) Ward(pCity);
            if (mages > 0 && CompoundLibrary.Active(pCity, CompoundLibrary.ArcaneLibrary)) Lessons(pCity, mages);
            int academy = GuildSystem.Level(pCity, GuildLibrary.Academy);
            if (academy > 0) Lessons(pCity, academy * (CompoundLibrary.Active(pCity, CompoundLibrary.Observatory) ? 2 : 1));
            if (GuildSystem.Level(pCity, GuildLibrary.Adventurer) > 0) PostBounty(pCity);
        }

        // ---- compound annexes -----------------------------------------------------------------------
        /// <summary>Herb Garden grows herbs (and mana herbs at guild level 3+); the Distillery turns herbs into potions.</summary>
        private static void Brew(City pCity, int pLevel)
        {
            if (CompoundLibrary.Active(pCity, CompoundLibrary.HerbGarden))
            {
                Ledger.Add(pCity, Goods.Herbs, 1 + pLevel / 2);
                if (pLevel >= 3) Ledger.Add(pCity, Goods.ManaHerb, 1);
            }
            if (CompoundLibrary.Active(pCity, CompoundLibrary.Distillery) && Ledger.Get(pCity, Goods.HealingPotion) < 8 * pLevel
                && Ledger.Take(pCity, Goods.Herbs, 2))
                Ledger.Add(pCity, Goods.HealingPotion, 1);
        }

        /// <summary>Reliquary Cloister: cures coughs and fevers and blesses the city's holy heroes.</summary>
        private static void Bless(City pCity, int pLevel)
        {
            int cures = 3 * pLevel;
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count && cures > 0; i++)
            {
                Actor a = units[i];
                if (!Mfe.IsAlive(a)) continue;
                bool cured = false;
                if (a.hasStatus("cough")) { a.finishStatusEffect("cough"); cured = true; }
                if (a.hasStatus("ash_fever")) { a.finishStatusEffect("ash_fever"); cured = true; }
                if (cured) cures--;
            }
            foreach (Actor hero in AdventurerSystem.RosterOf(pCity))
            {
                if (!Mfe.IsAlive(hero)) continue;
                string cls;
                hero.data.get(AdventurerSystem.KeyClass, out cls, null);
                if (cls == "priest" || cls == "healer" || cls == "paladin") AdventurerSystem.GrantXp(hero, 3 * pLevel, "the reliquary's blessing");
            }
        }

        private static void Heal(City pCity, int pLevel, int pFactor)
        {
            int left = 4 * pLevel * pFactor;
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count && left > 0; i++)
            {
                Actor a = units[i];
                if (!Mfe.IsAlive(a) || a.isFighting()) continue;
                int max = a.getMaxHealth();
                if (max <= 0 || a.getHealth() >= max) continue;
                a.restoreHealth(Math.Max(1, (int)(max * 0.05f * pLevel)));
                left--;
            }
        }

        private static void Potions(City pCity)
        {
            foreach (Actor hero in AdventurerSystem.RosterOf(pCity))
            {
                if (!Mfe.IsAlive(hero)) continue;
                int max = hero.getMaxHealth();
                if (max <= 0 || hero.getHealth() > max * 0.35f) continue;
                if (!Ledger.Take(pCity, Goods.HealingPotion, 1)) return;
                hero.restoreHealth(max / 2);
            }
        }

        private static void Mend(City pCity, int pLevel, int pPrice)
        {
            int left = 2 * pLevel;
            foreach (Actor hero in AdventurerSystem.RosterOf(pCity))
            {
                if (left <= 0 || !Mfe.IsAlive(hero) || !hero.hasEquipment()) continue;
                foreach (EquipmentType slot in new[] { EquipmentType.Weapon, EquipmentType.Armor, EquipmentType.Helmet, EquipmentType.Boots })
                {
                    ActorEquipmentSlot s = hero.equipment.getSlot(slot);
                    if (s == null || s.isEmpty()) continue;
                    Item item = s.getItem();
                    EquipmentAsset asset = item.getAsset();
                    if (asset == null || item.data.durability >= asset.durability) continue;
                    if (!GuildSystem.Withdraw(pCity, GuildLibrary.Blacksmith, pPrice)) return;
                    item.data.durability = asset.durability;
                    left--;
                }
            }
        }

        private static void Drill(City pCity, int pLevel)
        {
            int left = 6 * pLevel;
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count && left > 0; i++)
            {
                Actor a = units[i];
                if (!Mfe.IsAlive(a) || a.isBaby()) continue;
                ProfessionDef prof = ProfessionLibrary.Of(a);
                if (prof == null || (prof.Category != ProfessionCategory.Military && prof.Category != ProfessionCategory.Elite)) continue;
                a.addExperience(2 * pLevel);
                left--;
            }
        }

        private void Patrol(City pCity, int pLevel, float pRange)
        {
            WorldTile center = pCity.getTile(false);
            if (center == null) return;
            Actor prey = Nearest(center, pRange);
            if (prey == null) return;
            int sent = 0;
            foreach (Actor hero in AdventurerSystem.RosterOf(pCity))
            {
                if (sent >= pLevel) break;
                if (GuildOf(hero) != GuildLibrary.Hunter || !AdventureSystem.Idle(hero, false)) continue;
                AdventureSystem.Engage(hero, prey);
                sent++;
            }
        }

        private static void Ward(City pCity)
        {
            List<Actor> units = pCity.units;
            for (int i = 0; i < units.Count; i++)
                if (Mfe.IsAlive(units[i]) && MagicSystem.IsCaster(units[i])) units[i].addStatusEffect("spell_boost");
        }

        private static void Lessons(City pCity, int pLevel)
        {
            foreach (Actor hero in AdventurerSystem.RosterOf(pCity))
                if (Mfe.IsAlive(hero) && MagicSystem.IsCaster(hero)) AdventurerSystem.GrantXp(hero, 4 * pLevel, "academy lessons");
        }

        /// <summary>The Adventurer Guild pays for a bounty on a monster close to the city (at most once a year).</summary>
        private void PostBounty(City pCity)
        {
            float last;
            pCity.data.get(KeyLastBounty, out last, -9999f);
            // once a year; twice with a Quest Board Pavilion in the compound
            if (Mfe.Now - last < (CompoundLibrary.Active(pCity, CompoundLibrary.QuestBoard) ? 30 : 60)) return;
            WorldTile center = pCity.getTile(false);
            if (center == null) return;
            Actor monster = Nearest(center, 30f);
            if (monster == null || BountySystem.Reward > GuildSystem.Treasury(pCity, GuildLibrary.Adventurer)) return;
            if (!BountySystem.Place(BountyType.Attack, monster.current_tile)) return;
            GuildSystem.Withdraw(pCity, GuildLibrary.Adventurer, BountySystem.Reward);
            pCity.data.set(KeyLastBounty, (float)Mfe.Now);
            Chronicle.Add("The Adventurer Guild of " + Mfe.Name(pCity) + " put a price on " + Mfe.Name(monster));
        }

        // ---- monsters ------------------------------------------------------------------------------------
        private void CollectMonsters()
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

        private Actor Nearest(WorldTile pFrom, float pMax)
        {
            Actor best = null;
            float bestDist = pMax;
            foreach (Actor m in _monsters)
            {
                if (!Mfe.IsAlive(m) || m.current_tile == null) continue;
                float d = Mfe.Distance(m.current_tile, pFrom);
                if (d < bestDist) { best = m; bestDist = d; }
            }
            return best;
        }
    }
}
