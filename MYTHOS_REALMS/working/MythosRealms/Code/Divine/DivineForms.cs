using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.General;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Draws one 32x32 character sheet per deity and per Dragonkin rank/element,
    /// then exposes it through ActorAsset sprite overrides. The game still runs
    /// the normal unit AI; only the visual layer is replaced.
    /// </summary>
    public static class DivineForms
    {
        public const string Prefix = "divine_form_";
        private const int Size = 32;

        private static readonly Dictionary<string, Sprite> DeitySprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> DragonSprites = new Dictionary<string, Sprite>();
        private static bool _deitiesReady;
        private static bool _dragonReady;

        private enum Hat
        {
            None, Crown, Laurel, Horned, Sun, Jackal, Topknot, Tentacle, Hood, Feather, Halo, Helm
        }

        private enum Weapon
        {
            Staff, Spear, Hammer, Sword, Scythe, Claw, Trident, Orb
        }

        private struct Palette
        {
            public Color32 Skin;
            public Color32 Hair;
            public Color32 Cloth;
            public Color32 ClothDark;
            public Color32 Trim;
            public Color32 Metal;
            public Color32 Glow;
            public Hat Hat;
            public Weapon Weapon;
            public bool Cape;
            public bool Robe;
        }

        public static void RegisterDeities()
        {
            if (_deitiesReady)
            {
                return;
            }
            if (AssetManager.actor_library == null)
            {
                Main.LogWarning("Divine forms skipped: actor library unavailable");
                return;
            }
            _deitiesReady = true;

            int made = 0;
            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                if (deity == null || deity.DeityId == DivineData.TiamatId)
                {
                    continue;
                }
                string formId = FormId(deity.DeityId);
                if (AssetManager.actor_library.get(formId) != null)
                {
                    continue;
                }

                string sourceId = ResolveSpecies(deity.SpeciesId);
                ActorAsset template = AssetManager.actor_library.get(sourceId);
                if (template == null)
                {
                    Main.LogWarning("Divine form skipped: missing species " + sourceId + " for " + deity.DeityId);
                    continue;
                }

                try
                {
                    ActorAsset form = AssetManager.actor_library.clone(formId, sourceId);
                    if (form == null)
                    {
                        Main.LogWarning("Divine form clone returned null for " + deity.DeityId);
                        continue;
                    }

                    Sprite sprite = DeitySprite(deity, i);
                    Configure(form, formId, sprite);
                    AssetManager.actor_library.add(form);
                    InvalidateLibrary();
                    LM.AddToCurrentLocale(formId, deity.DisplayName);
                    LM.AddToCurrentLocale(formId + "_description", deity.SpecialNote);
                    made++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Divine form failed for " + deity.DeityId + ": " + e.Message);
                }
            }

            Main.LogInfo("Divine forms ready: " + made + " deity character sheets");
        }

        public static void RegisterDragonkin()
        {
            if (_dragonReady)
            {
                return;
            }
            if (AssetManager.actor_library == null || AssetManager.actor_library.list == null)
            {
                Main.LogWarning("Dragonkin forms skipped: actor library unavailable");
                return;
            }
            _dragonReady = true;

            for (int r = 0; r < DragonkinRanks.All.Count; r++)
            {
                for (int e = 0; e < DragonkinElements.All.Count; e++)
                {
                    DragonSpriteFor(DragonkinRanks.All[r].Id, DragonkinElements.All[e].Id);
                }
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
                if (asset.has_override_sprite)
                {
                    continue;
                }

                try
                {
                    asset.has_override_sprite = true;
                    asset.get_override_sprite = DragonkinSprite;
                    asset.has_override_avatar_frames = true;
                    asset.get_override_avatar_frames = actor => new[] { DragonkinSprite(actor) };
                    asset.animation_walk_speed = 8f;
                    asset.need_colored_sprite = false;
                    asset.use_phenotypes = false;
                    asset.use_items = false;
                    asset.use_tool_items = false;
                    asset.take_items = false;
                    asset.can_edit_equipment = false;
                    made++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin form failed for " + asset.id + ": " + e.Message);
                }
            }

            Main.LogInfo("Divine forms ready: " + made + " Dragonkin body sheets");
        }

        public static string SpeciesFor(DeityDef deity)
        {
            if (deity == null)
            {
                return "human";
            }
            string formId = FormId(deity.DeityId);
            return AssetManager.actor_library != null && AssetManager.actor_library.get(formId) != null
                ? formId
                : deity.SpeciesId;
        }

        public static bool IsForm(string id)
        {
            return !string.IsNullOrEmpty(id) && id.StartsWith(Prefix, StringComparison.Ordinal);
        }

        private static string FormId(string deityId)
        {
            return Prefix + deityId;
        }

        private static void Configure(ActorAsset form, string formId, Sprite sprite)
        {
            form.id = formId;
            form.name_locale = formId;
            form.has_override_sprite = true;
            form.get_override_sprite = actor => sprite;
            form.has_override_avatar_frames = true;
            form.get_override_avatar_frames = actor => new[] { sprite };
            form.animation_walk_speed = 8f;
            form.need_colored_sprite = false;
            form.use_phenotypes = false;
            form.use_items = false;
            form.use_tool_items = false;
            form.take_items = false;
            form.can_edit_equipment = false;
            form.can_evolve_into_new_species = false;
            form.evolution_id = "";
            form.needs_to_be_explored = false;
            form.has_override_avatar_frames = true;
            form.has_override_sprite = true;
        }

        private static void InvalidateLibrary()
        {
            try
            {
                FieldInfo field = AssetManager.actor_library.GetType().GetField(
                    "_array", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(AssetManager.actor_library, null);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Actor library refresh skipped: " + e.Message);
            }
        }

        private static string ResolveSpecies(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId))
            {
                return "human";
            }
            if (AssetManager.actor_library.get(speciesId) != null)
            {
                return speciesId;
            }
            string prefixed = speciesId.StartsWith("unit_", StringComparison.Ordinal)
                ? speciesId.Substring(5)
                : "unit_" + speciesId;
            return AssetManager.actor_library.get(prefixed) != null ? prefixed : speciesId;
        }

        private static Sprite DeitySprite(DeityDef deity, int index)
        {
            Sprite cached;
            if (DeitySprites.TryGetValue(deity.DeityId, out cached))
            {
                return cached;
            }

            Color32[] pixels = NewCanvas();
            Palette palette = PaletteFor(deity, index);
            DrawHumanoid(pixels, palette, deity, index);
            Sprite sprite = ToSprite(pixels, FormId(deity.DeityId));
            DeitySprites[deity.DeityId] = sprite;
            return sprite;
        }

        private static Sprite DragonkinSprite(Actor actor)
        {
            string rank = "dragon_adult";
            string element = "fire";
            if (actor != null)
            {
                if (actor.hasTrait(DivineData.TiamatTraitId))
                {
                    rank = DragonkinRanks.God;
                    element = "void";
                }
                else
                {
                    string foundRank = DragonkinVisual.RankOf(actor);
                    string foundElement = DragonkinVisual.ElementOf(actor);
                    if (!string.IsNullOrEmpty(foundRank)) rank = foundRank;
                    if (!string.IsNullOrEmpty(foundElement)) element = foundElement;
                }
            }

            return DragonSpriteFor(rank, element);
        }

        private static Sprite DragonSpriteFor(string rank, string element)
        {
            string key = rank + "|" + element;
            Sprite cached;
            if (DragonSprites.TryGetValue(key, out cached))
            {
                return cached;
            }

            Color32[] pixels = NewCanvas();
            DrawDragonkin(pixels, rank, element);
            Sprite sprite = ToSprite(pixels, "divine_dragonkin_" + rank + "_" + element);
            DragonSprites[key] = sprite;
            return sprite;
        }

        private static Palette PaletteFor(DeityDef deity, int index)
        {
            Palette p = new Palette();
            p.Skin = C(224, 178, 138);
            p.Hair = C(42, 32, 26);
            p.Cloth = C(78, 104, 146);
            p.ClothDark = C(38, 52, 78);
            p.Trim = C(224, 190, 84);
            p.Metal = C(168, 178, 194);
            p.Glow = C(255, 232, 140);
            p.Hat = Hat.None;
            p.Weapon = Weapon.Staff;
            p.Cape = false;
            p.Robe = false;

            string mythos = deity.Mythos ?? "";
            if (mythos == "Greek")
            {
                p.Cloth = C(232, 238, 248);
                p.ClothDark = C(168, 182, 204);
                p.Trim = C(232, 196, 88);
                p.Metal = C(198, 210, 224);
                p.Glow = C(255, 236, 150);
                p.Hat = Hat.Laurel;
                p.Weapon = Weapon.Spear;
                p.Cape = true;
            }
            else if (mythos == "Norse")
            {
                p.Cloth = C(66, 98, 142);
                p.ClothDark = C(34, 54, 82);
                p.Trim = C(198, 212, 226);
                p.Metal = C(150, 166, 184);
                p.Glow = C(142, 218, 255);
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Hammer;
                p.Cape = true;
            }
            else if (mythos == "Egyptian")
            {
                p.Cloth = C(238, 226, 188);
                p.ClothDark = C(176, 154, 106);
                p.Trim = C(230, 190, 62);
                p.Metal = C(214, 176, 64);
                p.Glow = C(255, 216, 96);
                p.Skin = C(186, 122, 74);
                p.Hat = Hat.Sun;
                p.Weapon = Weapon.Staff;
                p.Cape = true;
            }
            else if (mythos == "Japanese" || mythos == "Shinto")
            {
                p.Cloth = C(244, 240, 232);
                p.ClothDark = C(184, 64, 64);
                p.Trim = C(208, 72, 72);
                p.Metal = C(184, 194, 206);
                p.Glow = C(255, 188, 160);
                p.Hat = Hat.Topknot;
                p.Weapon = Weapon.Sword;
                p.Cape = true;
            }
            else if (mythos == "Chinese" || mythos == "Chinese Fiction")
            {
                p.Cloth = C(176, 42, 42);
                p.ClothDark = C(112, 24, 28);
                p.Trim = C(240, 196, 64);
                p.Metal = C(216, 178, 64);
                p.Glow = C(255, 216, 96);
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Staff;
                p.Cape = true;
            }
            else if (mythos == "Hindu")
            {
                p.Cloth = C(232, 144, 48);
                p.ClothDark = C(160, 82, 28);
                p.Trim = C(244, 214, 96);
                p.Metal = C(224, 184, 64);
                p.Glow = C(255, 232, 128);
                p.Skin = C(172, 112, 68);
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Trident;
                p.Cape = true;
            }
            else if (mythos == "Cthulhu" || mythos == "Cthulhu/Lovecraft" || mythos == "Outer")
            {
                p.Cloth = C(58, 34, 82);
                p.ClothDark = C(28, 16, 42);
                p.Trim = C(160, 96, 208);
                p.Metal = C(104, 84, 122);
                p.Glow = C(210, 130, 255);
                p.Skin = C(116, 84, 132);
                p.Hat = Hat.Tentacle;
                p.Weapon = Weapon.Orb;
                p.Cape = true;
            }
            else if (mythos == "Vodou")
            {
                p.Cloth = C(38, 28, 46);
                p.ClothDark = C(18, 12, 24);
                p.Trim = C(214, 190, 150);
                p.Metal = C(132, 120, 104);
                p.Glow = C(190, 120, 255);
                p.Skin = C(120, 82, 58);
                p.Hat = Hat.Hood;
                p.Weapon = Weapon.Staff;
                p.Cape = true;
            }
            else if (mythos == "Celtic")
            {
                p.Cloth = C(42, 92, 62);
                p.ClothDark = C(24, 54, 36);
                p.Trim = C(210, 176, 82);
                p.Metal = C(160, 174, 154);
                p.Glow = C(142, 255, 176);
                p.Hat = Hat.Laurel;
                p.Weapon = Weapon.Spear;
                p.Cape = true;
            }
            else if (mythos == "Persian")
            {
                p.Cloth = C(30, 78, 92);
                p.ClothDark = C(16, 44, 54);
                p.Trim = C(226, 184, 76);
                p.Metal = C(196, 174, 104);
                p.Glow = C(255, 214, 128);
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Spear;
                p.Cape = true;
            }
            else if (mythos == "African")
            {
                p.Cloth = C(156, 88, 38);
                p.ClothDark = C(96, 52, 24);
                p.Trim = C(232, 190, 84);
                p.Metal = C(184, 142, 72);
                p.Glow = C(255, 210, 120);
                p.Skin = C(120, 78, 52);
                p.Hat = Hat.Feather;
                p.Weapon = Weapon.Staff;
                p.Cape = true;
            }
            else if (mythos == "Middle-earth")
            {
                p.Cloth = C(42, 42, 50);
                p.ClothDark = C(20, 20, 26);
                p.Trim = C(162, 50, 50);
                p.Metal = C(118, 118, 128);
                p.Glow = C(255, 82, 50);
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Sword;
                p.Cape = true;
            }
            else if (mythos == "Warhammer" || mythos == "Warhammer 40k")
            {
                p.Cloth = C(112, 18, 18);
                p.ClothDark = C(62, 10, 12);
                p.Trim = C(212, 168, 64);
                p.Metal = C(136, 106, 86);
                p.Glow = C(255, 54, 32);
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Hammer;
                p.Cape = true;
            }
            else if (mythos == "Roman")
            {
                p.Cloth = C(242, 238, 226);
                p.ClothDark = C(180, 172, 154);
                p.Trim = C(214, 172, 66);
                p.Metal = C(196, 204, 214);
                p.Glow = C(255, 232, 148);
                p.Hat = Hat.Laurel;
                p.Weapon = Weapon.Spear;
                p.Cape = true;
            }
            else if (mythos == "Slavic")
            {
                p.Cloth = C(226, 232, 242);
                p.ClothDark = C(146, 164, 188);
                p.Trim = C(128, 184, 230);
                p.Metal = C(168, 180, 196);
                p.Glow = C(170, 226, 255);
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Hammer;
                p.Cape = true;
            }
            else if (mythos == "Aztec")
            {
                p.Cloth = C(42, 106, 74);
                p.ClothDark = C(24, 62, 46);
                p.Trim = C(224, 176, 64);
                p.Metal = C(168, 136, 64);
                p.Glow = C(96, 255, 176);
                p.Skin = C(186, 122, 82);
                p.Hat = Hat.Feather;
                p.Weapon = Weapon.Spear;
                p.Cape = true;
            }
            else if (mythos == "Mesopotamian")
            {
                p.Cloth = C(42, 74, 122);
                p.ClothDark = C(22, 40, 70);
                p.Trim = C(208, 176, 80);
                p.Metal = C(160, 172, 188);
                p.Glow = C(96, 192, 255);
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Claw;
                p.Cape = true;
            }
            else if (mythos == "Star Wars")
            {
                p.Cloth = C(28, 20, 28);
                p.ClothDark = C(12, 8, 12);
                p.Trim = C(168, 32, 48);
                p.Metal = C(82, 82, 92);
                p.Glow = C(255, 40, 40);
                p.Hat = Hat.Hood;
                p.Weapon = Weapon.Sword;
                p.Cape = true;
            }

            if (deity.GodRank == "primordial" || deity.GodRank == "outer_god" || deity.GodRank == "father_of_gods")
            {
                p.Cape = true;
                p.Trim = p.Glow;
            }
            if (deity.Alignment == "evil")
            {
                p.Cloth = Shade(p.Cloth, 0.62f);
                p.ClothDark = Shade(p.ClothDark, 0.60f);
                p.Trim = Shade(p.Trim, 0.82f);
            }

            string id = deity.DeityId ?? "";
            if (id.IndexOf("zeus", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("jupiter", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("perun", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Spear;
            }
            if (id.IndexOf("thor", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("khorne", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Weapon = Weapon.Hammer;
            }
            if (id.IndexOf("hades", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("anubis", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("baron", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Weapon = Weapon.Scythe;
                p.Hat = Hat.Jackal;
            }
            if (id.IndexOf("athena", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("odin", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("ares", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Weapon = Weapon.Spear;
                p.Hat = Hat.Helm;
            }
            if (id.IndexOf("loki", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Claw;
            }
            if (id.IndexOf("amaterasu", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Sun;
                p.Weapon = Weapon.Orb;
            }
            if (id.IndexOf("susanoo", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Sword;
            }
            if (id.IndexOf("izanagi", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("izanami", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Staff;
            }
            if (id.IndexOf("pangu", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Hammer;
            }
            if (id.IndexOf("nuwa", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Orb;
            }
            if (id.IndexOf("jade", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Staff;
            }
            if (id.IndexOf("shiva", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Trident;
            }
            if (id.IndexOf("vishnu", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Halo;
                p.Weapon = Weapon.Orb;
            }
            if (id.IndexOf("azathoth", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Tentacle;
                p.Weapon = Weapon.Orb;
            }
            if (id.IndexOf("nyarlathotep", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Tentacle;
                p.Weapon = Weapon.Claw;
            }
            if (id.IndexOf("cthulhu", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Tentacle;
                p.Weapon = Weapon.Claw;
            }
            if (id.IndexOf("melkor", StringComparison.OrdinalIgnoreCase) >= 0
                || id.IndexOf("sauron", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Sword;
            }
            if (id.IndexOf("tzeentch", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Hood;
                p.Weapon = Weapon.Orb;
            }
            if (id.IndexOf("quetzalcoatl", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Feather;
                p.Weapon = Weapon.Staff;
            }
            if (id.IndexOf("tiamat", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Horned;
                p.Weapon = Weapon.Claw;
            }
            if (id.IndexOf("wukong", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Crown;
                p.Weapon = Weapon.Staff;
            }
            if (id.IndexOf("sidious", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Hood;
                p.Weapon = Weapon.Sword;
            }
            if (id.IndexOf("emperor", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                p.Hat = Hat.Halo;
                p.Weapon = Weapon.Sword;
            }

            p.Cloth = Shade(p.Cloth, 0.90f + (index % 5) * 0.04f);
            p.Trim = Shade(p.Trim, 0.92f + (index % 3) * 0.05f);
            return p;
        }

        private static void DrawHumanoid(Color32[] pixels, Palette p, DeityDef deity, int index)
        {
            Color32 shadow = new Color32(0, 0, 0, 90);
            Ellipse(pixels, 16f, 3f, 9f, 2f, shadow);

            if (p.Cape)
            {
                Triangle(pixels, 8, 8, 24, 8, 16, 23, Shade(p.ClothDark, 0.86f));
            }

            if (p.Robe)
            {
                Triangle(pixels, 11, 3, 21, 3, 16, 22, p.Cloth);
                Rect(pixels, 11, 10, 20, 20, p.Cloth);
            }
            else
            {
                Rect(pixels, 12, 4, 15, 12, p.ClothDark);
                Rect(pixels, 17, 4, 20, 12, p.ClothDark);
                Rect(pixels, 11, 3, 15, 6, p.Metal);
                Rect(pixels, 17, 3, 21, 6, p.Metal);
                Rect(pixels, 11, 10, 20, 20, p.Cloth);
            }

            Rect(pixels, 8, 12, 10, 19, p.Cloth);
            Rect(pixels, 21, 12, 23, 19, p.Cloth);
            Rect(pixels, 8, 10, 10, 12, p.Skin);
            Rect(pixels, 21, 10, 23, 12, p.Skin);
            Rect(pixels, 12, 17, 19, 19, p.Trim);
            Rect(pixels, 12, 10, 19, 11, p.Metal);

            Ellipse(pixels, 15.5f, 24f, 4f, 5f, p.Skin);
            Rect(pixels, 12, 27, 19, 29, p.Hair);
            Rect(pixels, 11, 24, 12, 27, p.Hair);
            Rect(pixels, 19, 24, 20, 27, p.Hair);
            Set(pixels, 14, 25, p.Glow);
            Set(pixels, 18, 25, p.Glow);

            DrawHat(pixels, p);
            DrawWeapon(pixels, p);
            DrawAccent(pixels, p, deity, index);
        }

        private static void DrawHat(Color32[] pixels, Palette p)
        {
            switch (p.Hat)
            {
                case Hat.Crown:
                    Rect(pixels, 11, 28, 20, 29, p.Trim);
                    for (int x = 11; x <= 20; x += 3)
                    {
                        Rect(pixels, x, 29, x + 1, 31, p.Trim);
                        Set(pixels, x, 31, p.Glow);
                    }
                    Set(pixels, 15, 29, p.Glow);
                    Set(pixels, 16, 29, p.Glow);
                    break;
                case Hat.Laurel:
                    Line(pixels, 11, 27, 8, 30, p.Trim);
                    Line(pixels, 8, 30, 10, 31, p.Trim);
                    Line(pixels, 20, 27, 23, 30, p.Trim);
                    Line(pixels, 23, 30, 21, 31, p.Trim);
                    Set(pixels, 10, 30, p.Glow);
                    Set(pixels, 21, 30, p.Glow);
                    break;
                case Hat.Horned:
                    Line(pixels, 12, 28, 7, 31, p.Metal);
                    Line(pixels, 19, 28, 24, 31, p.Metal);
                    Set(pixels, 6, 31, p.Glow);
                    Set(pixels, 25, 31, p.Glow);
                    break;
                case Hat.Sun:
                    Ellipse(pixels, 15.5f, 29f, 6f, 2f, p.Glow);
                    Rect(pixels, 12, 27, 19, 29, p.Trim);
                    break;
                case Hat.Jackal:
                    Triangle(pixels, 11, 28, 13, 32, 14, 28, p.ClothDark);
                    Triangle(pixels, 18, 28, 19, 32, 21, 28, p.ClothDark);
                    Rect(pixels, 12, 27, 19, 29, p.Trim);
                    break;
                case Hat.Topknot:
                    Rect(pixels, 14, 29, 17, 31, p.Hair);
                    Rect(pixels, 13, 30, 18, 31, p.Trim);
                    break;
                case Hat.Tentacle:
                    Line(pixels, 12, 28, 7, 31, p.Trim);
                    Line(pixels, 19, 28, 24, 31, p.Trim);
                    Line(pixels, 11, 27, 5, 29, p.ClothDark);
                    Line(pixels, 20, 27, 26, 29, p.ClothDark);
                    Set(pixels, 6, 31, p.Glow);
                    Set(pixels, 25, 31, p.Glow);
                    break;
                case Hat.Hood:
                    Triangle(pixels, 9, 29, 22, 29, 15, 32, p.ClothDark);
                    Rect(pixels, 12, 26, 19, 28, p.ClothDark);
                    break;
                case Hat.Feather:
                    Line(pixels, 15, 29, 20, 32, p.Trim);
                    Line(pixels, 16, 29, 21, 31, p.Glow);
                    break;
                case Hat.Halo:
                    Ellipse(pixels, 15.5f, 30f, 5f, 1f, p.Glow);
                    Rect(pixels, 12, 27, 19, 29, p.Trim);
                    break;
                case Hat.Helm:
                    Rect(pixels, 11, 27, 20, 30, p.Metal);
                    Rect(pixels, 12, 25, 19, 27, p.ClothDark);
                    Rect(pixels, 13, 29, 18, 30, p.Trim);
                    Set(pixels, 13, 26, p.Glow);
                    Set(pixels, 18, 26, p.Glow);
                    break;
            }
        }

        private static void DrawWeapon(Color32[] pixels, Palette p)
        {
            switch (p.Weapon)
            {
                case Weapon.Spear:
                    Line(pixels, 27, 4, 27, 27, p.Metal);
                    Triangle(pixels, 25, 27, 29, 27, 27, 32, p.Trim);
                    break;
                case Weapon.Hammer:
                    Line(pixels, 27, 5, 27, 26, p.Metal);
                    Rect(pixels, 23, 25, 31, 28, p.Metal);
                    Rect(pixels, 24, 26, 30, 27, p.Trim);
                    break;
                case Weapon.Sword:
                    Line(pixels, 27, 6, 27, 25, p.Metal);
                    Line(pixels, 25, 23, 29, 23, p.Trim);
                    Set(pixels, 27, 6, p.Glow);
                    break;
                case Weapon.Scythe:
                    Line(pixels, 27, 5, 27, 25, p.Metal);
                    Line(pixels, 27, 25, 31, 28, p.Trim);
                    Line(pixels, 31, 28, 28, 30, p.Trim);
                    break;
                case Weapon.Claw:
                    Line(pixels, 23, 12, 28, 15, p.Glow);
                    Line(pixels, 23, 14, 29, 17, p.Glow);
                    Line(pixels, 23, 16, 28, 19, p.Glow);
                    break;
                case Weapon.Trident:
                    Line(pixels, 27, 5, 27, 27, p.Metal);
                    Line(pixels, 24, 27, 24, 31, p.Trim);
                    Line(pixels, 27, 27, 27, 31, p.Trim);
                    Line(pixels, 30, 27, 30, 31, p.Trim);
                    break;
                case Weapon.Orb:
                    Ellipse(pixels, 27f, 28f, 4f, 4f, p.Trim);
                    Ellipse(pixels, 27f, 28f, 2f, 2f, p.Glow);
                    break;
                default:
                    Line(pixels, 27, 5, 27, 26, p.Metal);
                    Ellipse(pixels, 27f, 29f, 3f, 3f, p.Glow);
                    break;
            }
        }

        private static void DrawAccent(Color32[] pixels, Palette p, DeityDef deity, int index)
        {
            int h = Hash(deity.DeityId + "|" + index);
            if ((h & 3) == 0)
            {
                Set(pixels, 9, 20, p.Glow);
                Set(pixels, 22, 20, p.Glow);
            }
            if ((h & 7) == 0)
            {
                Rect(pixels, 12, 12, 19, 13, p.Glow);
            }
            if (deity.Alignment == "evil")
            {
                Set(pixels, 12, 23, p.Glow);
                Set(pixels, 19, 23, p.Glow);
            }
        }

        private static void DrawDragonkin(Color32[] pixels, string rankId, string elementId)
        {
            DragonkinRankDef rank = DragonkinRanks.Get(rankId);
            DragonkinElementDef element = DragonkinElements.Get(elementId);
            int tier = 0;
            if (rank != null)
            {
                if (rank.Id == DragonkinRanks.God) tier = 5;
                else if (rank.Id == DragonkinRanks.King) tier = 4;
                else if (rank.Id == DragonkinRanks.Superior) tier = 3;
                else if (rank.Id == DragonkinRanks.Elder) tier = 2;
                else if (rank.Id == DragonkinRanks.Adult) tier = 1;
            }

            Color32 aura = element != null ? Parse(element.AuraHex, C(255, 180, 80)) : C(255, 180, 80);
            Color32 breath = element != null ? Parse(element.BreathHex, C(255, 120, 40)) : C(255, 120, 40);
            Color32 icon = element != null ? Parse(element.IconHex, C(180, 40, 40)) : C(180, 40, 40);
            Color32 scale = Shade(icon, 0.72f);
            Color32 dark = Shade(icon, 0.38f);
            Color32 metal = Shade(aura, 0.82f);

            Ellipse(pixels, 16f, 3f, 9f, 2f, new Color32(0, 0, 0, 100));

            if (tier >= 2)
            {
                Triangle(pixels, 11, 12, 1, 20, 11, 24, Shade(aura, 0.66f));
                Triangle(pixels, 21, 12, 31, 20, 21, 24, Shade(aura, 0.66f));
                Line(pixels, 11, 12, 3, 20, dark);
                Line(pixels, 21, 12, 29, 20, dark);
            }
            if (tier >= 4)
            {
                Triangle(pixels, 12, 14, 4, 25, 12, 24, Shade(aura, 0.52f));
                Triangle(pixels, 20, 14, 28, 25, 20, 24, Shade(aura, 0.52f));
            }

            Line(pixels, 22, 7, 29, 5, scale);
            Line(pixels, 29, 5, 31, 8, scale);

            int top = Mathf.Min(16 + tier, 18);
            Rect(pixels, 12, 4, 15, top - 7, dark);
            Rect(pixels, 17, 4, 20, top - 7, dark);
            Rect(pixels, 11, 3, 15, 5, metal);
            Rect(pixels, 17, 3, 21, 5, metal);
            Rect(pixels, 11, top - 8, 20, top, scale);
            Rect(pixels, 12, top - 5, 19, top - 3, breath);

            Rect(pixels, 8, top - 7, 10, top, scale);
            Rect(pixels, 21, top - 7, 23, top, scale);
            Rect(pixels, 8, top - 9, 10, top - 7, dark);
            Rect(pixels, 21, top - 9, 23, top - 7, dark);

            Ellipse(pixels, 15.5f, top + 4f, 4f, 4f, scale);
            Rect(pixels, 13, top + 2, 19, top + 5, dark);
            Set(pixels, 13, top + 5, aura);
            Set(pixels, 18, top + 5, aura);

            if (tier >= 1)
            {
                Line(pixels, 12, top + 7, 8, top + 11, metal);
                Line(pixels, 19, top + 7, 23, top + 11, metal);
            }
            if (tier >= 3)
            {
                Line(pixels, 12, top + 7, 6, top + 13, aura);
                Line(pixels, 19, top + 7, 25, top + 13, aura);
            }
            if (tier >= 5)
            {
                Line(pixels, 15, top + 8, 15, top + 13, aura);
                Line(pixels, 16, top + 8, 16, top + 13, aura);
            }

            if (elementId == "fire")
            {
                Line(pixels, 10, top - 3, 7, top + 2, breath);
                Line(pixels, 21, top - 3, 24, top + 2, breath);
            }
            else if (elementId == "ice")
            {
                Line(pixels, 9, top + 1, 6, top + 5, aura);
                Line(pixels, 22, top + 1, 25, top + 5, aura);
            }
            else if (elementId == "lightning")
            {
                Line(pixels, 6, top + 2, 10, top + 6, aura);
                Line(pixels, 10, top + 6, 7, top + 9, aura);
            }
            else if (elementId == "earth")
            {
                Rect(pixels, 9, top - 6, 11, top - 2, dark);
                Rect(pixels, 20, top - 6, 22, top - 2, dark);
            }
            else if (elementId == "water")
            {
                Line(pixels, 23, top - 5, 27, top - 8, aura);
                Line(pixels, 27, top - 8, 29, top - 5, aura);
            }
            else if (elementId == "wind")
            {
                Line(pixels, 8, top + 1, 4, top + 6, aura);
                Line(pixels, 23, top + 1, 27, top + 6, aura);
                Set(pixels, 3, top + 7, aura);
                Set(pixels, 28, top + 7, aura);
            }
            else if (elementId == "shadow")
            {
                Set(pixels, 12, top + 4, C(30, 10, 40));
                Set(pixels, 19, top + 4, C(30, 10, 40));
            }
            else if (elementId == "light")
            {
                Ellipse(pixels, 15.5f, top + 10f, 4f, 1f, aura);
            }
            else if (elementId == "poison")
            {
                Set(pixels, 10, top - 4, aura);
                Set(pixels, 21, top - 4, aura);
                Set(pixels, 10, top - 5, breath);
                Set(pixels, 21, top - 5, breath);
            }
            else if (elementId == "nature")
            {
                Line(pixels, 9, top + 1, 6, top + 4, C(80, 180, 70));
                Line(pixels, 22, top + 1, 25, top + 4, C(80, 180, 70));
            }
            else if (elementId == "void")
            {
                Set(pixels, 7, top + 8, aura);
                Set(pixels, 24, top + 8, aura);
                Set(pixels, 12, top + 12, aura);
                Set(pixels, 19, top + 12, aura);
            }
        }

        private static Color32[] NewCanvas()
        {
            return new Color32[Size * Size];
        }

        private static Sprite ToSprite(Color32[] pixels, string name)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 2f);
            sprite.name = name;
            return sprite;
        }

        private static void Set(Color32[] pixels, int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size)
            {
                return;
            }
            int at = y * Size + x;
            if (color.a >= 255)
            {
                pixels[at] = color;
                return;
            }
            Color32 old = pixels[at];
            float a = color.a / 255f;
            pixels[at] = new Color32(
                (byte)(color.r * a + old.r * (1f - a)),
                (byte)(color.g * a + old.g * (1f - a)),
                (byte)(color.b * a + old.b * (1f - a)),
                (byte)Mathf.Min(255f, color.a + old.a * (1f - a)));
        }

        private static void Rect(Color32[] pixels, int x0, int y0, int x1, int y1, Color32 color)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Set(pixels, x, y, color);
                }
            }
        }

        private static void Ellipse(Color32[] pixels, float cx, float cy, float rx, float ry, Color32 color)
        {
            int x0 = Mathf.FloorToInt(cx - rx);
            int x1 = Mathf.CeilToInt(cx + rx);
            int y0 = Mathf.FloorToInt(cy - ry);
            int y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) / Mathf.Max(0.001f, rx);
                    float dy = (y - cy) / Mathf.Max(0.001f, ry);
                    if (dx * dx + dy * dy <= 1f)
                    {
                        Set(pixels, x, y, color);
                    }
                }
            }
        }

        private static void Line(Color32[] pixels, int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            while (true)
            {
                Set(pixels, x0, y0, color);
                if (x0 == x1 && y0 == y1)
                {
                    break;
                }
                int e2 = err * 2;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        private static void Triangle(Color32[] pixels, int ax, int ay, int bx, int by, int cx, int cy, Color32 color)
        {
            int minX = Mathf.Min(ax, Mathf.Min(bx, cx));
            int maxX = Mathf.Max(ax, Mathf.Max(bx, cx));
            int minY = Mathf.Min(ay, Mathf.Min(by, cy));
            int maxY = Mathf.Max(ay, Mathf.Max(by, cy));
            float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            if (Mathf.Abs(area) < 0.001f)
            {
                return;
            }
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float w0 = ((bx - ax) * (y - ay) - (by - ay) * (x - ax)) / area;
                    float w1 = ((cx - bx) * (y - by) - (cy - by) * (x - bx)) / area;
                    float w2 = ((ax - cx) * (y - cy) - (ay - cy) * (x - cx)) / area;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f)
                    {
                        Set(pixels, x, y, color);
                    }
                }
            }
        }

        private static Color32 Parse(string hex, Color32 fallback)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? (Color32)color : fallback;
        }

        private static Color32 C(int r, int g, int b)
        {
            return new Color32((byte)r, (byte)g, (byte)b, 255);
        }

        private static Color32 Shade(Color32 color, float factor)
        {
            return new Color32(
                (byte)Mathf.Clamp(color.r * factor, 0f, 255f),
                (byte)Mathf.Clamp(color.g * factor, 0f, 255f),
                (byte)Mathf.Clamp(color.b * factor, 0f, 255f),
                color.a);
        }

        private static int Hash(string value)
        {
            unchecked
            {
                int hash = (int)2166136261;
                for (int i = 0; i < value.Length; i++)
                {
                    hash = (hash ^ value[i]) * 16777619;
                }
                return hash & 0x7fffffff;
            }
        }
    }
}
