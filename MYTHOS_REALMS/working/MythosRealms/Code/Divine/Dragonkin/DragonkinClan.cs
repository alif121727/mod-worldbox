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

        private static readonly Dictionary<long, string> Assigned = new Dictionary<long, string>();

        public static Dictionary<long, string> GetAllClans()
        {
            return new Dictionary<long, string>(Assigned);
        }

        public static void SetAllClans(Dictionary<long, string> clans)
        {
            Assigned.Clear();
            if (clans == null || World.world == null) return;
            foreach (KeyValuePair<long, string> pair in clans)
            {
                DragonkinClanDef clan = Get(pair.Value);
                if (clan == null) continue;
                Assigned[pair.Key] = clan.Id;
                Actor actor = World.world.units.get(pair.Key);
                if (actor != null && !actor.hasTrait(clan.TraitId)) actor.addTrait(clan.TraitId);
            }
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
                Assigned[actor.id] = clan.Id;
                Main.LogInfo("Dragonkin " + actor.getName() + " born into " + clan.DisplayName + " clan.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin clan assignment skipped: " + e.Message);
            }
        }
    }
}
