using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// The Hall of Heroes.
    ///   Statues   when a hero of Master rank or above (or an Arena Champion) dies, their home city raises a bronze
    ///             statue in their honour, and their guild gains experience from the legend.
    ///   Retiring  old veterans (Expert rank and up, past 80% of their lifespan) hang up their weapons: they stop
    ///             adventuring and become guild trainers, giving their guild a lump of experience. Their deeds are
    ///             written in the Chronicle.
    ///   Legends   the window "Heroes and Bounties" lists the fallen legends of this session.
    /// </summary>
    public sealed class HallOfHeroes : IWorldSystem
    {
        public const string StatueId = "mfe_hero_statue";
        public const string StatueType = "type_mfe_hero_statue";
        public const string FlagRetired = "mfe_retired";

        public string Id { get { return "hall_of_heroes"; } }
        public float Interval { get { return 20f; } }
        public bool Enabled { get { return MfeConfig.Adventurers; } }

        public static readonly List<string> Legends = new List<string>();
        private static readonly Queue<KeyValuePair<City, string>> _pendingStatues = new Queue<KeyValuePair<City, string>>();

        public static void RegisterContent()
        {
            if (AssetManager.buildings.get(StatueId) != null) return;
            BuildingAsset template = AssetManager.buildings.get("statue") ?? AssetManager.buildings.get("monolith");
            if (template == null) return;
            BuildingAsset statue = FantasyBuildings.CreateAsset(template, StatueId, StatueType, "MedievalFantasy/Buildings/Special/HeroStatue", new ConstructionCost(0, 0, 0, 0), 2f);
            if (statue == null) return;
            statue.housing_slots = 0;
            statue.tower = false;
            Locale.Add("building_" + StatueId, "Hero Statue");
            Locale.Add(StatueId, "Hero Statue");
        }

        public void OnWorldReset() { Legends.Clear(); _pendingStatues.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            while (_pendingStatues.Count > 0)
            {
                KeyValuePair<City, string> s = _pendingStatues.Dequeue();
                try { RaiseStatue(s.Key, s.Value); } catch (Exception e) { MfeLog.Throttled("hero statue", e); }
            }
            foreach (Actor hero in new List<Actor>(AdventurerSystem.All))
            {
                try { MaybeRetire(hero); } catch (Exception e) { MfeLog.Throttled("retirement", e); }
            }
        }

        private static void MaybeRetire(Actor pHero)
        {
            if (!Mfe.IsAlive(pHero) || pHero.data.hasFlag(FlagRetired) || !pHero.hasCity()) return;
            int rank = AdventurerLibrary.RankIndex(AdventurerSystem.Level(pHero));
            if (rank < 3 || pHero.getAgeRatio() < 0.8f || !Mfe.Chance(0.3f)) return;
            pHero.data.addFlag(FlagRetired);
            pHero.data.removeFlag(AdventurerSystem.Flag);
            string guild = HomeGuild(pHero);
            GuildSystem.AddXp(pHero.city, guild, 80f + 30f * rank);
            Chronicle.Add(Mfe.Name(pHero) + " retired from adventuring and now trains the recruits of " + Mfe.Name(pHero.city));
        }

        private static string HomeGuild(Actor pHero)
        {
            string cls;
            pHero.data.get(AdventurerSystem.KeyClass, out cls, null);
            AdventurerClass c = AdventurerLibrary.GetClass(cls);
            return c != null && c.Guild != null ? c.Guild : GuildLibrary.Adventurer;
        }

        /// <summary>Called from the Actor.die postfix.</summary>
        private static void OnDeath(Actor pActor)
        {
            if (pActor == null || pActor.data == null || !Main.ContentReady) return;
            bool hero = AdventurerSystem.IsAdventurer(pActor) || pActor.data.hasFlag(FlagRetired);
            int rank = hero ? AdventurerLibrary.RankIndex(AdventurerSystem.Level(pActor)) : 0;
            bool champion = pActor.hasTrait(TownLifeSystem.ChampionTrait);
            if (!(hero && rank >= 4) && !champion) return;
            City city = pActor.city;
            string title = champion && rank < 4 ? "Arena Champion" : AdventurerLibrary.Ranks[rank].Name;
            string legend = Mfe.Name(pActor) + ", " + title + (city != null ? " of " + Mfe.Name(city) : string.Empty)
                            + " (" + pActor.data.kills + " kills)";
            Legends.Insert(0, legend);
            if (Legends.Count > 40) Legends.RemoveAt(Legends.Count - 1);
            if (Mfe.IsAlive(city))
            {
                GuildSystem.AddXp(city, HomeGuild(pActor), 60f + 40f * rank);
                _pendingStatues.Enqueue(new KeyValuePair<City, string>(city, Mfe.Name(pActor)));
            }
            Chronicle.Add("The legend " + legend + " has fallen. The realm mourns.");
        }

        /// <summary>The tiles round a centre, ring by ring from one distance out to another.</summary>
        private static IEnumerable<WorldTile> Rings(WorldTile pCenter, int pFrom, int pTo)
        {
            for (int ring = pFrom; ring <= pTo; ring++)
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        if (Math.Abs(dx) != ring && Math.Abs(dy) != ring) continue;
                        WorldTile t = Mfe.Tile(pCenter.x + dx, pCenter.y + dy);
                        if (t != null) yield return t;
                    }
        }

        private static void RaiseStatue(City pCity, string pName)
        {
            if (!Mfe.IsAlive(pCity)) return;
            BuildingAsset asset = AssetManager.buildings.get(StatueId);
            WorldTile center = pCity.getTile(false);
            if (asset == null || center == null) return;
            if (pCity.countBuildingsType(StatueType, false) >= 6) return;
            // beyond the town's square (the campfire's plaza stays clear), with room round it like any building
            int from = Math.Max(3, GrandKingdoms.PlazaSystem.Radius(pCity) + 2);
            foreach (WorldTile t in Rings(center, from, from + 8))
            {
                if (t.Type == null || !t.Type.ground || t.Type.liquid || t.zone == null || t.zone.city != pCity) continue;
                if (!Spawner.ClearFootprint(asset, t)) continue;
                try { if (GrandKingdoms.Density.Active && !GrandKingdoms.Density.HasRoom(t, asset)) continue; } catch (Exception) { }
                Building b = World.world.buildings.addBuilding(asset, t, false, false, BuildPlacingType.New);
                if (b == null) continue;
                if (pCity.kingdom != null) b.setKingdom(pCity.kingdom);
                Chronicle.Add(Mfe.Name(pCity) + " raised a statue of " + pName + " in the Hall of Heroes");
                return;
            }
        }

        [HarmonyPatch(typeof(Actor), "die")]
        internal static class DeathPatch
        {
            private static void Prefix(Actor __instance)
            {
                try
                {
                    if (__instance != null && __instance.isAlive()) OnDeath(__instance);
                }
                catch (Exception e) { MfeLog.Throttled("hero death", e); }
            }
        }
    }
}
