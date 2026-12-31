using System;

namespace MedievalFantasy
{
    /// <summary>
    /// City progression: Village → Town → City → Large City → Capital → Grand Capital.
    /// The tier is derived from real city state (population, buildings, guilds, capital status) and
    /// stored on the city so other systems can read it cheaply. Development "points" accumulate over time
    /// (scaled by the City Development Speed setting), so a city needs to sustain its size for a while
    /// before it is promoted: tiers feel earned instead of flickering with population.
    /// </summary>
    public static class CityTiers
    {
        public const int Village = 0;
        public const int Town = 1;
        public const int City = 2;
        public const int LargeCity = 3;
        public const int Capital = 4;
        public const int GrandCapital = 5;

        public const string KeyTier = "mfe_tier";
        public const string KeyProgress = "mfe_tier_progress";

        public static readonly string[] Names = { "Village", "Town", "City", "Large City", "Capital", "Grand Capital" };

        /// <summary>Population needed for each tier.</summary>
        public static readonly int[] PopulationNeeded = { 0, 18, 40, 70, 55, 110 };
        /// <summary>Development points needed to be promoted INTO each tier.</summary>
        public static readonly int[] ProgressNeeded = { 0, 20, 60, 120, 140, 260 };

        public static int Of(global::City pCity)
        {
            if (!MfeConfig.CityTiers || !Mfe.IsAlive(pCity)) return Town; // neutral defaults when disabled
            int tier;
            pCity.data.get(KeyTier, out tier, 0);
            return Mfe.Clamp(tier, Village, GrandCapital);
        }

        public static string NameOf(global::City pCity)
        {
            return Names[Of(pCity)];
        }

        /// <summary>The highest tier this city currently qualifies for (ignoring accumulated progress).</summary>
        public static int Eligible(global::City pCity)
        {
            int pop = pCity.getPopulationPeople();
            bool capital = pCity.isCapitalCity();
            int strongGuilds = GuildSystem.CountGuilds(pCity, 3);
            int buildings = pCity.buildings != null ? pCity.buildings.Count : 0;

            int tier = Village;
            if (pop >= PopulationNeeded[Town] && buildings >= 8) tier = Town;
            if (pop >= PopulationNeeded[City] && buildings >= 18) tier = City;
            if (pop >= PopulationNeeded[LargeCity] && buildings >= 30) tier = LargeCity;
            if (capital && tier >= City && pop >= PopulationNeeded[Capital]) tier = Capital;
            if (capital && pop >= PopulationNeeded[GrandCapital] && strongGuilds >= 3) tier = GrandCapital;
            return tier;
        }

        /// <summary>Max number of guilds a city of this tier can support.</summary>
        public static int GuildSlots(int pTier)
        {
            switch (pTier)
            {
                case Village: return 2;
                case Town: return 3;
                case City: return 5;
                case LargeCity: return 6;
                case Capital: return 7;
                default: return 10;
            }
        }

        /// <summary>Highest guild level a city of this tier can sustain.</summary>
        public static int MaxGuildLevel(int pTier)
        {
            if (pTier <= Village) return 1;
            if (pTier == Town) return 2;
            if (pTier == City) return 3;
            return 4;
        }

        /// <summary>Highest equipment material tier (1-4) local smiths can work.</summary>
        public static int MaxMaterialTier(int pTier)
        {
            if (pTier <= Village) return 1;
            if (pTier <= City) return 2;
            if (pTier <= LargeCity) return 3;
            return 4;
        }

        public static int FarmSlots(int pTier)
        {
            return Math.Min(5, 2 + pTier);
        }
    }
}
