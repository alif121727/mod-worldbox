using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public sealed class BroodDef
    {
        public string Id;
        public string Affinity;
        public string Role;
        public string DisplayName;
        public float Health;
        public float Damage;
        public float DamageMult;
        public float Scale;

        public BroodDef(string id, string affinity, string role, string displayName,
            float health, float damage, float damageMult, float scale)
        {
            Id = id;
            Affinity = affinity;
            Role = role;
            DisplayName = displayName;
            Health = health;
            Damage = damage;
            DamageMult = damageMult;
            Scale = scale;
        }

        public string TraitId { get { return "dragonkin_brood_" + Id; } }
        public string PowerId { get { return "summon_brood_" + Id; } }
    }

    public static class Broods
    {
        public static readonly List<BroodDef> All = new List<BroodDef>();

        static Broods()
        {
            for (int i = 0; i < DragonkinElements.All.Count; i++)
            {
                DragonkinElementDef element = DragonkinElements.All[i];
                All.Add(new BroodDef(element.Id + "_warrior", element.Id, "warrior",
                    element.DisplayName + " Brood Warrior", 5000f, 80f, 2.2f, 1.3f));
                All.Add(new BroodDef(element.Id + "_mother", element.Id, "mother",
                    element.DisplayName + " Broodmother", 7000f, 70f, 2.0f, 1.7f));
            }
            All.Add(new BroodDef("brood_superior", "void", "superior",
                "Tiamat Superior Brood", 15000f, 160f, 4.0f, 2.4f));
            All.Add(new BroodDef("brood_matriarch", "void", "matriarch",
                "Tiamat Brood Matriarch", 26000f, 240f, 5.0f, 3.2f));
        }

        public static BroodDef Get(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
            return null;
        }
    }
}
