using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public enum GodRank
    {
        FatherOfGods = 0,
        OuterGod = 1,
        Primordial = 2,
        Sovereign = 3,
        Major = 4,
        Strong = 5,
        Lesser = 6,
        Demigod = 7
    }

    public sealed class GodRankDef
    {
        public GodRank Rank;
        public string Id;
        public string DisplayName;
        public string Title;
        public float Health;
        public float Damage;
        public float DamageMult;
        public int Tier;

        public GodRankDef(GodRank rank, string id, string displayName, string title,
            float health, float damage, float damageMult, int tier)
        {
            Rank = rank;
            Id = id;
            DisplayName = displayName;
            Title = title;
            Health = health;
            Damage = damage;
            DamageMult = damageMult;
            Tier = tier;
        }

        public string TraitId { get { return "divine_rank_" + Id; } }
    }

    public static class GodRanks
    {
        public static readonly List<GodRankDef> All = new List<GodRankDef>
        {
            new GodRankDef(GodRank.FatherOfGods, "father_of_gods", "Father of Gods", "The First and the Pinnacle", 25000f, 300f, 8f, 8),
            new GodRankDef(GodRank.OuterGod, "outer_god", "Outer God", "Beyond the Primordial Veil", 50000f, 500f, 20f, 7),
            new GodRankDef(GodRank.Primordial, "primordial", "Primordial", "Firstborn of Chaos", 15000f, 180f, 4.5f, 6),
            new GodRankDef(GodRank.Sovereign, "sovereign", "Pantheon Sovereign", "King or Queen of a Pantheon", 12000f, 150f, 3.5f, 5),
            new GodRankDef(GodRank.Major, "major", "Major God", "Great Divine Power", 8000f, 100f, 2.5f, 4),
            new GodRankDef(GodRank.Strong, "strong", "Strong God", "Powerful Divine Warrior", 5000f, 70f, 2f, 3),
            new GodRankDef(GodRank.Lesser, "lesser", "Lesser God", "Minor Divine Power", 3500f, 40f, 1.5f, 2),
            new GodRankDef(GodRank.Demigod, "demigod", "Demigod", "Half-God or Spirit", 2500f, 30f, 1.2f, 1)
        };

        public static GodRankDef Get(GodRank rank)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Rank == rank)
                {
                    return All[i];
                }
            }
            return All[All.Count - 1];
        }

        public static GodRankDef Get(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
            return All[All.Count - 1];
        }

        public static List<string> GroupNames()
        {
            List<string> result = new List<string>();
            for (int i = 0; i < All.Count; i++)
            {
                result.Add(All[i].DisplayName);
            }
            return result;
        }
    }
}
