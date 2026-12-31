using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public sealed class DragonkinElementDef
    {
        public string Id;
        public string DisplayName;
        public string AuraHex;
        public string BreathHex;
        public string IconHex;
        public string Feature;
        public DivineAttackEffect AttackEffect;
        public string StatusId;
        public string ProjectileId;

        public DragonkinElementDef(string id, string displayName, string auraHex, string breathHex,
            string iconHex, string feature, DivineAttackEffect attackEffect, string statusId, string projectileId)
        {
            Id = id;
            DisplayName = displayName;
            AuraHex = auraHex;
            BreathHex = breathHex;
            IconHex = iconHex;
            Feature = feature;
            AttackEffect = attackEffect;
            StatusId = statusId;
            ProjectileId = projectileId;
        }

        public Color AuraColor()
        {
            return Hex(AuraHex);
        }

        public Color BreathColor()
        {
            return Hex(BreathHex);
        }

        public Color IconColor()
        {
            return Hex(IconHex);
        }

        private static Color Hex(string value)
        {
            Color result;
            return ColorUtility.TryParseHtmlString(value, out result) ? result : Color.white;
        }
    }

    public static class DragonkinElements
    {
        public static readonly List<DragonkinElementDef> All = new List<DragonkinElementDef>
        {
            new DragonkinElementDef("fire", "Fire", "#FFD700", "#FF6B00", "#C41E3A", "mane api, sisik bara, retakan magma", DivineAttackEffect.AreaBlast, "burning", "fireball"),
            new DragonkinElementDef("ice", "Ice", "#2E5C8A", "#F0F8FF", "#A8D8EA", "tanduk kristal es, kabut beku", DivineAttackEffect.Status, "slow", "arrow"),
            new DragonkinElementDef("lightning", "Lightning", "#7B2FBE", "#FFD700", "#4169E1", "busur listrik, sayap awan badai", DivineAttackEffect.Lightning, "", "arrow"),
            new DragonkinElementDef("earth", "Earth", "#808080", "#8B4513", "#4A5D23", "pelat batu, punggung berlumut", DivineAttackEffect.AreaBlast, "slow", "bone"),
            new DragonkinElementDef("wind", "Wind", "#87CEEB", "#F5F5F5", "#98FB98", "sayap tembus pandang, bulu melayang", DivineAttackEffect.Status, "slow", "arrow"),
            new DragonkinElementDef("water", "Water", "#7FFFD4", "#0077BE", "#40E0D0", "sirip ekor, celah insang, sisik tembus", DivineAttackEffect.Status, "slow", "water_ball"),
            new DragonkinElementDef("shadow", "Shadow", "#555555", "#0D0D0D", "#2D1B4E", "tubuh asap, mata ungu menyala", DivineAttackEffect.SoulDrain, "fear", "bone"),
            new DragonkinElementDef("light", "Light", "#FFFACD", "#FFFFFF", "#FFD700", "halo, mane bercahaya, sayap cahaya", DivineAttackEffect.Status, "burning", "green_orb"),
            new DragonkinElementDef("poison", "Poison", "#ADFF2F", "#39FF14", "#8B008B", "pustula toksik, asam menetes", DivineAttackEffect.PoisonMist, "poisoned", "green_orb"),
            new DragonkinElementDef("nature", "Nature", "#A0522D", "#228B22", "#FFD700", "mahkota bunga, sulur, daun di tubuh", DivineAttackEffect.Status, "slow", "green_orb"),
            new DragonkinElementDef("void", "Void / Black", "#5B2C83", "#120018", "#0A0A0A", "hitam pekat, retakan kehampaan, mata bintang, aura kosmik", DivineAttackEffect.DarkCorruption, "fear", "madness_ball")
        };

        public static DragonkinElementDef Get(string id)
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

        public static List<string> Ids()
        {
            List<string> result = new List<string>();
            for (int i = 0; i < All.Count; i++)
            {
                result.Add(All[i].Id);
            }
            return result;
        }
    }
}
