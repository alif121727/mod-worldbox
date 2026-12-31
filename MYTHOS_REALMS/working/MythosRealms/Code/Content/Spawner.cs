using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// The actions behind every spawn-menu entry. Each returns how many things it made or removed and writes a
    /// player-facing message to <see cref="SpawnContext.Result"/>.
    /// </summary>
    public static class Spawner
    {
        public const string FlagManual = "mfe_manual";

        /// <summary>Units created by the last SpawnProfession / SpawnHero call (used by guild spawners).</summary>
        public static readonly List<Actor> LastSpawned = new List<Actor>();

        // ---- buildings & castles -------------------------------------------------------------------
        public static int PlaceBuildings(SpawnContext pCtx, string pAssetId)
        {
            // a base design placed inside a city uses the racial version of that city
            FantasyBuildingDef styled = FantasyBuildings.OfAsset(pAssetId);
            if (styled != null && pCtx.City != null)
            {
                int level = FantasyBuildings.LevelOf(pAssetId);
                if (pAssetId == styled.LevelId("human", level)) pAssetId = FantasyBuildings.AssetFor(styled, pCtx.City, level);
            }
            BuildingAsset asset = AssetManager.buildings.get(pAssetId);
            if (asset == null) { pCtx.Result = "This building is not available."; return 0; }
            int spacing = (asset.fundament != null ? asset.fundament.left + asset.fundament.right + 2 : 4);
            int placed = 0;
            foreach (WorldTile tile in Spiral(pCtx.Tile, pCtx.Amount * 6, spacing))
            {
                if (placed >= pCtx.Amount) break;
                if (tile.Type == null || !tile.Type.ground || tile.Type.liquid) continue;
                if (!ClearFootprint(asset, tile)) continue;
                Building building = World.world.buildings.addBuilding(asset, tile, false, placed == 0, BuildPlacingType.New);
                if (building == null) continue;
                City city = building.city;
                if (city != null && city.kingdom != null) building.setKingdom(city.kingdom);
                placed++;
            }
            pCtx.Result = placed > 0 ? "Placed " + placed + " x " + Name(pAssetId) : "Not enough free space here for " + Name(pAssetId) + ".";
            return placed;
        }

        /// <summary>
        /// Make room for a manually placed building: trees, plants and rocks in its footprint are cleared, but nothing
        /// is ever placed over another real building or over water. Returns false when the spot is unusable.
        /// </summary>
        public static bool ClearFootprint(BuildingAsset pAsset, WorldTile pTile)
        {
            BuildingFundament f = pAsset.fundament;
            int left = f != null ? f.left : 1, right = f != null ? f.right : 1, top = f != null ? f.top : 1, bottom = f != null ? f.bottom : 0;
            List<Building> nature = new List<Building>();
            for (int x = pTile.x - left; x <= pTile.x + right; x++)
            {
                for (int y = pTile.y - bottom; y <= pTile.y + top; y++)
                {
                    WorldTile t = Mfe.Tile(x, y);
                    if (t == null || t.Type == null || t.Type.liquid || !t.Type.ground) return false;
                    Building b = t.building;
                    if (b == null || b.asset == null) continue;
                    bool natural = b.asset.is_vegetation || !b.asset.city_building || b.asset.building_type == BuildingType.Building_Tree
                                   || b.asset.building_type == BuildingType.Building_Plant || b.asset.building_type == BuildingType.Building_Mineral;
                    if (!natural || b.asset.id.StartsWith("mfe_")) return false;
                    if (!nature.Contains(b)) nature.Add(b);
                }
            }
            foreach (Building b in nature)
            {
                try { b.removeBuildingFinal(); }
                catch (Exception e) { MfeLog.Warn("could not clear " + b.asset.id + ": " + e.Message); return false; }
            }
            return true;
        }

        public static int RemoveBuildings(SpawnContext pCtx, string pAssetId)
        {
            HashSet<Building> found = new HashSet<Building>();
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pAssetId);
            foreach (WorldTile tile in Area(pCtx.Tile, 10))
            {
                Building b = tile.building;
                if (b == null || b.asset == null || !b.isAlive()) continue;
                bool same = b.asset.id == pAssetId || (def != null && pAssetId == def.Id && FantasyBuildings.OfAsset(b.asset.id) == def);
                if (same) found.Add(b);
            }
            foreach (Building b in found) b.startRemove();
            pCtx.Result = found.Count > 0 ? "Removed " + found.Count + " x " + Name(pAssetId) : "No " + Name(pAssetId) + " nearby.";
            return found.Count;
        }

        private static string Name(string pAssetId)
        {
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pAssetId);
            if (def != null) return def.Name;
            CastleDef castle = CastleLibrary.Get(pAssetId);
            return castle != null ? castle.Name : pAssetId;
        }

        // ---- guilds ------------------------------------------------------------------------------------
        public static int FoundGuild(SpawnContext pCtx, GuildDef pGuild)
        {
            if (pCtx.City == null) { pCtx.Result = "Click inside a city to found " + Mfe.A(pGuild.Name) + "."; return 0; }
            int level = Mfe.Clamp(pCtx.Amount, 1, GuildLibrary.MaxLevel);
            GuildSystem.Found(pCtx.City, pGuild, level);
            if (pGuild.Building != null && FantasyBuildings.Count(pCtx.City, pGuild.Building) == 0)
            {
                SpawnContext place = new SpawnContext { Tile = pCtx.Tile, Amount = 1, City = pCtx.City };
                PlaceBuildings(place, "mfe_" + pGuild.Building);
            }
            pCtx.Result = "The " + pGuild.Name + " of " + Mfe.Name(pCtx.City) + " is now level " + level + " (" + GuildLibrary.LevelNames[level] + ")";
            return 1;
        }

        public static int DisbandGuild(SpawnContext pCtx, GuildDef pGuild)
        {
            if (pCtx.City == null || GuildSystem.Level(pCtx.City, pGuild.Id) <= 0) { pCtx.Result = "No " + pGuild.Name + " here."; return 0; }
            GuildSystem.Disband(pCtx.City, pGuild);
            pCtx.Result = "The " + pGuild.Name + " of " + Mfe.Name(pCtx.City) + " was disbanded.";
            return 1;
        }

        // ---- units -------------------------------------------------------------------------------------
        private static Actor NewCitizen(SpawnContext pCtx, int pIndex)
        {
            City city = pCtx.City;
            string species = city != null ? city.getSpecies() : null;
            if (string.IsNullOrEmpty(species) || AssetManager.actor_library.get(species) == null) species = "human";
            WorldTile tile = Mfe.Tile(pCtx.Tile.x + Mfe.Rand(-2, 3), pCtx.Tile.y + Mfe.Rand(-2, 3));
            if (tile == null || tile.Type == null || tile.Type.liquid || !tile.isSameIsland(pCtx.Tile)) tile = pCtx.Tile;
            Actor actor = World.world.units.spawnNewUnit(species, tile, pIndex == 0, true, 0f, null, false, true);
            if (!Mfe.IsAlive(actor)) return null;
            if (city != null) actor.joinCity(city);
            actor.data.addFlag(FlagManual);
            LastSpawned.Add(actor);
            return actor;
        }

        public static int SpawnProfession(SpawnContext pCtx, ProfessionDef pDef)
        {
            LastSpawned.Clear();
            int made = 0;
            for (int i = 0; i < pCtx.Amount; i++)
            {
                Actor actor = NewCitizen(pCtx, i);
                if (actor == null) continue;
                bool fighter = pDef.Category == ProfessionCategory.Military || pDef.Category == ProfessionCategory.Elite;
                if (fighter) actor.setProfession(UnitProfession.Warrior, true);
                if (pDef.Id == ProfessionLibrary.Adventurer) AdventurerSystem.Recruit(actor, pCtx.City);
                else if (pDef.Id == ProfessionLibrary.GuildMaster) actor.data.addFlag(GuildSystem.FlagGuildMaster);
                else if (pDef.Id == ProfessionLibrary.Assassin) actor.data.addFlag(ThievesSystem.FlagThief);
                ProfessionSystem.Assign(actor, pDef.Id);
                actor.data.set(ProfessionSystem.KeySkill, 40 + pCtx.Rarity * 10);
                if (MagicSystem.IsCaster(actor)) MagicSystem.Awaken(actor, pDef.Id == ProfessionLibrary.Wizard ? 1 : 0);
                Outfit(actor, pDef.Id, pCtx.City, pCtx.Rarity);
                made++;
            }
            pCtx.Result = made > 0 ? "Spawned " + made + " x " + pDef.Name : "Could not spawn here (click on land).";
            return made;
        }

        public static int SpawnHero(SpawnContext pCtx, AdventurerClass pClass, int pLevel)
        {
            LastSpawned.Clear();
            int made = 0;
            int level = pLevel > 1 ? pLevel : AdventurerLibrary.Ranks[Math.Min(AdventurerLibrary.Ranks.Count - 1, Math.Max(0, pCtx.Amount - 1))].MinLevel;
            int count = pLevel > 1 ? pCtx.Amount : 1;
            for (int i = 0; i < count; i++)
            {
                Actor actor = NewCitizen(pCtx, i);
                if (actor == null) continue;
                AdventurerSystem.Recruit(actor, pCtx.City);
                AdventurerClass cls = pClass ?? Mfe.Pick(AdventurerLibrary.Classes);
                AdventurerSystem.SetClass(actor, cls);
                AdventurerSystem.SetLevel(actor, level);
                if (MagicSystem.IsCaster(actor)) MagicSystem.Awaken(actor, level >= 41 ? 2 : (level >= 18 ? 1 : 0));
                int rank = AdventurerLibrary.RankIndex(level);
                Outfit(actor, ClassProfession(cls), pCtx.City, Math.Min(RarityTiers.Mythic, 1 + rank));
                made++;
            }
            pCtx.Result = made > 0 ? "Spawned " + made + " hero" + (made > 1 ? "es" : "") + " (level " + level + ")" : "Could not spawn here (click on land).";
            return made;
        }

        /// <summary>The profession whose gear a hero of this class is outfitted with.</summary>
        public static string ClassProfession(AdventurerClass pClass)
        {
            switch (pClass.Id)
            {
                case "knight": return ProfessionLibrary.Knight;
                case "archer": return ProfessionLibrary.Archer;
                case "ranger": return ProfessionLibrary.Ranger;
                case "mage": return ProfessionLibrary.Mage;
                case "wizard": return ProfessionLibrary.Wizard;
                case "healer": return ProfessionLibrary.Healer;
                case "priest": return ProfessionLibrary.Priest;
                case "paladin": return ProfessionLibrary.Paladin;
                case "assassin": return ProfessionLibrary.Assassin;
                case "druid": return ProfessionLibrary.Mage;
                case "bard": return ProfessionLibrary.Adventurer;
                default: return ProfessionLibrary.Warrior;
            }
        }

        /// <summary>Weapon and armor suited to a profession, of the given rarity.</summary>
        public static void Outfit(Actor pActor, string pProfession, City pCity, int pRarity)
        {
            if (!pActor.hasEquipment() || !pActor.understandsHowToUseItems()) return;
            ProfessionDef prof = ProfessionLibrary.Get(pProfession);
            bool fighter = prof != null && (prof.Category == ProfessionCategory.Military || prof.Category == ProfessionCategory.Elite
                                            || prof.Category == ProfessionCategory.Magic || prof.Category == ProfessionCategory.Faith
                                            || prof.Category == ProfessionCategory.Shadow || prof.Category == ProfessionCategory.Adventure
                                            || prof.Id == ProfessionLibrary.Noble || prof.Id == ProfessionLibrary.Hunter);
            string material = pRarity >= RarityTiers.Legendary ? Materials.Adamantine : (pRarity >= RarityTiers.Epic ? Materials.Mythril : (pRarity >= RarityTiers.Rare ? Materials.Steel : Materials.Iron));
            if (fighter)
            {
                WeaponDef weapon = null;
                foreach (WeaponDef def in WeaponLibrary.All)
                    if (!def.Fantasy && def.PreferredBy != null && Array.IndexOf(def.PreferredBy, pProfession) >= 0) { weapon = def; break; }
                if (weapon == null) weapon = WeaponLibrary.Get("long_sword");
                EquipmentAsset w = BestMaterial(weapon.Id, weapon.MaterialList, material, true);
                if (pRarity >= RarityTiers.Legendary && Mfe.Chance(0.5f)) w = SmithingSystem.RandomFantasyWeapon() ?? w;
                Give(pActor, w, pCity, pRarity);
            }
            ArmorDef armor = null;
            foreach (ArmorDef def in ArmorLibrary.OfSlot(EquipmentType.Armor))
                if (def.PreferredBy != null && Array.IndexOf(def.PreferredBy, pProfession) >= 0) { armor = def; break; }
            if (armor == null && fighter) armor = ArmorLibrary.Get(pRarity >= RarityTiers.Epic ? "knight_armor" : "chainmail");
            if (armor != null) Give(pActor, BestMaterial(armor.Id, armor.MaterialList, material, false), pCity, pRarity);
            if (!fighter) return;
            string race = pActor.asset != null ? pActor.asset.id : null;
            GiveWear(pActor, EquipmentType.Helmet, pProfession, race, material, pCity, pRarity, pRarity >= RarityTiers.Epic ? "great_helm" : "horned_helm");
            GiveWear(pActor, EquipmentType.Boots, pProfession, race, material, pCity, pRarity, pRarity >= RarityTiers.Rare ? "sabatons" : "leather_boots");
            if (pRarity >= RarityTiers.Rare) GiveWear(pActor, EquipmentType.Ring, pProfession, race, material, pCity, pRarity, null);
            if (pRarity >= RarityTiers.Epic) GiveWear(pActor, EquipmentType.Amulet, pProfession, race, material, pCity, pRarity, null);
        }

        /// <summary>A worn piece for a slot: the profession's favourite, else the race's own, else the fallback (or a random one).</summary>
        private static void GiveWear(Actor pActor, EquipmentType pSlot, string pProfession, string pRace, string pMaterial, City pCity, int pRarity, string pFallback)
        {
            List<ArmorDef> defs = ArmorLibrary.OfSlot(pSlot);
            ArmorDef pick = null;
            foreach (ArmorDef def in defs)
                if (def.PreferredBy != null && Array.IndexOf(def.PreferredBy, pProfession) >= 0) { pick = def; break; }
            if (pick == null)
                foreach (ArmorDef def in defs)
                    if (def.Culture != null && def.Culture == pRace) { pick = def; break; }
            if (pick == null && pFallback != null) pick = ArmorLibrary.Get(pFallback);
            if (pick == null)
            {
                List<ArmorDef> open = defs.FindAll(d => d.Culture == null && d.MinGuildLevel <= 3);
                if (open.Count > 0) pick = open[UnityEngine.Random.Range(0, open.Count)];
            }
            if (pick != null) Give(pActor, BestMaterial(pick.Id, pick.MaterialList, pMaterial, false), pCity, pRarity);
        }

        private static EquipmentAsset BestMaterial(string pType, string[] pMaterials, string pWanted, bool pWeapon)
        {
            int wanted = Array.IndexOf(Materials.MeleeLadder, pWanted);
            string best = pMaterials[0];
            foreach (string m in pMaterials)
            {
                int idx = Array.IndexOf(Materials.MeleeLadder, m);
                if (idx <= wanted || m == Materials.Cloth || m == Materials.Leather) best = m;
            }
            return pWeapon ? EquipmentRegistry.Weapon(pType, best) : EquipmentRegistry.Armor(pType, best);
        }

        private static void Give(Actor pActor, EquipmentAsset pAsset, City pCity, int pRarity)
        {
            if (pAsset == null) return;
            Item item = Forge.Create(pAsset, pCity, null, pRarity);
            if (item != null && !Forge.Equip(pActor, item) && pCity != null) pCity.tryToPutItem(item);
        }

        public static int RemoveUnits(SpawnContext pCtx, Predicate<Actor> pMatch)
        {
            int removed = 0;
            foreach (Actor actor in UnitsNear(pCtx.Tile, 6f))
            {
                if (!pMatch(actor)) continue;
                actor.die(true, AttackType.Other, false, false);
                removed++;
            }
            pCtx.Result = removed > 0 ? "Removed " + removed + " unit" + (removed > 1 ? "s" : "") : "No matching units nearby.";
            return removed;
        }

        // ---- items ---------------------------------------------------------------------------------------
        public static int GiveItem(SpawnContext pCtx, EquipmentAsset pAsset)
        {
            int made = 0;
            Actor unit = pCtx.Unit;
            City city = pCtx.City ?? (unit != null && unit.hasCity() ? unit.city : null);
            for (int i = 0; i < pCtx.Amount; i++)
            {
                Item item = Forge.Create(pAsset, city, null, pCtx.Rarity);
                if (item == null) continue;
                if (i == 0 && unit != null && unit.hasEquipment() && Forge.Equip(unit, item)) { made++; continue; }
                if (city != null) { city.tryToPutItem(item); made++; }
            }
            string name = EquipmentRegistry.DisplayName(pAsset);
            if (made == 0) pCtx.Result = "Click a unit that can use items, or a city with storage.";
            else if (unit != null) pCtx.Result = Mfe.Name(unit) + " received " + name + (made > 1 ? " (+" + (made - 1) + " stored)" : "");
            else pCtx.Result = made + " x " + name + " stored in " + Mfe.Name(city);
            return made;
        }

        public static int TakeItem(SpawnContext pCtx, EquipmentAsset pAsset)
        {
            int removed = 0;
            foreach (Actor actor in UnitsNear(pCtx.Tile, 4f))
            {
                if (!actor.hasEquipment()) continue;
                ActorEquipmentSlot slot = actor.equipment.getSlot(pAsset.equipment_type);
                if (slot == null || slot.isEmpty() || slot.getItem().getAsset() != pAsset) continue;
                slot.takeAwayItem();
                actor.setStatsDirty();
                removed++;
            }
            pCtx.Result = removed > 0 ? "Took " + removed + " x " + EquipmentRegistry.DisplayName(pAsset) : "Nobody nearby carries that item.";
            return removed;
        }

        // ---- goods -----------------------------------------------------------------------------------------
        public static int AddGoods(SpawnContext pCtx, Good pGood)
        {
            if (pCtx.City == null) { pCtx.Result = "Click inside a city to add " + pGood.Name.ToLower() + " to its stores."; return 0; }
            int added = Ledger.Add(pCtx.City, pGood.Id, pCtx.Amount * 10);
            pCtx.Result = added > 0 ? Mfe.Name(pCtx.City) + " received " + added + " " + pGood.Name.ToLower() : Mfe.Name(pCtx.City) + " has no room (needs a stockpile).";
            return added;
        }

        public static int ClearGoods(SpawnContext pCtx, Good pGood)
        {
            if (pCtx.City == null) { pCtx.Result = "Click inside a city."; return 0; }
            int have = Ledger.Get(pCtx.City, pGood.Id);
            Ledger.Take(pCtx.City, pGood.Id, have);
            pCtx.Result = "Removed " + have + " " + pGood.Name.ToLower() + " from " + Mfe.Name(pCtx.City);
            return have;
        }

        // ---- monsters ------------------------------------------------------------------------------------
        public static int SpawnDungeon(SpawnContext pCtx, DungeonDef pDef, bool pBossOnly)
        {
            int made = 0;
            int count = pBossOnly ? pCtx.Amount : 1;
            for (int i = 0; i < count; i++)
            {
                WorldTile tile = i == 0 ? pCtx.Tile : Mfe.Tile(pCtx.Tile.x + Mfe.Rand(-4, 5), pCtx.Tile.y + Mfe.Rand(-4, 5)) ?? pCtx.Tile;
                if (DungeonSystem.SpawnAt(pDef, tile, pBossOnly ? 0 : pCtx.Amount - 1, pBossOnly) != null) made++;
            }
            pCtx.Result = made > 0 ? (pBossOnly ? "A boss of the " + pDef.Name + " appeared!" : "The " + pDef.Name + " appeared!") : "Monsters need open land.";
            return made;
        }

        /// <summary>Spawn a single new dungeon creature (without a lair).</summary>
        public static int SpawnMonster(SpawnContext pCtx, MonsterDef pDef)
        {
            int made = 0;
            for (int i = 0; i < pCtx.Amount; i++)
            {
                WorldTile tile = i == 0 ? pCtx.Tile : Mfe.Tile(pCtx.Tile.x + Mfe.Rand(-3, 4), pCtx.Tile.y + Mfe.Rand(-3, 4)) ?? pCtx.Tile;
                if (tile.Type == null || tile.Type.liquid != pCtx.Tile.Type.liquid) tile = pCtx.Tile;   // sea monsters stay in water
                Actor actor = World.world.units.spawnNewUnit(pDef.Id, tile, i == 0, true, 0f, null, false, true);
                if (!Mfe.IsAlive(actor)) continue;
                actor.data.addFlag(DungeonSystem.FlagMinion);
                if (pDef.Boss) actor.addTrait(DungeonSystem.BossTraitPrefix + "1");
                made++;
            }
            pCtx.Result = made > 0 ? "Spawned " + made + " x " + pDef.Name : "Could not spawn " + pDef.Name + " here.";
            return made;
        }

        public static int ClearMonsters(SpawnContext pCtx)
        {
            int removed = 0;
            foreach (Actor actor in UnitsNear(pCtx.Tile, 14f))
            {
                if (!actor.data.hasFlag(DungeonSystem.FlagBoss) && !actor.data.hasFlag(DungeonSystem.FlagMinion)) continue;
                actor.die(true, AttackType.Other, false, false);
                removed++;
            }
            pCtx.Result = removed > 0 ? "Banished " + removed + " monsters." : "No dungeon monsters nearby.";
            return removed;
        }

        // ---- geometry -------------------------------------------------------------------------------------
        public static IEnumerable<WorldTile> Spiral(WorldTile pCenter, int pMax, int pStep)
        {
            yield return pCenter;
            int n = 1;
            for (int ring = 1; n < pMax && ring < 8; ring++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        if (Math.Abs(dx) != ring && Math.Abs(dy) != ring) continue;
                        WorldTile t = Mfe.Tile(pCenter.x + dx * pStep, pCenter.y + dy * pStep);
                        if (t == null) continue;
                        n++;
                        yield return t;
                    }
            }
        }

        public static IEnumerable<WorldTile> Area(WorldTile pCenter, int pRadius)
        {
            for (int dx = -pRadius; dx <= pRadius; dx++)
                for (int dy = -pRadius; dy <= pRadius; dy++)
                {
                    WorldTile t = Mfe.Tile(pCenter.x + dx, pCenter.y + dy);
                    if (t != null) yield return t;
                }
        }

        public static List<Actor> UnitsNear(WorldTile pTile, float pRadius)
        {
            List<Actor> result = new List<Actor>();
            if (pTile == null) return result;
            foreach (Actor actor in World.world.units.getSimpleList())
                if (Mfe.IsAlive(actor) && actor.current_tile != null && Mfe.Distance(actor.current_tile, pTile) <= pRadius) result.Add(actor);
            return result;
        }

        public static Actor NearestUnit(WorldTile pTile, float pRadius)
        {
            Actor best = null;
            float bestDist = pRadius;
            foreach (Actor actor in UnitsNear(pTile, pRadius))
            {
                float d = Mfe.Distance(actor.current_tile, pTile);
                if (d <= bestDist) { best = actor; bestDist = d; }
            }
            return best;
        }
    }
}
