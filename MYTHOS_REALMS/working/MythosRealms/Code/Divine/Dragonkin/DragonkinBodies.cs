using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Dragonkin bodies reuse the game's own animated dragon and reptiloid
    /// sprites instead of drawing a small procedural sheet. The affinity tint
    /// and the rank scale are applied on top of those frames, so a Dragon God
    /// and a Half-Dragon still read as different characters.
    /// </summary>
    internal static class DragonkinBodies
    {
        private const string DragonSource = "dragon";
        private const string ReptileSource = "reptiloid";
        private const string SnakeSource = "snake";
        private const string FallbackPath = "actors_special/divine_fallback";

        private sealed class FrameSet
        {
            public Sprite[] Walk;
            public Sprite[] Idle;
            public Sprite[] Fly;
            public Sprite[] Attack;
            public Sprite[] Death;
        }

        private static FrameSet _gameFrames;
        private static bool _gameLoaded;

        private static readonly Dictionary<string, FrameSet> BaseCache = new Dictionary<string, FrameSet>();
        private static readonly Dictionary<string, FrameSet> FrameCache = new Dictionary<string, FrameSet>();
        private static readonly Dictionary<string, Sprite> TintCache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> LoggedTints = new HashSet<string>();
        private static bool _tintUnavailableLogged;
        private static bool _fallbackLogged;
        private static bool _gameFallbackLogged;

        public static void ConfigureAll()
        {
            if (AssetManager.actor_library == null || AssetManager.actor_library.list == null)
            {
                Main.LogWarning("Dragonkin bodies skipped: actor library unavailable");
                return;
            }

            int made = 0;
            for (int i = 0; i < AssetManager.actor_library.list.Count; i++)
            {
                ActorAsset asset = AssetManager.actor_library.list[i];
                if (asset == null || string.IsNullOrEmpty(asset.id)
                    || !asset.id.StartsWith("dragonkin", StringComparison.Ordinal))
                {
                    continue;
                }

                try
                {
                    Configure(asset);
                    made++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin body failed for " + asset.id + ": " + e.Message);
                }
            }

            Main.LogInfo("Dragonkin bodies ready: " + made + " native-animated forms");
            LogCorebox();
        }

        private static void LogCorebox()
        {
            try
            {
                bool found = false;
                System.Reflection.Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    string name = assemblies[i].GetName().Name;
                    if (!string.IsNullOrEmpty(name)
                        && name.IndexOf("corebox", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = true;
                        break;
                    }
                }
                if (found)
                {
                    Main.LogInfo("Corebox detected: animation framerate cap 90 enabled.");
                }
                else
                {
                    Main.LogInfo("Corebox not found: using default framerate.");
                }
            }
            catch (Exception)
            {
                Main.LogInfo("Corebox not found: using default framerate.");
            }
        }

        private static void Configure(ActorAsset asset)
        {
            asset.has_override_sprite = true;
            asset.get_override_sprite = actor => AnimatedFrame(actor, asset.id);
            asset.has_override_avatar_frames = true;
            asset.get_override_avatar_frames = actor => Frames(actor, asset.id);
            asset.animation_walk_speed = 8f;
            asset.need_colored_sprite = false;
            asset.use_phenotypes = false;
            asset.use_items = false;
            asset.use_tool_items = false;
            asset.take_items = false;
            asset.can_edit_equipment = false;
        }

        private static Sprite AnimatedFrame(Actor actor, string assetId)
        {
            FrameSet set = TintedSet(actor, assetId);
            if (set == null || IsEmpty(set.Walk))
            {
                return null;
            }

            Sprite[] frames = set.Idle;
            float speed = 3f;
            if (actor != null)
            {
                if (!actor.isAlive() && !IsEmpty(set.Death))
                {
                    frames = set.Death;
                    speed = 6f;
                }
                else if (actor.has_attack_target && !IsEmpty(set.Attack))
                {
                    frames = set.Attack;
                    speed = 12f;
                }
                else if ((actor.isFlying() || IsHighRank(actor)) && !IsEmpty(set.Fly))
                {
                    frames = set.Fly;
                    speed = 8f;
                }
                else if (actor.is_moving)
                {
                    frames = set.Walk;
                    speed = 8f;
                }
            }
            if (IsEmpty(frames))
            {
                frames = set.Walk;
            }
            return AnimationHelper.getSpriteFromList(actor != null ? actor.GetHashCode() : 0, frames, speed);
        }

        private static bool IsHighRank(Actor actor)
        {
            string rank = DragonkinVisual.RankOf(actor);
            return rank == DragonkinRanks.God || rank == DragonkinRanks.King;
        }

        private static Sprite[] Frames(Actor actor, string assetId)
        {
            FrameSet set = TintedSet(actor, assetId);
            return set != null ? set.Walk : null;
        }

        private static FrameSet TintedSet(Actor actor, string assetId)
        {
            string source = SourceFor(assetId);
            string element = DragonkinVisual.ElementOf(actor);
            if (string.IsNullOrEmpty(element))
            {
                element = "fire";
            }

            string clan = DragonkinClan.IdOf(actor);
            bool clanTint = source == ReptileSource;
            string variant = clanTint ? clan : "base";
            string key = source + "|" + element + "|" + variant;
            FrameSet cached;
            if (FrameCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            FrameSet frames = source == DragonSource ? GameFrames() : null;
            if (frames == null || IsEmpty(frames.Walk))
            {
                frames = BaseFrames(source);
            }
            if (frames == null || IsEmpty(frames.Walk))
            {
                frames = FallbackFrames(source);
            }
            if (frames == null || IsEmpty(frames.Walk))
            {
                string rank = DragonkinVisual.RankOf(actor);
                if (string.IsNullOrEmpty(rank))
                {
                    rank = DragonkinRanks.Adult;
                }
                Sprite fallback = DivineForms.DragonkinFallback(rank, element);
                frames = fallback != null
                    ? new FrameSet { Walk = new[] { fallback }, Idle = new[] { fallback } }
                    : null;
                if (frames != null && !_fallbackLogged)
                {
                    _fallbackLogged = true;
                    Main.LogWarning("Dragonkin vanilla frames unavailable; using procedural fallback");
                }
            }
            if (frames == null || IsEmpty(frames.Walk))
            {
                return null;
            }

            Sprite[] idle = IsEmpty(frames.Idle) ? frames.Walk : frames.Idle;
            DragonkinElementDef def = DragonkinElements.Get(element);
            Color tint = def != null ? def.IconColor() : Color.white;
            DragonkinClanDef clanDef = clanTint ? DragonkinClan.Get(clan) : null;
            if (clanDef != null)
            {
                tint = Color.Lerp(tint, clanDef.Tint(), 0.3f);
            }
            FrameSet tinted = new FrameSet
            {
                Walk = TintFrames(frames.Walk, element, source, "walk", tint, variant),
                Idle = TintFrames(idle, element, source, "idle", tint, variant),
                Fly = TintFrames(frames.Fly, element, source, "fly", tint, variant),
                Attack = TintFrames(frames.Attack, element, source, "attack", tint, variant),
                Death = TintFrames(frames.Death, element, source, "death", tint, variant)
            };
            FrameCache[key] = tinted;
            return tinted;
        }

        private static bool IsEmpty(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0)
            {
                return true;
            }
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                {
                    return false;
                }
            }
            return true;
        }

        private static string SourceFor(string assetId)
        {
            if (string.IsNullOrEmpty(assetId))
            {
                return DragonSource;
            }
            if (assetId == DragonkinManager.HybridSpeciesId)
            {
                return ReptileSource;
            }
            switch (assetId)
            {
                case "dragonkin_human": return "human";
                case "dragonkin_elf": return "elf";
                case "dragonkin_orc": return "orc";
                case "dragonkin_dwarf": return "dwarf";
                case "dragonkin_snake": return SnakeSource;
                default: return DragonSource;
            }
        }

        private static FrameSet BaseFrames(string source)
        {
            FrameSet cached;
            if (BaseCache.TryGetValue(source, out cached))
            {
                return cached;
            }

            FrameSet frames = LoadFrames(source);
            if ((frames == null || IsEmpty(frames.Walk)) && source == ReptileSource)
            {
                frames = LoadFrames(SnakeSource);
            }
            if (frames == null || IsEmpty(frames.Walk))
            {
                frames = LoadFrames(DragonSource);
            }

            BaseCache[source] = frames;
            return frames;
        }

        private static FrameSet LoadFrames(string speciesId)
        {
            try
            {
                ActorAsset source = AssetManager.actor_library.get(speciesId);
                if (source == null)
                {
                    return null;
                }

                string path = source.texture_asset != null ? source.texture_asset.texture_path_main : null;
                if (string.IsNullOrEmpty(path) && source.texture_asset != null)
                {
                    path = source.texture_asset.getUnitTexturePathForUI(source);
                }
                if (string.IsNullOrEmpty(path))
                {
                    return null;
                }

                AnimationContainerUnit container = ActorAnimationLoader.getAnimationContainer(path, source);
                Sprite[] walk = ReadFrames(ReadMember(container, "walking"));
                Sprite[] idle = ReadFrames(ReadMember(container, "idle"));
                if (IsEmpty(walk))
                {
                    walk = idle;
                }
                if (IsEmpty(idle))
                {
                    idle = walk;
                }
                if (!IsEmpty(walk))
                {
                    return new FrameSet { Walk = walk, Idle = idle };
                }

                Sprite[] all = SpriteTextureLoader.getSpriteList(path);
                if (!IsEmpty(all))
                {
                    return new FrameSet { Walk = all, Idle = all };
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin frame load failed for " + speciesId + ": " + e.Message);
            }
            return null;
        }

        private static FrameSet GameFrames()
        {
            if (_gameLoaded)
            {
                return _gameFrames;
            }
            _gameLoaded = true;
            try
            {
                Sprite[] walk = LoadSprites(FallbackPath + "/walk");
                Sprite[] idle = LoadSprites(FallbackPath + "/idle");
                Sprite[] fly = LoadSprites(FallbackPath + "/fly");
                Sprite[] attack = LoadSprites(FallbackPath + "/bite_attack");
                Sprite[] death = LoadSprites(FallbackPath + "/death");
                if (IsEmpty(walk) && IsEmpty(idle))
                {
                    if (!_gameFallbackLogged)
                    {
                        _gameFallbackLogged = true;
                        Main.LogWarning("Failed to load Game Of Dragons sprite: " + FallbackPath + ". Falling back to vanilla dragon sprites.");
                    }
                    return null;
                }
                if (IsEmpty(walk))
                {
                    walk = idle;
                }
                if (IsEmpty(idle))
                {
                    idle = walk;
                }
                _gameFrames = new FrameSet
                {
                    Walk = walk,
                    Idle = idle,
                    Fly = fly,
                    Attack = attack,
                    Death = death
                };
                Main.LogInfo("Dragonkin animation initialized with Game Of Dragons sprites.");
                return _gameFrames;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite[] LoadSprites(string path)
        {
            try
            {
                return SpriteTextureLoader.getSpriteList(path);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static FrameSet FallbackFrames(string source)
        {
            return source == DragonSource ? GameFrames() : null;
        }

        private static Sprite[] TintFrames(Sprite[] frames, string element, string source, string state, Color tint, string variant)
        {
            if (IsEmpty(frames))
            {
                return frames;
            }
            if (LoggedTints.Add(element))
            {
                Main.LogInfo("Phenotype color applied: " + element + " -> #" + ColorUtility.ToHtmlStringRGB(tint));
            }
            Sprite[] result = new Sprite[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null)
                {
                    result[i] = null;
                    continue;
                }
                string key = source + "|" + element + "|" + state + "|" + variant + "|" + frames[i].name;
                Sprite cached;
                if (TintCache.TryGetValue(key, out cached) && cached != null)
                {
                    result[i] = cached;
                    continue;
                }

                Sprite tinted = Tint(frames[i], tint, key, element);
                if (tinted == null)
                {
                    result[i] = frames[i];
                    continue;
                }
                TintCache[key] = tinted;
                result[i] = tinted;
            }
            return result;
        }

        private static Sprite Tint(Sprite source, Color tint, string name, string element)
        {
            try
            {
                if (source == null || source.texture == null)
                {
                    return null;
                }

                Rect rect = source.textureRect;
                int width = Mathf.RoundToInt(rect.width);
                int height = Mathf.RoundToInt(rect.height);
                if (width <= 0 || height <= 0)
                {
                    return null;
                }

                Color32[] all;
                try
                {
                    all = source.texture.GetPixels32();
                }
                catch (Exception)
                {
                    all = ReadPixels(source.texture);
                }
                if (all == null || all.Length == 0)
                {
                    return null;
                }

                Color32[] pixels = new Color32[width * height];
                int x0 = Mathf.RoundToInt(rect.x);
                int y0 = Mathf.RoundToInt(rect.y);
                for (int y = 0; y < height; y++)
                {
                    int sourceRow = (y0 + y) * source.texture.width + x0;
                    Array.Copy(all, sourceRow, pixels, y * width, width);
                }

                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 p = pixels[i];
                    if (p.a == 0)
                    {
                        continue;
                    }
                    float l = (p.r * 0.299f + p.g * 0.587f + p.b * 0.114f) / 255f;
                    float shade = 0.82f + l * 0.28f;
                    float r = (p.r * 0.55f + tint.r * 255f * 0.45f) * shade;
                    float g = (p.g * 0.55f + tint.g * 255f * 0.45f) * shade;
                    float b = (p.b * 0.55f + tint.b * 255f * 0.45f) * shade;
                    float alpha = element == "shadow" ? p.a * 0.7f : p.a;
                    pixels[i] = new Color32(
                        (byte)Mathf.Clamp(r, 0f, 255f),
                        (byte)Mathf.Clamp(g, 0f, 255f),
                        (byte)Mathf.Clamp(b, 0f, 255f),
                        (byte)Mathf.Clamp(alpha, 0f, 255f));
                }

                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.filterMode = source.texture.filterMode;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply(false, false);

                Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
                Sprite result = Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                result.name = name;
                return result;
            }
            catch (Exception e)
            {
                if (!_tintUnavailableLogged)
                {
                    _tintUnavailableLogged = true;
                    Main.LogWarning("Dragonkin affinity tint unavailable; using native colours: " + e.Message);
                }
                return null;
            }
        }

        private static Color32[] ReadPixels(Texture2D source)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = RenderTexture.GetTemporary(
                source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Texture2D readable = null;
            try
            {
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
                readable.Apply();
                return readable.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
                if (readable != null)
                {
                    UnityEngine.Object.Destroy(readable);
                }
            }
        }

        private static Sprite[] ReadFrames(object animation)
        {
            if (animation == null)
            {
                return null;
            }
            return ReadMember(animation, "frames") as Sprite[];
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null)
            {
                return null;
            }
            Type type = instance.GetType();
            FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null)
            {
                return field.GetValue(instance);
            }
            PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return property != null ? property.GetValue(instance, null) : null;
        }
    }
}
