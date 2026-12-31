using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public static class DivineAvatar
    {
        private static readonly Dictionary<string, float> Returning = new Dictionary<string, float>();

        public static void Reset()
        {
            Returning.Clear();
        }

        public static void Initialize()
        {
            Main.LogInfo("DivineAvatar initialized.");
        }

        public static Actor SendAvatar(string deityId, WorldTile tile)
        {
            DeityDef def = DivineData.Get(deityId);
            if (def == null || tile == null) return null;
            try
            {
                string species = DivineForms.SpeciesFor(def);
                Actor avatar = World.world.units.spawnNewUnit(species, tile, true, true, 6f, null, true, true);
                if (avatar == null && species != def.SpeciesId)
                {
                    avatar = World.world.units.spawnNewUnit(def.SpeciesId, tile, true, true, 6f, null, true, true);
                }
                if (avatar == null && def.SpeciesId != "human")
                {
                    avatar = World.world.units.spawnNewUnit("human", tile, true, true, 6f, null, true, true);
                }
                if (avatar == null) return null;
                avatar.addTrait("divine_core");
                avatar.addTrait(def.TraitId);
                DivineLooks.Apply(avatar, def);
                avatar.setName(def.DisplayName + " Avatar", false);
                Main.LogInfo(def.DisplayName + " sent an avatar to the world.");
                return avatar;
            }
            catch (Exception e)
            {
                Main.LogWarning("Avatar spawn skipped: " + e.Message);
                return null;
            }
        }

        public static void Reincarnate(string deityId, WorldTile tile)
        {
            if (tile == null) return;
            Returning[deityId] = Time.unscaledTime + 120f;
            Main.LogInfo(deityId + " has reincarnated as a mortal.");
        }

        public static void Tick(float dt)
        {
            if (Returning.Count == 0) return;
            List<string> ready = null;
            foreach (KeyValuePair<string, float> pair in Returning)
            {
                if (Time.unscaledTime >= pair.Value)
                {
                    if (ready == null) ready = new List<string>();
                    ready.Add(pair.Key);
                }
            }
            if (ready == null) return;
            for (int i = 0; i < ready.Count; i++)
            {
                Returning.Remove(ready[i]);
                Main.LogInfo(ready[i] + " has returned from reincarnation.");
            }
        }
    }
}
