using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Castle sieges. A kingdom at war that holds a Fortress or greater builds siege engines at its castle (more and
    /// bigger ones with a bigger castle): rams batter buildings up close, ballistae shoot bolts, catapults and
    /// trebuchets hurl stones, mangonels throw fire. Each engine belongs to the kingdom, rolls toward the nearest enemy
    /// city on its island and attacks its buildings, the castle first. Engines are slow and fragile up close: towers,
    /// castles and soldiers wreck them. When the war ends (or no target is left) they are dismantled.
    /// </summary>
    public sealed class SiegeSystem : IWorldSystem
    {
        public const string RamId = MonsterLibrary.Prefix + "siege_ram";
        /// <summary>Siege weapons were removed at the user's request: castles build none, they are not in the spawn tabs,
        /// and engines left in saved worlds are dismantled. The assets stay registered so old saves load cleanly.</summary>
        public const bool Removed = true;

        /// <summary>Engine, castle tier needed, attack item (null = the ram's own melee), vanilla template, projectile.</summary>
        private static readonly string[][] Engines =
        {
            new[] { "siege_ram", "2", null, null, null },
            new[] { "ballista", "2", "mfe_siege_bolt", "boat_arrow", "arrow" },
            new[] { "catapult", "3", "mfe_siege_stone", "boat_cannonball", "rock" },
            new[] { "mangonel", "3", "mfe_siege_fire", "boat_cannonball", "firebomb" },
            new[] { "trebuchet", "4", "mfe_siege_great_stone", "boat_cannonball", "rock" },
        };

        public string Id { get { return "sieges"; } }
        public float Interval { get { return 5f; } }
        public bool Enabled { get { return MfeConfig.Castles; } }

        public static int Built { get; private set; }

        private static readonly Dictionary<Actor, City> _rams = new Dictionary<Actor, City>();
        private int _tick;
        private bool _adopted;

        public static bool IsEngine(Actor pActor)
        {
            if (pActor == null || pActor.asset == null) return false;
            MonsterDef def = MonsterLibrary.Get(pActor.asset.id);
            return def != null && def.Siege;
        }

        /// <summary>A siege weapon (ram, ballista, catapult, mangonel, trebuchet), not the trade caravan.</summary>
        public static bool IsWeapon(MonsterDef pDef) { return pDef != null && pDef.Siege && pDef.Kind == "siege"; }

        public static bool IsWeapon(Actor pActor)
        {
            return pActor != null && pActor.asset != null && IsWeapon(MonsterLibrary.Get(pActor.asset.id));
        }

        public static void RegisterContent()
        {
            foreach (string[] e in Engines)
            {
                ActorAsset engine = AssetManager.actor_library.get(MonsterLibrary.Prefix + e[0]);
                if (engine == null) continue;
                engine.can_attack_buildings = true;
                if (e[2] == null) continue;
                EquipmentAsset attack = AttackItem(e[2], e[3], e[4], e[0]);
                if (attack == null) continue;
                engine.default_attack = attack.id;
                engine.only_melee_attack = false;
                engine.use_items = false;
                engine.default_weapons = null;
            }
        }

        /// <summary>A ranged attack for an engine, cloned from the vanilla boat weapons (which fire the same way).</summary>
        private static EquipmentAsset AttackItem(string pId, string pTemplate, string pProjectile, string pEngine)
        {
            EquipmentAsset have = AssetManager.items.get(pId);
            if (have != null) return have;
            EquipmentAsset template = AssetManager.items.get(pTemplate);
            if (template == null || AssetManager.projectiles.get(pProjectile) == null) { MfeLog.Warn("siege attack template missing: " + pTemplate + "/" + pProjectile); return null; }
            EquipmentAsset item = EquipmentRegistry.CloneFrom(template, pId);
            item.projectile = pProjectile;
            item.translation_key = pId;
            item.is_pool_weapon = false;
            item.has_locales = false;
            switch (pEngine)
            {
                case "ballista":
                    item.base_stats["damage"] = 34f; item.base_stats["range"] = 13f; item.base_stats["projectiles"] = 1f;
                    item.base_stats["targets"] = 1f; item.base_stats["accuracy"] = 6f; item.base_stats["attack_speed"] = 0.3f;
                    break;
                case "catapult":
                    item.base_stats["damage"] = 45f; item.base_stats["range"] = 16f; item.base_stats["area_of_effect"] = 2f;
                    break;
                case "mangonel":
                    item.base_stats["damage"] = 30f; item.base_stats["range"] = 14f; item.base_stats["area_of_effect"] = 3f;
                    break;
                case "trebuchet":
                    item.base_stats["damage"] = 80f; item.base_stats["range"] = 22f; item.base_stats["area_of_effect"] = 3f;
                    item.base_stats["attack_speed"] = -0.5f;
                    break;
            }
            AssetManager.items.add(item);
            return item;
        }

        public void OnWorldReset() { _rams.Clear(); _adopted = false; }

        public void Tick()
        {
            if (!Main.ContentReady || AssetManager.actor_library.get(RamId) == null) return;
            _tick++;
            if (Removed) { try { Dismantle(); } catch (Exception e) { MfeLog.Throttled("siege dismantle", e); } return; }
            try { Adopt(); } catch (Exception e) { MfeLog.Throttled("siege adopt", e); }
            try { Steer(); } catch (Exception e) { MfeLog.Throttled("siege steer", e); }
            if (_tick % 3 == 0) { try { Build(); } catch (Exception e) { MfeLog.Throttled("siege build", e); } }
        }

        /// <summary>Removes every siege engine on the map (once after a world loads, then every half minute).</summary>
        private void Dismantle()
        {
            if (_adopted && _tick % 6 != 0) return;
            _adopted = true;
            _rams.Clear();
            if (World.world.units == null) return;
            List<Actor> engines = new List<Actor>();
            foreach (Actor a in World.world.units.getSimpleList())
                if (Mfe.IsAlive(a) && IsWeapon(a)) engines.Add(a);
            foreach (Actor a in engines) a.die(true, AttackType.Other, false, false);
        }

        /// <summary>
        /// The registry lives in memory only, so after a save is loaded it is empty and a kingdom would rebuild
        /// engines it already has (and never steer the old ones). Adopt the engines already on the map once.
        /// </summary>
        private void Adopt()
        {
            if (_adopted) return;
            _adopted = true;
            if (World.world.units == null) return;
            foreach (Actor a in World.world.units.getSimpleList())
            {
                if (!Mfe.IsAlive(a) || _rams.ContainsKey(a) || !IsEngine(a)) continue;
                if (a.kingdom == null || !a.kingdom.isCiv() || a.current_tile == null) continue;
                City target = Target(a.kingdom, a.current_tile);
                if (target != null) _rams[a] = target;
            }
        }

        private static void Build()
        {
            if (!MfeConfig.SiegeEngines) return;
            foreach (Kingdom k in World.world.kingdoms.list)
            {
                if (!Mfe.IsAlive(k) || !k.hasCapital() || !k.hasEnemies()) continue;
                int tier = CastleSystem.KingdomTier(k);
                if (tier < 2) continue;
                int have = 0;
                foreach (Actor r in _rams.Keys) if (Mfe.IsAlive(r) && r.kingdom == k) have++;
                if (have >= tier || !Mfe.Chance(0.3f * MfeConfig.CastleSpeed)) continue;
                Building castle = k.capital.getBuildingOfType(CastleLibrary.Type, false, false, false, null);
                WorldTile at = castle != null ? (castle.door_tile ?? castle.current_tile) : k.capital.getTile(false);
                if (at == null) continue;
                City target = Target(k, at);
                if (target == null) continue;
                string engineId = Pick(tier);
                Actor ram = World.world.units.spawnNewUnit(engineId, at, false, true, 0f, null, false, true);
                if (!Mfe.IsAlive(ram)) continue;
                ram.setKingdom(k);
                _rams[ram] = target;
                Built++;
                MonsterDef def = MonsterLibrary.Get(engineId);
                Chronicle.Add(Mfe.Name(k) + " rolled a " + (def != null ? def.Name.ToLower() : "siege engine") + " out of its castle toward " + Mfe.Name(target));
            }
        }

        /// <summary>A random engine the castle can build (bigger castles unlock heavier engines).</summary>
        private static string Pick(int pTier)
        {
            List<string> options = new List<string>();
            foreach (string[] e in Engines)
            {
                string id = MonsterLibrary.Prefix + e[0];
                if (int.Parse(e[1]) <= pTier && AssetManager.actor_library.get(id) != null) options.Add(id);
            }
            return options.Count > 0 ? options[UnityEngine.Random.Range(0, options.Count)] : RamId;
        }

        private static City Target(Kingdom pKingdom, WorldTile pFrom)
        {
            City best = null;
            float bestDist = 220f;
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c) || c.kingdom == null || !pKingdom.isEnemy(c.kingdom)) continue;
                WorldTile t = c.getTile(false);
                if (t == null || !t.isSameIsland(pFrom)) continue;
                float d = Mfe.Distance(t, pFrom);
                if (d < bestDist) { best = c; bestDist = d; }
            }
            return best;
        }

        private static void Steer()
        {
            List<Actor> done = new List<Actor>();
            foreach (KeyValuePair<Actor, City> kv in new List<KeyValuePair<Actor, City>>(_rams))
            {
                Actor ram = kv.Key;
                City target = kv.Value;
                if (!Mfe.IsAlive(ram)) { done.Add(ram); continue; }
                if (ram.kingdom == null || !Mfe.IsAlive(target) || target.kingdom == null || !ram.kingdom.isEnemy(target.kingdom))
                {
                    target = ram.kingdom != null && ram.current_tile != null ? Target(ram.kingdom, ram.current_tile) : null;
                    if (target == null)
                    {
                        done.Add(ram);
                        ram.die(true, AttackType.Other, false, false);   // war over: dismantled
                        continue;
                    }
                    _rams[ram] = target;
                }
                WorldTile goal = target.getTile(false);
                if (goal == null || ram.current_tile == null) continue;
                if (Mfe.Distance(ram.current_tile, goal) <= 16f)
                {
                    Building wall = Nearest(target, ram.current_tile);
                    if (wall != null && ram.attack_target != wall) ram.startFightingWith(wall);
                    if (wall != null) continue;
                }
                if (!ram.isFighting() && !ram.is_moving) ram.goTo(goal);
            }
            foreach (Actor r in done) _rams.Remove(r);
        }

        /// <summary>The castle of the city if it stands, else its nearest building.</summary>
        private static Building Nearest(City pCity, WorldTile pFrom)
        {
            Building castle = pCity.getBuildingOfType(CastleLibrary.Type, false, false, false, null);
            if (castle != null && castle.isAlive() && castle.current_tile != null && Mfe.Distance(castle.current_tile, pFrom) <= 25f) return castle;
            Building best = null;
            float bestDist = 18f;
            foreach (Building b in pCity.buildings)
            {
                if (b == null || !b.isAlive() || b.isRuin() || b.current_tile == null) continue;
                float d = Mfe.Distance(b.current_tile, pFrom);
                if (d < bestDist) { best = b; bestDist = d; }
            }
            return best;
        }
    }
}
