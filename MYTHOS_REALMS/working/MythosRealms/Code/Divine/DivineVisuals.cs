using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Procedural sprite effects for divine arrivals, wrath, duels and deaths.
    /// Textures are generated at runtime, so the effects need no new game assets.
    /// The layer is capped and every entry point fails safely.
    /// </summary>
    public static class DivineVisuals
    {
        private const int MaxParticles = 360;
        private const string PrimordialTraitId = "sakuga_tier_primordial";
        private static readonly List<Particle> Live = new List<Particle>();
        private static readonly List<Particle> Free = new List<Particle>();
        private static Transform _root;
        private static bool _installed;
        private static Sprite _mote, _ring, _sigil, _beam, _star, _slash;

        public static void Install()
        {
            if (_installed)
            {
                return;
            }
            _installed = true;
            try
            {
                GameObject go = new GameObject("MythosDivineFx");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _root = go.transform;
                go.AddComponent<DivineFxTicker>();
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine visual layer could not start: " + e.Message);
            }
        }

        public static float RankScale(string rankId)
        {
            switch (rankId)
            {
                case "father_of_gods": return 1.65f;
                case "outer_god": return 1.85f;
                case "primordial": return 1.75f;
                case "sovereign": return 1.55f;
                case "major": return 1.40f;
                case "strong": return 1.25f;
                case "lesser": return 1.12f;
                default: return 1f;
            }
        }

        public static void Clear()
        {
            try { DivineOverlay.Clear(); } catch (Exception) { }
            for (int i = 0; i < Live.Count; i++)
            {
                Particle p = Live[i];
                if (p != null && p.Renderer != null)
                {
                    p.Renderer.enabled = false;
                }
            }
            Live.Clear();
            Free.Clear();
        }

        public static void Summon(DeityDef deity, WorldTile tile, Actor actor)
        {
            if (deity == null || tile == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                Vector2 center = ToWorld(tile, actor);
                Color primary = Primary(deity);
                Color accent = Accent(deity);
                Color white = Color.Lerp(primary, Color.white, 0.72f);
                int rank = (int)DivineCombat.RankOf(deity) + 1;

                SpawnRing(center, primary, 2.8f, 1.1f, 1.3f, 0f, -0.06f, "EffectsBack");
                SpawnRing(center, accent, 1.6f, 0.7f, 1.0f, 0.18f, -0.055f, "EffectsBack");
                SpawnSigil(center, white, 2.2f, 1.4f, -0.05f);

                SpawnBeam(center + new Vector2(-0.7f, 0f), white, 0.9f + rank * 0.08f, 1.2f, 0.15f);
                SpawnBeam(center + new Vector2(0.7f, 0f), primary, 0.7f + rank * 0.07f, 1.1f, 0.3f);
                SpawnBeam(center, accent, 1.0f + rank * 0.1f, 1.5f, 0.4f);

                int motes = 18 + rank * 4;
                for (int i = 0; i < motes; i++)
                {
                    float angle = UnityEngine.Random.Range(0f, 360f);
                    float speed = UnityEngine.Random.Range(0.4f, 2.6f);
                    Vector2 offset = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad) * UnityEngine.Random.Range(0.2f, 1.6f),
                        Mathf.Sin(angle * Mathf.Deg2Rad) * UnityEngine.Random.Range(0.2f, 1.6f));
                    Particle p = Spawn(_mote, center + offset, UnityEngine.Random.Range(0.8f, 1.4f), 1.5f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * speed;
                    p.VZ = UnityEngine.Random.Range(0.8f, 2.2f);
                    p.Gravity = UnityEngine.Random.Range(1.2f, 3.4f);
                    p.Spin = UnityEngine.Random.Range(-180f, 180f);
                    p.Color(white, primary, new Color(accent.r, accent.g, accent.b, 0f));
                    p.Delay = UnityEngine.Random.Range(0f, 0.25f);
                }

                for (int i = 0; i < 6 + rank; i++)
                {
                    float angle = 360f * i / (6f + rank);
                    Vector2 offset = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 1.1f;
                    Particle p = Spawn(_star, center + offset, 0.8f, 0.9f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = offset.normalized * 1.9f;
                    p.VZ = 0.2f;
                    p.Spin = 220f;
                    p.Color(white, accent, new Color(primary.r, primary.g, primary.b, 0f));
                }

                if (deity.Alignment == "evil")
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Vector2 offset = new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(-1.5f, 1.5f));
                        Particle p = Spawn(_slash, center + offset, 1.0f, 1.0f, "EffectsTop");
                        if (p == null)
                        {
                            continue;
                        }
                        p.Rot = UnityEngine.Random.Range(0f, 360f);
                        p.Spin = UnityEngine.Random.Range(-250f, 250f);
                        p.Color(accent, new Color(0.1f, 0f, 0.05f, 0f));
                    }
                }
                else if (deity.Alignment == "good")
                {
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 offset = new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-0.6f, 1.7f));
                        Particle p = Spawn(_star, center + offset, 0.65f, 1.4f, "EffectsTop");
                        if (p == null)
                        {
                            continue;
                        }
                        p.VZ = 0.6f;
                        p.Gravity = -0.15f;
                        p.Color(white, new Color(1f, 0.9f, 0.55f, 0f));
                    }
                }
                else
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Vector2 offset = new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(-1.2f, 1.2f));
                        Particle p = Spawn(_ring, center + offset, 1.2f, 1.0f, "EffectsTop");
                        if (p == null)
                        {
                            continue;
                        }
                        p.Vel = new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.8f, 0.8f));
                        p.Color(accent, new Color(primary.r, primary.g, primary.b, 0f));
                    }
                }

                if (IsPrimordial(actor))
                {
                    PrimordialArrival(center, rank);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Summon visuals skipped for " + deity.DeityId + ": " + e.Message);
            }
        }

        public static void Combat(DeityDef deity, WorldTile center, Actor target)
        {
            if (deity == null || center == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                Vector2 at = ToWorld(center, target);
                Color primary = Primary(deity);
                SpawnRing(at, primary, 1.1f, 0.15f, 0.55f, 0f, -0.035f, "EffectsTop");
                for (int i = 0; i < 5; i++)
                {
                    Particle p = Spawn(_star, at + new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-0.4f, 0.4f)), 0.55f, 0.5f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(-0.2f, 1.5f));
                    p.Color(primary, new Color(1f, 1f, 1f, 0f));
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Combat visuals skipped: " + e.Message);
            }
        }

        public static void Wrath(DeityDef deity, WorldTile center, Actor source)
        {
            if (deity == null || center == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                Vector2 at = ToWorld(center, source);
                Color primary = Primary(deity);
                Color accent = Accent(deity);
                int rank = (int)DivineCombat.RankOf(deity) + 1;
                SpawnRing(at, Color.Lerp(primary, Color.white, 0.4f), 2.2f + rank * 0.2f, 0.15f, 1.1f, 0f, -0.05f, "EffectsTop");
                SpawnBeam(at, accent, 1.4f + rank * 0.12f, 1.1f, 0.1f);
                for (int i = 0; i < 20; i++)
                {
                    Particle p = Spawn(_mote, at + new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(-1.2f, 1.2f)), 0.9f, 0.9f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(-0.5f, 2.5f));
                    p.VZ = 1f;
                    p.Gravity = 2f;
                    p.Color(Color.white, primary, new Color(accent.r, accent.g, accent.b, 0f));
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Wrath visuals skipped: " + e.Message);
            }
        }

        public static void Duel(DeityDef deity, Actor actor, WorldTile tile)
        {
            if (deity == null || tile == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                Vector2 at = ToWorld(tile, actor);
                Color primary = Primary(deity);
                Color accent = Accent(deity);
                SpawnSigil(at, Color.Lerp(primary, Color.white, 0.35f), 2.8f, 1.8f, -0.045f);
                SpawnRing(at, accent, 1.2f, 0.6f, 1.1f, 0.1f, -0.04f, "EffectsTop");
                for (int i = 0; i < 14; i++)
                {
                    float angle = 360f * i / 14f;
                    Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    Particle p = Spawn(_slash, at + dir * 1.2f, 0.85f, 0.8f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = dir * 2.4f;
                    p.Rot = angle;
                    p.Color(accent, new Color(primary.r, primary.g, primary.b, 0f));
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Duel visuals skipped: " + e.Message);
            }
        }

        public static void Death(Actor actor, DeityDef deity)
        {
            if (actor == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                WorldTile tile = actor.current_tile;
                Vector2 at = tile != null
                    ? ToWorld(tile, actor)
                    : new Vector2(actor.current_position.x, actor.current_position.y);
                Color primary = deity != null ? Primary(deity) : new Color(1f, 0.82f, 0.3f);
                Color accent = deity != null ? Accent(deity) : new Color(0.5f, 0.7f, 1f);

                EffectsLibrary.spawnAtTile("fx_explosion_huge", tile, 0.6f);
                SpawnRing(at, primary, 2.7f, 0.5f, 1.5f, 0f, -0.055f, "EffectsBack");
                SpawnRing(at, accent, 1.6f, 0.15f, 1.2f, 0.1f, -0.05f, "EffectsTop");
                SpawnBeam(at, Color.Lerp(primary, Color.white, 0.5f), 1.7f, 1.8f, 0.2f);

                for (int i = 0; i < 34; i++)
                {
                    float angle = UnityEngine.Random.Range(0f, 360f);
                    float speed = UnityEngine.Random.Range(0.5f, 3.0f);
                    Particle p = Spawn(_mote, at + new Vector2(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(-0.6f, 0.6f)), UnityEngine.Random.Range(0.7f, 1.4f), 1.7f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * speed;
                    p.VZ = UnityEngine.Random.Range(0.5f, 2.5f);
                    p.Gravity = UnityEngine.Random.Range(1f, 3f);
                    p.Spin = UnityEngine.Random.Range(-200f, 200f);
                    p.Color(Color.white, primary, new Color(accent.r, accent.g, accent.b, 0f));
                }

                if (deity != null && deity.Alignment == "evil")
                {
                    for (int i = 0; i < 12; i++)
                    {
                        Particle p = Spawn(_slash, at + new Vector2(UnityEngine.Random.Range(-1.3f, 1.3f), UnityEngine.Random.Range(-1.3f, 1.3f)), 0.85f, 1.1f, "EffectsTop");
                        if (p == null)
                        {
                            continue;
                        }
                        p.Rot = UnityEngine.Random.Range(0f, 360f);
                        p.Spin = UnityEngine.Random.Range(-180f, 180f);
                        p.Color(accent, new Color(0.1f, 0f, 0.05f, 0f));
                    }
                }

                if (IsPrimordial(actor))
                {
                    PrimordialDeath(at);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Death visuals skipped: " + e.Message);
            }
        }

        private static bool IsPrimordial(Actor actor)
        {
            try
            {
                return actor != null && actor.hasTrait(PrimordialTraitId);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>The full prismatic arrival: seven rings, a void sigil, and a crown of stars.</summary>
        private static void PrimordialArrival(Vector2 at, int rank)
        {
            for (int i = 0; i < 7; i++)
            {
                Color prism = Color.HSVToRGB(i / 7f, 0.75f, 1f);
                float size = 2.0f + i * 0.55f + rank * 0.08f;
                SpawnRing(at, prism, size, size * 1.8f, 1.8f + i * 0.08f, i * 0.12f, -0.065f, "EffectsBack");
            }
            SpawnSigil(at, Color.white, 4.2f, 2.0f, -0.06f);
            for (int i = 0; i < 5; i++)
            {
                float offset = (i - 2) * 0.55f;
                SpawnBeam(at + new Vector2(offset, 0f), Color.HSVToRGB((0.12f + i * 0.17f) % 1f, 0.75f, 1f), 1.5f, 2.0f, i * 0.15f);
            }
            for (int i = 0; i < 28; i++)
            {
                float angle = 360f * i / 28f;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_star, at + dir * UnityEngine.Random.Range(0.6f, 2.0f), UnityEngine.Random.Range(0.5f, 1.0f), 1.8f, "EffectsTop");
                if (p == null)
                {
                    continue;
                }
                p.Vel = dir * UnityEngine.Random.Range(1.2f, 2.8f);
                p.VZ = UnityEngine.Random.Range(0.4f, 1.6f);
                p.Gravity = -0.2f;
                p.Spin = UnityEngine.Random.Range(-220f, 220f);
                p.Color(Color.HSVToRGB((i / 28f), 0.65f, 1f), new Color(0.7f, 0.3f, 1f, 0f));
            }
        }

        private static void PrimordialDeath(Vector2 at)
        {
            for (int i = 0; i < 9; i++)
            {
                Color prism = Color.HSVToRGB(i / 9f, 0.8f, 1f);
                float size = 2.2f + i * 0.65f;
                SpawnRing(at, prism, size, size * 2.0f, 2.0f, i * 0.10f, -0.065f, "EffectsBack");
            }
            for (int i = 0; i < 7; i++)
            {
                float offset = (i - 3) * 0.5f;
                SpawnBeam(at + new Vector2(offset, 0f), Color.HSVToRGB(i / 7f, 0.7f, 1f), 2.0f, 2.4f, i * 0.08f);
            }
            for (int i = 0; i < 22; i++)
            {
                float angle = 360f * i / 22f;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_star, at + dir * UnityEngine.Random.Range(0.5f, 2.4f), UnityEngine.Random.Range(0.4f, 1.0f), 2.0f, "EffectsTop");
                if (p == null)
                {
                    continue;
                }
                p.Vel = dir * UnityEngine.Random.Range(1.8f, 4.0f);
                p.VZ = UnityEngine.Random.Range(0.8f, 2.8f);
                p.Gravity = 0.8f;
                p.Spin = UnityEngine.Random.Range(-260f, 260f);
                p.Color(Color.HSVToRGB(i / 22f, 0.7f, 1f), new Color(0.2f, 0f, 0.3f, 0f));
            }
        }

        public static void DragonkinSummon(Vector2 at, Color aura, Color breath, int stars)
        {
            EnsureArt();
            SpawnRing(at, aura, 2.2f, 0.9f, 1.2f, 0f, -0.055f, "EffectsBack");
            SpawnRing(at, breath, 1.4f, 0.35f, 0.9f, 0.12f, -0.05f, "EffectsTop");
            SpawnBeam(at, aura, 1.2f + stars * 0.12f, 1.3f, 0.2f);
            for (int i = 0; i < 14 + stars * 3; i++)
            {
                float angle = 360f * i / (14f + stars * 3f);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_mote, at + dir * UnityEngine.Random.Range(0.2f, 1.3f), 0.7f, 1.2f, "EffectsTop");
                if (p == null) continue;
                p.Vel = dir * UnityEngine.Random.Range(0.8f, 2.2f);
                p.VZ = UnityEngine.Random.Range(0.4f, 1.5f);
                p.Gravity = 1.2f;
                p.Color(breath, aura, new Color(aura.r, aura.g, aura.b, 0f));
            }
        }

        /// <summary>Small persistent-looking pulse drawn every aura tick.</summary>
        public static void Aura(Actor actor, Color color, int rank)
        {
            if (actor == null || actor.current_tile == null)
            {
                return;
            }
            try
            {
                EnsureArt();
                Vector2 at = ToWorld(actor.current_tile, actor);
                SpawnRing(at, color, 1.4f + rank * 0.12f, 0.5f, 1.2f, 0f, -0.05f, "EffectsBack");
                for (int i = 0; i < 4 + rank; i++)
                {
                    float angle = UnityEngine.Random.Range(0f, 360f);
                    Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    Particle p = Spawn(_mote, at + dir * UnityEngine.Random.Range(0.2f, 0.9f),
                        UnityEngine.Random.Range(0.5f, 0.9f), 1.0f, "EffectsTop");
                    if (p == null)
                    {
                        continue;
                    }
                    p.Vel = dir * UnityEngine.Random.Range(0.3f, 0.8f);
                    p.VZ = UnityEngine.Random.Range(0.4f, 1.2f);
                    p.Color(Color.Lerp(color, Color.white, 0.35f), new Color(color.r, color.g, color.b, 0f));
                }
            }
            catch (Exception)
            {
            }
        }

        public static void DragonkinHit(Vector2 at, Color breath)
        {
            EnsureArt();
            SpawnRing(at, breath, 0.9f, 0.15f, 0.45f, 0f, -0.035f, "EffectsTop");
            for (int i = 0; i < 4; i++)
            {
                Particle p = Spawn(_star, at + new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(-0.3f, 0.3f)), 0.45f, 0.45f, "EffectsTop");
                if (p == null) continue;
                p.Vel = new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(-0.2f, 1.2f));
                p.Color(Color.white, breath);
            }
        }

        public static void DragonkinDeath(Vector2 at, Color aura, Color breath, int stars)
        {
            EnsureArt();
            SpawnRing(at, aura, 2.0f + stars * 0.2f, 0.3f, 1.2f, 0f, -0.055f, "EffectsBack");
            SpawnBeam(at, breath, 1.4f + stars * 0.1f, 1.5f, 0.1f);
            for (int i = 0; i < 18; i++)
            {
                float angle = UnityEngine.Random.Range(0f, 360f);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_mote, at + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(-0.5f, 0.5f)), 0.7f, 1.3f, "EffectsTop");
                if (p == null) continue;
                p.Vel = dir * UnityEngine.Random.Range(0.8f, 2.8f);
                p.VZ = UnityEngine.Random.Range(0.4f, 2.2f);
                p.Gravity = 1.5f;
                p.Color(breath, aura, new Color(0.1f, 0f, 0.1f, 0f));
            }
        }

        public static void DragonGodSummon(Vector2 at, Color affinity, Color gold)
        {
            EnsureArt();
            for (int i = 0; i < 3; i++)
            {
                SpawnRing(at, i == 1 ? Color.white : (i == 0 ? gold : affinity),
                    2.8f + i * 1.1f, 0.7f, 2.0f, i * 0.15f, -0.06f, "EffectsBack");
            }
            SpawnBeam(at, gold, 2.4f, 2.4f, 0f);
            SpawnSigil(at, gold, 5.2f, 2.4f, -0.07f);
            for (int i = 0; i < 36; i++)
            {
                float angle = 360f * i / 36f;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_star, at + dir * UnityEngine.Random.Range(0.8f, 3.2f), UnityEngine.Random.Range(0.6f, 1.2f), 2.2f, "EffectsTop");
                if (p == null) continue;
                p.Vel = dir * UnityEngine.Random.Range(1.4f, 3.4f);
                p.VZ = UnityEngine.Random.Range(0.6f, 2.2f);
                p.Color(i % 2 == 0 ? gold : affinity, new Color(0.1f, 0f, 0.1f, 0f));
            }
        }

        public static void DragonGodDeath(Vector2 at, Color affinity, Color gold)
        {
            EnsureArt();
            for (int i = 0; i < 4; i++)
            {
                SpawnRing(at, i % 2 == 0 ? gold : affinity, 3.0f + i * 1.2f, 0.4f, 2.2f, i * 0.1f, -0.07f, "EffectsBack");
            }
            SpawnBeam(at, gold, 3.0f, 2.6f, 0f);
            for (int i = 0; i < 30; i++)
            {
                float angle = 360f * i / 30f;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Particle p = Spawn(_mote, at + dir * UnityEngine.Random.Range(0.5f, 2.8f), 0.7f, 1.4f, "EffectsTop");
                if (p == null) continue;
                p.Vel = dir * UnityEngine.Random.Range(1.4f, 4.0f);
                p.VZ = UnityEngine.Random.Range(0.8f, 3.0f);
                p.Color(affinity, gold, new Color(0.1f, 0f, 0.1f, 0f));
            }
        }

        public static void ZeusSummon(Vector2 at)
        {
            EnsureArt();
            SpawnRing(at, new Color(1f, 0.8f, 0.2f), 2.4f, 0.9f, 1.6f, 0f, -0.06f, "EffectsBack");
            SpawnBeam(at, new Color(0.9f, 0.9f, 1f), 1.7f, 1.8f, 0.1f);
            SpawnSigil(at, new Color(1f, 0.85f, 0.25f), 3.8f, 2.0f, -0.07f);
            for (int i = 0; i < 22; i++)
            {
                Particle p = Spawn(_star, at + new Vector2(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(-1.6f, 1.6f)), 0.7f, 1.5f, "EffectsTop");
                if (p == null) continue;
                p.Vel = new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), UnityEngine.Random.Range(0.2f, 2.0f));
                p.Color(new Color(0.8f, 0.9f, 1f), new Color(1f, 0.7f, 0.1f, 0f));
            }
        }

        public static void ZeusDeath(Vector2 at)
        {
            EnsureArt();
            for (int i = 0; i < 3; i++)
            {
                SpawnRing(at, new Color(1f, 0.7f, 0.1f), 2.4f + i * 1.0f, 0.3f, 2.0f, i * 0.12f, -0.07f, "EffectsBack");
            }
            SpawnBeam(at, new Color(0.8f, 0.9f, 1f), 2.4f, 2.2f, 0f);
            for (int i = 0; i < 26; i++)
            {
                Particle p = Spawn(_mote, at + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-1.4f, 1.4f)), 0.6f, 1.3f, "EffectsTop");
                if (p == null) continue;
                p.Vel = new Vector2(UnityEngine.Random.Range(-2.0f, 2.0f), UnityEngine.Random.Range(0.4f, 3.0f));
                p.Color(new Color(0.8f, 0.9f, 1f), new Color(1f, 0.7f, 0.1f, 0f));
            }
        }

        public static void Update(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }
            // Mount state must advance even before the first visual effect creates _root.
            try
            {
                DragonkinMountManager.Tick(dt);
                DivineOverlay.Tick(dt);
            }
            catch (Exception)
            {
            }
            if (_root == null)
            {
                return;
            }
            try
            {
                DragonGodSuzerain.Update(dt);
                DivineScreenEffects.Tick(dt);
                DivineAmbientEffects.Tick(dt);
                DivineInteractionEffects.Tick(dt);
                DivineSystemsRegistry.Tick(dt);
                OuterGodManager.Tick(dt);
                ZeusVisual.Tick(dt);
                bool show = World.world != null && MapBox.isRenderGameplay();
                if (_root.gameObject.activeSelf != show)
                {
                    _root.gameObject.SetActive(show);
                }
                if (!show)
                {
                    return;
                }
                for (int i = Live.Count - 1; i >= 0; i--)
                {
                    Particle p = Live[i];
                    if (p == null || p.Renderer == null)
                    {
                        Live.RemoveAt(i);
                        continue;
                    }
                    if (p.Delay > 0f)
                    {
                        p.Delay -= dt;
                        continue;
                    }
                    p.Age += dt;
                    if (p.Age >= p.Life)
                    {
                        Recycle(p);
                        Live.RemoveAt(i);
                        continue;
                    }
                    float k = Mathf.Clamp01(p.Age / p.Life);
                    p.Pos += p.Vel * dt;
                    p.Z += p.VZ * dt;
                    p.VZ -= p.Gravity * dt;
                    p.Rot += p.Spin * dt;
                    p.Renderer.transform.position = new Vector3(p.Pos.x, p.Pos.y + p.Z, -0.04f);
                    p.Renderer.transform.rotation = Quaternion.Euler(0f, 0f, p.Rot);
                    float size = Mathf.Lerp(p.Size0, p.Size1, 1f - (1f - k) * (1f - k));
                    p.Renderer.transform.localScale = new Vector3(size, size, 1f);
                    Color color = p.HasMid
                        ? (k < 0.5f
                            ? Color.Lerp(p.From, p.Mid, k * 2f)
                            : Color.Lerp(p.Mid, p.To, (k - 0.5f) * 2f))
                        : Color.Lerp(p.From, p.To, k);
                    color.a *= 1f - k * 0.25f;
                    p.Renderer.color = color;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine visual update skipped: " + e.Message);
            }
        }

        private static Vector2 ToWorld(WorldTile tile, Actor actor)
        {
            if (tile != null)
            {
                return new Vector2(tile.pos.x, tile.pos.y);
            }
            if (actor != null)
            {
                return new Vector2(actor.current_position.x, actor.current_position.y);
            }
            return Vector2.zero;
        }

        private static Color Primary(DeityDef deity)
        {
            Color baseColor;
            if (deity.Alignment == "good")
            {
                baseColor = new Color(1f, 0.84f, 0.32f);
            }
            else if (deity.Alignment == "evil")
            {
                baseColor = new Color(0.72f, 0.05f, 0.12f);
            }
            else
            {
                baseColor = new Color(0.32f, 0.82f, 0.86f);
            }
            return Tint(deity, baseColor);
        }

        private static Color Accent(DeityDef deity)
        {
            Color accent;
            switch (DivineCombat.AuthorityOf(deity))
            {
                case DivineAuthority.Storm:
                    accent = new Color(0.55f, 0.95f, 1f);
                    break;
                case DivineAuthority.War:
                    accent = new Color(1f, 0.24f, 0.12f);
                    break;
                case DivineAuthority.Death:
                    accent = new Color(0.38f, 1f, 0.55f);
                    break;
                case DivineAuthority.Life:
                    accent = new Color(0.52f, 1f, 0.48f);
                    break;
                case DivineAuthority.Chaos:
                    accent = new Color(0.78f, 0.26f, 1f);
                    break;
                case DivineAuthority.Shadow:
                    accent = new Color(0.52f, 0.2f, 0.9f);
                    break;
                case DivineAuthority.Dragon:
                    accent = new Color(1f, 0.42f, 0.06f);
                    break;
                case DivineAuthority.Trickster:
                    accent = new Color(1f, 0.38f, 0.88f);
                    break;
                default:
                    accent = new Color(0.72f, 0.9f, 1f);
                    break;
            }
            return Tint(deity, accent);
        }

        private static Color Tint(DeityDef deity, Color baseColor)
        {
            unchecked
            {
                uint hash = 2166136261u;
                string id = deity != null ? deity.DeityId : "divine";
                for (int i = 0; i < id.Length; i++)
                {
                    hash = (hash ^ id[i]) * 16777619u;
                }
                float hue = (hash % 360u) / 360f;
                Color shifted = Color.HSVToRGB(hue, 0.55f, 1f);
                Color result = Color.Lerp(baseColor, shifted, 0.22f);
                if (deity != null && deity.AffinityColor != Color.white)
                {
                    result = Color.Lerp(result, deity.AffinityColor, 0.55f);
                }
                return result;
            }
        }

        private static void EnsureArt()
        {
            if (!_installed)
            {
                Install();
            }
            if (_mote != null)
            {
                return;
            }
            _mote = MakeMote();
            _ring = MakeRing();
            _sigil = MakeSigil();
            _beam = MakeBeam();
            _star = MakeStar();
            _slash = MakeSlash();
        }

        private static void SpawnRing(Vector2 at, Color color, float size0, float size1, float life, float delay, float z, string layer)
        {
            Particle p = Spawn(_ring, at, size0, life, layer);
            if (p == null)
            {
                return;
            }
            p.Size0 = size0;
            p.Size1 = size1;
            p.Delay = delay;
            p.Z = z;
            p.Rot = UnityEngine.Random.Range(0f, 360f);
            p.Spin = UnityEngine.Random.Range(-25f, 25f);
            p.Color(color, new Color(color.r, color.g, color.b, 0f));
        }

        private static void SpawnSigil(Vector2 at, Color color, float size, float life, float z)
        {
            Particle p = Spawn(_sigil, at, size, life, "EffectsBack");
            if (p == null)
            {
                return;
            }
            p.Delay = 0.1f;
            p.Z = z;
            p.Rot = UnityEngine.Random.Range(0f, 360f);
            p.Spin = 18f;
            p.Color(color, new Color(color.r, color.g, color.b, 0f));
        }

        private static void SpawnBeam(Vector2 at, Color color, float size, float life, float delay)
        {
            Particle p = Spawn(_beam, at, size, life, "EffectsTop");
            if (p == null)
            {
                return;
            }
            p.Delay = delay;
            p.Z = 0.2f;
            p.Color(color, new Color(color.r, color.g, color.b, 0f));
        }

        private static Particle _hidden;

        private static Particle Spawn(Sprite sprite, Vector2 at, float size, float life, string layer)
        {
            if (sprite == null || life <= 0f)
            {
                return null;
            }
            if (!DivinePerformance.AllowParticle(at))
            {
                if (_hidden == null)
                {
                    _hidden = Create();
                }
                _hidden.Renderer.enabled = false;
                _hidden.Life = 0f;
                return _hidden;
            }
            if (Live.Count >= MaxParticles)
            {
                Particle oldest = Live[0];
                Live.RemoveAt(0);
                Recycle(oldest);
            }
            Particle p = Free.Count > 0 ? Free[Free.Count - 1] : Create();
            if (Free.Count > 0)
            {
                Free.RemoveAt(Free.Count - 1);
            }
            p.Renderer.sprite = sprite;
            p.Renderer.enabled = true;
            p.Renderer.color = Color.white;
            p.Renderer.sortingLayerID = SortingLayer.NameToID(layer);
            p.Renderer.sortingOrder = layer == "EffectsBack" ? -20 : 80;
            p.Pos = at;
            p.Z = 0f;
            p.Vel = Vector2.zero;
            p.VZ = 0f;
            p.Gravity = 0f;
            p.Size0 = size;
            p.Size1 = size;
            p.Age = 0f;
            p.Life = life;
            p.Delay = 0f;
            p.Rot = 0f;
            p.Spin = 0f;
            p.From = Color.white;
            p.To = Color.white;
            p.Renderer.transform.position = new Vector3(at.x, at.y, -0.04f);
            p.Renderer.transform.localScale = new Vector3(size, size, 1f);
            Live.Add(p);
            return p;
        }

        private static Particle Create()
        {
            GameObject go = new GameObject("divine_fx");
            go.transform.SetParent(_root, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            return new Particle { Renderer = renderer };
        }

        private static void Recycle(Particle p)
        {
            if (p == null)
            {
                return;
            }
            if (p.Renderer != null)
            {
                p.Renderer.enabled = false;
            }
            if (Free.Count < MaxParticles)
            {
                Free.Add(p);
            }
        }

        private sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Z, VZ, Gravity;
            public float Size0, Size1;
            public float Age, Life, Delay;
            public float Rot, Spin;
            public Color From, Mid, To;
            public bool HasMid;

            public void Color(Color from, Color to)
            {
                From = from;
                To = to;
                HasMid = false;
            }

            public void Color(Color from, Color mid, Color to)
            {
                From = from;
                Mid = mid;
                To = to;
                HasMid = true;
            }
        }

        private static Sprite MakeMote()
        {
            const int n = 9;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - (n - 1) * 0.5f;
                    float dy = y - (n - 1) * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - d / (n * 0.55f)) * 255f), 0, 255);
                    pixels[y * n + x] = new Color32(255, 255, 255, a);
                }
            }
            return TextureSprite("divine_mote", n, n, pixels);
        }

        private static Sprite MakeRing()
        {
            const int n = 96;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - (n - 1) * 0.5f;
                    float dy = y - (n - 1) * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (n * 0.5f);
                    float band = Mathf.Abs(d - 0.76f);
                    float a = Mathf.Clamp01(1f - band * 13f);
                    if (d > 0.96f)
                    {
                        a *= Mathf.Clamp01((1f - d) * 18f);
                    }
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            return TextureSprite("divine_ring", n, n, pixels);
        }

        private static Sprite MakeSigil()
        {
            const int n = 128;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - (n - 1) * 0.5f;
                    float dy = y - (n - 1) * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (n * 0.5f);
                    float a = 0f;
                    if (d < 0.2f)
                    {
                        a = 0.35f;
                    }
                    if (Mathf.Abs(d - 0.48f) < 0.012f)
                    {
                        a = 1f;
                    }
                    if (Mathf.Abs(d - 0.82f) < 0.008f)
                    {
                        a = 0.8f;
                    }
                    float angle = Mathf.Atan2(dy, dx);
                    if (d > 0.25f && d < 0.8f && Mathf.Abs(Mathf.Sin(angle * 6f)) < 0.035f)
                    {
                        a = 0.8f;
                    }
                    if (Mathf.Abs(dx) < 1.5f && d < 0.8f)
                    {
                        a = Mathf.Max(a, 0.55f);
                    }
                    if (Mathf.Abs(dy) < 1.5f && d < 0.8f)
                    {
                        a = Mathf.Max(a, 0.55f);
                    }
                    if (d > 0.98f)
                    {
                        a *= Mathf.Clamp01((1f - d) * 35f);
                    }
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            return TextureSprite("divine_sigil", n, n, pixels);
        }

        private static Sprite MakeBeam()
        {
            const int w = 24, h = 128;
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ty = y / (float)(h - 1);
                float vertical = Mathf.Sin(ty * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float tx = Mathf.Abs((x - (w - 1) * 0.5f) / (w * 0.5f));
                    float a = Mathf.Clamp01(1f - tx) * vertical;
                    a = a * a;
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            return TextureSprite("divine_beam", w, h, pixels);
        }

        private static Sprite MakeStar()
        {
            const int n = 48;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - (n - 1) * 0.5f) / (n * 0.5f);
                    float dy = (y - (n - 1) * 0.5f) / (n * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d * 2.4f);
                    a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(dx) * 10f) * Mathf.Clamp01(1f - Mathf.Abs(dy) * 1.5f));
                    a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(dy) * 10f) * Mathf.Clamp01(1f - Mathf.Abs(dx) * 1.5f));
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            return TextureSprite("divine_star", n, n, pixels);
        }

        private static Sprite MakeSlash()
        {
            const int w = 12, h = 80;
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ty = y / (float)(h - 1);
                float taper = Mathf.Sin(ty * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float tx = Mathf.Abs((x - (w - 1) * 0.5f) / (w * 0.5f));
                    float a = Mathf.Clamp01(1f - tx * 1.6f) * taper;
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            return TextureSprite("divine_slash", w, h, pixels);
        }

        private static Sprite TextureSprite(string name, int width, int height, Color32[] pixels)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
        }
    }

    public sealed class DivineFxTicker : MonoBehaviour
    {
        private void Update()
        {
            DivineVisuals.Update(Time.unscaledDeltaTime);
        }
    }

    /// <summary>Deities leave a visible divine death instead of disappearing like a normal unit.</summary>
    [HarmonyPatch(typeof(Actor), "die")]
    internal static class DivineDeathVisualPatch
    {
        private static void Prefix(Actor __instance)
        {
            try
            {
                if (__instance == null || !__instance.isAlive())
                {
                    return;
                }
                if (__instance.hasTrait("dragon_god_immortal"))
                {
                    DragonGodSuzerain.OnDeath(__instance);
                    return;
                }
                if (!__instance.hasTrait(DivineData.CoreTraitId) && DragonkinManager.IsDragonkin(__instance))
                {
                    string rankId = DragonkinVisual.RankOf(__instance);
                    string elementId = DragonkinVisual.ElementOf(__instance);
                    DragonkinVisual.ApplyDeathVisual(__instance, rankId, elementId);
                    return;
                }
                if (!__instance.hasTrait(DivineData.CoreTraitId))
                {
                    return;
                }
                DeityDef deity = DivineData.FindForActor(__instance);
                DivineOverlay.Remove(__instance.id);
                DivineArtifacts.DropFor(__instance);
                OuterGodManager.OnDeath(__instance, deity);
                if (deity != null && deity.DeityId == DivineData.TiamatId)
                {
                    TiamatManager.OnTiamatKilled(__instance);
                }
                if (deity != null && deity.DeityId == "zeus_olympian")
                {
                    ZeusVisual.ApplyDeath(__instance);
                    ZeusFatherOfGods.OnDeath(__instance);
                }
                DivineVisuals.Death(__instance, deity);
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine death visual skipped: " + e.Message);
            }
        }
    }
}
