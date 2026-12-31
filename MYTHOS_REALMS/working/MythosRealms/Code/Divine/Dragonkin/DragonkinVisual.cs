using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Rank x element appearance for the sixty Dragonkin powers. The game does
    /// not expose a safe runtime sprite replacement API for actors, so the
    /// logical appearance is expressed through generated icons, auras, breath
    /// colours, and summon/attack/death effects; the actor keeps a dragon body.
    /// </summary>
    public static class DragonkinVisual
    {
        public static string Describe(string rankId, string elementId)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            if (rank == null || element == null)
            {
                return "Dragonkin";
            }
            return rank.DisplayName + " — " + element.DisplayName
                + ": " + Body(rank) + ", " + element.Feature
                + ", aura " + element.AuraHex + ", nafas " + element.BreathHex + ".";
        }

        private static string Body(DragonkinRankDef rank)
        {
            switch (rank.Id)
            {
                case DragonkinRanks.God:
                    return "naga 6 m, 4 sayap berlapis, 3 tanduk mahkota, halo ilahi, 4 lengan bercakar";
                case DragonkinRanks.King:
                    return "naga 4 m, 2 sayap lebar, 2 tanduk bengkok, jubah sisik kerajaan";
                case DragonkinRanks.Superior:
                    return "naga 3 m, 2 sayap sedang, 2 tanduk lurus, otot dan bekas luka perang";
                case DragonkinRanks.Elder:
                    return "naga 2,5 m, 2 sayap lebar, 2 tanduk melengkung, janggut sisik";
                case DragonkinRanks.Adult:
                    return "naga 2 m, 2 sayap standar, tanduk pendek, ekor standar";
                default:
                    return "humanoid 1,8 m, sisik di lengan dan wajah, tanduk kecil, ekor tipis";
            }
        }

        public static string RankOf(Actor actor)
        {
            if (actor == null) return null;
            for (int i = 0; i < DragonkinRanks.All.Count; i++)
            {
                string rankId = DragonkinRanks.All[i].Id;
                for (int e = 0; e < DragonkinElements.All.Count; e++)
                {
                    if (actor.hasTrait(DragonkinRanks.All[i].TraitId(DragonkinElements.All[e].Id)))
                    {
                        return rankId;
                    }
                }
            }
            return null;
        }

        public static string ElementOf(Actor actor)
        {
            if (actor == null) return null;
            for (int i = 0; i < DragonkinRanks.All.Count; i++)
            {
                for (int e = 0; e < DragonkinElements.All.Count; e++)
                {
                    if (actor.hasTrait(DragonkinRanks.All[i].TraitId(DragonkinElements.All[e].Id)))
                    {
                        return DragonkinElements.All[e].Id;
                    }
                }
            }
            return null;
        }

        public static Color GetAuraColor(string elementId)
        {
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            return element != null ? element.AuraColor() : Color.white;
        }

        public static Color GetBreathColor(string elementId)
        {
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            return element != null ? element.BreathColor() : Color.white;
        }

        /// <summary>32x32 icon: element background, dark rim, and a rank silhouette.</summary>
        public static Sprite CreateButtonIcon(string rankId, string elementId)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            if (rank == null || element == null)
            {
                return null;
            }

            const int size = 32;
            Color background = element.IconColor();
            Color secondary = element.AuraColor();
            Color dark = new Color(0.04f, 0.04f, 0.07f, 1f);
            Color white = new Color(1f, 1f, 1f, 1f);
            Color32[] pixels = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color color = background;
                    if (d > 15.5f)
                    {
                        color = dark;
                    }
                    else if (d > 13.5f)
                    {
                        color = Color.Lerp(background, white, 0.55f);
                    }
                    else if (rank.Stars == 0)
                    {
                        if (d > 7.0f && d < 9.0f)
                        {
                            color = secondary;
                        }
                    }
                    else if (IsStar(x, y, cx, cy, rank.Stars))
                    {
                        color = white;
                    }
                    pixels[y * size + x] = color;
                }
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private static bool IsStar(int x, int y, float cx, float cy, int stars)
        {
            // a compact five-point star; higher ranks get progressively more points
            float angle = Mathf.Atan2(y - cy, x - cx);
            float radius = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            int points = 5;
            float wave = Mathf.Abs(Mathf.Sin(angle * points * (0.5f + stars * 0.05f)));
            float limit = 7.5f * (0.55f + 0.45f * wave);
            return radius < limit;
        }

        public static void ApplySummonVisual(Vector2 position, string rankId, string elementId)
        {
            try
            {
                DivineSummonEffects.Play(position, rankId, elementId, 3);
                DivineVisuals.DragonkinSummon(position, GetAuraColor(elementId), GetBreathColor(elementId),
                    DragonkinRanks.Get(rankId) != null ? DragonkinRanks.Get(rankId).Stars : 0);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin summon visual skipped: " + e.Message);
            }
        }

        public static void ApplyAttackVisual(Actor attacker, Actor target, string elementId)
        {
            try
            {
                if (attacker != null && target != null)
                {
                    if (!target.isAlive()) DragonkinEvolution.OnKill(attacker, target);
                    DivineScreenEffects.AttackTrail(attacker, target, GetAuraColor(elementId));
                    if (target.current_tile != null) DivineScreenEffects.HitSpark(target.current_tile, GetBreathColor(elementId));
                    if (Randy.randomChance(0.1f)) DivineScreenEffects.CriticalHit(target);
                    DivineAudioManager.Attack(elementId);
                }
                Vector2 at = target != null && target.current_tile != null
                    ? new Vector2(target.current_tile.pos.x, target.current_tile.pos.y)
                    : (attacker != null ? new Vector2(attacker.current_position.x, attacker.current_position.y) : Vector2.zero);
                DivineVisuals.DragonkinHit(at, GetBreathColor(elementId));
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin attack visual skipped: " + e.Message);
            }
        }

        public static void ApplyDeathVisual(Actor actor, string rankId, string elementId)
        {
            try
            {
                DivineScreenEffects.DeathEffects(actor, GetAuraColor(elementId));
                DivineAudioManager.Death(rankId);
                Vector2 at = actor != null && actor.current_tile != null
                    ? new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y)
                    : (actor != null ? new Vector2(actor.current_position.x, actor.current_position.y) : Vector2.zero);
                int stars = DragonkinRanks.Get(rankId) != null ? DragonkinRanks.Get(rankId).Stars : 0;
                DivineVisuals.DragonkinDeath(at, GetAuraColor(elementId), GetBreathColor(elementId), stars);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin death visual skipped: " + e.Message);
            }
        }
    }
}
