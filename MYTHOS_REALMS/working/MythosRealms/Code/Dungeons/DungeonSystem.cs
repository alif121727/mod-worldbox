using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>A live dungeon: a boss, its minions, its lair tile and a landmark building.</summary>
    public sealed class Dungeon
    {
        public DungeonDef Def;
        public Actor Boss;
        public WorldTile Lair;
        public int Level;
        public Building Landmark;
        public readonly List<Actor> Minions = new List<Actor>();
        public double NextRespawn;
        /// <summary>Raid in progress: the war band and the city it marches on (session state).</summary>
        public readonly List<Actor> Raiders = new List<Actor>();
        public City RaidTarget;
        public double NextRaid, RaidEnds;
        public string Name { get { return Def != null ? Def.Name : "Dungeon"; } }
    }

    /// <summary>
    /// Spawns rare dungeons in the wilderness far from cities, keeps their monsters near the lair,
    /// slowly replenishes minions while the boss lives, and pays out treasure when the boss is slain.
    ///
    /// Save-safety: a dungeon is anchored on its boss's save data (flag mfe_dboss + type/level/lair),
    /// minions carry mfe_dmin + their boss id. On load the registry is rebuilt from units, so dungeons
    /// persist across saves without any extra file. Removing the mod leaves ordinary monsters behind.
    /// </summary>
    public sealed class DungeonSystem : IWorldSystem
    {
        public const string FlagRaider = "mfe_raider";
        public const string FlagBoss = "mfe_dboss";
        public const string FlagMinion = "mfe_dmin";
        private const string KType = "mfe_dtype", KLevel = "mfe_dlvl", KX = "mfe_dx", KY = "mfe_dy", KBossOf = "mfe_dboss_id", KMark = "mfe_dmark";
        public const string BossTraitPrefix = "mfe_boss_";
        public const string MinionTrait = "mfe_lair_spawn";
        public const string Group = "mfe_dungeon";

        public string Id { get { return "dungeons"; } }
        public float Interval { get { return 8f; } }
        public bool Enabled { get { return MfeConfig.Dungeons; } }

        private static readonly List<Dungeon> _dungeons = new List<Dungeon>();
        public static IList<Dungeon> Active { get { return _dungeons; } }
        public static int Cleared { get; private set; }
        private int _tick;

        public DungeonSystem()
        {
            WorldHooks.AddReadyHandler("dungeons", Rebuild);
        }

        public void OnWorldReset() { _dungeons.Clear(); _tick = 0; Cleared = 0; _readySince = -1; }

        /// <summary>World time the dungeon registry was last rebuilt from the save (-1: not yet). The lair sweep waits for
        /// it, or it would take every lair for an orphan while the registry is still empty.</summary>
        private static double _readySince = -1;

        // ---- content registration (traits + marker building) ------------------------------------
        public static void RegisterContent()
        {
            // New creatures for every dungeon (vanilla creatures stay as a fallback if one fails to register).
            MonsterLibrary.Register();
            foreach (DungeonDef def in DungeonLibrary.All)
            {
                MonsterDef bossDef = MonsterLibrary.BossOf(def.Id), minionDef = MonsterLibrary.MinionOf(def.Id);
                if (bossDef != null && AssetManager.actor_library.get(bossDef.Id) != null) def.Boss = bossDef.Id;
                if (minionDef != null && AssetManager.actor_library.get(minionDef.Id) != null) def.Minions = new[] { minionDef.Id };
            }
            WorldHooks.AddReadyHandler("monster sprites", MonsterLibrary.Warm);

            TraitFactory.AddGroup(Group, "#D05050");
            string[] names = { "Lair Lord", "Dread Lord", "Ancient Terror" };
            float[] health = { 300f, 800f, 2000f };
            float[] damage = { 15f, 35f, 70f };
            float[] armor = { 4f, 10f, 20f };
            for (int i = 0; i < 3; i++)
            {
                ActorTrait trait = TraitFactory.Create(BossTraitPrefix + (i + 1), "MedievalFantasy/Icons/Bosses/boss_" + (i + 1), Group, 95 - i);
                trait.rarity = i == 0 ? Rarity.R1_Rare : (i == 1 ? Rarity.R2_Epic : Rarity.R3_Legendary);
                trait.base_stats["health"] = health[i];
                trait.base_stats["damage"] = damage[i];
                trait.base_stats["armor"] = armor[i];
                trait.base_stats["scale"] = 0.02f * (i + 1);
                TraitFactory.Add(trait, names[i], "Master of a dungeon. Guards a treasure hoard.");
            }
            ActorTrait minion = TraitFactory.Create(MinionTrait, "MedievalFantasy/Icons/Monsters/lair_spawn", Group, 60);
            minion.base_stats["health"] = 40f;
            minion.base_stats["damage"] = 4f;
            TraitFactory.Add(minion, "Lair Spawn", "Born in a dungeon. Never strays far from its master.");

            // Each dungeon type has its own lair structure (custom art), built on the stone monolith's passive behaviour.
            BuildingAsset monolith = AssetManager.buildings.get("monolith");
            if (monolith == null) return;
            foreach (DungeonDef def in DungeonLibrary.All)
            {
                if (AssetManager.buildings.get(def.Landmark) != null) continue;
                BuildingAsset lair = FantasyBuildings.CreateAsset(monolith, def.Landmark, "type_mfe_lair", DungeonLibrary.LairArt(def),
                    new ConstructionCost(0, 0, 0, 0), 1f);
                if (lair == null) continue;
                if (lair.base_stats != null) lair.base_stats["health"] = 1500f + 600f * def.MinLevel;
                lair.can_be_living_house = false;
                lair.has_kingdom_color = false;
                lair.city_building = false;
                lair.housing_slots = 0;
                lair.tower = false;
                lair.spawn_units = false;
                lair.has_special_animation_state = false;
                Locale.Add("building_" + lair.id, def.Name);
                Locale.Add(lair.id, def.Name);
            }
        }

        public static Dungeon Nearest(WorldTile pFrom, float pMaxDistance)
        {
            Dungeon best = null;
            float bestDist = pMaxDistance;
            foreach (Dungeon d in _dungeons)
            {
                if (!Mfe.IsAlive(d.Boss) || d.Lair == null || !d.Lair.isSameIsland(pFrom)) continue;
                float dist = Mfe.Distance(pFrom, d.Lair);
                if (dist < bestDist) { best = d; bestDist = dist; }
            }
            return best;
        }

        // ---- ticking -------------------------------------------------------------------------
        public void Tick()
        {
            _tick++;
            double now = Mfe.Now;
            for (int i = _dungeons.Count - 1; i >= 0; i--)
            {
                Dungeon d = _dungeons[i];
                if (!Mfe.IsAlive(d.Boss)) { Collapse(d, null); _dungeons.RemoveAt(i); continue; }
                try { Raid(d, now); } catch (Exception e) { MfeLog.Throttled("dungeon raid", e); }
                Leash(d);
                if (now >= d.NextRespawn) Respawn(d, now);
            }
            // lairs left without a living master come down (also those left in saved worlds)
            if (_tick % 4 == 2 && _readySince >= 0 && now - _readySince > 30.0) { try { SweepLairs(); } catch (Exception e) { MfeLog.Throttled("lair sweep", e); } }
            if (_tick % 8 == 0 && _dungeons.Count < MfeConfig.DungeonMax && Mfe.Chance(0.3f)) TrySpawn(null, null);
        }

        private static void Leash(Dungeon pDungeon)
        {
            pDungeon.Minions.RemoveAll(m => !Mfe.IsAlive(m));
            // the boss keeps to its lair: home within 8 tiles, and it gives up any chase that takes it past 16
            Actor boss = pDungeon.Boss;
            if (Mfe.IsAlive(boss) && boss.current_tile != null && pDungeon.Lair != null && Mfe.Distance(boss.current_tile, pDungeon.Lair) > 16f)
            {
                try { boss.clearAttackTarget(); } catch (Exception) { }
                WorldTile home = Mfe.Tile(pDungeon.Lair.x + Mfe.Rand(-2, 3), pDungeon.Lair.y + Mfe.Rand(-2, 3)) ?? pDungeon.Lair;
                if (home.isSameIsland(boss.current_tile)) boss.goTo(home);
            }
            else Return(boss, pDungeon.Lair, 8f);
            foreach (Actor minion in pDungeon.Minions)
            {
                Ally(minion, pDungeon.Boss);                     // also mends lairs from older saves
                if (!pDungeon.Raiders.Contains(minion)) Return(minion, pDungeon.Lair, 14f);
            }
        }

        /// <summary>
        /// A lair is one war band: its minions serve the boss's own kingdom. Every creature type has its own wild kingdom,
        /// and some of those are hostile to each other, so without this the minions fought their own boss (v2.4.2).
        /// </summary>
        private static void Ally(Actor pMinion, Actor pBoss)
        {
            if (!Mfe.IsAlive(pMinion) || !Mfe.IsAlive(pBoss) || pBoss.kingdom == null || pMinion.kingdom == pBoss.kingdom) return;
            try { pMinion.setKingdom(pBoss.kingdom); }
            catch (Exception e) { MfeLog.Throttled("dungeon allegiance", e); }
        }

        // ---- raids (Majesty-style lairs that attack towns) --------------------------------------
        public static int Raids { get; private set; }

        /// <summary>
        /// Every few years a dungeon sends a war band against the nearest city on its island: some of its minions plus
        /// fresh raiders, led by the boss itself once the dungeon is strong. Each raid makes the dungeon stronger (level
        /// +1, up to 8), so a lair left alone becomes a growing threat: a reason to clear it, or post a bounty on it.
        /// The band marches for up to two years, then the survivors go home.
        /// </summary>
        private static void Raid(Dungeon pDungeon, double pNow)
        {
            if (pDungeon.Lair == null) return;
            if (pDungeon.NextRaid <= 0) { pDungeon.NextRaid = pNow + Mfe.SecondsPerYear * Mfe.Rand(3, 6) / Math.Max(0.25f, MfeConfig.MonsterDifficulty); return; }
            pDungeon.Raiders.RemoveAll(a => !Mfe.IsAlive(a));
            if (pDungeon.RaidTarget != null)
            {
                bool over = pNow > pDungeon.RaidEnds || pDungeon.Raiders.Count == 0 || !Mfe.IsAlive(pDungeon.RaidTarget);
                if (over)
                {
                    foreach (Actor a in pDungeon.Raiders) a.data.removeFlag(FlagRaider);
                    pDungeon.Raiders.Clear();
                    pDungeon.RaidTarget = null;
                    return;
                }
                WorldTile goal = pDungeon.RaidTarget.getTile(false);
                if (goal == null) return;
                foreach (Actor a in pDungeon.Raiders)
                {
                    if (a.current_tile == null || a.has_attack_target || a.isFighting()) continue;
                    WorldTile spot = Mfe.Tile(goal.x + Mfe.Rand(-4, 5), goal.y + Mfe.Rand(-4, 5)) ?? goal;
                    if (spot.isSameIsland(a.current_tile) && Mfe.Distance(a.current_tile, goal) > 3f) a.goTo(spot);
                }
                return;
            }
            if (pNow < pDungeon.NextRaid) return;
            pDungeon.NextRaid = pNow + Mfe.SecondsPerYear * Mfe.Rand(4, 7) / Math.Max(0.25f, MfeConfig.MonsterDifficulty);
            City target = null;
            float best = 130f;
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c)) continue;
                WorldTile ct = c.getTile(false);
                if (ct == null || !ct.isSameIsland(pDungeon.Lair)) continue;
                float dist = Mfe.Distance(ct, pDungeon.Lair);
                if (dist < best) { best = dist; target = c; }
            }
            if (target == null) return;
            pDungeon.Minions.RemoveAll(m => !Mfe.IsAlive(m));
            int band = 2 + pDungeon.Level;
            foreach (Actor m in pDungeon.Minions)
            {
                if (pDungeon.Raiders.Count >= band / 2) break;
                pDungeon.Raiders.Add(m);
            }
            for (int i = pDungeon.Raiders.Count; i < band; i++)
            {
                Actor fresh = SpawnMinion(pDungeon);
                if (fresh == null) break;
                pDungeon.Raiders.Add(fresh);
            }
            const bool bossLeads = false;   // the boss stays at its lair: its war bands go without it
            foreach (Actor a in pDungeon.Raiders) a.data.addFlag(FlagRaider);
            pDungeon.RaidTarget = target;
            pDungeon.RaidEnds = pNow + Mfe.SecondsPerYear * 2f;
            pDungeon.Level = Math.Min(6, pDungeon.Level + 1);
            Raids++;
            Chronicle.Add("A war band of " + pDungeon.Raiders.Count + " from the " + pDungeon.Name + (bossLeads ? ", led by " + Mfe.Name(pDungeon.Boss) + "," : "")
                          + " is marching on " + Mfe.Name(target) + "!");
        }

        public static bool IsRaider(Actor pActor) { return pActor != null && pActor.data != null && pActor.data.hasFlag(FlagRaider); }

        private static void Return(Actor pActor, WorldTile pLair, float pRadius)
        {
            if (!Mfe.IsAlive(pActor) || pActor.current_tile == null || pLair == null) return;
            if (pActor.has_attack_target || pActor.isFighting()) return;
            if (Mfe.Distance(pActor.current_tile, pLair) <= pRadius) return;
            WorldTile spot = Mfe.Tile(pLair.x + Mfe.Rand(-3, 4), pLair.y + Mfe.Rand(-3, 4)) ?? pLair;
            if (spot.isSameIsland(pActor.current_tile)) pActor.goTo(spot);
        }

        private static void Respawn(Dungeon pDungeon, double pNow)
        {
            pDungeon.NextRespawn = pNow + Mfe.SecondsPerYear * 2f;
            int wanted = MinionCount(pDungeon.Level);
            for (int i = pDungeon.Minions.Count; i < wanted; i++)
            {
                Actor minion = SpawnMinion(pDungeon);
                if (minion == null) break;
            }
        }

        private static int MinionCount(int pLevel)
        {
            return Math.Max(1, (int)Math.Round((2 + pLevel * 1.5f) * MfeConfig.MonsterDifficulty));
        }

        /// <summary>
        /// The Monster Difficulty setting scales the creatures of a lair: health by the full factor, damage and armour
        /// by a gentler curve (so 300% is hard, not instantly lethal). Applied when a creature is spawned or respawned.
        /// </summary>
        private static void ApplyDifficulty(Actor pActor)
        {
            if (pActor == null || pActor.stats == null) return;
            float diff = Mfe.Clamp(MfeConfig.MonsterDifficulty, 0.25f, 3f);
            if (diff < 0.99f || diff > 1.01f)
            {
                float combat = 0.75f + 0.25f * diff;
                if (pActor.stats.hasStat("health")) pActor.stats["health"] = pActor.stats["health"] * diff;
                if (pActor.stats.hasStat("damage")) pActor.stats["damage"] = pActor.stats["damage"] * combat;
                if (pActor.stats.hasStat("armor")) pActor.stats["armor"] = pActor.stats["armor"] * combat;
                pActor.restoreHealthPercent(1f);
            }
        }

        /// <summary>Loot grows with the difficulty setting, so a harder world pays better.</summary>
        private static float LootScale()
        {
            return 0.8f + 0.2f * Mfe.Clamp(MfeConfig.MonsterDifficulty, 0.25f, 3f);
        }

        // ---- spawning ------------------------------------------------------------------------
        /// <summary>Spawn a dungeon close to a tile (used when an explorer discovers one).</summary>
        public static bool TrySpawnNear(WorldTile pTile, string pDiscoverer)
        {
            if (pTile == null || _dungeons.Count >= MfeConfig.DungeonMax) return false;
            return TrySpawn(pTile, pDiscoverer);
        }

        /// <summary>Spawn a dungeon at a random wilderness spot, ignoring the dungeon cap (god power).</summary>
        public static bool SpawnRandom() { return TrySpawn(null, null); }

        /// <summary>Spawn a specific dungeon (or only its boss) at a tile, ignoring caps (spawn menu).</summary>
        public static Dungeon SpawnAt(DungeonDef pDef, WorldTile pTile, int pLevelBonus, bool pBossOnly)
        {
            if (pDef == null || pTile == null || pTile.Type == null || pTile.Type.liquid) return null;
            if (AssetManager.actor_library.get(pDef.Boss) == null) return null;
            Dungeon d = Create(pDef, pTile, pLevelBonus, !pBossOnly);
            if (d == null) return null;
            if (pBossOnly)
            {
                _dungeons.Remove(d);
                d.Boss.data.removeFlag(FlagBoss);
                d.Boss.data.addFlag(FlagMinion);
            }
            return d;
        }

        private static bool TrySpawn(WorldTile pNear, string pDiscoverer)
        {
            // dungeons rise in the wilds, far from the kingdoms: 90 tiles from any town and no kingdom's land within 24
            // tiles; only on a crowded map, 70 and 20, then 55 and 16 (a hero's discovery looks round a wider area)
            for (int attempt = 0; attempt < 150; attempt++)
            {
                int spread = pNear == null ? 0 : 15 + attempt / 2;
                WorldTile tile = pNear != null
                    ? Mfe.Tile(pNear.x + Mfe.Rand(-spread, spread + 1), pNear.y + Mfe.Rand(-spread, spread + 1))
                    : Mfe.RandomTile();
                float fromTowns = attempt < 70 ? 90f : attempt < 115 ? 70f : 55f;
                float fromLand = attempt < 70 ? 24f : attempt < 115 ? 20f : 16f;
                if (!GoodLair(tile, fromTowns, fromLand)) continue;
                DungeonDef def = ChooseType(tile);
                if (def == null) continue;
                Dungeon d = Create(def, tile, 0, true);
                if (d == null) continue;
                string text = pDiscoverer != null
                    ? pDiscoverer + " discovered " + Mfe.A(def.Name) + " ruled by " + Mfe.Name(d.Boss) + "!"
                    : char.ToUpperInvariant(Mfe.A(def.Name)[0]) + Mfe.A(def.Name).Substring(1) + " has appeared in the wilds. " + Mfe.Name(d.Boss) + " gathers minions...";
                Mfe.Notify(text, "#FF7A5A");
                return true;
            }
            return false;
        }

        private static bool GoodLair(WorldTile pTile, float pFromTowns = 90f, float pFromLand = 24f)
        {
            if (pTile == null || pTile.Type == null || !pTile.Type.ground || pTile.Type.block || pTile.Type.liquid) return false;
            if (pTile.zone_city != null || pTile.building != null) return false;
            foreach (City city in World.world.cities.list)
            {
                WorldTile c = Mfe.IsAlive(city) ? city.getTile() : null;
                if (c != null && Mfe.Distance(c, pTile) < pFromTowns) return false;
            }
            for (int i = 0; i < 16; i++)                                   // no kingdom's land close by
            {
                double a = i * Math.PI / 8.0;
                for (int k = 1; k <= 4; k++)
                {
                    float r = pFromLand * k / 4f;
                    WorldTile t = Mfe.Tile(pTile.x + (int)(Math.Cos(a) * r), pTile.y + (int)(Math.Sin(a) * r));
                    if (t != null && t.zone_city != null) return false;
                }
            }
            foreach (Dungeon d in _dungeons)
                if (d.Lair != null && Mfe.Distance(d.Lair, pTile) < 40f) return false;
            return true;
        }

        private static DungeonDef ChooseType(WorldTile pTile)
        {
            string biome = pTile.Type.biome_id ?? string.Empty;
            string id = pTile.Type.id ?? string.Empty;
            bool mountain = id == "hills" || id == "mountains" || id == "snow_hills";
            List<DungeonDef> pool = new List<DungeonDef>();
            List<float> weights = new List<float>();
            float total = 0f;
            foreach (DungeonDef def in DungeonLibrary.All)
            {
                if (AssetManager.actor_library.get(def.Boss) == null) continue;
                if (def.Fiction && !MfeConfig.FictionDungeons) continue;
                float w = def.Weight * 0.3f;
                if (def.Biomes.Contains(biome)) w = def.Weight * 2f;
                if (def.Mountains && mountain) w += def.Weight * 1.5f;
                pool.Add(def);
                weights.Add(w);
                total += w;
            }
            float roll = Mfe.Rand() * total;
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return pool[i];
            }
            return pool.Count > 0 ? pool[0] : null;
        }

        private static Dungeon Create(DungeonDef pDef, WorldTile pTile, int pLevelBonus, bool pLair)
        {
            int level = Mfe.Clamp(pDef.MinLevel + Mfe.Rand(0, 3) + (int)(MfeConfig.MonsterDifficulty - 1f) + pLevelBonus, 1, 9);
            Actor boss = World.world.units.spawnNewUnit(pDef.Boss, pTile, false, false, 0f, null, false, true);
            if (!Mfe.IsAlive(boss)) return null;
            boss.data.addFlag(FlagBoss);
            boss.data.set(KType, pDef.Id);
            boss.data.set(KLevel, level);
            boss.data.set(KX, pTile.x);
            boss.data.set(KY, pTile.y);
            boss.data.name = Mfe.Pick(pDef.BossNames);
            boss.data.custom_name = true;
            boss.addTrait(BossTraitPrefix + (level >= 6 ? 3 : (level >= 3 ? 2 : 1)));
            boss.restoreHealthPercent(1f);
            boss.setStatsDirty();
            ApplyDifficulty(boss);

            Dungeon d = new Dungeon { Def = pDef, Boss = boss, Lair = pTile, Level = level, NextRespawn = Mfe.Now + Mfe.SecondsPerYear * 2f };
            if (pLair) PlaceLandmark(d);
            _dungeons.Add(d);
            if (pLair) for (int i = 0; i < MinionCount(level); i++) SpawnMinion(d);
            return d;
        }

        private static Actor SpawnMinion(Dungeon pDungeon)
        {
            string assetId = Mfe.Pick(pDungeon.Def.Minions);
            if (AssetManager.actor_library.get(assetId) == null) return null;
            WorldTile spot = Mfe.Tile(pDungeon.Lair.x + Mfe.Rand(-3, 4), pDungeon.Lair.y + Mfe.Rand(-3, 4));
            if (spot == null || !spot.isSameIsland(pDungeon.Lair) || spot.Type == null || spot.Type.liquid) spot = pDungeon.Lair;
            Actor minion = World.world.units.spawnNewUnit(assetId, spot, false, false, 0f, null, false, true);
            if (!Mfe.IsAlive(minion)) return null;
            minion.data.addFlag(FlagMinion);
            minion.data.set(KBossOf, pDungeon.Boss.data.id);
            minion.addTrait(MinionTrait);
            Ally(minion, pDungeon.Boss);
            ApplyDifficulty(minion);
            pDungeon.Minions.Add(minion);
            return minion;
        }

        // ---- endings -------------------------------------------------------------------------
        /// <summary>Kill hook: the boss's slayer and nearby adventurers share the treasure.</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (!pDead.data.hasFlag(FlagBoss)) return;
            Dungeon d = null;
            foreach (Dungeon candidate in _dungeons) if (candidate.Boss == pDead) { d = candidate; break; }
            if (d == null) return;
            _dungeons.Remove(d);
            Collapse(d, pKiller);
        }

        /// <summary>The dungeon's lair building, placed by its lair tile (or null where there is no room).</summary>
        private static Building PlaceLandmark(Dungeon d)
        {
            if (d == null || d.Def == null || d.Lair == null || string.IsNullOrEmpty(d.Def.Landmark)) return null;
            BuildingAsset lairAsset = AssetManager.buildings.get(d.Def.Landmark);
            if (lairAsset == null) return null;
            WorldTile spot = Mfe.Tile(d.Lair.x + 2, d.Lair.y + 2) ?? d.Lair;
            Building mark = null;
            foreach (WorldTile t in Spawner.Spiral(spot, 12, 3))
            {
                if (!Spawner.ClearFootprint(lairAsset, t)) continue;
                try { mark = World.world.buildings.addBuilding(lairAsset, t, false, false, BuildPlacingType.New); } catch (Exception) { mark = null; }
                if (mark != null) break;
            }
            if (mark == null) return null;
            d.Landmark = mark;
            if (Mfe.IsAlive(d.Boss)) d.Boss.data.set(KMark, mark.data.id);
            return mark;
        }

        /// <summary>Take a lair down at once (the game's "destroy" left a ruin of it standing for good).</summary>
        private static void TearDown(Building pLair)
        {
            if (pLair == null || pLair.isRemoved()) return;
            try { pLair.removeBuildingFinal(); }
            catch (Exception e) { MfeLog.Throttled("lair remove", e); try { pLair.startRemove(); } catch (Exception) { } }
        }

        /// <summary>
        /// Every half minute: a dungeon that lost track of its lair (after a load) finds it again nearby, and any lair (or
        /// ruin of one) with no living dungeon is taken down, including those left in saved worlds.
        /// </summary>
        private static void SweepLairs()
        {
            List<Building> lairs = new List<Building>();
            foreach (Building b in World.world.buildings.getSimpleList())
                if (b != null && b.asset != null && b.asset.type == "type_mfe_lair" && !b.isRemoved()) lairs.Add(b);
            if (lairs.Count == 0) return;
            HashSet<Building> owned = new HashSet<Building>();
            foreach (Dungeon d in _dungeons) if (d.Landmark != null && !d.Landmark.isRemoved()) owned.Add(d.Landmark);
            foreach (Dungeon d in _dungeons)
            {
                if ((d.Landmark != null && !d.Landmark.isRemoved()) || d.Lair == null || !Mfe.IsAlive(d.Boss)) continue;
                foreach (Building b in lairs)
                {
                    if (owned.Contains(b) || b.isRuin() || b.current_tile == null) continue;
                    if (b.asset.id == d.Def.Landmark && Mfe.Distance(b.current_tile, d.Lair) <= 14f) { d.Landmark = b; owned.Add(b); break; }
                }
            }
            // a lair destroyed while its boss lives is raised again: the dungeon stands until its boss is defeated
            foreach (Dungeon d in _dungeons)
                if (Mfe.IsAlive(d.Boss) && d.Lair != null && (d.Landmark == null || d.Landmark.isRemoved() || !d.Landmark.isAlive() || d.Landmark.isRuin()))
                {
                    Building again = PlaceLandmark(d);
                    if (again != null) { owned.Add(again); MfeLog.Info("dungeons: raised the " + d.Name + "'s lair again (its master still lives)"); }
                }
            int removed = 0;
            foreach (Building b in lairs)
                if (!owned.Contains(b)) { TearDown(b); removed++; }
            if (removed > 0) MfeLog.Info("dungeons: took down " + removed + " lair(s) with no living master");
        }

        private static void Collapse(Dungeon pDungeon, Actor pSlayer)
        {
            TearDown(pDungeon.Landmark);                                           // gone at once, no ruin left standing
            if (pSlayer == null || !Mfe.IsAlive(pSlayer))
            {
                Chronicle.Add("The " + pDungeon.Name + " fell silent: its master is dead");
                return;
            }
            Cleared++;
            MythosRealms.MythosDivineBridge.OnDungeonCleared(pDungeon.Def.Id, pSlayer);
            City city = pSlayer.hasCity() ? pSlayer.city : null;

            // Treasure item: epic+, often a fantasy weapon.
            int rarity = RarityTiers.Roll(1.2f + pDungeon.Level * 0.25f, RarityTiers.Mythic);
            rarity = Math.Max(rarity, pDungeon.Level >= 4 ? RarityTiers.Epic : RarityTiers.Rare);
            EquipmentAsset loot = Mfe.Chance(0.25f + 0.08f * pDungeon.Level) ? SmithingSystem.RandomFantasyWeapon() : null;
            if (loot == null) loot = EquipmentRegistry.Weapon("long_sword", pDungeon.Level >= 4 ? Materials.Adamantine : Materials.Steel);
            Item item = loot != null && pSlayer.hasEquipment() ? Forge.Create(loot, city, null, rarity) : null;
            if (item != null && !Forge.Equip(pSlayer, item) && city != null) city.tryToPutItem(item);

            int gold = (int)((50 + 40 * pDungeon.Level) * LootScale());
            pSlayer.addMoney(gold);
            if (city != null)
                foreach (string good in pDungeon.Def.Treasure)
                    Ledger.Add(city, good, Math.Max(1, (pDungeon.Level + 1) / (Goods.Get(good) != null && Goods.Get(good).Rare ? 2 : 1)));
            if (city != null) GuildSystem.AddXp(city, GuildLibrary.Adventurer, (70f + 25f * pDungeon.Level) * LootScale());

            // Party members nearby share the glory.
            foreach (Actor hero in AdventurerSystem.All)
                if (hero != pSlayer && Mfe.IsAlive(hero) && Mfe.Distance(hero.current_tile, pDungeon.Lair) < 30f)
                    AdventurerSystem.GrantXp(hero, (int)((70 + 25 * pDungeon.Level) * LootScale()), "dungeon");

            string loot2 = item != null ? " and claimed " + item.getName(false) : "";
            Mfe.Notify(Mfe.Name(pSlayer) + " slew " + Mfe.Name(pDungeon.Boss) + " and cleared the " + pDungeon.Name + loot2 + "!", "#FFD24A");
        }

        // ---- save/load -----------------------------------------------------------------------
        /// <summary>Rebuild the registry from unit save data after a world loads (one scan per load).</summary>
        public static void Rebuild()
        {
            _readySince = Mfe.Now;
            _dungeons.Clear();
            Dictionary<long, Dungeon> byBoss = new Dictionary<long, Dungeon>();
            List<Actor> units = World.world.units.getSimpleList();
            foreach (Actor actor in units)
            {
                if (!Mfe.IsAlive(actor) || !actor.data.hasFlag(FlagBoss)) continue;
                string type;
                int level, x, y;
                long mark;
                actor.data.get(KType, out type, null);
                actor.data.get(KLevel, out level, 1);
                actor.data.get(KX, out x, -1);
                actor.data.get(KY, out y, -1);
                actor.data.get(KMark, out mark, -1L);
                DungeonDef def = DungeonLibrary.Get(type);
                WorldTile lair = Mfe.Tile(x, y);
                if (def == null || lair == null) continue;
                Dungeon d = new Dungeon { Def = def, Boss = actor, Lair = lair, Level = level, NextRespawn = Mfe.Now + Mfe.SecondsPerYear };
                if (mark >= 0) d.Landmark = World.world.buildings.get(mark);
                _dungeons.Add(d);
                byBoss[actor.data.id] = d;
            }
            foreach (Actor actor in units)
            {
                if (!Mfe.IsAlive(actor) || !actor.data.hasFlag(FlagMinion)) continue;
                long bossId;
                actor.data.get(KBossOf, out bossId, -1L);
                Dungeon d;
                if (byBoss.TryGetValue(bossId, out d)) d.Minions.Add(actor);
            }
            if (_dungeons.Count > 0) MfeLog.Info("restored " + _dungeons.Count + " dungeons from save");
        }
    }
}
