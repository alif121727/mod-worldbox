using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public sealed class DragonkinRankDef
    {
        public string Id;
        public string DisplayName;
        public float Scale;
        public float Health;
        public float Damage;
        public float DamageMult;
        public float Armor;
        public float Speed;
        public float Lifespan;
        public string KingdomId;
        public string KingdomName;
        public int Stars;

        public DragonkinRankDef(string id, string displayName, float scale, float health, float damage,
            float damageMult, float armor, float speed, string kingdomId, string kingdomName, int stars)
        {
            Id = id;
            DisplayName = displayName;
            Scale = scale;
            Health = health;
            Damage = damage;
            DamageMult = damageMult;
            Armor = armor;
            Speed = speed;
            Lifespan = 100000f;
            KingdomId = kingdomId;
            KingdomName = kingdomName;
            Stars = stars;
        }

        public string TraitId(string elementId)
        {
            return "dragonkin_" + Id + "_" + elementId;
        }

        public string PowerId(string elementId)
        {
            return "summon_dragonkin_" + Id + "_" + elementId;
        }
    }

    public static class DragonkinRanks
    {
        public const string God = "dragon_god";
        public const string King = "dragon_king";
        public const string Superior = "dragon_superior";
        public const string Elder = "dragon_elder";
        public const string Adult = "dragon_adult";
        public const string Half = "half_dragon";

        public static readonly List<DragonkinRankDef> All = new List<DragonkinRankDef>
        {
            new DragonkinRankDef(God, "Dragon God", 3.0f, 38000f, 450f, 16.0f, 40f, 5f,
                "kingdom_dragonkin_god", "Dragonkin Divine Empire", 5),
            new DragonkinRankDef(King, "Dragon King", 2.2f, 7000f, 90f, 2.4f, 34f, 4f,
                "kingdom_dragonkin_king", "Dragonkin Kingdom", 4),
            new DragonkinRankDef(Superior, "Dragon Superior", 1.7f, 5500f, 75f, 2.0f, 28f, 3f,
                "kingdom_dragonkin_war", "Dragonkin Warband", 3),
            new DragonkinRankDef(Elder, "Dragon Elder", 1.4f, 4500f, 65f, 1.8f, 24f, 3f,
                "kingdom_dragonkin_sanctuary", "Dragonkin Sanctuary", 2),
            new DragonkinRankDef(Adult, "Dragon Adult", 1.2f, 3500f, 50f, 1.5f, 20f, 3f,
                "kingdom_dragonkin_settlement", "Dragonkin Settlement", 1),
            new DragonkinRankDef(Half, "Half-Dragon", 1.0f, 2000f, 30f, 1.2f, 15f, 2f,
                "kingdom_dragonkin_village", "Half-Dragon Village", 0)
        };

        public static DragonkinRankDef Get(string id)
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

        public static List<string> GroupNames()
        {
            List<string> result = new List<string>();
            for (int i = 0; i < All.Count; i++)
            {
                result.Add(All[i].DisplayName);
            }
            result.Add("Brood");
            result.Add("Dragonkin Powers");
            result.Add("Dragon God Skills");
            return result;
        }
    }
}
