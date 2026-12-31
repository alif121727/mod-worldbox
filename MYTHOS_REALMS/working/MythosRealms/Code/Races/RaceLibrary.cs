using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.utils;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>A new civilization race built on a vanilla species (human by default).</summary>
    public sealed class RaceDef
    {
        public string Id;          // species id, e.g. "mfe_dark_knight"
        /// <summary>The vanilla species the race is built on ("human" or "elf"): its body, AI, culture and buildings.</summary>
        public string Base = "human";
        public string Short;       // token for building ids, e.g. "dark_knight"
        public string Name;        // one unit
        public string Plural;      // the people
        public string Description;
        public string ColorHex;
        public string TraitId { get { return "mfe_race_" + Short; } }
        public string TraitName;
        public string TraitDescription;
        public Action<ActorTrait> TraitStats;
        public AttackAction TraitAttack;
        /// <summary>Recolour of a vanilla human building pixel for this race's architecture.</summary>
        public Func<Color32, Color32> BuildingTint;
        /// <summary>Extra silhouette details on the race's buildings (pixels bottom-up, rows h..h+3 free).</summary>
        public Action<Color32[], int, int> Decorate;
        /// <summary>Vanilla traits every unit of the race is born with (when they exist in this game version).</summary>
        public string[] BornTraits = new string[0];
        /// <summary>Biome the race's buildings spread around them (vanilla biome id), like necromancer cities.</summary>
        public string Biome;
        /// <summary>Buildings that do not burn.</summary>
        public bool Fireproof;
        /// <summary>Castle / guild-hall architecture style (CastleLibrary: human, elven, dwarven, orc, dark); null = by id.</summary>
        public string Style;
        /// <summary>Unit look (UnitLooks race looks): armour ramp, trim ramp, skin ramp (null keeps the human skin),
        /// cape colours (dark, lining; null = no cape), and whether hair and leather take the vampire's dark tint.</summary>
        public string[] LookArmor, LookTrim, LookSkin, LookCape;
        public bool LookDarkTint;
        /// <summary>Clad head to foot in ice plate (the Wild Hunt): arms and legs armoured too, ice spikes on the shoulders,
        /// and every head an ice helm with a crown of spikes and a dark visor.</summary>
        public bool LookIce;
        /// <summary>A base-game icon to use instead of the mod's own (name under ui/Icons, loaded from the installed game).</summary>
        public string GameIcon;
        public string Icon { get { return GameIcon ?? "MedievalFantasy/race_" + Short; } }
        public string TraitIcon { get { return GameIcon != null ? "ui/Icons/" + GameIcon : "MedievalFantasy/Icons/Races/" + Short; } }
        public string ArchitectureId { get { return Id; } }
    }

    /// <summary>
    /// The Blood Knight Order: vampire knights, a new civilization built on the human species (same AI, jobs, culture
    /// and diplomacy as humans) but unlike any other race:
    ///   Blood Drinker  every hit drains blood and heals; blood is their food (no farming needed to stay fed);
    ///                  a person they slay may rise again as a new vampire knight of the Order; holy magic burns them x3.
    ///   Dark fantasy   gothic architecture: their human-style buildings are recoloured purple-black with blood-red
    ///                  windows and get a spiked roofline and a blood-tipped spire; guild halls and farms use the
    ///                  "darkknight" theme (spikes, skulls, blood runes); castles are the Dark Fortress line up to the
    ///                  Dark Citadel (CastleLibrary "dark").
    ///   Look           black plate with a kingdom tabard and crimson trim over pale vampire skin (UnitLooks race looks).
    /// The Wild Hunt (v2.4.0): storm elves, a new civilization built on the elf species, who swear the Wild Hunt order:
    ///   Storm Rider    swift and sharp-eyed; their blows carry the winter's cold (foes slowed, sometimes frozen); the
    ///                  cold does not hurt them.
    ///   Look           head to foot in dark frost-steel (grey-teal and deep sea-blue) with pale ice horns on the shoulders
    ///                  and a helm crowned with ice spikes over a dark visor.
    ///   Architecture   the elven buildings recoloured to black wood and frost-white with ice-blue light, crowned with
    ///                  icicle shards; castles in the elven line; the land around their cities turns to frost.
    /// (The other knight-order races of v2.4.0 were removed at the user's request; knight orders are nations instead.)
    /// The species is an ActorAsset cloned field-by-field from "human" (own name, icon, colour, trait and architecture);
    /// its buildings are clones of the human ones with art recoloured at load from the installed game (nothing copied into
    /// the mod). It keeps the human kingdom type, so relations behave like human kingdoms.
    /// </summary>
    public static class RaceLibrary
    {
        private static readonly List<RaceDef> _all = new List<RaceDef>();
        private static readonly Dictionary<string, RaceDef> _byId = new Dictionary<string, RaceDef>();
        private static readonly Dictionary<Texture2D, Color32[]> _pixels = new Dictionary<Texture2D, Color32[]>();
        public static IList<RaceDef> All { get { return _all; } }

        /// <summary>A race's own town building (a recoloured human building), for the spawn menu and tabs.</summary>
        public sealed class RaceBuilding { public RaceDef Race; public string Id; public string Name; public string Icon; }
        public static readonly List<RaceBuilding> Buildings = new List<RaceBuilding>();
        public static int Registered { get; private set; }

        public static RaceDef Get(string pSpeciesId)
        {
            RaceDef def;
            return pSpeciesId != null && _byId.TryGetValue(pSpeciesId, out def) ? def : null;
        }

        public const string DarkKnight = "mfe_dark_knight";
        public const string WildHunt = "mfe_wild_hunt";
        /// <summary>v2.4.0: the races are not offered in the spawn tabs (the Order of the Blood Knights and the Wild Hunt
        /// spawn them as orders); they stay registered so saved units and the orders keep working.</summary>
        public const bool Hidden = true;

        /// <summary>The vanilla species a species counts as for culture (gods, magic, crafting): the mod's races give
        /// their base species, everything else itself.</summary>
        public static string Kin(string pSpecies)
        {
            RaceDef def = Get(pSpecies);
            return def != null ? def.Base : pSpecies;
        }

        static RaceLibrary()
        {
            Add(new RaceDef
            {
                Id = DarkKnight, Short = "dark_knight", Name = "Blood Knight", Plural = "Blood Knight Order",
                Description = "An order of vampire knights in black plate. They drink the blood of the living, raise gothic citadels of "
                              + "black stone and blood-red light, and the fallen they bite rise again to join the Order.",
                ColorHex = "#5A1824",
                TraitName = "Blood Drinker",
                TraitDescription = "Vampire knight of the Blood Knight Order. Every hit drains blood and heals; blood is their only food; "
                                   + "slain foes may rise as new vampire knights. Holy magic burns them threefold.",
                TraitStats = t => { t.base_stats["armor"] = 5f; t.base_stats["damage"] = 4f; t.base_stats["health"] = 40f; t.base_stats["speed"] = 2f; },
                TraitAttack = BloodDrain,
                BuildingTint = VampireTint,
                Decorate = Gothic,
                Biome = "biome_corrupted",
                LookArmor = new[] { "8c8ea0", "5e6072", "40424f", "262834" },
                LookTrim = new[] { "b02838", "7c1626", "520c1a", "300610" },
                LookSkin = new[] { "f2ecf6", "d8cee2", "b4a6c4", "887898" },
                LookCape = new[] { "241a2a", "aa162a" },
                LookDarkTint = true
            });
            Add(new RaceDef
            {
                Id = WildHunt, Short = "wild_hunt", Base = "elf",
                GameIcon = "iconWalker",   // the game's own frost-knight icon
                Name = "Wild Hunter", Plural = "The Wild Hunt",
                Description = "Elves of the winter storm in black frost-rimed plate and spiked helms of ice. They ride out of the "
                              + "blizzard when the horn sounds, and the land turns white around their halls.",
                ColorHex = "#7EC8E8",
                TraitName = "Storm Rider",
                TraitDescription = "An elf of the Wild Hunt, a deadly storm warrior. Very swift and sharp-eyed, hard to wound; every "
                                   + "blow carries the winter's cold (extra frost damage, often slows, may freeze) and frozen or slowed "
                                   + "foes take far more. Each kill heals them. Born with a cold aura and immune to freezing.",
                TraitStats = t =>
                {
                    t.base_stats["health"] = 70f; t.base_stats["damage"] = 9f; t.base_stats["armor"] = 7f; t.base_stats["speed"] = 10f;
                    t.base_stats["accuracy"] = 0.15f; t.base_stats["critical_chance"] = 0.12f; t.base_stats["attack_speed"] = 0.3f;
                },
                TraitAttack = FrostBite,
                BornTraits = new[] { "cold_aura", "freeze_proof" },          // the winter walks with them; ice cannot hold them
                BuildingTint = FrostTint,
                Decorate = Icicles,
                Style = "elven",
                Biome = "biome_permafrost",
                LookArmor = new[] { "7e9b9b", "538a8c", "225b6b", "0a3240" },   // dark frost-steel
                LookTrim = new[] { "b0bcbc", "7e9b9b", "538a8c", "1a425b" },     // pale ice horns
                LookSkin = new[] { "f4fbff", "d6e8f4", "a8c4dc", "7894b0" },
                LookIce = true
            });
        }

        private static void Add(RaceDef pDef)
        {
            _all.Add(pDef);
            _byId[pDef.Id] = pDef;
        }

        // ---- registration (mod load, before FantasyBuildings so their orders reach the new architectures) ----
        public static void Register()
        {
            foreach (RaceDef def in _all)
            {
                try
                {
                    ActorAsset baseActor = AssetManager.actor_library.get(def.Base);
                    ArchitectureAsset baseArch = AssetManager.architecture_library.get(def.Base);
                    if (baseActor == null || baseArch == null) { MfeLog.Warn("race " + def.Id + ": " + def.Base + " assets not found"); continue; }
                    RegisterTrait(def);
                    ArchitectureAsset arch = CreateArchitecture(def, baseArch);
                    CreateSpecies(def, baseActor, arch);
                    Registered++;
                }
                catch (Exception e) { MfeLog.Warn("race " + def.Id + " failed: " + e); }
            }
            _pixels.Clear();
            MfeLog.Info("races registered: " + Registered + " / " + _all.Count);
        }

        private static void RegisterTrait(RaceDef pDef)
        {
            if (AssetManager.traits.get(pDef.TraitId) != null) return;
            ActorTrait trait = TraitFactory.Create(pDef.TraitId, pDef.TraitIcon, AdventurerLibrary.Group, 80);
            if (pDef.TraitStats != null) pDef.TraitStats(trait);
            if (pDef.TraitAttack != null) trait.action_attack_target = pDef.TraitAttack;
            trait.can_be_given = false;
            trait.can_be_removed = false;
            TraitFactory.Add(trait, pDef.TraitName, pDef.TraitDescription);
        }

        private static ArchitectureAsset CreateArchitecture(RaceDef pDef, ArchitectureAsset pHuman)
        {
            ArchitectureAsset arch = AssetManager.architecture_library.get(pDef.ArchitectureId);
            if (arch != null) return arch;
            arch = new ArchitectureAsset();
            CopyFields(pHuman, arch);
            arch.id = pDef.ArchitectureId;
            if (!string.IsNullOrEmpty(pDef.Biome) && AssetManager.biome_library.get(pDef.Biome) != null)
            {
                arch.spread_biome = true;
                arch.spread_biome_id = pDef.Biome;
            }
            if (pDef.Fireproof) arch.burnable_buildings = false;
            arch.building_ids_for_construction = new Dictionary<string, string>();
            Dictionary<string, string> cloned = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> kv in pHuman.building_ids_for_construction)
            {
                string id = kv.Value;
                if (!string.IsNullOrEmpty(id) && id.Contains(pDef.Base)) id = CloneBuildingChain(pDef, id, cloned);
                arch.building_ids_for_construction[kv.Key] = id;
            }
            AssetManager.architecture_library.add(arch);
            return arch;
        }

        /// <summary>Clone a human building (and the buildings it upgrades into) with this race's id and recoloured art.</summary>
        private static string CloneBuildingChain(RaceDef pDef, string pHumanId, Dictionary<string, string> pDone)
        {
            string newId;
            if (pDone.TryGetValue(pHumanId, out newId)) return newId;
            BuildingAsset src = AssetManager.buildings.get(pHumanId);
            if (src == null) return pHumanId;
            newId = pHumanId.Replace(pDef.Base, pDef.Short);
            pDone[pHumanId] = newId;
            if (AssetManager.buildings.get(newId) != null) return newId;

            BuildingAsset b = new BuildingAsset();
            CopyFields(src, b);
            b.id = newId;
            b.buildings = new HashSet<Building>();
            b.base_stats = src.base_stats != null ? (BaseStats)src.base_stats.Clone() : new BaseStats();
            b.sprites_are_initiated = false;
            b.building_sprites = null;
            // the race's own drawn building (Tools/art/race_art.py), else the human art recoloured
            string custom = "MedievalFantasy/Buildings/Races/" + pDef.Short + "/" + newId;
            Sprite[] own = null;
            try { own = SpriteTextureLoader.getSpriteList(custom, true); } catch { own = null; }
            string path;
            if (own != null && own.Length > 0)
            {
                path = custom;
                _lastMainSprite = "main_0";
                foreach (Sprite sp in own) if (sp != null && sp.name.StartsWith("main")) { _lastMainSprite = sp.name; break; }
            }
            else path = RecolorSprites(pDef, src, newId);
            if (path != null) b.sprite_path = path;
            if (!string.IsNullOrEmpty(pDef.Biome) && AssetManager.biome_library.get(pDef.Biome) != null)
            {
                b.spread_biome = true;
                b.spread_biome_id = pDef.Biome;
            }
            if (pDef.Fireproof) b.burnable = false;
            if (!string.IsNullOrEmpty(src.upgrade_to) && src.upgrade_to.Contains(pDef.Base))
                b.upgrade_to = CloneBuildingChain(pDef, src.upgrade_to, pDone);
            if (!string.IsNullOrEmpty(src.upgraded_from) && src.upgraded_from.Contains(pDef.Base))
                b.upgraded_from = src.upgraded_from.Replace(pDef.Base, pDef.Short);
            AssetManager.buildings.add(b);
            string label = pDef.Plural + " " + Pretty(pHumanId, pDef.Base) + LevelSuffix(pHumanId);
            Locale.Add("building_" + newId, label);
            Locale.Add(newId, label);
            string icon = path != null && path.StartsWith("MedievalFantasy/") ? "MedievalFantasy/Icons/Buildings/race_" + newId : (path != null ? path + "/" + _lastMainSprite : null);
            Buildings.Add(new RaceBuilding { Race = pDef, Id = newId, Name = label, Icon = icon });
            return newId;
        }

        private static string _lastMainSprite = "main_0";

        /// <summary>" (2)" for upgraded vanilla buildings like house_human_2.</summary>
        private static string LevelSuffix(string pHumanId)
        {
            char last = pHumanId[pHumanId.Length - 1];
            return char.IsDigit(last) && last != '0' ? " " + (last - '0' + 1) : string.Empty;
        }

        private static string Pretty(string pHumanId, string pBase)
        {
            string s = pHumanId.Replace("_" + pBase, string.Empty).Replace(pBase + "_", string.Empty).Replace('_', ' ').Trim();
            while (s.Length > 0 && char.IsDigit(s[s.Length - 1])) s = s.Substring(0, s.Length - 1).Trim();
            return s.Length > 0 ? char.ToUpperInvariant(s[0]) + s.Substring(1) : "Building";
        }

        /// <summary>The human building's sprites (main, ruins, construction, map icon), recoloured into resources
        /// under "mfe_races/&lt;race&gt;/&lt;building&gt;". Returns that path, or null to keep the human art.</summary>
        private static string RecolorSprites(RaceDef pDef, BuildingAsset pSrc, string pNewId)
        {
            string srcPath = !string.IsNullOrEmpty(pSrc.sprite_path) ? pSrc.sprite_path : pSrc.main_path + pSrc.id;
            Sprite[] sprites;
            try { sprites = SpriteTextureLoader.getSpriteList(srcPath, true); }
            catch { sprites = null; }
            if (sprites == null || sprites.Length == 0) return null;
            string path = ("mfe_races/" + pDef.Short + "/" + pNewId).ToLowerInvariant();
            int made = 0;
            foreach (Sprite s in sprites)
            {
                if (s == null || s.texture == null) continue;
                Color32[] all = Pixels(s.texture);
                if (all == null) continue;
                Rect r = s.textureRect;
                int w = (int)r.width, h = (int)r.height, tw = s.texture.width;
                bool decorate = s.name.StartsWith("main") || s.name.StartsWith("disabled") || s.name.StartsWith("special") || s.name.StartsWith("spawn");
                int extra = decorate ? 4 : 0;                       // headroom for spikes and spires
                int H = h + extra;
                Color32[] px = new Color32[w * H];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        px[y * w + x] = pDef.BuildingTint(all[((int)r.y + y) * tw + (int)r.x + x]);
                if (decorate && pDef.Decorate != null) pDef.Decorate(px, w, h);
                Texture2D tex = new Texture2D(w, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(px);
                tex.Apply(false, false);
                Vector2 pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / H);
                Sprite copy = Sprite.Create(tex, new Rect(0, 0, w, H), pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                copy.name = s.name;
                ResourcesPatch.PatchResource(path + "/" + s.name, copy);
                if (made == 0 || (!_lastMainSprite.StartsWith("main") && s.name.StartsWith("main"))) _lastMainSprite = s.name;   // icon: first main sprite
                made++;
            }
            return made > 0 ? path : null;
        }

        private static readonly Color32 SpikeDark = new Color32(46, 34, 56, 255), SpikeMid = new Color32(78, 62, 92, 255), Blood = new Color32(220, 36, 52, 255);

        /// <summary>Dark-fantasy silhouette: black spikes along the roofline every third column and a tall spire with a
        /// blood-red tip on the highest point. Pixels are bottom-up (Unity textures); rows h..h+3 are free headroom.</summary>
        private static void Gothic(Color32[] pPx, int pW, int pH)
        {
            int bestX = -1, bestTop = -1;
            int[] tops = new int[pW];
            for (int x = 0; x < pW; x++)
            {
                tops[x] = -1;
                for (int y = pH - 1; y >= 0; y--)
                    if (pPx[y * pW + x].a > 0) { tops[x] = y; break; }
                if (tops[x] > bestTop) { bestTop = tops[x]; bestX = x; }
            }
            for (int x = 1; x < pW - 1; x += 3)
            {
                if (tops[x] < 2) continue;
                pPx[(tops[x] + 1) * pW + x] = SpikeMid;
                pPx[(tops[x] + 2) * pW + x] = SpikeDark;
            }
            if (bestX >= 0)
            {
                for (int k = 1; k <= 3; k++) pPx[(bestTop + k) * pW + bestX] = SpikeDark;
                pPx[(bestTop + 4) * pW + bestX] = Blood;
            }
        }

        private static Color32[] Pixels(Texture2D pTex)
        {
            Color32[] cached;
            if (_pixels.TryGetValue(pTex, out cached)) return cached;
            cached = UnitLooks.ReadPixels(pTex);
            _pixels[pTex] = cached;
            return cached;
        }

        private static void CreateSpecies(RaceDef pDef, ActorAsset pHuman, ArchitectureAsset pArch)
        {
            if (AssetManager.actor_library.get(pDef.Id) != null) return;
            ActorAsset a = new ActorAsset();
            CopyFields(pHuman, a);
            a.id = pDef.Id;
            a.name_locale = pDef.Id;
            a.icon = pDef.Icon;
            a.color_hex = pDef.ColorHex;
            try { a.color = Toolbox.makeColor(pDef.ColorHex); } catch { a.color = pHuman.color; }
            a._cached_sprite = null;
            a._cached_overview_stats = null;
            a.units = new HashSet<Actor>();
            a.base_asset_id = null;
            a.texture_id = pDef.Base;
            a.texture_asset = pHuman.texture_asset;
            a.architecture_id = pArch.id;
            a.architecture_asset = pArch;
            a.base_stats = pHuman.base_stats != null ? (BaseStats)pHuman.base_stats.Clone() : new BaseStats();
            a.traits = pHuman.traits != null ? new List<string>(pHuman.traits) : new List<string>();
            if (!a.traits.Contains(pDef.TraitId)) a.traits.Add(pDef.TraitId);
            foreach (string born in pDef.BornTraits)
                if (AssetManager.traits.get(born) != null && !a.traits.Contains(born)) a.traits.Add(born);
            AssetManager.actor_library.add(a);
            Locale.Sticky(pDef.Id, pDef.Plural);
            Locale.Sticky(pDef.Id + "_description", pDef.Description);
        }

        /// <summary>Shallow copy of every instance field (assets carry many runtime-only fields that clone() skips).</summary>
        internal static void CopyFields(object pFrom, object pTo)
        {
            for (Type t = pFrom.GetType(); t != null && t != typeof(object); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.IsInitOnly && !f.IsLiteral) f.SetValue(pTo, f.GetValue(pFrom));
        }

        // ---- spawning (spawn menu / FR Units tab) --------------------------------------------------------
        public static int Spawn(SpawnContext pCtx, RaceDef pDef)
        {
            Spawner.LastSpawned.Clear();
            int made = 0;
            int amount = Math.Max(1, pCtx.Amount);
            for (int i = 0; i < amount; i++)
            {
                WorldTile tile = Mfe.Tile(pCtx.Tile.x + Mfe.Rand(-2, 3), pCtx.Tile.y + Mfe.Rand(-2, 3));
                if (tile == null || tile.Type == null || tile.Type.liquid || !tile.isSameIsland(pCtx.Tile)) tile = pCtx.Tile;
                Actor actor = World.world.units.spawnNewUnit(pDef.Id, tile, i == 0, true, 0f, null, false, true);
                if (!Mfe.IsAlive(actor)) continue;
                Spawner.LastSpawned.Add(actor);
                made++;
            }
            pCtx.Result = made > 0 ? "Spawned " + made + " " + (made == 1 ? pDef.Name : pDef.Plural) : "Could not spawn here (click on land).";
            return made;
        }

        // ---- racial palettes and powers ------------------------------------------------------------------
        private static bool IsMagenta(Color32 c) { return c.g < 40 && c.r > 70 && c.b > 70 && Math.Abs(c.r - c.b) < 40; }
        private static bool IsLight(Color32 c) { return c.r > 200 && c.g > 140 && c.b < 120; }

        private static Color32 DarkTint(Color32 c)
        {
            if (c.a == 0 || IsMagenta(c) || IsLight(c)) return c;
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            float r = Mathf.Lerp(c.r, l, 0.65f) * 0.6f, g = Mathf.Lerp(c.g, l, 0.65f) * 0.6f, b = Mathf.Lerp(c.b, l, 0.65f) * 0.6f + 10f;
            return new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), c.a);
        }

        private static Color32 VampireTint(Color32 c)
        {
            if (c.a == 0 || IsMagenta(c)) return c;
            if (IsLight(c)) return c.g > 210 ? new Color32(255, 120, 120, c.a) : new Color32(220, 36, 52, c.a);
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return new Color32((byte)Mathf.Clamp(l * 0.66f + 8f, 0, 255), (byte)Mathf.Clamp(l * 0.5f, 0, 255), (byte)Mathf.Clamp(l * 0.7f + 10f, 0, 255), c.a);
        }

        // ---- the Wild Hunt ----
        private static readonly Color32 IceHi = new Color32(220, 252, 255, 255), Ice = new Color32(143, 230, 250, 255), IceDeep = new Color32(78, 168, 200, 255);

        /// <summary>Elven buildings in the winter storm: dark wood and stone gone black-blue, roofs and leaves frost-white,
        /// lit windows ice-blue.</summary>
        private static Color32 FrostTint(Color32 c)
        {
            if (c.a == 0 || IsMagenta(c)) return c;
            if (IsLight(c)) return c.g > 210 ? IceHi : Ice;
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            bool leafy = c.g > c.r + 12 && c.g > c.b + 6;                  // elven leaves and green roofs turn to frost
            if (leafy || l > 150f)
                return new Color32((byte)Mathf.Clamp(l * 0.78f + 40f, 0, 255), (byte)Mathf.Clamp(l * 0.9f + 44f, 0, 255), (byte)Mathf.Clamp(l * 0.96f + 60f, 0, 255), c.a);
            return new Color32((byte)Mathf.Clamp(l * 0.42f + 8f, 0, 255), (byte)Mathf.Clamp(l * 0.5f + 12f, 0, 255), (byte)Mathf.Clamp(l * 0.66f + 22f, 0, 255), c.a);
        }

        /// <summary>Icicle shards along the roofline every fourth column and a tall ice spire on the highest point.</summary>
        private static void Icicles(Color32[] pPx, int pW, int pH)
        {
            int bestX = -1, bestTop = -1;
            int[] tops = new int[pW];
            for (int x = 0; x < pW; x++)
            {
                tops[x] = -1;
                for (int y = pH - 1; y >= 0; y--)
                    if (pPx[y * pW + x].a > 0) { tops[x] = y; break; }
                if (tops[x] > bestTop) { bestTop = tops[x]; bestX = x; }
            }
            for (int x = 2; x < pW - 1; x += 4)
            {
                if (tops[x] < 2) continue;
                pPx[(tops[x] + 1) * pW + x] = Ice;
                if (x % 8 == 2) pPx[(tops[x] + 2) * pW + x] = IceHi;
            }
            if (bestX >= 0)
            {
                pPx[(bestTop + 1) * pW + bestX] = IceDeep;
                pPx[(bestTop + 2) * pW + bestX] = Ice;
                pPx[(bestTop + 3) * pW + bestX] = Ice;
                pPx[(bestTop + 4) * pW + bestX] = IceHi;
            }
        }

        public static bool IsWildHunt(Actor pActor) { return pActor != null && pActor.asset != null && pActor.asset.id == WildHunt; }

        /// <summary>The storm's cold: blows may slow or freeze the foe, and the rider shakes off frost.</summary>
        private static bool FrostBite(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (pSelf == null || !pSelf.isActor() || pTarget == null || !pTarget.isActor()) return false;
            Actor rider = pSelf.a, foe = pTarget.a;
            if (!Mfe.IsAlive(rider) || !Mfe.IsAlive(foe) || IsWildHunt(foe)) return false;
            try
            {
                float dmg = rider.stats != null ? rider.stats["damage"] : 10f;
                bool chilled = foe.hasStatus("frozen") || foe.hasStatus("slowness");
                foe.getHit(dmg * (chilled ? 0.6f : 0.25f), true, AttackType.Weapon, rider, false, false, true);   // the storm's bite
                if (Mfe.Chance(0.45f)) foe.addStatusEffect("slowness", 4f, true);
                if (Mfe.Chance(0.12f)) foe.addStatusEffect("frozen", 2f, true);
                if (rider.hasStatus("frozen")) rider.finishStatusEffect("frozen");
                if (!Mfe.IsAlive(foe)) rider.restoreHealthPercent(0.3f);           // the hunt feeds on the kill
            }
            catch { }
            return false;
        }

        public static bool IsDarkKnight(Actor pActor) { return pActor != null && pActor.asset != null && pActor.asset.id == DarkKnight; }

        public static int Turned { get; private set; }

        /// <summary>Blood drain: every hit heals the vampire knight and feeds it (blood is their food).</summary>
        private static bool BloodDrain(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (pSelf == null || !pSelf.isActor() || pTarget == null || !pTarget.isActor()) return false;
            Actor vampire = pSelf.a;
            if (!Mfe.IsAlive(vampire) || IsDarkKnight(pTarget.a)) return false;
            int heal = Math.Max(2, (int)(vampire.stats != null ? vampire.stats["damage"] * 0.4f : 3f));
            vampire.restoreHealth(heal);
            try { vampire.addNutritionFromEating(8, false, false); } catch { }
            return false;
        }

        /// <summary>Kill hook: a vampire knight feasts on the slain, and a fallen person may rise as a new vampire knight.</summary>
        public static void OnKill(Actor pKiller, Actor pDead)
        {
            if (!IsDarkKnight(pKiller) || pDead == null || IsDarkKnight(pDead) || !Mfe.IsAlive(pKiller)) return;
            try { pKiller.addNutritionFromEating(100, true, true); } catch { }
            pKiller.restoreHealthPercent(0.25f);
            if (!pDead.isSapient() || pDead.asset == null || !pDead.asset.civ || pDead.current_tile == null) return;
            if (!Mfe.Chance(BloodMoonSystem.Active ? 0.4f : 0.2f)) return;
            Actor risen = World.world.units.spawnNewUnit(DarkKnight, pDead.current_tile, false, true, 0f, null, false, true);
            if (!Mfe.IsAlive(risen)) return;
            if (pKiller.hasCity()) risen.joinCity(pKiller.city);
            Turned++;
            if (Mfe.Chance(0.25f)) Chronicle.Add(Mfe.Name(pDead) + " was bitten by " + Mfe.Name(pKiller) + " and rose again as a vampire knight");
        }
    }
}
