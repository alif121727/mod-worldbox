using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public sealed class DragonkinClanDef
    {
        public string Id;
        public string DisplayName;
        public string TraitId;
        public string TintHex;

        public DragonkinClanDef(string id, string displayName, string tintHex)
        {
            Id = id;
            DisplayName = displayName;
            TraitId = "dragonkin_clan_" + id;
            TintHex = tintHex;
        }

        public Color Tint()
        {
            Color result;
            return ColorUtility.TryParseHtmlString(TintHex, out result) ? result : Color.white;
        }
    }

    public static class DragonkinClan
    {
        public static readonly List<DragonkinClanDef> All = new List<DragonkinClanDef>
        {
            new DragonkinClanDef("bloodscale", "Bloodscale", "#8B0000"),
            new DragonkinClanDef("ironscale", "Ironscale", "#4A4A4A"),
            new DragonkinClanDef("stonescale", "Stonescale", "#6B5B3E")
        };

        public static DragonkinClanDef Get(string id)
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

        public static DragonkinClanDef Of(Actor actor)
        {
            if (actor == null)
            {
                return null;
            }
            for (int i = 0; i < All.Count; i++)
            {
                if (actor.hasTrait(All[i].TraitId))
                {
                    return All[i];
                }
            }
            return null;
        }

        public static string IdOf(Actor actor)
        {
            DragonkinClanDef clan = Of(actor);
            return clan != null ? clan.Id : "none";
        }

        public static void Assign(Actor actor)
        {
            if (actor == null || Of(actor) != null)
            {
                return;
            }
            try
            {
                DragonkinClanDef clan = All[Randy.randomInt(0, All.Count)];
                actor.addTrait(clan.TraitId);
                Main.LogInfo("Dragonkin " + actor.getName() + " born into " + clan.DisplayName + " clan.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin clan assignment skipped: " + e.Message);
            }
        }
    }
}
