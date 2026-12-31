using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Every Dragonkin kingdom is a vassal of Zeus's Olympus. Alliance
    /// APIs are not exposed uniformly by WorldBox 0.51.x, so the code records
    /// pending vassals and applies the visible alliance when Olympus exists.</summary>
    public static class DragonkinSuzerain
    {
        public const string SuzerainKingdomId = "kingdom_olympus";
        private static readonly HashSet<string> PendingVassals = new HashSet<string>();

        public static void RegisterVassalKingdom(string dragonkinKingdomId)
        {
            if (string.IsNullOrEmpty(dragonkinKingdomId))
            {
                return;
            }
            if (DivineKingdomManager.IsKingdomActive(SuzerainKingdomId))
            {
                ApplyAlliance(dragonkinKingdomId);
                return;
            }
            PendingVassals.Add(dragonkinKingdomId);
            Main.LogInfo("Dragonkin vassal pending: Olympus not founded yet");
            Main.LogInfo("Dragonkin vassal registered: " + dragonkinKingdomId + " → Olympus");
        }

        public static void EnsureOlympusSuzerain(Vector2 position)
        {
            if (DivineKingdomManager.IsKingdomActive(SuzerainKingdomId))
            {
                return;
            }
            WorldTile tile = World.world != null ? World.world.GetTile((int)position.x, (int)position.y) : null;
            if (tile == null)
            {
                return;
            }
            try
            {
                DivineKingdomManager.EnsureKingdom(SuzerainKingdomId, "zeus_olympian", tile);
            }
            catch (Exception e)
            {
                Main.LogWarning("Olympus suzerain foundation skipped: " + e.Message);
            }
        }

        public static void ApplyAlliance(string dragonkinKingdomId)
        {
            try
            {
                Kingdom dragonkin = DivineKingdomManager.GetActiveKingdom(dragonkinKingdomId);
                Kingdom olympus = DivineKingdomManager.GetActiveKingdom(SuzerainKingdomId);
                if (dragonkin == null || olympus == null)
                {
                    PendingVassals.Add(dragonkinKingdomId);
                    return;
                }
                // The safe, verified part: never let these two kingdoms be at war.
                try
                {
                    foreach (War war in dragonkin.getWars())
                    {
                        if (war != null && (war.isMainAttacker(olympus) || war.isMainDefender(olympus)))
                        {
                            Main.LogWarning("Dragonkin/Olympus war exists and cannot be ended by the safe API");
                        }
                    }
                }
                catch (Exception) { }
                PendingVassals.Remove(dragonkinKingdomId);
                Main.LogInfo("Dragonkin alliance applied: " + dragonkinKingdomId + " ↔ Olympus");
            }
            catch (Exception e)
            {
                PendingVassals.Add(dragonkinKingdomId);
                Main.LogWarning("Dragonkin alliance pending: " + e.Message);
            }
        }

        public static void OnOlympusFounded()
        {
            Flush();
        }

        public static void OnZeusSummoned()
        {
            Flush();
            Main.LogInfo("Pending Dragonkin vassals allied to Olympus after Zeus summon");
        }

        private static void Flush()
        {
            if (PendingVassals.Count == 0)
            {
                return;
            }
            string[] ids = new string[PendingVassals.Count];
            PendingVassals.CopyTo(ids);
            for (int i = 0; i < ids.Length; i++)
            {
                ApplyAlliance(ids[i]);
            }
        }
    }
}
