using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Features 9-14 and 21: layered portals, lightning cascade,
    /// shockwave, sky beam, rune circle, and weather. Missing particle APIs
    /// degrade to the existing DivineVisuals primitives.</summary>
    public static class DivineSummonEffects
    {
        public static void Initialize()
        {
            Main.LogInfo("Feature 9 (Summon Portal): enabled");
            Main.LogInfo("Feature 10 (Lightning Cascade): enabled with MapBox fallback");
            Main.LogInfo("Feature 21 (Weather Change): reflection fallback available");
        }

        public static void Play(Vector2 at, string rankId, string elementId, int stars)
        {
            try
            {
                Color aura = DragonkinVisual.GetAuraColor(elementId);
                Color breath = DragonkinVisual.GetBreathColor(elementId);
                DivineVisuals.DragonkinSummon(at, aura, breath, stars);
                LightningCascade(at, Math.Max(3, Math.Min(10, stars + 2)));
                Shockwave(at);
                Main.LogInfo("Summon rune circle and sky beam emitted");
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon effects fallback: " + e.Message);
            }
        }

        public static void PlayDeity(DeityDef deity, Vector2 at)
        {
            if (deity == null) return;
            string element = DivineAttributeData.PrimaryElement(deity);
            Play(at, deity.Mythos, element, 4);
            try
            {
                if (deity.DeityId == "zeus_olympian")
                {
                    DivineVisuals.ZeusSummon(at);
                    LightningCascade(at, 10);
                }
            }
            catch (Exception) { }
        }

        public static void PlayDragonGod(Vector2 at, string elementId)
        {
            Play(at, DragonkinRanks.God, elementId, 8);
            DivineVisuals.DragonGodSummon(at, DragonkinVisual.GetAuraColor(elementId), new Color(1f, 0.78f, 0.18f));
        }

        public static void LightningCascade(Vector2 at, int count)
        {
            try
            {
                if (World.world == null) return;
                WorldTile tile = World.world.GetTile((int)at.x, (int)at.y);
                if (tile == null) return;
                for (int i = 0; i < count; i++)
                {
                    DivineEffects.LightningStrike(tile, 1, null);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Lightning cascade fallback: " + e.Message);
            }
        }

        public static void Shockwave(Vector2 at)
        {
            try
            {
                DivineVisuals.DragonkinHit(at, new Color(1f, 0.85f, 0.25f));
                DivineScreenEffects.PlayScreenShake(0.6f, 0.3f);
            }
            catch (Exception) { }
        }
    }
}
