using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum BountyType { Attack, Explore, Defend }

    /// <summary>A reward flag placed by the player.</summary>
    public sealed class Bounty
    {
        public int Id;
        public BountyType Type;
        public int Reward;
        public WorldTile Tile;
        public Actor Target;
        public Dungeon Dungeon;
        public Building Flag;
        public double Expires;
        public double DefendUntil;
        public double NextCall;
        public int Called;
        public string Title;
        public bool Done;
        /// <summary>The city whose Adventurer Guild posted it (null for the player's own bounties).</summary>
        public City Poster;
        public readonly List<Actor> Heroes = new List<Actor>();
    }

    /// <summary>
    /// Bounties in the spirit of Majesty: you don't command heroes, you pay them. Place a reward flag and adventurers
    /// decide for themselves whether the gold is worth it:
    ///   Attack   on a creature, unit or dungeon (its boss): paid to the hero who lands the killing blow.
    ///   Explore  on any spot: paid to the first hero who reaches it (explorers sometimes uncover a hidden dungeon).
    ///   Defend   on a place: heroes guard it for a while; each kill nearby earns a share, and the rest is split
    ///            among the guards present when the watch ends.
    /// The bigger the reward, the more heroes answer, from farther away, and the braver of them (a low reward
    /// mostly tempts low-level heroes; veterans want real gold). Rewards come from the gods' purse.
    /// Bounties are session state: after a world load their flags are cleared.
    /// </summary>
    public sealed class BountySystem : IWorldSystem
    {
        public const string FlagType = "type_mfe_bounty";
        public static readonly int[] Rewards = { 50, 100, 250, 500, 1000 };
        public static readonly string[] FlagAssets = { "mfe_bounty_attack", "mfe_bounty_explore", "mfe_bounty_defend" };

        public string Id { get { return "bounties"; } }
        public float Interval { get { return 2f; } }
        public bool Enabled { get { return MfeConfig.Adventurers; } }

        public static int RewardLevel = 2;
        public static int Reward { get { return Rewards[Mfe.Clamp(RewardLevel, 0, Rewards.Length - 1)]; } }
        public static int Claimed { get; private set; }
        public static IList<Bounty> Active { get { return _bounties; } }

        private static readonly List<Bounty> _bounties = new List<Bounty>();
        private static readonly Dictionary<long, Bounty> _byHero = new Dictionary<long, Bounty>();
        private static int _nextId = 1;
        private static double _nextSweep;

        // ---- content -------------------------------------------------------------------------------
        public static void RegisterContent()
        {
            BuildingAsset monolith = AssetManager.buildings.get("monolith");
            if (monolith == null) return;
            string[] art = { "BountyAttack", "BountyExplore", "BountyDefend" };
            string[] names = { "Attack Bounty", "Explore Bounty", "Defend Bounty" };
            for (int i = 0; i < FlagAssets.Length; i++)
            {
                if (AssetManager.buildings.get(FlagAssets[i]) != null) continue;
                BuildingAsset flag = FantasyBuildings.CreateAsset(monolith, FlagAssets[i], FlagType, "MedievalFantasy/Buildings/Bounty/" + art[i],
                    new ConstructionCost(0, 0, 0, 0), 1f);
                if (flag == null) continue;
                if (flag.base_stats != null) flag.base_stats["health"] = 5000f;
                flag.can_be_living_house = false;
                flag.has_kingdom_color = false;
                flag.city_building = false;
                flag.housing_slots = 0;
                flag.tower = false;
                flag.spawn_units = false;
                flag.has_special_animation_state = false;
                Locale.Add("building_" + flag.id, names[i]);
                Locale.Add(flag.id, names[i]);
            }
        }

        public void OnWorldReset()
        {
            _bounties.Clear();
            _byHero.Clear();
            _nextSweep = 0;
        }

        public static bool IsOnBounty(Actor pHero)
        {
            return pHero != null && pHero.data != null && _byHero.ContainsKey(pHero.data.id);
        }

        // ---- placing (god powers) --------------------------------------------------------------------
        public static bool Place(BountyType pType, WorldTile pTile)
        {
            if (pTile == null || !Main.ContentReady) return false;
            Bounty b = new Bounty { Id = _nextId++, Type = pType, Reward = Reward, Tile = pTile, Expires = Mfe.Now + Mfe.SecondsPerYear * 6f, NextCall = Mfe.Now + 12.0 };
            switch (pType)
            {
                case BountyType.Attack:
                    Dungeon d = DungeonSystem.Nearest(pTile, 6f);
                    if (d != null && Mfe.IsAlive(d.Boss) && Mfe.Distance(pTile, d.Lair) <= 6f)
                    {
                        b.Dungeon = d;
                        b.Target = d.Boss;
                        b.Tile = d.Lair;
                        b.Title = "the " + d.Name;
                    }
                    else
                    {
                        Actor target = TargetNear(pTile);
                        if (target == null) return false;
                        b.Target = target;
                        b.Tile = target.current_tile;
                        b.Title = Mfe.Name(target);
                    }
                    if (Find(b.Target) != null) return false; // one bounty per target
                    break;
                case BountyType.Explore:
                    b.Title = "an expedition";
                    break;
                default:
                    b.DefendUntil = Mfe.Now + Mfe.SecondsPerYear * 1.5f;
                    b.Title = pTile.zone != null && pTile.zone.city != null ? "the defence of " + Mfe.Name(pTile.zone.city) : "a guard post";
                    break;
            }
            b.Flag = PlantFlag(pType, b.Tile);
            _bounties.Add(b);
            Chronicle.Add("A " + b.Reward + "-gold " + pType.ToString().ToLower() + " bounty was posted: " + b.Title);
            return true;
        }

        /// <summary>A bounty posted by a city's Adventurer Guild (GuildBountySystem) on a monster or a dungeon's boss.</summary>
        public static bool PostGuild(City pCity, Actor pTarget, Dungeon pDungeon, int pReward)
        {
            if (!Main.ContentReady || !Mfe.IsAlive(pTarget) || pTarget.current_tile == null || Find(pTarget) != null) return false;
            Bounty b = new Bounty
            {
                Id = _nextId++, Type = BountyType.Attack, Reward = pReward, Poster = pCity, Target = pTarget, Dungeon = pDungeon,
                Tile = pDungeon != null && pDungeon.Lair != null ? pDungeon.Lair : pTarget.current_tile,
                Title = pDungeon != null ? "the " + pDungeon.Name : Mfe.Name(pTarget),
                Expires = Mfe.Now + Mfe.SecondsPerYear * 5f, NextCall = Mfe.Now + 12.0
            };
            if (pDungeon != null) b.Flag = PlantFlag(BountyType.Attack, b.Tile);   // monsters get no flag: guilds post all over the map
            _bounties.Add(b);
            Chronicle.Add("The Adventurer Guild of " + Mfe.Name(pCity) + " posted a " + pReward + "-gold bounty on " + b.Title);
            return true;
        }

        /// <summary>Open bounties a city's guild has posted.</summary>
        public static int PostedBy(City pCity)
        {
            int n = 0;
            foreach (Bounty b in _bounties) if (!b.Done && b.Poster == pCity) n++;
            return n;
        }

        public static bool HasBounty(Actor pTarget) { return pTarget != null && Find(pTarget) != null; }

        /// <summary>Withdraw the bounty nearest to the clicked tile (no reward is paid).</summary>
        public static bool RemoveNear(WorldTile pTile)
        {
            Bounty best = null;
            float bestDist = 10f;
            foreach (Bounty b in _bounties)
            {
                WorldTile at = b.Type == BountyType.Attack && Mfe.IsAlive(b.Target) ? b.Target.current_tile : b.Tile;
                if (at == null) continue;
                float dist = Mfe.Distance(pTile, at);
                if (dist < bestDist) { best = b; bestDist = dist; }
            }
            if (best == null) return false;
            Close(best);
            Chronicle.Add("The bounty on " + best.Title + " was withdrawn");
            return true;
        }

        private static Actor TargetNear(WorldTile pTile)
        {
            Actor best = null;
            float bestDist = 5f;
            foreach (Actor a in Spawner.UnitsNear(pTile, 5f))
            {
                if (!Mfe.IsAlive(a) || AdventurerSystem.IsAdventurer(a) || a.current_tile == null) continue;
                if (a.asset != null && a.asset.is_boat) continue;
                float dist = Mfe.Distance(pTile, a.current_tile);
                // prefer monsters over citizens at the same spot
                if (a.kingdom != null && !a.kingdom.isCiv()) dist -= 1.5f;
                if (dist < bestDist) { best = a; bestDist = dist; }
            }
            return best;
        }

        private static Bounty Find(Actor pTarget)
        {
            foreach (Bounty b in _bounties) if (!b.Done && b.Target == pTarget) return b;
            return null;
        }

        private static Building PlantFlag(BountyType pType, WorldTile pTile)
        {
            BuildingAsset asset = AssetManager.buildings.get(FlagAssets[(int)pType]);
            if (asset == null || pTile == null) return null;
            try
            {
                foreach (WorldTile t in Spawner.Spiral(pTile, 6, 1))
                {
                    if (t.building != null || t.Type == null || t.Type.liquid || !Spawner.ClearFootprint(asset, t)) continue;
                    Building flag = World.world.buildings.addBuilding(asset, t, false, false, BuildPlacingType.New);
                    if (flag != null) return flag;
                }
            }
            catch (Exception e) { MfeLog.Throttled("bounty flag", e); }
            return null;
        }

        private static void RemoveFlag(Bounty pBounty)
        {
            Kill(pBounty.Flag);
            pBounty.Flag = null;
        }

        /// <summary>Take a flag down at once. (The game's slow "remove" animation could leave flags standing for good:
        /// every flag a wandering target dragged along, and every closed bounty's, stayed on the map.)</summary>
        private static void Kill(Building pFlag)
        {
            if (pFlag == null || pFlag.isRemoved()) return;
            try { pFlag.removeBuildingFinal(); }
            catch (Exception e) { MfeLog.Throttled("bounty flag remove", e); try { pFlag.startRemove(); } catch (Exception) { } }
        }

        // ---- simulation -------------------------------------------------------------------------------
        public void Tick()
        {
            if (!Main.ContentReady) return;
            double now = Mfe.Now;
            if (now >= _nextSweep) { _nextSweep = now + 30.0; SweepOrphanFlags(); }
            for (int i = _bounties.Count - 1; i >= 0; i--)
            {
                Bounty b = _bounties[i];
                try
                {
                    if (b.Done) { _bounties.RemoveAt(i); continue; }
                    b.Heroes.RemoveAll(h => !Mfe.IsAlive(h));
                    if (now > b.Expires) { Chronicle.Add("Nobody claimed the bounty on " + b.Title); Close(b); continue; }
                    switch (b.Type)
                    {
                        case BountyType.Attack: TickAttack(b); break;
                        case BountyType.Explore: TickExplore(b); break;
                        default: TickDefend(b, now); break;
                    }
                    if (b.Done) continue;
                    Recruit(b);
                    Steer(b);
                }
                catch (Exception e) { MfeLog.Throttled("bounty", e); }
            }
        }

        private static void TickAttack(Bounty pBounty)
        {
            if (!Mfe.IsAlive(pBounty.Target))
            {
                // slain by someone who isn't a hero (paid heroes are handled in OnKill)
                Chronicle.Add("The bounty on " + pBounty.Title + " lapsed: the target fell before any hero could claim it");
                Close(pBounty);
                return;
            }
            // the flag follows a wandering target
            WorldTile at = pBounty.Target.current_tile;
            if (pBounty.Poster == null && pBounty.Dungeon == null && at != null && pBounty.Flag != null && Mfe.Distance(at, pBounty.Flag.current_tile) > 10f)
            {
                RemoveFlag(pBounty);
                pBounty.Flag = PlantFlag(BountyType.Attack, at);
            }
            pBounty.Tile = at ?? pBounty.Tile;
        }

        private static void TickExplore(Bounty pBounty)
        {
            foreach (Actor hero in pBounty.Heroes)
            {
                if (hero.current_tile == null || Mfe.Distance(hero.current_tile, pBounty.Tile) > 3f) continue;
                Pay(hero, pBounty.Reward, pBounty);
                if (MfeConfig.Dungeons && Mfe.Chance(0.2f)) DungeonSystem.TrySpawnNear(pBounty.Tile, Mfe.Name(hero));
                Close(pBounty);
                return;
            }
        }

        private static void TickDefend(Bounty pBounty, double pNow)
        {
            if (pNow < pBounty.DefendUntil) return;
            List<Actor> present = pBounty.Heroes.FindAll(h => h.current_tile != null && Mfe.Distance(h.current_tile, pBounty.Tile) <= 12f);
            if (present.Count == 0) { Chronicle.Add("No hero kept watch over " + pBounty.Title); Close(pBounty); return; }
            int share = Math.Max(1, pBounty.Reward / present.Count);
            foreach (Actor hero in present) Pay(hero, share, pBounty);
            Close(pBounty);
        }

        /// <summary>Heroes decide whether the reward is worth it: bigger rewards reach farther and tempt veterans.</summary>
        private static void Recruit(Bounty pBounty)
        {
            int max = Math.Min(8, 1 + pBounty.Reward / 100);
            if (pBounty.Type == BountyType.Explore) max = Math.Min(max, 3);
            if (pBounty.Heroes.Count >= max) return;
            float range = Math.Min(220f, 40f + pBounty.Reward / 4f);
            if (pBounty.Poster != null) range = Math.Max(MapBox.width, MapBox.height) * 1.5f;   // a guild's bounty: heroes come from anywhere
            foreach (Actor hero in AdventurerSystem.All)
            {
                if (pBounty.Heroes.Count >= max) break;
                if (!AdventureSystem.Idle(hero, true) || IsOnBounty(hero) || HeroLifeSystem.IsBusy(hero) || TownLifeSystem.IsBusy(hero) || PartySystem.InParty(hero)) continue;
                WorldTile from = hero.current_tile;
                if (pBounty.Tile == null) continue;
                // across the water only with a Guild Dock to sail from
                if (!from.isSameIsland(pBounty.Tile) && !FerrySystem.CanSail(hero, pBounty.Tile)) continue;
                float dist = Mfe.Distance(from, pBounty.Tile);
                if (dist > range) continue;
                int level = AdventurerSystem.Level(hero);
                float appeal = pBounty.Reward / (40f + 15f * level);              // veterans want more gold
                if (pBounty.Target != null && pBounty.Target.data != null)
                    appeal *= Math.Max(0.3f, 1f - (pBounty.Target.data.level - level) * 0.05f); // and nobody wants to die
                appeal *= 1f - dist / (range * 1.5f);
                if (!Mfe.Chance(Mfe.Clamp(appeal * 0.4f, 0.03f, 0.85f))) continue;
                pBounty.Heroes.Add(hero);
                _byHero[hero.data.id] = pBounty;
                if (pBounty.Heroes.Count == 1)
                    Chronicle.Add(Mfe.Name(hero) + " took up the bounty on " + pBounty.Title);
            }
            if (pBounty.Heroes.Count == 0) CallToArms(pBounty);
        }

        /// <summary>
        /// Nobody answered: like in Majesty, gold makes new heroes. A fighter (or any able adult) of the nearest city on
        /// the same island signs up as an adventurer and takes the bounty. At most 1 + reward/250 recruits per bounty.
        /// </summary>
        private static void CallToArms(Bounty pBounty)
        {
            if (Mfe.Now < pBounty.NextCall || pBounty.Tile == null) return;
            pBounty.NextCall = Mfe.Now + 15.0;
            if (pBounty.Called >= 1 + pBounty.Reward / 250) return;
            City best = null;
            float bestDist = 400f;
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c)) continue;
                WorldTile ct = c.getTile(false);
                if (ct == null || !ct.isSameIsland(pBounty.Tile)) continue;
                float dist = Mfe.Distance(ct, pBounty.Tile);
                if (dist < bestDist) { best = c; bestDist = dist; }
            }
            if (best == null) return;
            Actor pick = null;
            foreach (Actor a in best.units)
            {
                if (!Mfe.IsAlive(a) || a.isBaby() || AdventurerSystem.IsAdventurer(a)) continue;
                if (a.isKing() || a.isCityLeader() || a.hasArmy() || !a.understandsHowToUseItems()) continue;
                if (pick == null || (a.isWarrior() && !pick.isWarrior()) || (a.isWarrior() == pick.isWarrior() && a.data.level > pick.data.level))
                    pick = a;
            }
            if (pick == null) return;
            AdventurerSystem.Recruit(pick, best);
            pBounty.Called++;
            pBounty.Heroes.Add(pick);
            _byHero[pick.data.id] = pBounty;
            Chronicle.Add(Mfe.Name(pick) + " of " + Mfe.Name(best) + " answered the call of gold and took up the bounty on " + pBounty.Title);
        }

        private static void Steer(Bounty pBounty)
        {
            foreach (Actor hero in pBounty.Heroes)
            {
                if (FerrySystem.IsSailing(hero)) continue;                                // on the way to (or across) the water
                if (hero.isInsideSomething() || hero.current_tile == null || HeroLifeSystem.IsBusy(hero)) continue; // gone home to heal
                // close to the bounty target: attack it (even if it is not a sworn enemy)
                if (pBounty.Type == BountyType.Attack && Mfe.IsAlive(pBounty.Target) && pBounty.Target.current_tile != null
                    && Mfe.Distance(hero.current_tile, pBounty.Target.current_tile) <= 8f)
                {
                    if (hero.attack_target != pBounty.Target) AdventureSystem.Engage(hero, pBounty.Target);
                    continue;
                }
                if (hero.isFighting() || hero.isTask(AdventureSystem.TaskId)) continue;
                WorldTile goal = pBounty.Tile;
                if (pBounty.Type == BountyType.Attack && Mfe.IsAlive(pBounty.Target)) goal = pBounty.Target.current_tile;
                if (goal == null || hero.current_tile == null) continue;
                if (pBounty.Type == BountyType.Defend && Mfe.Distance(hero.current_tile, goal) <= 6f)
                {
                    // patrol around the flag
                    goal = Mfe.Tile(goal.x + Mfe.Rand(-4, 5), goal.y + Mfe.Rand(-4, 5)) ?? goal;
                    if (!Mfe.Chance(0.3f)) continue;
                }
                if (!hero.current_tile.isSameIsland(goal))
                {
                    FerrySystem.Sail(hero, goal);                                        // to the dock, and over the sea
                    continue;
                }
                AdventureSystem.Go(hero, goal);
            }
        }

        /// <summary>Kill hook (from the Actor.newKillAction patch).</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (_bounties.Count == 0 || pDead == null) return;
            bool hero = AdventurerSystem.IsAdventurer(pKiller) && Mfe.IsAlive(pKiller);
            foreach (Bounty b in _bounties)
            {
                if (b.Done) continue;
                if (b.Type == BountyType.Attack && b.Target == pDead)
                {
                    if (hero)
                    {
                        Pay(pKiller, b.Reward, b);
                        Close(b);
                    }
                    return;
                }
                if (b.Type == BountyType.Defend && hero && b.Heroes.Contains(pKiller) && pDead.current_tile != null
                    && Mfe.Distance(pDead.current_tile, b.Tile) <= 14f && pKiller.kingdom != null && pKiller.kingdom.isEnemy(pDead.kingdom))
                {
                    int bonus = Math.Max(1, b.Reward / 10);
                    pKiller.addMoney(bonus);
                    AdventurerSystem.GrantXp(pKiller, bonus / 2 + 5, "bounty");
                }
            }
        }

        private static void Pay(Actor pHero, int pGold, Bounty pBounty)
        {
            pHero.addMoney(pGold);
            pHero.data.change(KeyBounties, 1, 0, int.MaxValue);
            AdventurerSystem.GrantXp(pHero, 20 + pGold / 2, "bounty");
            Claimed++;
            Chronicle.Add(Mfe.Name(pHero) + " claimed " + pGold + " gold for " + pBounty.Title);
        }

        public const string KeyBounties = "mfe_abounties";

        private static void Close(Bounty pBounty)
        {
            pBounty.Done = true;
            RemoveFlag(pBounty);
            foreach (Actor hero in pBounty.Heroes)
            {
                if (hero == null || hero.data == null) continue;
                try { FerrySystem.ReturnHome(hero); } catch (Exception e) { MfeLog.Throttled("ferry home", e); }   // far from home: sail back
                Bounty mine;
                if (_byHero.TryGetValue(hero.data.id, out mine) && mine == pBounty) _byHero.Remove(hero.data.id);
            }
            pBounty.Heroes.Clear();
        }

        /// <summary>Flags left in a loaded world (bounties are not saved) or by a closed bounty are removed.</summary>
        private static void SweepOrphanFlags()
        {
            HashSet<Building> live = new HashSet<Building>();
            foreach (Bounty b in _bounties) if (b.Flag != null) live.Add(b.Flag);
            List<Building> orphans = new List<Building>();
            foreach (Building building in World.world.buildings.getSimpleList())
                if (building != null && building.asset != null && building.asset.type == FlagType && !building.isRemoved() && !live.Contains(building))
                    orphans.Add(building);                                   // also flags stuck half-removed or ruined
            foreach (Building building in orphans) Kill(building);
            if (orphans.Count > 0) MfeLog.Info("bounty flags: took down " + orphans.Count + " left on the map");
        }
    }
}
