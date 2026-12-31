using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    public enum Specialization { None, Plains, Mountain, Forest, Desert, Coastal, Magical }

    /// <summary>
    /// Reads the land around each city and gives it (and its kingdom) a specialization:
    ///   Mountain → mining, smithing, heavy armor        Forest  → hunting, archery, woodworking
    ///   Plains   → farming, cavalry-style warriors       Desert  → trade and caravans
    ///   Coastal  → fishing and sea trade                 Magical → mages, alchemy, magical materials
    /// Sampling is cheap (a few dozen tiles per city) and refreshed every two years.
    /// </summary>
    public sealed class SpecializationSystem : IWorldSystem
    {
        public const string KeyCity = "mfe_spec";
        public const string KeyCoastal = "mfe_coastal";
        public const string KeyKingdom = "mfe_kspec";

        public static readonly string[] Names = { "Unremarkable", "Plains", "Mountain", "Forest", "Desert", "Coastal", "Magical" };
        public static readonly string[] Descriptions =
        {
            "No strong specialty yet.",
            "Rich farmland: big harvests, large cities and strong warrior guilds.",
            "Mines and forges: ore, coal, rare metals and heavy armor.",
            "Deep woods: timber, hunters, archers and ranger guilds.",
            "Sand and caravans: merchants thrive and trade pays more.",
            "Harbors and fisheries: fish, sea trade and sailors.",
            "Ley lines: mana herbs, arcanite, mage guilds and academies."
        };

        public string Id { get { return "specialization"; } }
        public float Interval { get { return 30f; } }
        public bool Enabled { get { return true; } }

        private readonly List<City> _cities = new List<City>();
        private readonly int[] _scores = new int[7];

        public void OnWorldReset() { _cities.Clear(); }

        public static Specialization Of(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return Specialization.None;
            int value;
            pCity.data.get(KeyCity, out value, 0);
            return (Specialization)value;
        }

        public static Specialization Of(Kingdom pKingdom)
        {
            if (!Mfe.IsAlive(pKingdom)) return Specialization.None;
            int value;
            pKingdom.data.get(KeyKingdom, out value, 0);
            return (Specialization)value;
        }

        public static bool IsCoastal(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return false;
            bool coastal;
            pCity.data.get(KeyCoastal, out coastal, false);
            return coastal;
        }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            double now = Mfe.Now;
            foreach (City city in _cities)
            {
                if (!Mfe.IsAlive(city)) continue;
                float next;
                city.data.get("mfe_spec_next", out next, 0f);
                if (now < next && Of(city) != Specialization.None) continue;
                city.data.set("mfe_spec_next", (float)(now + Mfe.SecondsPerYear * 2f));
                Evaluate(city);
            }
            foreach (Kingdom kingdom in World.world.kingdoms.list)
                if (Mfe.IsAlive(kingdom)) EvaluateKingdom(kingdom);
        }

        private void Evaluate(City pCity)
        {
            Array.Clear(_scores, 0, _scores.Length);
            int water = 0, sampled = 0;
            List<TileZone> zones = pCity.zones;
            int zoneCount = zones != null ? zones.Count : 0;
            int zoneSamples = Math.Min(zoneCount, 8);
            for (int z = 0; z < zoneSamples; z++)
            {
                TileZone zone = zones[zoneCount <= 8 ? z : Mfe.Rand(0, zoneCount)];
                if (zone == null) continue;
                for (int t = 0; t < 8; t++)
                {
                    WorldTile tile = zone.tiles[Mfe.Rand(0, zone.tiles.Length)];
                    if (tile == null) continue;
                    sampled++;
                    Score(tile, ref water);
                    // Look one ring further out for the land the city can reach.
                    WorldTile outer = Mfe.Tile(tile.x + Mfe.Rand(-12, 13), tile.y + Mfe.Rand(-12, 13));
                    if (outer != null) Score(outer, ref water);
                }
            }
            if (sampled == 0) return;

            bool coastal = water >= Math.Max(3, sampled / 6);
            pCity.data.set(KeyCoastal, coastal);
            if (coastal) _scores[(int)Specialization.Coastal] += water / 2;

            int best = (int)Specialization.Plains;
            for (int i = 2; i < _scores.Length; i++)
                if (_scores[i] > _scores[best]) best = i;
            // Need a clear signal; otherwise plains.
            if (_scores[best] < sampled / 5) best = (int)Specialization.Plains;
            int old;
            pCity.data.get(KeyCity, out old, 0);
            pCity.data.set(KeyCity, best);
        }

        private void Score(WorldTile pTile, ref int pWater)
        {
            TileTypeBase type = pTile.Type;
            if (type == null) return;
            if (type.liquid || type.ocean) { pWater++; return; }
            string id = type.id ?? string.Empty;
            string biome = type.biome_id ?? string.Empty;

            if (id == "mountains" || id == "summit" || id == "snow_summit") _scores[(int)Specialization.Mountain] += 3;
            else if (id == "hills" || id == "snow_hills") _scores[(int)Specialization.Mountain] += 2;
            if (biome == "biome_hill" || biome == "biome_rocklands") _scores[(int)Specialization.Mountain] += 2;

            if (biome == "biome_desert" || biome == "biome_sand" || biome == "biome_savanna" && id == "sand") _scores[(int)Specialization.Desert] += 3;
            else if (id == "sand") _scores[(int)Specialization.Desert] += 1;

            if (biome == "biome_jungle" || biome == "biome_maple" || biome == "biome_birch") _scores[(int)Specialization.Forest] += 2;
            if (biome == "biome_enchanted" || biome == "biome_crystal" || biome == "biome_celestial" || biome == "biome_singularity"
                || biome == "biome_paradox" || biome == "biome_mushroom" || biome == "biome_flower" || biome == "biome_corrupted")
                _scores[(int)Specialization.Magical] += 3;
            if (biome == "biome_grass" || biome == "biome_savanna" || biome == "biome_clover") _scores[(int)Specialization.Plains] += 1;

            Building building = pTile.building;
            if (building != null && building.asset != null)
            {
                string btype = building.asset.type;
                if (btype == "type_tree") _scores[(int)Specialization.Forest] += 2;
                else if (btype == "type_mineral") _scores[(int)Specialization.Mountain] += 2;
            }
        }

        private static void EvaluateKingdom(Kingdom pKingdom)
        {
            int[] votes = new int[7];
            foreach (City city in pKingdom.getCities())
                votes[(int)Of(city)] += Math.Max(1, city.getPopulationPeople());
            int best = 0;
            for (int i = 1; i < votes.Length; i++)
                if (votes[i] > votes[best]) best = i;
            pKingdom.data.set(KeyKingdom, best);
        }
    }
}
