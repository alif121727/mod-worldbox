using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Mythic creatures appear in the wilds that suit them, far from cities, a few at a time:
    ///   griffins in hills and rocky highlands, pegasi on grass and flower meadows, ents in old forests,
    ///   wyverns in swamps and jungles, and (rarely) a phoenix over deserts and burning lands.
    /// They are wild beasts (pegasi are peaceful), and the mightiest are worthy foes for epic quests.
    /// </summary>
    public sealed class WildlifeSystem : IWorldSystem
    {
        private sealed class Kind
        {
            public string Key, Name;
            public string[] Biomes;
            public int Cap, Group;
            public float Chance;
        }

        private static readonly Kind[] Kinds =
        {
            new Kind { Key = "griffin", Name = "Griffins", Biomes = new[] { "biome_hill", "biome_rocklands", "biome_savanna" }, Cap = 3, Group = 2, Chance = 1f },
            new Kind { Key = "pegasus", Name = "Pegasi", Biomes = new[] { "biome_grass", "biome_clover", "biome_flower", "biome_birch" }, Cap = 3, Group = 2, Chance = 1f },
            new Kind { Key = "ent", Name = "Ents", Biomes = new[] { "biome_maple", "biome_birch", "biome_jungle", "biome_enchanted" }, Cap = 3, Group = 1, Chance = 0.8f },
            new Kind { Key = "wyvern", Name = "A wyvern", Biomes = new[] { "biome_swamp", "biome_jungle", "biome_corrupted", "biome_rocklands" }, Cap = 2, Group = 1, Chance = 0.6f },
            new Kind { Key = "phoenix", Name = "A phoenix", Biomes = new[] { "biome_desert", "biome_sand", "biome_savanna", "biome_infernal" }, Cap = 1, Group = 1, Chance = 0.25f },
        };

        public string Id { get { return "mythic_creatures"; } }
        public float Interval { get { return 25f; } }
        public bool Enabled { get { return MfeConfig.MythicCreatures; } }

        public void OnWorldReset() { }

        public void Tick()
        {
            if (!Main.ContentReady || !Mfe.Chance(0.3f)) return;
            try { Appear(Kinds[Mfe.Rand(0, Kinds.Length)]); }
            catch (Exception e) { MfeLog.Throttled("mythic creatures", e); }
        }

        private static void Appear(Kind pKind)
        {
            if (!Mfe.Chance(pKind.Chance) || WorldUnits.OfMonster(pKind.Key).Count >= pKind.Cap) return;
            HashSet<string> biomes = new HashSet<string>(pKind.Biomes);
            WorldTile spot = WorldUnits.FindTile(t => !t.Type.liquid && biomes.Contains(t.Type.biome_id ?? "") && (t.zone == null || t.zone.city == null), 120);
            if (spot == null) return;
            int made = 0;
            for (int i = 0; i < pKind.Group; i++)
            {
                WorldTile t = Mfe.Tile(spot.x + Mfe.Rand(-2, 3), spot.y + Mfe.Rand(-2, 3));
                if (t == null || t.Type == null || t.Type.liquid) t = spot;
                if (WorldUnits.Spawn(pKind.Key, t) != null) made++;
            }
            if (made > 0) Chronicle.Add(pKind.Name + (made > 1 || pKind.Name.EndsWith("s") ? " have" : " has") + " appeared in the wilds");
        }
    }
}
