using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Blacksmiths, armorers and tailors at work.
    ///
    /// Every few months each city's crafters make items:
    ///  * Commissions first: adventurers, knights, mages and other elite citizens whose gear is weak get a
    ///    piece made for them (they pay from their own purse when they can) and equip it immediately.
    ///  * Otherwise smiths stock the city armory for the army; vanilla WorldBox hands stored items to
    ///    soldiers automatically.
    ///
    /// Material is the best the city can afford within its limits:
    ///   no guild → tier 1 (wood/stone/copper)   guild L1-2 → tier 2 (iron/steel)
    ///   guild L3 → tier 3 (silver/gold)        guild L4 → tier 4 (mythril/adamantine/arcanite)
    /// further capped by city tier. Rarity is rolled from smith skill, guild level, material, forge and
    /// enchanter tower. Fantasy weapons (flame sword, demon axe...) can only come from Grand forges with
    /// magical support, from legendary rolls on tier-4 metals, or from dungeon treasure.
    /// </summary>
    public sealed class SmithingSystem : IWorldSystem
    {
        public string Id { get { return "smithing"; } }
        public float Interval { get { return 12f; } }
        public bool Enabled { get { return MfeConfig.Smithing && EquipmentRegistry.Registered; } }

        private readonly List<City> _cities = new List<City>();
        private static readonly List<KeyValuePair<string, int>> _scaled = new List<KeyValuePair<string, int>>();

        public static int ItemsForged { get; private set; }

        public void OnWorldReset() { _cities.Clear(); }

        public void Tick()
        {
            EquipmentRegistry.ApplyVanillaPools();
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city)) continue;
                int smiths = ProfessionSystem.Count(city, ProfessionLibrary.Blacksmith);
                int armorers = ProfessionSystem.Count(city, ProfessionLibrary.Armorer);
                int tailors = ProfessionSystem.Count(city, ProfessionLibrary.Tailor);
                if (!MfeConfig.Professions) smiths = Math.Max(1, city.getPopulationPeople() / 25);
                if (smiths + armorers + tailors == 0) continue;

                int forges = FantasyBuildings.Count(city, FantasyBuildings.Forge) + FantasyBuildings.Count(city, FantasyBuildings.Armory);
                int capacity = Math.Min(6, (smiths + armorers + 1) / 2 + forges);
                for (int i = 0; i < capacity; i++)
                    if (!CraftOne(city, armorers > 0 && Mfe.Chance(0.5f) ? CraftKind.Armor : CraftKind.Weapon)) break;
                if (tailors > 0) CraftOne(city, CraftKind.Tailored);
            }
        }

        private enum CraftKind { Weapon, Armor, Tailored }

        private static bool CraftOne(City pCity, CraftKind pKind)
        {
            Actor client = FindClient(pCity);
            ProfessionDef clientProf = client != null ? ProfessionLibrary.Of(client) : null;
            if (client != null)
            {
                bool wantsArmor = Forge.SlotValue(client, EquipmentType.Armor) < Forge.SlotValue(client, EquipmentType.Weapon);
                pKind = wantsArmor ? (IsCaster(clientProf) || pKind == CraftKind.Tailored ? CraftKind.Tailored : CraftKind.Armor) : CraftKind.Weapon;
            }
            else if (!StorageWants(pCity, pKind))
            {
                return false;
            }

            Actor smith = FindSmith(pCity, pKind);
            int skill = smith != null ? ProfessionSystem.Skill(smith) : 20;
            int guild = GuildSystem.Level(pCity, GuildLibrary.Blacksmith);
            int maxTier = Math.Min(CityTiers.MaxMaterialTier(CityTiers.Of(pCity)), guild <= 0 ? 1 : (guild <= 2 ? 2 : guild));

            EquipmentAsset asset;
            MaterialDef material;
            if (pKind == CraftKind.Weapon) PickWeapon(pCity, clientProf, maxTier, out asset, out material);
            else
            {
                EquipmentType slot = client != null ? WeakestWearSlot(client) : RandomWearSlot();
                PickArmor(pCity, client, clientProf, maxTier, guild, pKind == CraftKind.Tailored, slot, out asset, out material);
                if (asset == null && slot != EquipmentType.Armor)
                    PickArmor(pCity, client, clientProf, maxTier, guild, pKind == CraftKind.Tailored, EquipmentType.Armor, out asset, out material);
            }
            if (asset == null || material == null) return false;

            // Don't waste metal on something worse than what the client already has.
            if (client != null && asset.equipment_value <= Forge.SlotValue(client, asset.equipment_type) / 2) return false;

            if (!PayMaterials(pCity, material, pKind != CraftKind.Weapon)) return false;

            float quality = skill / 50f + guild * 0.3f + material.QualityBonus
                            + (FantasyBuildings.Count(pCity, FantasyBuildings.Forge) > 0 ? 0.2f : 0f)
                            + (FantasyBuildings.Count(pCity, FantasyBuildings.EnchanterTower) > 0 ? 0.3f : 0f)
                            + (SpecializationSystem.Of(pCity.kingdom) == Specialization.Mountain ? 0.15f : 0f);
            int rarityCap = guild <= 1 ? RarityTiers.Rare : (guild == 2 ? RarityTiers.Epic : (guild == 3 ? RarityTiers.Legendary : RarityTiers.Mythic));
            int rarity = RarityTiers.Roll(quality, rarityCap);

            // A masterwork on a tier-4 metal may become a fantasy weapon.
            if (pKind == CraftKind.Weapon && rarity >= RarityTiers.Legendary && material.Tier >= 4)
            {
                EquipmentAsset fantasy = PickFantasy(pCity);
                if (fantasy != null) asset = fantasy;
            }
            else if (pKind == CraftKind.Weapon && guild >= 4 && Mfe.Chance(0.02f)
                     && (FantasyBuildings.Count(pCity, FantasyBuildings.EnchanterTower) > 0 || GuildSystem.Level(pCity, GuildLibrary.Academy) > 0))
            {
                EquipmentAsset fantasy = PickFantasy(pCity);
                if (fantasy != null) { asset = fantasy; rarity = Math.Max(rarity, RarityTiers.Epic); }
            }

            Item item = Forge.Create(asset, pCity, smith, rarity);
            if (item == null) return false;
            ItemsForged++;
            if (smith != null) smith.data.change(ProfessionSystem.KeySkill, 1, 0, 100);

            if (client != null)
            {
                int price = Math.Max(1, item.getValue() / 4);
                if (client.data.money >= price) { client.spendMoney(price); Ledger.Add(pCity, Goods.Gold, price); }
                if (!Forge.Equip(client, item)) pCity.tryToPutItem(item);
            }
            else
            {
                pCity.tryToPutItem(item);
            }

            if (rarity >= RarityTiers.Legendary)
            {
                string who = smith != null ? Mfe.Name(smith) : "The smiths";
                Mfe.Notify(who + " of " + Mfe.Name(pCity) + " forged the " + RarityTiers.Names[rarity].ToLower() + " "
                           + item.getName(false) + "!", RarityTiers.Colors[rarity]);
            }
            return true;
        }

        // ---------------------------------------------------------------------------------------
        private static bool IsCaster(ProfessionDef pDef)
        {
            return pDef != null && (pDef.Category == ProfessionCategory.Magic || pDef.Id == ProfessionLibrary.Priest || pDef.Id == ProfessionLibrary.Healer);
        }

        /// <summary>A few random looks at the city for someone important with weak gear. O(1), no scans.</summary>
        private static Actor FindClient(City pCity)
        {
            List<Actor> units = pCity.units;
            if (units.Count == 0) return null;
            Actor best = null;
            int bestNeed = 0;
            for (int i = 0; i < 6; i++)
            {
                Actor actor = units[Mfe.Rand(0, units.Count)];
                if (!Mfe.IsAlive(actor) || actor.isBaby() || !actor.hasEquipment() || !actor.understandsHowToUseItems()) continue;
                ProfessionDef prof = ProfessionLibrary.Of(actor);
                bool vip = AdventurerSystem.IsAdventurer(actor)
                           || (prof != null && (prof.Category == ProfessionCategory.Elite || prof.Category == ProfessionCategory.Magic
                                                || prof.Category == ProfessionCategory.Noble || prof.Id == ProfessionLibrary.GuildMaster));
                if (!vip) continue;
                int need = 100 - Math.Min(Forge.SlotValue(actor, EquipmentType.Weapon), Forge.SlotValue(actor, EquipmentType.Armor)) + actor.data.level;
                if (need > bestNeed) { best = actor; bestNeed = need; }
            }
            return best;
        }

        private static Actor FindSmith(City pCity, CraftKind pKind)
        {
            string wanted = pKind == CraftKind.Weapon ? ProfessionLibrary.Blacksmith : (pKind == CraftKind.Tailored ? ProfessionLibrary.Tailor : ProfessionLibrary.Armorer);
            List<Actor> units = pCity.units;
            for (int i = 0; i < 10 && units.Count > 0; i++)
            {
                Actor actor = units[Mfe.Rand(0, units.Count)];
                if (Mfe.IsAlive(actor) && ProfessionLibrary.Is(actor, wanted)) return actor;
            }
            return null;
        }

        /// <summary>Does the city armory want more of this kind of item?</summary>
        private static bool StorageWants(City pCity, CraftKind pKind)
        {
            int warriors = Math.Max(2, pCity.countProfession(UnitProfession.Warrior));
            EquipmentType type = pKind == CraftKind.Weapon ? EquipmentType.Weapon : EquipmentType.Armor;
            int stored = pCity.data.equipment.getEquipmentList(type).Count;
            return stored < Math.Min(12, warriors / 2 + 2);
        }

        private static void PickWeapon(City pCity, ProfessionDef pClient, int pMaxTier, out EquipmentAsset pAsset, out MaterialDef pMaterial)
        {
            pAsset = null;
            pMaterial = null;
            WeaponDef type = null;
            if (pClient != null)
            {
                List<WeaponDef> liked = new List<WeaponDef>();
                foreach (WeaponDef def in WeaponLibrary.All)
                    if (!def.Fantasy && def.PreferredBy != null && Array.IndexOf(def.PreferredBy, pClient.Id) >= 0) liked.Add(def);
                if (liked.Count > 0) type = Mfe.Pick(liked);
                if (type == null && pClient.Id == ProfessionLibrary.Adventurer) type = WeaponLibrary.Get(Mfe.Chance(0.5f) ? "long_sword" : "short_sword");
            }
            if (type == null) type = RegionalWeapon(pCity);
            string[] ladder = type.Class == WeaponClass.Bow || type.Class == WeaponClass.Crossbow ? Materials.BowLadder : Materials.MeleeLadder;
            for (int i = ladder.Length - 1; i >= 0; i--)
            {
                MaterialDef material = Materials.Get(ladder[i]);
                if (material == null || material.Tier > pMaxTier || Array.IndexOf(type.MaterialList, material.Id) < 0) continue;
                if (!CanAfford(pCity, material, false)) continue;
                EquipmentAsset asset = EquipmentRegistry.Weapon(type.Id, material.Id);
                if (asset == null) continue;
                pAsset = asset;
                pMaterial = material;
                return;
            }
        }

        /// <summary>Weapons follow the land: forest kingdoms make bows, mountain kingdoms make axes and hammers.</summary>
        private static WeaponDef RegionalWeapon(City pCity)
        {
            Specialization spec = SpecializationSystem.Of(pCity.kingdom);
            string[] pool;
            switch (spec)
            {
                case Specialization.Forest: pool = new[] { "short_bow", "long_bow", "long_bow", "spear", "short_sword" }; break;
                case Specialization.Mountain: pool = new[] { "battle_axe", "war_hammer", "mace", "halberd", "crossbow", "long_sword" }; break;
                case Specialization.Desert: pool = new[] { "spear", "short_sword", "rapier", "crossbow", "dagger" }; break;
                case Specialization.Magical: pool = new[] { "long_sword", "rapier", "long_bow", "spear" }; break;
                case Specialization.Coastal: pool = new[] { "spear", "short_sword", "crossbow", "short_bow" }; break;
                default: pool = new[] { "spear", "long_sword", "short_sword", "short_bow", "halberd", "great_sword" }; break;
            }
            return WeaponLibrary.Get(Mfe.Pick(pool)) ?? WeaponLibrary.Get("spear");
        }

        /// <summary>The worn slot (armor, helmet, boots, ring, amulet) holding the least valuable item.</summary>
        private static EquipmentType WeakestWearSlot(Actor pActor)
        {
            EquipmentType best = EquipmentType.Armor;
            int lowest = int.MaxValue;
            foreach (EquipmentType slot in ArmorLibrary.WearSlots)
            {
                int v = Forge.SlotValue(pActor, slot);
                if (v < lowest) { lowest = v; best = slot; }
            }
            return best;
        }

        /// <summary>Stock for the armory: mostly body armor, then helmets and boots, sometimes jewellery.</summary>
        private static EquipmentType RandomWearSlot()
        {
            float r = UnityEngine.Random.value;
            return r < 0.4f ? EquipmentType.Armor : r < 0.6f ? EquipmentType.Helmet : r < 0.8f ? EquipmentType.Boots : r < 0.9f ? EquipmentType.Ring : EquipmentType.Amulet;
        }

        private static void PickArmor(City pCity, Actor pClient, ProfessionDef pClientProf, int pMaxTier, int pGuild, bool pTailored,
            EquipmentType pSlot, out EquipmentAsset pAsset, out MaterialDef pMaterial)
        {
            pAsset = null;
            pMaterial = null;
            string race = RaceLibrary.Kin(pCity.getSpecies());
            List<ArmorDef> candidates = new List<ArmorDef>();
            foreach (ArmorDef def in ArmorLibrary.All)
            {
                if (def.Slot != pSlot || def.Order != null) continue;                // order sets are never crafted
                // jewellery is made by anyone; cloth and leather pieces only by tailors
                if (pSlot != EquipmentType.Ring && pSlot != EquipmentType.Amulet && def.Tailored != pTailored) continue;
                if (def.MinGuildLevel > pGuild) continue;
                if (def.Culture != null && def.Culture != race) continue;
                bool preferred = pClientProf != null && def.PreferredBy != null && Array.IndexOf(def.PreferredBy, pClientProf.Id) >= 0;
                if (preferred) { candidates.Clear(); candidates.Add(def); break; }
                if (def.PreferredBy == null || def.Culture != null) candidates.Add(def);
            }
            if (candidates.Count == 0) return;
            // Try the most valuable affordable combination among a few candidates.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                ArmorDef type = Mfe.Pick(candidates);
                for (int i = type.MaterialList.Length - 1; i >= 0; i--)
                {
                    MaterialDef material = Materials.Get(type.MaterialList[i]);
                    if (material == null || material.Tier > pMaxTier || !CanAfford(pCity, material, true)) continue;
                    EquipmentAsset asset = EquipmentRegistry.Armor(type.Id, material.Id);
                    if (asset == null) continue;
                    pAsset = asset;
                    pMaterial = material;
                    return;
                }
            }
        }

        private static EquipmentAsset PickFantasy(City pCity)
        {
            List<EquipmentAsset> options = new List<EquipmentAsset>();
            foreach (WeaponDef def in WeaponLibrary.All)
            {
                if (!def.Fantasy) continue;
                // The temple makes holy weapons; dark cities make cursed and demonic ones.
                EquipmentAsset asset = EquipmentRegistry.Weapon(def.Id, def.MaterialList[0]);
                if (asset != null) options.Add(asset);
            }
            return Mfe.Pick(options);
        }

        /// <summary>Random fantasy weapon, used for dungeon treasure.</summary>
        public static EquipmentAsset RandomFantasyWeapon() { return PickFantasy(null); }

        private static bool CanAfford(City pCity, MaterialDef pMaterial, bool pArmor)
        {
            foreach (KeyValuePair<string, int> cost in pMaterial.Cost)
                if (!Ledger.Has(pCity, cost.Key, pArmor ? (cost.Value * 3 + 1) / 2 : cost.Value)) return false;
            return true;
        }

        private static bool PayMaterials(City pCity, MaterialDef pMaterial, bool pArmor)
        {
            _scaled.Clear();
            foreach (KeyValuePair<string, int> cost in pMaterial.Cost)
                _scaled.Add(new KeyValuePair<string, int>(cost.Key, pArmor ? (cost.Value * 3 + 1) / 2 : cost.Value));
            return Ledger.TakeAll(pCity, _scaled);
        }

        /// <summary>
        /// Commission a specific piece for an actor (used by adventurers ranking up).
        /// Returns true if an item was made and equipped.
        /// </summary>
        public static bool Commission(Actor pActor, City pCity, int pMinRarity)
        {
            if (!MfeConfig.Smithing || !Mfe.IsAlive(pCity) || !Mfe.IsAlive(pActor)) return false;
            int guild = GuildSystem.Level(pCity, GuildLibrary.Blacksmith);
            int maxTier = Math.Min(CityTiers.MaxMaterialTier(CityTiers.Of(pCity)), Math.Max(1, guild));
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            EquipmentType wear = WeakestWearSlot(pActor);
            bool armor = Forge.SlotValue(pActor, wear) < Forge.SlotValue(pActor, EquipmentType.Weapon);
            EquipmentAsset asset;
            MaterialDef material;
            if (armor) PickArmor(pCity, pActor, prof, maxTier, guild, IsCaster(prof), wear, out asset, out material);
            else asset = null;
            if (armor && asset == null) PickArmor(pCity, pActor, prof, maxTier, guild, IsCaster(prof), EquipmentType.Armor, out asset, out material);
            else PickWeapon(pCity, prof, maxTier, out asset, out material);
            if (asset == null || !PayMaterials(pCity, material, armor)) return false;
            int rarity = Math.Max(pMinRarity, RarityTiers.Roll(guild * 0.3f + material.QualityBonus, Math.Max(pMinRarity, guild + 1)));
            Item item = Forge.Create(asset, pCity, null, rarity);
            if (item == null) return false;
            ItemsForged++;
            if (Forge.Equip(pActor, item)) return true;
            pCity.tryToPutItem(item);
            return false;
        }
    }
}
