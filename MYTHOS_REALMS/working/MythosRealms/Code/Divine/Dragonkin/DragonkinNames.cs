using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Eleven affinity name pools. Names are consumed in order so a
    /// normal session never repeats a Dragonkin name inside one affinity.</summary>
    public static class DragonkinNames
    {
        public static bool Enabled = true;

        private static readonly Dictionary<string, string[]> Pools = new Dictionary<string, string[]>
        {
            { "fire", new[] { "Ignaroth", "Pyraxis", "Emberclaw", "Cinderwing", "Ashscale", "Vulkarion", "Solfang", "Magmara", "Scorith", "Blazemaw" } },
            { "ice", new[] { "Frostgar", "Glaciera", "Winterclaw", "Rimefang", "Cryostrasz", "Snowscale", "Borealith", "Iceveil", "Shiveron", "Permafrost" } },
            { "lightning", new[] { "Voltaerion", "Stormfang", "Thunderclaw", "Arcscale", "Tempestrix", "Skysunder", "Boltarion", "Galewing", "Electra", "Riftclaw" } },
            { "earth", new[] { "Terrakon", "Stonefang", "Bedrock", "Mossclaw", "Quakestrasz", "Ironhide", "Geomara", "Cragwing", "Dustscale", "Titanmaw" } },
            { "wind", new[] { "Zephyrion", "Galeclaw", "Skyfang", "Wispwing", "Cyclona", "Aetheris", "Breezestrider", "Cloudscale", "Sylphara", "Tempestus" } },
            { "water", new[] { "Tidalon", "Waveclaw", "Coralstrasz", "Deepfang", "Aquara", "Brinewing", "Maelstrom", "Riverclaw", "Seaborn", "Torrentis" } },
            { "shadow", new[] { "Umbrax", "Nightfang", "Duskclaw", "Shadeborn", "Veilstrasz", "Obsidian", "Gloomwing", "Eclipsara", "Hollowfang", "Murkmaw" } },
            { "light", new[] { "Luminara", "Dawnclaw", "Solaris", "Radiantfang", "Halowwing", "Prismara", "Aetherlight", "Glorion", "Sunscale", "Seraphix" } },
            { "poison", new[] { "Venomara", "Toxifang", "Blightclaw", "Acidwing", "Miasmara", "Serpentine", "Corrosia", "Noxious", "Plaguefang", "Venomstrasz" } },
            { "nature", new[] { "Sylvanon", "Thornclaw", "Bloomfang", "Verdantwing", "Rootstrasz", "Mossara", "Petalfang", "Wildgrowth", "Brambleclaw", "Florion" } },
            { "void", new[] { "Nihiloth", "Voidfang", "Entropy", "Abyssal", "Nullstrasz", "Darkstar", "Oblivion", "Riftmaw", "Umbrath", "Cosmara" } }
        };

        private static readonly Dictionary<string, int> Next = new Dictionary<string, int>();
        private static readonly HashSet<string> Used = new HashSet<string>();

        public static void Reset()
        {
            Next.Clear();
            Used.Clear();
        }

        public static string GetUniqueName(string affinity, string rankId, long actorId)
        {
            if (!Enabled)
            {
                return Fallback(affinity, rankId);
            }

            string key = string.IsNullOrEmpty(affinity) ? "void" : affinity.ToLowerInvariant();
            string[] pool;
            if (!Pools.TryGetValue(key, out pool))
            {
                key = "void";
                pool = Pools[key];
            }

            int index;
            Next.TryGetValue(key, out index);
            for (int attempt = 0; attempt < pool.Length; attempt++)
            {
                string candidate = pool[(index + attempt) % pool.Length];
                if (Used.Add(candidate + "#" + key))
                {
                    Next[key] = (index + attempt + 1) % pool.Length;
                    return Compose(candidate, rankId, key);
                }
            }

            // Pool exhausted: cycle with a numeric suffix so names stay readable.
            int cycle = index / pool.Length + 1;
            Next[key] = (index + 1) % pool.Length;
            return Compose(pool[index % pool.Length] + " " + cycle, rankId, key);
        }

        public static string GetUniqueName(string affinity, string rankId)
        {
            return GetUniqueName(affinity, rankId, 0L);
        }

        private static string Compose(string name, string rankId, string affinity)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(affinity);
            string rankName = rank != null ? rank.DisplayName : "Dragonkin";
            string elementName = element != null ? element.DisplayName : "Void";
            return name + " the " + rankName + " " + elementName + " Dragon";
        }

        private static string Fallback(string affinity, string rankId)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(affinity);
            return (rank != null ? rank.DisplayName : "Dragonkin") + " — "
                + (element != null ? element.DisplayName : "Void");
        }
    }
}
