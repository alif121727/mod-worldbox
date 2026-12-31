using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Builds and upgrades guild halls.
    ///
    /// Vanilla city growth rarely finds room for a big hall in a town that is already full of houses, which left most
    /// guilds homeless (and a homeless guild stays level 1 and hires nobody). So this system has two jobs:
    ///  * <b>Raise the hall</b>: when a city has founded a guild but has no hall for it, the guild pays the hall's gold
    ///    cost out of its own coffer and the city builds it normally. If there is no free plot, the guild buys out the
    ///    houses standing on one (Majesty-style: the guild clears a block and raises its hall) and pays for it.
    ///  * <b>Upgrade the hall</b> level 1 → 2 → 3 when the guild has grown to that level, again with the coffer
    ///    helping to pay, using the game's own building upgrade (same spot, the hall keeps its heroes).
    ///  * <b>Grow the compound</b> (v2.4): an Established / Advanced guild raises its annexes (<see cref="CompoundLibrary"/>)
    ///    on the free plots closest to its hall, so the hall and its annexes stand together.
    /// Vanilla never upgrades guild halls on its own: a prefix on CityBehBuild.upgradeBuilding blocks it unless this
    /// system asks. Every level has its own art and footprint.
    /// </summary>
    public sealed class GuildHallSystem : IWorldSystem
    {
        /// <summary>Guild halls this system may try to raise per pass (each try scans the city for a free plot).</summary>
        private const int HallAttempts = 3;
        private const float HallChance = 0.25f;

        public string Id { get { return "guild_halls"; } }
        public float Interval { get { return 12f; } }
        public bool Enabled { get { return MfeConfig.Buildings && MfeConfig.Guilds; } }

        public static int Upgraded { get; private set; }
        public static int Raised { get; private set; }

        private static bool _allow;
        private readonly List<Building> _halls = new List<Building>();
        private readonly List<GuildDef> _wanted = new List<GuildDef>();
        private static readonly List<Building> _doomed = new List<Building>();

        /// <summary>Annexes raised in the whole world per pass, and the chance a ready guild raises one.</summary>
        private const int AnnexesPerPass = 2;
        private const float AnnexChance = 0.2f;
        /// <summary>How far from its hall (in tiles) an annex may stand; nearest free plot wins.</summary>
        private const int AnnexRings = 9;

        public static int AnnexesRaised { get; private set; }

        private readonly List<Building> _allHalls = new List<Building>();

        public void OnWorldReset() { _halls.Clear(); _allHalls.Clear(); _wanted.Clear(); _doomed.Clear(); Raised = 0; Upgraded = 0; AnnexesRaised = 0; }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            try { RaiseHalls(); } catch (Exception e) { MfeLog.Throttled("guild hall build", e); }
            try { UpgradeHalls(); } catch (Exception e) { MfeLog.Throttled("guild hall upgrade", e); }
            try { RaiseAnnexes(); } catch (Exception e) { MfeLog.Throttled("guild annex build", e); }
        }

        // ---- guild compounds: annexes next to the hall --------------------------------------------
        /// <summary>
        /// An Established (2) or Advanced (3) guild with a standing hall raises its next annex (<see cref="CompoundLibrary"/>)
        /// on the free plot closest to its hall, so hall and annexes stand together as one compound. The guild's coffer
        /// pays the gold first; when no plot is free the guild buys out houses near the hall, as it does for halls.
        /// </summary>
        private void RaiseAnnexes()
        {
            _allHalls.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin() || b.isUnderConstruction()) continue;
                if (!b.asset.id.StartsWith("mfe_")) continue;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(b.asset.id);
                if (def != null && def.Category == BuildingCategory.Guild) _allHalls.Add(b);
            }
            int raised = 0;
            foreach (Building hall in _allHalls)
            {
                if (raised >= AnnexesPerPass) return;
                try
                {
                    City city = hall.city;
                    if (!Mfe.IsAlive(city) || city.isInDanger() || city.isGettingCaptured()) continue;
                    FantasyBuildingDef hallDef = FantasyBuildings.OfAsset(hall.asset.id);
                    GuildDef guild = hallDef != null ? GuildLibrary.Get(hallDef.Guild) : null;
                    if (guild == null || guild.Building != hallDef.Key) continue;   // only a guild's own hall anchors its compound
                    int level = GuildSystem.Level(city, guild.Id);
                    if (level < 2) continue;
                    AnnexDef annex = CompoundLibrary.NextFor(city, guild.Id, level);
                    if (annex == null || !Mfe.Chance(Math.Min(1f, AnnexChance * MfeConfig.CitySpeed))) continue;
                    if (!TryRaiseAnnex(city, guild, hall, annex)) continue;
                    raised++;
                    AnnexesRaised++;
                    string text = "The " + guild.Name + " of " + Mfe.Name(city) + " raised " + Mfe.A(annex.Name) + " beside its hall";
                    if (guild.Hidden) Chronicle.Add("Strange comings and goings were seen at a new building in " + Mfe.Name(city));
                    else Mfe.Notify(char.ToUpperInvariant(text[0]) + text.Substring(1) + "!", "#D8C07A");
                }
                catch (Exception e) { MfeLog.Throttled("guild annex raise", e); }
            }
        }

        private static bool TryRaiseAnnex(City pCity, GuildDef pGuild, Building pHall, AnnexDef pAnnex)
        {
            FantasyBuildingDef def = FantasyBuildings.Get(pAnnex.Key);
            WorldTile anchor = pHall.current_tile;
            if (def == null || anchor == null) return false;
            BuildingAsset asset = AssetManager.buildings.get(FantasyBuildings.AssetFor(def, pCity));
            if (asset == null || asset.cost == null) return false;
            ConstructionCost cost = asset.cost;
            FundFromCoffer(pCity, pGuild.Id, Math.Max(0, cost.gold - Ledger.Get(pCity, Goods.Gold)));
            if (!CanPay(pCity, cost)) return false;
            WorldTile spot = FindPlot(pCity, asset, anchor, AnnexRings, false);
            bool boughtOut = false;
            if (spot == null) { spot = FindPlot(pCity, asset, anchor, AnnexRings, true); boughtOut = spot != null; }
            if (spot == null) return false;
            if (!PlaceFinished(pCity, asset, spot, boughtOut)) return false;
            if (boughtOut && !pGuild.Hidden)
                Chronicle.Add("The " + pGuild.Name + " of " + Mfe.Name(pCity) + " bought out the houses beside its hall for " + Mfe.A(pAnnex.Name));
            return true;
        }

        private static bool CanPay(City pCity, ConstructionCost pCost)
        {
            return Ledger.Has(pCity, Goods.Wood, pCost.wood) && Ledger.Has(pCity, Goods.Stone, pCost.stone)
                   && Ledger.Has(pCity, Goods.Iron, pCost.common_metals) && Ledger.Has(pCity, Goods.Gold, pCost.gold);
        }

        /// <summary>Clear the plot (collected in _doomed), raise the building finished and charge the city.</summary>
        private static bool PlaceFinished(City pCity, BuildingAsset pAsset, WorldTile pSpot, bool pBuyout)
        {
            _doomed.Clear();
            if (!FootprintFree(pAsset, pSpot, pCity, _doomed, pBuyout)) return false;
            foreach (Building old in _doomed)
            {
                try { old.removeBuildingFinal(); }
                catch (Exception e) { MfeLog.Throttled("guild site clear", e); return false; }
            }
            Building placed = World.world.buildings.addBuilding(pAsset, pSpot, false, true, BuildPlacingType.New);
            if (placed == null) return false;
            if (pCity.kingdom != null) placed.setKingdom(pCity.kingdom);
            ConstructionCost cost = pAsset.cost;
            Ledger.Take(pCity, Goods.Wood, cost.wood);
            Ledger.Take(pCity, Goods.Stone, cost.stone);
            Ledger.Take(pCity, Goods.Iron, cost.common_metals);
            Ledger.Take(pCity, Goods.Gold, cost.gold);
            return true;
        }

        // ---- raising a missing hall ---------------------------------------------------------------
        private void RaiseHalls()
        {
            int attempts = 0;
            foreach (City city in World.world.cities.list)
            {
                if (attempts >= HallAttempts) return;
                if (!Mfe.IsAlive(city) || city.isInDanger() || city.isGettingCaptured()) continue;
                if (city.getPopulationPeople() < 5) continue;
                _wanted.Clear();
                foreach (GuildDef def in GuildLibrary.All)
                {
                    if (def.Building == null) continue;
                    if (GuildSystem.Level(city, def.Id) <= 0) continue;
                    if (FantasyBuildings.Count(city, def.Building) > 0) continue;
                    _wanted.Add(def);
                }
                if (_wanted.Count == 0) continue;
                attempts++;
                // the Adventurer Guild's hall goes up first, and sooner
                GuildDef adventurers = _wanted.Find(g => g.Id == GuildLibrary.Adventurer);
                if (!Mfe.Chance(adventurers != null ? 0.7f : HallChance)) continue;
                GuildDef guild = adventurers ?? Mfe.Pick(_wanted);
                try
                {
                    if (TryRaise(city, guild))
                    {
                        Raised++;
                        string text = "The " + guild.Name + " of " + Mfe.Name(city) + " raised its hall";
                        if (guild.Hidden) Chronicle.Add(text);
                        else Mfe.Notify(char.ToUpperInvariant(text[0]) + text.Substring(1) + "!", "#D8C07A");
                    }
                }
                catch (Exception e) { MfeLog.Throttled("guild hall raise", e); }
            }
        }

        /// <summary>
        /// Raise a building for a city the way halls are raised: the city's own placement first (real construction), and
        /// if there is no free plot, a plot cleared of trees and decorations near the centre (never houses). Used for
        /// kingdom mines (MineSystem). The city pays.
        /// </summary>
        public static bool RaiseFor(City pCity, BuildingAsset pAsset)
        {
            if (pAsset == null || pAsset.cost == null || !Mfe.IsAlive(pCity)) return false;
            if (pCity.under_construction_building == null && pCity.hasEnoughResourcesFor(pAsset.cost))
            {
                Building normal = CityBehBuild.tryToBuild(pCity, pAsset);
                if (normal != null) return true;
            }
            if (!CanPay(pCity, pAsset.cost)) return false;
            WorldTile centre = pCity.getTile(false);
            if (centre == null) return false;
            WorldTile spot = FindPlot(pCity, pAsset, centre, 14, false);
            return spot != null && PlaceFinished(pCity, pAsset, spot, false);
        }

        private static bool TryRaise(City pCity, GuildDef pGuild)
        {
            FantasyBuildingDef hallDef = FantasyBuildings.Get(pGuild.Building);
            if (hallDef == null) return false;
            string assetId = FantasyBuildings.AssetFor(hallDef, pCity, 1);
            BuildingAsset asset = AssetManager.buildings.get(assetId);
            if (asset == null || asset.cost == null) return false;
            ConstructionCost cost = asset.cost;
            // The guild's own coffer pays the coin first: that is what dues and tithes are for.
            FundFromCoffer(pCity, pGuild.Id, Math.Max(0, cost.gold - Ledger.Get(pCity, Goods.Gold)));

            // 1) The city's own placement: real construction, real scaffolding, the way any building is raised.
            //    (Not while another site is being built - that would steal the city's single construction slot.)
            if (pCity.under_construction_building == null && pCity.hasEnoughResourcesFor(cost))
            {
                Building normal = CityBehBuild.tryToBuild(pCity, asset);
                if (normal != null) return true;
            }

            // 2) No free plot: clear a plot of nature/decorations, or (last resort) buy out the houses on one.
            if (!CanPay(pCity, cost)) return false;
            WorldTile centre = pCity.getTile(false);
            if (centre == null) return false;
            WorldTile spot = FindPlot(pCity, asset, centre, 12, false);
            bool boughtOut = false;
            if (spot == null) { spot = FindPlot(pCity, asset, centre, 12, true); boughtOut = spot != null; }
            if (spot == null) return false;
            if (!PlaceFinished(pCity, asset, spot, boughtOut)) return false;
            if (boughtOut) Chronicle.Add("The " + pGuild.Name + " of " + Mfe.Name(pCity) + " bought out a block of houses and raised its hall");
            return true;
        }

        /// <summary>The free plot inside the city nearest to pCentre (ring by ring): footprint on the city's own ground,
        /// never on the city centre.</summary>
        private static WorldTile FindPlot(City pCity, BuildingAsset pAsset, WorldTile centre, int pRings, bool pAllowBuyout)
        {
            if (centre == null) return null;
            // round the town's centre, the square (and the campfire on it) stays clear: start beyond it
            int first = 0;
            if (centre == pCity.getTile(false))
            {
                BuildingFundament f = pAsset.fundament;
                int half = f == null ? 2 : Math.Max(Math.Max(f.left, f.right), Math.Max(f.top, f.bottom));
                first = Math.Max(3, GrandKingdoms.PlazaSystem.Radius(pCity) + 1) + half;
                pRings += first;
            }
            for (int ring = first; ring <= pRings; ring++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        if (ring > 0 && Math.Abs(dx) != ring && Math.Abs(dy) != ring) continue;
                        WorldTile tile = Mfe.Tile(centre.x + dx, centre.y + dy);
                        if (tile == null || tile.Type == null || tile.Type.liquid || !tile.Type.ground) continue;
                        if (tile.zone_city != pCity) continue;
                        _doomed.Clear();
                        if (FootprintFree(pAsset, tile, pCity, _doomed, pAllowBuyout)) return tile;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Every tile of the footprint is the city's own ground and holds nothing but decorations or nature - and, when
        /// pAllowBuyout is set, houses (which the guild may pull down). The city centre and any other real building
        /// block the plot. Buildings to be cleared are collected into pDoomed.
        /// </summary>
        private static bool FootprintFree(BuildingAsset pAsset, WorldTile pSpot, City pCity, List<Building> pDoomed, bool pAllowBuyout)
        {
            BuildingFundament f = pAsset.fundament;
            int left = f != null ? f.left : 2, right = f != null ? f.right : 2;
            int top = f != null ? f.top : 2, bottom = f != null ? f.bottom : 1;
            WorldTile centre = pCity.getTile(false);
            for (int x = pSpot.x - left; x <= pSpot.x + right; x++)
            {
                for (int y = pSpot.y - bottom; y <= pSpot.y + top; y++)
                {
                    WorldTile t = Mfe.Tile(x, y);
                    if (t == null || t.Type == null || t.Type.liquid || !t.Type.ground) return false;
                    if (t.zone_city != pCity) return false;
                    if (t == centre || (centre != null && t.building != null && t.building == centre.building)) return false;
                    Building b = t.building;
                    if (b == null || b.asset == null) continue;
                    if (!Clearable(b, pAllowBuyout)) return false;
                    if (!pDoomed.Contains(b)) pDoomed.Add(b);
                }
            }
            // the same room round it as any building the town raises (its neighbours are not squeezed against it);
            // a buy-out, the last resort, takes the plot as it is
            if (!pAllowBuyout)
            {
                try { if (GrandKingdoms.Density.Active && !GrandKingdoms.Density.HasRoom(pSpot, pAsset)) return false; }
                catch (Exception) { }
            }
            return true;
        }

        /// <summary>Buildings a guild may clear: street decorations and nature always, houses only when buying them out.</summary>
        private static bool Clearable(Building pBuilding, bool pAllowBuyout)
        {
            BuildingAsset asset = pBuilding.asset;
            if (asset == null || !pBuilding.isAlive() || pBuilding.isUnderConstruction() || pBuilding.isRuin()) return false;
            if (asset.id.StartsWith("mfe_") && FantasyBuildings.OfAsset(asset.id) != null) return false; // never a fantasy building
            if (asset.hasHousingSlots()) return pAllowBuyout;
            if (asset.is_vegetation) return true;
            try { if (GrandKingdoms.DecorLibrary.IsDecor(asset)) return true; }
            catch { }
            return !asset.city_building;
        }

        /// <summary>Move the hall's gold cost from the guild's coffer into the city treasury, as far as the coffer goes.</summary>
        private static void FundFromCoffer(City pCity, string pGuild, int pGold)
        {
            if (pGold <= 0) return;
            int have = GuildSystem.Treasury(pCity, pGuild);
            int give = Math.Min(have, pGold);
            if (give <= 0 || !GuildSystem.Withdraw(pCity, pGuild, give)) return;
            Ledger.Add(pCity, Goods.Gold, give);
        }

        // ---- upgrading a standing hall --------------------------------------------------------------
        private void UpgradeHalls()
        {
            _halls.Clear();
            foreach (Building b in World.world.buildings.getSimpleList())
            {
                if (b == null || b.asset == null || !b.isAlive() || b.isRuin() || b.isUnderConstruction()) continue;
                if (!b.asset.can_be_upgraded || !b.asset.id.StartsWith("mfe_")) continue;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(b.asset.id);
                if (def != null && def.HasLevels && def.Category == BuildingCategory.Guild) _halls.Add(b); // mines: MineSystem
            }
            foreach (Building hall in _halls)
            {
                try
                {
                    City city = hall.city;
                    if (!Mfe.IsAlive(city) || city.isInDanger()) continue;
                    FantasyBuildingDef def = FantasyBuildings.OfAsset(hall.asset.id);
                    int level = FantasyBuildings.LevelOf(hall.asset.id);
                    int guild = def.Guild != null ? GuildSystem.Level(city, def.Guild) : 1;
                    int target = Math.Min(FantasyBuildings.MaxHallLevel, Math.Max(1, guild));
                    float up = def.Guild == GuildLibrary.Adventurer ? 1f : 0.5f;   // the adventurers' hall is enlarged first
                    if (level >= target || !Mfe.Chance(up * MfeConfig.CitySpeed)) continue;
                    if (TryUpgrade(hall, city))
                    {
                        Upgraded++;
                        Chronicle.Add("The " + def.Name + " of " + Mfe.Name(city) + " was enlarged to " + FantasyBuildings.HallLevelNames[level + 1].ToLower());
                    }
                }
                catch (Exception e) { MfeLog.Throttled("guild hall upgrade", e); }
            }
        }

        public static bool TryUpgrade(Building pHall, City pCity)
        {
            // The guild pays the coin for the bigger hall when the city is short (coffers used to grow to no purpose).
            FantasyBuildingDef def = FantasyBuildings.OfAsset(pHall.asset.id);
            int level = FantasyBuildings.LevelOf(pHall.asset.id);
            if (def != null && def.Guild != null && level + 1 <= FantasyBuildings.MaxHallLevel)
            {
                BuildingAsset next = AssetManager.buildings.get(FantasyBuildings.AssetFor(def, pCity, level + 1));
                if (next != null && next.cost != null)
                    FundFromCoffer(pCity, def.Guild, Math.Max(0, next.cost.gold - Ledger.Get(pCity, Goods.Gold)));
            }
            _allow = true;
            try { return CityBehBuild.upgradeBuilding(pHall, pCity); }
            finally { _allow = false; }
        }

        /// <summary>Only this system upgrades guild halls.</summary>
        [HarmonyPatch(typeof(CityBehBuild), "upgradeBuilding")]
        internal static class HallUpgradeGate
        {
            private static bool Prefix(Building pBuilding, ref bool __result)
            {
                if (_allow || pBuilding == null || pBuilding.asset == null || !pBuilding.asset.id.StartsWith("mfe_")) return true;
                FantasyBuildingDef def = FantasyBuildings.OfAsset(pBuilding.asset.id);
                if (def == null || !def.HasLevels) return true;
                __result = false;
                return false;
            }
        }
    }
}
