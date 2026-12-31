using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using NeoModLoader.utils;
using UnityEngine;

namespace MedievalFantasy
{
    public enum HatStyle { None, Pointed, Brim, Cap, Hood, Helmet, Band, Leaf, Turban, Horned, Feather, Circlet, Antlers, Hair }

    /// <summary>How a profession looks: clothing colours on the body and headgear on the head.</summary>
    public sealed class UnitLook
    {
        public string Id;
        /// <summary>Clothing ramp, light to dark (replaces the kingdom-colour mask on the body).</summary>
        public Color32[] Garment;
        /// <summary>Armor: the brightest mask shades stay kingdom-coloured (a tabard), the rest become Garment.</summary>
        public bool Tabard;
        /// <summary>Long robe: legs are covered by the garment.</summary>
        public bool Robe;
        /// <summary>Leather apron over the lower body.</summary>
        public bool Apron;
        public HatStyle Hat;
        public Color32[] HatColors;
        /// <summary>Accent pixel on the hat (star, feather, plume, gem).</summary>
        public Color32 Accent;
        public bool HasAccent;
        /// <summary>A cape down the back (promoted adventurer classes): CapeColors = (cloth, lining).</summary>
        public bool Cape;
        public Color32[] CapeColors;
        /// <summary>Two swords slung across the back, their hilts over the shoulder (a steel blade and a silver one).</summary>
        public bool BackSwords;
        /// <summary>Helmet-type headgear: drawn on the race's warrior helmet head, recoloured in HatColors.</summary>
        public bool Helm { get { return Hat == HatStyle.Helmet || Hat == HatStyle.Horned; } }
        /// <summary>Species this look is generated for; null means every profession race.</summary>
        public string[] Species;
    }

    /// <summary>
    /// Profession looks for the four main races (human, orc, elf, dwarf), the same way vanilla dresses warriors and kings.
    ///
    /// Vanilla picks a unit's body sheet in ActorTextureSubAsset.getUnitTexturePath (citizen skin, warrior skin, king...)
    /// and its head in Actor.checkSpriteHead (normal head, warrior helmet, crown). At world load this class reads each of
    /// the race's own body sheets and heads from the game and makes a recoloured/outfitted copy per profession (robes,
    /// aprons, armor with a kingdom tabard; hats, hoods and helmets), registers the bodies with NML's resource tree under
    /// "mfe_units/...", and two Harmony postfixes swap them in for units holding that profession. Nothing from the game's
    /// files is copied into the mod: the variants are generated in memory from the installed game every session.
    /// Kings, leaders, babies and zombies keep their vanilla look.
    /// </summary>
    public static class UnitLooks
    {
        public static readonly string[] Races = { "human", "orc", "elf", "dwarf", "demon", "dragon", "dragonkin", "rat" };

        private static readonly Dictionary<string, UnitLook> _looks = new Dictionary<string, UnitLook>();
        /// <summary>actor id → look id (written on the main thread, read by render jobs).</summary>
        private static readonly ConcurrentDictionary<long, string> _actorLook = new ConcurrentDictionary<long, string>();
        /// <summary>vanilla body path → (look → generated body path). Read-only once built.</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> _bodies = new Dictionary<string, Dictionary<string, string>>();
        /// <summary>"base path|look|m/f/w" → generated head.</summary>
        private static readonly Dictionary<string, Sprite> _heads = new Dictionary<string, Sprite>();
        private static readonly Dictionary<Texture, Color32[]> _texCache = new Dictionary<Texture, Color32[]>();
        /// <summary>Race looks (RaceLibrary races): vanilla body path -> (race id -> generated body path).</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> _raceBodies = new Dictionary<string, Dictionary<string, string>>();
        /// <summary>race id -> (vanilla head sprite -> race head).</summary>
        private static readonly Dictionary<string, Dictionary<Sprite, Sprite>> _raceHeads = new Dictionary<string, Dictionary<Sprite, Sprite>>();
        private static volatile bool _ready;
        private static bool _building;

        public static bool Ready { get { return _ready; } }

        static UnitLooks()
        {
            Color32[] steel = Ramp("e4e8ee", "b4bcc8", "848c9c", "565c6a");
            Color32[] gold = Ramp("fff0a0", "f2c43a", "c08a1e", "805410");
            Color32[] white = Ramp("ffffff", "e6e4dc", "c2beb2", "8c887e");
            Color32[] darkIron = Ramp("9a9ca8", "6e707c", "4c4e58", "30323a");
            L("farmer", Ramp("e8c878", "c89c50", "9a7034", "6a4a20"), HatStyle.Brim, Ramp("f4dc8a", "dcb85c", "b08a3a", "7a5c24"));
            L("woodcutter", Ramp("d65a4a", "aa3a32", "7c2622", "521814"), HatStyle.Cap, Ramp("d65a4a", "aa3a32", "7c2622", "521814"));
            L("miner", Ramp("a88a6a", "806648", "5c4632", "3a2c20"), HatStyle.Helmet, Ramp("f6d65a", "d8aa2a", "a07818", "604610"), "ffffe0");
            L("fisherman", Ramp("7ab0e0", "4c84c0", "345e94", "223e66"), HatStyle.Brim, Ramp("f0e6b4", "d4c48a", "a89660", "786a40"));
            L("hunter", Ramp("8cae5a", "62883c", "466428", "2c4218"), HatStyle.Cap, Ramp("8cae5a", "62883c", "466428", "2c4218"), "e04040");
            L("herbalist", Ramp("a8dc78", "7cbc50", "589238", "386624"), HatStyle.Leaf, Ramp("b4f080", "7cd050", "4c9a30", "2c6420"), "ff8ad0");
            L("builder", Ramp("d8b888", "b08c5c", "86663e", "5a4428"), HatStyle.Cap, Ramp("f0c040", "d09a20", "9a6c14", "60420c"));
            L("mason", Ramp("c4c4bc", "9c9c94", "74746e", "4c4c48"), HatStyle.Band, Ramp("e8e4d8", "c4beb0", "948e80", "64604e"));
            L("carpenter", Ramp("c09468", "966c44", "6e4c2e", "4a321e"), HatStyle.Band, Ramp("c09468", "966c44", "6e4c2e", "4a321e"));
            L("blacksmith", Ramp("8a8c94", "64666e", "46484e", "2c2e32"), HatStyle.Band, Ramp("3a3a3e", "2a2a2e", "1e1e22", "121214")).Apron = true;
            L("armorer", darkIron, HatStyle.Band, Ramp("6a4a32", "4e3624", "38261a", "241810")).Apron = true;
            L("tailor", Ramp("c8a0ec", "a274d4", "7a50aa", "54347a"), HatStyle.Cap, Ramp("c8a0ec", "a274d4", "7a50aa", "54347a"), "ffd040");
            L("alchemist", Ramp("7cd8b4", "4cb48c", "348866", "205c44"), HatStyle.Hood, Ramp("7cd8b4", "4cb48c", "348866", "205c44"), "c0ff60").Robe = true;
            L("merchant", Ramp("e05454", "b4343a", "84222a", "58141c"), HatStyle.Brim, Ramp("e05454", "b4343a", "84222a", "58141c"), "fff080");
            L("trader", Ramp("e8d8a8", "c8b47c", "9c8656", "6c5a38"), HatStyle.Turban, Ramp("f4ece0", "dcd0bc", "b0a28a", "7c705c"), "40a0e0");
            L("guard", darkIron, HatStyle.Helmet, darkIron).Tabard = true;
            L("warrior", Ramp("a87c58", "84603e", "604428", "402c18"), HatStyle.Helmet, steel).Tabard = true;
            L("knight", steel, HatStyle.Helmet, steel, "ff00ff").Tabard = true;
            L("archer", Ramp("a4b46a", "7c8c48", "5a6630", "3a421e"), HatStyle.Cap, Ramp("6c8c3a", "4e6a28", "38501c", "243412"), "f0f0f0").Tabard = true;
            L("ranger", Ramp("6c8c4a", "4c6a32", "344a22", "223216"), HatStyle.Hood, Ramp("6c8c4a", "4c6a32", "344a22", "223216")).Tabard = true;
            L("paladin", white, HatStyle.Helmet, gold, "ffe040").Tabard = true;
            L("royal_guard", gold, HatStyle.Helmet, gold, "ff00ff").Tabard = true;
            L("mage", Ramp("a87ce8", "7e52c8", "5a3696", "3a2264"), HatStyle.Pointed, Ramp("a87ce8", "7e52c8", "5a3696", "3a2264"), "fff060").Robe = true;
            L("wizard", Ramp("6a9cf0", "4672d0", "30509c", "1e3468"), HatStyle.Pointed, Ramp("6a9cf0", "4672d0", "30509c", "1e3468"), "ffffff").Robe = true;
            L("priest", white, HatStyle.Hood, white, "f2c43a").Robe = true;
            L("healer", Ramp("f4f4ec", "d8e8cc", "a8c49c", "748c6a"), HatStyle.Band, Ramp("ffffff", "f0f0f0", "c8c8c8", "909090"), "e03030").Robe = true;
            L("assassin", Ramp("4a4652", "34303c", "24202a", "16121a"), HatStyle.Hood, Ramp("4a4652", "34303c", "24202a", "16121a"), "e02020");
            L("adventurer", Ramp("b88c5c", "8e663e", "684828", "443018"), HatStyle.Cap, Ramp("8e663e", "684828", "443018", "2c1e10"), "e0c040").Tabard = true;
            L("guild_master", Ramp("a03838", "7a2228", "561418", "380c10"), HatStyle.Brim, Ramp("3a2a2e", "2a1e22", "1e1418", "120c0e"), "f2c43a").Robe = true;

            // ---- adventurer classes (v2.4.0): "cls_<class>", promoted advanced class "cls_<class>_p" (with a cape) ----
            Color32[] ironHorn = Ramp("b8b8c0", "8a8a94", "62626c", "3e3e46");
            Color32[] fur = Ramp("a08a6c", "7c6850", "5a4a38", "3a3024");
            L("cls_warrior", Ramp("9aa6b8", "72809a", "566278", "3a4456"), HatStyle.Helmet, steel).Tabard = true;
            Caped(L("cls_warrior_p", Ramp("d0484a", "a8303a", "7c2028", "521418"), HatStyle.Helmet, gold, "ff4040"), "b02838", "f2c43a").Tabard = true;
            L("cls_knight", steel, HatStyle.Helmet, steel, "ff00ff").Tabard = true;
            Caped(L("cls_knight_p", steel, HatStyle.Helmet, gold, "ffffff"), "3050b0", "f2c43a").Tabard = true;
            L("cls_archer", Ramp("a4b46a", "7c8c48", "5a6630", "3a421e"), HatStyle.Feather, Ramp("6c8c3a", "4e6a28", "38501c", "243412"), "f0f0f0").Tabard = true;
            Caped(L("cls_archer_p", Ramp("7c9a4a", "5c7a3a", "425a28", "2a3a18"), HatStyle.Feather, Ramp("9a6a40", "7a5030", "583820", "3a2414"), "e04040"), "3a5a28", "a07838").Tabard = true;
            L("cls_ranger", Ramp("6c8c4a", "4c6a32", "344a22", "223216"), HatStyle.Hood, Ramp("6c8c4a", "4c6a32", "344a22", "223216")).Tabard = true;
            Caped(L("cls_ranger_p", Ramp("566e3a", "3e5428", "2a3a1a", "1a2610"), HatStyle.Hood, Ramp("4a6a30", "36502a", "26381c", "182412"), "b4f080"), "4a6a30", "2a3a1a").Tabard = true;
            L("cls_mage", Ramp("a87ce8", "7e52c8", "5a3696", "3a2264"), HatStyle.Pointed, Ramp("a87ce8", "7e52c8", "5a3696", "3a2264"), "fff060").Robe = true;
            Caped(L("cls_mage_p", Ramp("9a7cc8", "7458a8", "523c80", "342456"), HatStyle.Circlet, gold, "ff6060"), "2a2030", "a070e0").Tabard = true;
            L("cls_wizard", Ramp("6a9cf0", "4672d0", "30509c", "1e3468"), HatStyle.Pointed, Ramp("6a9cf0", "4672d0", "30509c", "1e3468"), "ffffff").Robe = true;
            Caped(L("cls_wizard_p", Ramp("f0f0f8", "c8cce0", "9aa0bc", "6a7090"), HatStyle.Pointed, Ramp("e8ecf8", "c0c8e0", "8c96b8", "5c6488"), "f2c43a"), "283c8c", "f2d060").Robe = true;
            L("cls_healer", Ramp("f4f4ec", "d8e8cc", "a8c49c", "748c6a"), HatStyle.Band, Ramp("ffffff", "f0f0f0", "c8c8c8", "909090"), "e03030").Robe = true;
            Caped(L("cls_healer_p", Ramp("f4fcf0", "d4ecc8", "a0cc94", "6a9a60"), HatStyle.Circlet, gold, "60ff90"), "4caa60", "f4f4ec").Robe = true;
            L("cls_priest", white, HatStyle.Hood, white, "f2c43a").Robe = true;
            Caped(L("cls_priest_p", Ramp("fffbea", "f0e2b0", "d0b878", "9a8048"), HatStyle.Pointed, Ramp("ffffff", "f0ecd8", "d8c890", "a08c50"), "f2c43a"), "d8a830", "ffffff").Robe = true;
            L("cls_paladin", white, HatStyle.Helmet, gold, "ffe040").Tabard = true;
            Caped(L("cls_paladin_p", white, HatStyle.Helmet, gold, "ff3030"), "e8e4dc", "c02030").Tabard = true;
            L("cls_assassin", Ramp("4a4652", "34303c", "24202a", "16121a"), HatStyle.Hood, Ramp("4a4652", "34303c", "24202a", "16121a"), "e02020");
            Caped(L("cls_assassin_p", Ramp("343040", "24202e", "18141e", "0e0a12"), HatStyle.Hood, Ramp("2c2834", "1e1a26", "14101a", "0a080e"), "b050ff"), "1e1a24", "6a2aa0");
            L("cls_berserker", fur, HatStyle.Horned, ironHorn, "e03030");
            Caped(L("cls_berserker_p", Ramp("a0584a", "7c3e34", "5a2a24", "3a1a16"), HatStyle.Horned, darkIron, "ff2020"), "6a5640", "3a2e22");
            L("cls_bard", Ramp("4cc0b0", "2e9a8c", "1e7064", "124a42"), HatStyle.Feather, Ramp("d04848", "a83038", "7c2028", "521418"), "ffe040");
            Caped(L("cls_bard_p", Ramp("c04848", "9a3036", "722026", "4a1418"), HatStyle.Feather, gold, "ffffff"), "3a64c0", "f2d060");
            // ---- knight orders (v2.4.0): members wear their order's colours, "order_<id>" ----------------------------
            // Dragon Knights (in place of the Ashen Pyre): crimson dragon-scale plate, horned dragon helms, gold trim and a
            // fire-red cape; the Dragon Lord's horned helm is gold
            Color32[] dragonScale = Ramp("d4583a", "a83a28", "78241c", "4a1412");
            Caped(L("order_radiant", dragonScale, HatStyle.Horned, Ramp("c8402c", "962c20", "641c16", "3c100c"), "ffb030"), "8a1c14", "f2c43a").Tabard = true;
            Caped(L("order_radiant_gm", dragonScale, HatStyle.Horned, gold, "ff6020"), "8a1c14", "ffe070").Tabard = true;
            // The Silver Wolves: dark studded leather, grey wolf-pelt hoods and fur mantles, silver trim; the Grand Master's
            // pelt is silver-white
            // v2.4.0 restyle: bare-headed hunters with long pale hair tied back, black-brown studded leather and two swords
            // slung across the back (one steel, one silver); the Grand Master's hair is snow-white
            Color32[] hunterLeather = Ramp("4a3e38", "332a26", "221c1a", "141010");
            L("order_wyrmbane", hunterLeather, HatStyle.Hair, Ramp("d4d6da", "b0b2b8", "8a8c94", "5e6068"), "3a2a22").BackSwords = true;
            L("order_wyrmbane_gm", hunterLeather, HatStyle.Hair, Ramp("fcfcfc", "e6e8ec", "c4c8d0", "8e94a0"), "c8d0dc").BackSwords = true;
            // The Wild Hunt (elves): black frost-rimed plate, spiked horned helms of ice, cold glowing eyes, a dark cloak;
            // the Huntsman's helm is crowned with taller ice
            Color32[] rime = Ramp("5a6478", "3c4458", "282e3e", "161a26");
            Caped(L("order_silver_wolf", rime, HatStyle.Horned, Ramp("d8f4ff", "a0dcf0", "6aaccc", "3c7896"), "8ff0ff"), "10141e", "8ff0ff");
            Caped(L("order_silver_wolf_gm", rime, HatStyle.Horned, Ramp("ffffff", "c8f4ff", "8cd8f0", "4ea0c8"), "c8fcff"), "0a0c14", "c8fcff");
            // Oath of the Deep Anvil (dwarves): heavy blue steel with gold trim, a gold-crested helm with a glowing rune,
            // a deep blue cape; the Anvil-Lord's helm is all gold
            Color32[] runeSteel = Ramp("7c90b0", "5a6e90", "3e4e6e", "26304a");
            Caped(L("order_deep_anvil", runeSteel, HatStyle.Helmet, Ramp("c8ccd8", "9ca4b8", "6e7890", "48506a"), "60d8ff"), "2c3a56", "e8b848").Tabard = true;
            Caped(L("order_deep_anvil_gm", runeSteel, HatStyle.Helmet, gold, "60d8ff"), "2c3a56", "f2d060").Tabard = true;
            // The Bloodtusk Warband (orcs): rust-red spiked iron, bone-horned skull helms, red war paint, a hide cloak
            Color32[] rust = Ramp("9a5034", "763a26", "52281a", "321810");
            Caped(L("order_blood_tusk", rust, HatStyle.Horned, Ramp("8a7a6a", "6a5a4a", "4a3e34", "2e2620"), "ff3020"), "5a4430", "a02818");
            Caped(L("order_blood_tusk_gm", rust, HatStyle.Horned, Ramp("e8dcc0", "c8b890", "9a8a64", "6a5c40"), "ff3020"), "3a2a1e", "c83020");
            // Iron Gauntlet: bright polished steel, crimson plume and cape with gold
            Color32[] polished = Ramp("d0d4dc", "a8acb6", "80848e", "585c66");
            Caped(L("order_black_rose", polished, HatStyle.Helmet, Ramp("c4c8d0", "9ca0aa", "747882", "4c5058"), "e02828"), "a01818", "f2c43a").Tabard = true;
            Caped(L("order_black_rose_gm", polished, HatStyle.Circlet, gold, "e02828"), "a01818", "f2c43a").Tabard = true;

            L("cls_druid", Ramp("8aa060", "66803e", "4a5e2c", "303e1c"), HatStyle.Antlers, Ramp("d8b888", "b08c5c", "86663e", "5a4428"), "9ae060").Robe = true;
            Caped(L("cls_druid_p", Ramp("7cbc58", "5a9a3e", "407428", "2a4e1a"), HatStyle.Antlers, Ramp("e8cc98", "c8a070", "9a7848", "6a5030"), "ff8ad0"), "3a7a3a", "a0d870").Robe = true;
        }

        private static UnitLook Caped(UnitLook pLook, string pCloth, string pLining)
        {
            pLook.Cape = true;
            pLook.CapeColors = new[] { Hex(pCloth), Hex(pLining) };
            return pLook;
        }

        private static UnitLook L(string pId, Color32[] pGarment, HatStyle pHat, Color32[] pHatColors, string pAccent = null)
        {
            UnitLook look = new UnitLook { Id = pId, Garment = pGarment, Hat = pHat, HatColors = pHatColors };
            if (pAccent != null) { look.Accent = Hex(pAccent); look.HasAccent = true; }
            _looks[pId] = look;
            return look;
        }

        private static Color32[] Ramp(params string[] pHex)
        {
            Color32[] r = new Color32[pHex.Length];
            for (int i = 0; i < pHex.Length; i++) r[i] = Hex(pHex[i]);
            return r;
        }

        private static Color32 Hex(string pHex)
        {
            return new Color32(Convert.ToByte(pHex.Substring(0, 2), 16), Convert.ToByte(pHex.Substring(2, 2), 16), Convert.ToByte(pHex.Substring(4, 2), 16), 255);
        }

        // ---- which look a unit wears -------------------------------------------------------------
        public static string LookFor(Actor pActor)
        {
            // sworn knights of an order wear the order's colours over everything else (every unit of an order nation)
            KnightOrderDef order = KnightOrderSystem.OrderOf(pActor);
            if (order != null)
            {
                string gm = "order_" + order.Id + "_gm";
                if (pActor.hasTrait(KnightOrderSystem.GrandMasterTrait) && _looks.ContainsKey(gm)) return gm;
                if (_looks.ContainsKey("order_" + order.Id)) return "order_" + order.Id;
            }
            ProfessionDef prof = ProfessionLibrary.Of(pActor);
            if (prof == null) return null;
            if (prof.Id == ProfessionLibrary.Adventurer)
            {
                // every class has its own look, and a grander one (with a cape) once promoted
                string cls;
                pActor.data.get(AdventurerSystem.KeyClass, out cls, null);
                if (cls == null) return "adventurer";
                string id = "cls_" + cls + (AdventurerLibrary.IsPromoted(pActor) ? "_p" : string.Empty);
                return _looks.ContainsKey(id) ? id : "adventurer";
            }
            return _looks.ContainsKey(prof.Id) ? prof.Id : null;
        }

        /// <summary>Remember the unit's look and ask the game to rebuild its sprite (main thread).</summary>
        public static void Refresh(Actor pActor)
        {
            if (!Mfe.IsAlive(pActor)) return;
            string old;
            _actorLook.TryGetValue(pActor.data.id, out old);
            if (old != null && (old.StartsWith("divine_", StringComparison.Ordinal) || old.StartsWith("dragonkin_", StringComparison.Ordinal))) return;
            string look = LookFor(pActor);
            if (look == old) return;
            if (look == null) _actorLook.TryRemove(pActor.data.id, out old);
            else _actorLook[pActor.data.id] = look;
            pActor.dirty_sprite_main = true;
            pActor.clearLastColorCache();
        }

        public static void Clear() { _actorLook.Clear(); }

        /// <summary>Registers a generated look (divine/dragonkin) before the world builds look sheets.</summary>
        public static void AddCustomLook(UnitLook pLook)
        {
            if (pLook == null || string.IsNullOrEmpty(pLook.Id)) return;
            _looks[pLook.Id] = pLook;
        }

        /// <summary>Assigns a generated look to one actor and asks the game to rebuild its body and head.</summary>
        public static void AssignLook(Actor pActor, string pLookId)
        {
            if (!Mfe.IsAlive(pActor) || pActor.data == null || string.IsNullOrEmpty(pLookId)) return;
            _actorLook[pActor.data.id] = pLookId;
            pActor.dirty_sprite_main = true;
            pActor.clearLastColorCache();
        }

        // ---- generation (main thread, once per session) ----------------------------------------
        public static void Build()
        {
            if (_ready || _building) return;
            _building = true;
            Stopwatch watch = Stopwatch.StartNew();
            int bodies = 0, heads = 0;
            foreach (string race in Races)
            {
                ActorAsset asset = AssetManager.actor_library.get(race);
                if (asset == null || asset.has_override_sprite || asset.texture_asset == null || !asset.texture_asset.has_advanced_textures) continue;
                ActorTextureSubAsset tex = asset.texture_asset;
                try
                {
                    bodies += BuildBodies(asset, tex, asset.skin_citizen_male, "m");
                    bodies += BuildBodies(asset, tex, asset.skin_citizen_female, "f");
                    bodies += BuildBodies(asset, tex, asset.skin_warrior, "w");
                    heads += BuildHeads(asset, tex);
                }
                catch (Exception e)
                {
                    MfeLog.Warn("unit looks for " + race + " failed: " + e);
                }
            }
            int raceBodies = 0, raceHeads = 0;
            foreach (RaceDef race in RaceLibrary.All)
            {
                try { BuildRace(race, ref raceBodies, ref raceHeads); }
                catch (Exception e) { MfeLog.Warn("race looks for " + race.Id + " failed: " + e); }
            }
            if (raceBodies > 0) MfeLog.Info("race looks: " + raceBodies + " body sheets and " + raceHeads + " heads");
            _texCache.Clear();
            _ready = true;
            MfeLog.Info("unit looks: " + bodies + " body sheets and " + heads + " heads for " + _looks.Count + " professions in " + watch.ElapsedMilliseconds + " ms");
        }

        private static int BuildBodies(ActorAsset pAsset, ActorTextureSubAsset pTex, string[] pSkins, string pKind)
        {
            if (pSkins == null) return 0;
            int made = 0;
            foreach (string skin in pSkins)
            {
                string vanillaPath = pTex.texture_path_base + skin;
                Sprite[] sprites = SpriteTextureLoader.getSpriteList(vanillaPath, true);
                if (sprites == null || sprites.Length == 0) continue;
                Dictionary<string, string> byLook;
                if (!_bodies.TryGetValue(vanillaPath, out byLook)) { byLook = new Dictionary<string, string>(); _bodies[vanillaPath] = byLook; }
                foreach (UnitLook look in _looks.Values)
                {
                    if (look.Species != null && Array.IndexOf(look.Species, pAsset.id) < 0) continue;
                    string path = ("mfe_units/" + pAsset.id + "/" + skin + "/" + look.Id).ToLowerInvariant();
                    if (MakeBodySheet(sprites, look, path))
                    {
                        // Warm the animation cache on the main thread so render jobs never load resources.
                        ActorAnimationLoader.getAnimationContainer(path, pAsset, null, null);
                        byLook[look.Id] = path;
                        made++;
                    }
                }
            }
            return made;
        }

        private static bool MakeBodySheet(Sprite[] pSprites, UnitLook pLook, string pPath)
        {
            Texture2D src = pSprites[0].texture;
            Color32[] pixels = Read(src);
            if (pixels == null) return false;
            int w = src.width, h = src.height;
            Color32[] outPx = (Color32[])pixels.Clone();
            foreach (Sprite s in pSprites)
            {
                if (s == null || s.texture != src) continue;
                Rect r = s.textureRect;
                int x0 = (int)r.x, y0 = (int)r.y, rw = (int)r.width, rh = (int)r.height;
                for (int y = 0; y < rh; y++)
                {
                    float rel = y / (float)Math.Max(1, rh - 1); // 0 = feet, 1 = top
                    for (int x = 0; x < rw; x++)
                    {
                        int i = (y0 + y) * w + x0 + x;
                        if (i < 0 || i >= outPx.Length) continue;
                        outPx[i] = Dress(outPx[i], pLook, rel);
                    }
                }
                if (pLook.Cape && !s.name.EndsWith("_head") && !s.name.EndsWith("_item")) DrawCape(outPx, w, x0, y0, rw, rh, pLook.CapeColors);
                if (pLook.BackSwords && !s.name.EndsWith("_head") && !s.name.EndsWith("_item")) DrawBackSwords(outPx, w, x0, y0, rw, rh);
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(outPx);
            tex.Apply(false, false);
            foreach (Sprite s in pSprites)
            {
                if (s == null || s.texture != src) continue;
                Vector2 pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                Sprite copy = Sprite.Create(tex, s.textureRect, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                copy.name = s.name;
                ResourcesPatch.PatchResource(pPath + "/" + s.name, copy);
            }
            return true;
        }

        private static readonly Color32 Leather = new Color32(106, 74, 50, 255);

        /// <summary>A cape hanging down the back of a body frame (texture pixels, y up; units face left, so the back
        /// is on the right), only into transparent pixels, with the lining showing at the hem.</summary>
        private static void DrawCape(Color32[] pPx, int pW, int pX0, int pY0, int pRw, int pRh, Color32[] pColors)
        {
            int right = -1, bottom = int.MaxValue, top = -1;
            for (int y = 0; y < pRh; y++)
                for (int x = 0; x < pRw; x++)
                {
                    int i = (pY0 + y) * pW + pX0 + x;
                    if (i < 0 || i >= pPx.Length || pPx[i].a == 0) continue;
                    if (x > right) right = x;
                    if (y < bottom) bottom = y;
                    if (y > top) top = y;
                }
            if (right < 0 || top - bottom < 3) return;
            Action<int, int, Color32> put = (x, y, c) =>
            {
                if (x < 0 || y < 0 || x >= pRw || y >= pRh) return;
                int i = (pY0 + y) * pW + pX0 + x;
                if (i >= 0 && i < pPx.Length && pPx[i].a == 0) pPx[i] = c;
            };
            for (int y = bottom + 1; y <= top - 1; y++) put(right + 1, y, y == bottom + 1 ? pColors[1] : pColors[0]);
            put(right + 2, bottom + 1, pColors[1]);
            put(right + 2, bottom + 2, pColors[0]);
        }

        private static readonly Color32 SwordSteel = new Color32(150, 156, 168, 255), SwordSilver = new Color32(226, 232, 242, 255);
        private static readonly Color32 SwordGrip = new Color32(40, 28, 22, 255), SwordGuard = new Color32(110, 112, 120, 255);

        /// <summary>Two swords on the back of a body frame (the back is on the right): the blades run diagonally behind
        /// the body, only into transparent pixels, and the hilts rise above the far shoulder.</summary>
        private static void DrawBackSwords(Color32[] pPx, int pW, int pX0, int pY0, int pRw, int pRh)
        {
            int right = -1, bottom = int.MaxValue, top = -1;
            for (int y = 0; y < pRh; y++)
                for (int x = 0; x < pRw; x++)
                {
                    int i = (pY0 + y) * pW + pX0 + x;
                    if (i < 0 || i >= pPx.Length || pPx[i].a == 0) continue;
                    if (x > right) right = x;
                    if (y < bottom) bottom = y;
                    if (y > top) top = y;
                }
            if (right < 0 || top - bottom < 3) return;
            Action<int, int, Color32, bool> put = (x, y, c, over) =>
            {
                if (x < 0 || y < 0 || x >= pRw || y >= pRh) return;
                int i = (pY0 + y) * pW + pX0 + x;
                if (i >= 0 && i < pPx.Length && (over || pPx[i].a == 0)) pPx[i] = c;
            };
            for (int k = 0; k < 2; k++)
            {
                Color32 blade = k == 0 ? SwordSilver : SwordSteel;
                int lo = bottom + 1 + k, hi = top - 1;
                for (int y = lo; y <= hi; y++)
                {
                    int x = right + 1 - k + (hi - y) * 2 / Math.Max(1, hi - lo + 1);   // leans: tip low and out, hilt high and in
                    put(x, y, blade, false);
                }
                int hx = right - k;
                put(hx, top, SwordGuard, true);       // crossguard at the shoulder
                put(hx - 1, top, SwordGuard, false);
                put(hx, top + 1, SwordGrip, false);   // grip and pommel above the shoulder (if the frame has room)
                put(hx - 1, top + 2, SwordGuard, false);
            }
        }

        private static bool IsMagenta(Color32 c) { return c.a > 0 && c.g == 0 && c.r == c.b && c.r >= 80; }
        private static bool IsSkinMask(Color32 c) { return c.a > 0 && c.r == 0 && c.b == 0 && c.g >= 150; }

        private static Color32 Dress(Color32 pC, UnitLook pLook, float pRel)
        {
            if (pC.a == 0) return pC;
            if (IsMagenta(pC))
            {
                int shade = pC.r >= 240 ? 0 : (pC.r >= 200 ? 1 : (pC.r >= 150 ? 2 : 3));
                if (pLook.Tabard && shade <= 1) return pC; // kingdom-coloured tabard
                if (pLook.Apron && pRel < 0.55f) return Mix(Leather, shade); // leather apron over the lower body
                return pLook.Garment[Math.Min(shade, pLook.Garment.Length - 1)];
            }
            if (pLook.Robe && pRel < 0.32f && !IsDark(pC)) return pLook.Garment[IsSkinMask(pC) ? 2 : 3];
            return pC;
        }

        private static Color32 Mix(Color32 pBase, int pShade)
        {
            float f = 1f - 0.12f * pShade;
            return new Color32((byte)(pBase.r * f), (byte)(pBase.g * f), (byte)(pBase.b * f), 255);
        }

        private static bool IsDark(Color32 c) { return c.r + c.g + c.b < 90; }


        // ---- race looks ---------------------------------------------------------------------------------
        private static readonly Color32[] BlackSteel = Ramp("8c8ea0", "5e6072", "40424f", "262834");
        private static readonly Color32[] Crimson = Ramp("b02838", "7c1626", "520c1a", "300610");
        private static readonly Color32[] Pale = Ramp("f2ecf6", "d8cee2", "b4a6c4", "887898");
        private static readonly Color32 HornLight = new Color32(236, 226, 196, 255), HornShade = new Color32(180, 164, 130, 255);

        private static void BuildRace(RaceDef pRace, ref int pBodies, ref int pHeads)
        {
            ActorAsset asset = AssetManager.actor_library.get(pRace.Id);
            if (asset == null || asset.texture_asset == null) return;
            ActorTextureSubAsset tex = asset.texture_asset;
            List<string> skins = new List<string>();
            if (asset.skin_citizen_male != null) skins.AddRange(asset.skin_citizen_male);
            if (asset.skin_citizen_female != null) skins.AddRange(asset.skin_citizen_female);
            if (asset.skin_warrior != null) skins.AddRange(asset.skin_warrior);
            List<string> paths = new List<string>();
            foreach (string skin in skins) paths.Add(tex.texture_path_base + skin);
            foreach (string extra in new[] { tex.texture_path_king, tex.texture_path_leader })
                if (!string.IsNullOrEmpty(extra) && !paths.Contains(extra)) paths.Add(extra);
            foreach (string vanillaPath in paths)
            {
                Sprite[] sprites;
                try { sprites = SpriteTextureLoader.getSpriteList(vanillaPath, true); }
                catch { sprites = null; }
                if (sprites == null || sprites.Length == 0) continue;
                string path = ("mfe_units/race/" + pRace.Short + "/" + vanillaPath.Replace('/', '_')).ToLowerInvariant();
                if (!MakeRaceSheet(sprites, pRace, path)) continue;
                ActorAnimationLoader.getAnimationContainer(path, asset, null, null);
                Dictionary<string, string> byRace;
                if (!_raceBodies.TryGetValue(vanillaPath, out byRace)) { byRace = new Dictionary<string, string>(); _raceBodies[vanillaPath] = byRace; }
                byRace[pRace.Id] = path;
                pBodies++;
            }
            Dictionary<Sprite, Sprite> heads = new Dictionary<Sprite, Sprite>();
            foreach (string headPath in new[] { tex.texture_heads_male, tex.texture_heads_female, tex.texture_heads, tex.texture_heads_old_male, tex.texture_heads_old_female })
            {
                if (string.IsNullOrEmpty(headPath)) continue;
                Sprite[] list;
                try { list = SpriteTextureLoader.getSpriteList(headPath, true); }
                catch { list = null; }
                if (list == null) continue;
                foreach (Sprite s in list) AddRaceHead(heads, s, pRace, ref pHeads);
            }
            foreach (string special in new[] { tex.texture_head_warrior, tex.texture_head_king })
                AddRaceHead(heads, SafeSpecial(special), pRace, ref pHeads);
            _raceHeads[pRace.Id] = heads;
        }

        private static void AddRaceHead(Dictionary<Sprite, Sprite> pHeads, Sprite pSource, RaceDef pRace, ref int pCount)
        {
            if (pSource == null || pSource.texture == null || pHeads.ContainsKey(pSource)) return;
            Color32[] all = Read(pSource.texture);
            if (all == null) return;
            Rect r = pSource.textureRect;
            int w = (int)r.width, h = (int)r.height, tw = pSource.texture.width;
            int H = h;
            Color32[] px = new Color32[w * H];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = RaceColor(all[((int)r.y + y) * tw + (int)r.x + x], pRace);
            if (pRace.LookIce)
            {
                Color32[] raw = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        raw[y * w + x] = all[((int)r.y + y) * tw + (int)r.x + x];
                px = IceHelm(raw, w, h, pRace, out H);
            }
            Texture2D tex = new Texture2D(w, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Sprite head = Sprite.Create(tex, new Rect(0, 0, w, H), new Vector2(pSource.pivot.x / w, pSource.pivot.y / H), pSource.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            head.name = pSource.name;
            pHeads[pSource] = head;
            pCount++;
        }

        private static bool MakeRaceSheet(Sprite[] pSprites, RaceDef pRace, string pPath)
        {
            Texture2D src = pSprites[0].texture;
            Color32[] pixels = Read(src);
            if (pixels == null) return false;
            int w = src.width, h = src.height;
            Color32[] outPx = (Color32[])pixels.Clone();
            foreach (Sprite s in pSprites)
            {
                if (s == null || s.texture != src) continue;
                Rect r = s.textureRect;
                int x0 = (int)r.x, y0 = (int)r.y, rw = (int)r.width, rh = (int)r.height;
                bool icePlate = pRace.LookIce && !s.name.EndsWith("_head") && !s.name.EndsWith("_item");
                for (int y = 0; y < rh; y++)
                    for (int x = 0; x < rw; x++)
                    {
                        int i = (y0 + y) * w + x0 + x;
                        if (i >= 0 && i < outPx.Length) outPx[i] = icePlate ? IcePlate(outPx[i], pRace) : RaceColor(outPx[i], pRace);
                    }
                if (!s.name.EndsWith("_head") && !s.name.EndsWith("_item")) Accessories(outPx, w, x0, y0, rw, rh, pRace);
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(outPx);
            tex.Apply(false, false);
            foreach (Sprite s in pSprites)
            {
                if (s == null || s.texture != src) continue;
                Vector2 pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                Sprite copy = Sprite.Create(tex, s.textureRect, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                copy.name = s.name;
                ResourcesPatch.PatchResource(pPath + "/" + s.name, copy);
            }
            return true;
        }

        private static readonly Color32 CapeDark = new Color32(36, 26, 42, 255), CapeLining = new Color32(170, 22, 42, 255);
        private static readonly Color32 WingDark = new Color32(120, 22, 22, 255), WingLight = new Color32(170, 40, 34, 255);

        /// <summary>
        /// Race accessories drawn into the free space of each body frame (texture pixels, y up; units face left, so the
        /// back is on the right): Blood Knights wear a cape with a crimson hem.
        /// </summary>
        private static void Accessories(Color32[] pPx, int pW, int pX0, int pY0, int pRw, int pRh, RaceDef pRace)
        {
            int left = int.MaxValue, right = -1, bottom = int.MaxValue, top = -1;
            for (int y = 0; y < pRh; y++)
                for (int x = 0; x < pRw; x++)
                {
                    if (pPx[(pY0 + y) * pW + pX0 + x].a == 0) continue;
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < bottom) bottom = y;
                    if (y > top) top = y;
                }
            if (right < 0 || top - bottom < 3) return;
            Action<int, int, Color32> put = (x, y, c) =>
            {
                if (x < 0 || y < 0 || x >= pRw || y >= pRh) return;
                int i = (pY0 + y) * pW + pX0 + x;
                if (pPx[i].a == 0) pPx[i] = c;
            };
            if (pRace.LookIce)
            {
                // ice shards jut from both shoulders and the back
                Color32[] trim = RaceRamp(pRace, "trim", pRace.LookTrim) ?? Crimson;
                int shoulder = -1, sLeft = -1, sRight = -1;                    // the widest row near the top: the shoulders
                for (int y = top; y >= Math.Max(bottom, top - 3); y--)
                {
                    int l = -1, r = -1;
                    for (int x = 0; x < pRw; x++)
                        if (pPx[(pY0 + y) * pW + pX0 + x].a > 0) { if (l < 0) l = x; r = x; }
                    if (l >= 0 && r - l > sRight - sLeft) { shoulder = y; sLeft = l; sRight = r; }
                }
                if (shoulder >= 0)
                {
                    put(sLeft - 1, shoulder + 1, trim[1]); put(sLeft - 1, shoulder + 2, trim[0]);
                    put(sRight + 1, shoulder + 1, trim[1]); put(sRight + 1, shoulder + 2, trim[0]);
                }
                put(right + 1, top - 2, trim[2]); put(right + 2, top - 1, trim[1]);
            }
            if (pRace.LookCape != null && pRace.LookCape.Length >= 2)
            {
                Color32 dark = Hex(pRace.LookCape[0]), lining = Hex(pRace.LookCape[1]);
                for (int y = bottom + 1; y <= top; y++) put(right + 1, y, y == bottom + 1 ? lining : dark);
                put(right + 2, bottom + 1, lining);
                put(right + 2, bottom + 2, dark);
            }
        }

        private static readonly Dictionary<string, Color32[]> _raceRamps = new Dictionary<string, Color32[]>();

        /// <summary>Ice plate over the whole body (RaceDef.LookIce): clothes, skin and hair all become the armour ramp by
        /// brightness; the kingdom tabard stays; near-black outlines stay dark.</summary>
        private static Color32 IcePlate(Color32 pC, RaceDef pRace)
        {
            if (pC.a == 0) return pC;
            if (IsMagenta(pC)) return RaceColor(pC, pRace);
            Color32[] armor = RaceRamp(pRace, "armor", pRace.LookArmor) ?? BlackSteel;
            if (IsDark(pC)) return armor[3];
            int lum = (pC.r * 3 + pC.g * 6 + pC.b) / 10;
            return armor[lum > 200 ? 0 : (lum > 150 ? 1 : (lum > 95 ? 2 : 3))];
        }

        private static readonly Color32 Visor = new Color32(16, 24, 40, 255), VisorGlow = new Color32(96, 196, 196, 255);

        /// <summary>An ice helm from any head: the face goes behind a dark visor slit with cold glowing eyes, the rest is ice
        /// plate, and a crown of ice spikes rises from the top (3 rows of headroom).</summary>
        private static Color32[] IceHelm(Color32[] pSrc, int pW, int pH, RaceDef pRace, out int pOutH)
        {
            Color32[] armor = RaceRamp(pRace, "armor", pRace.LookArmor) ?? BlackSteel;
            Color32[] trim = RaceRamp(pRace, "trim", pRace.LookTrim) ?? Crimson;
            int outH = pH + 3;
            pOutH = outH;
            Color32[] px = new Color32[pW * outH];
            int minX = int.MaxValue, maxX = -1, topY = -1, bottomY = int.MaxValue;
            for (int y = 0; y < pH; y++)
                for (int x = 0; x < pW; x++)
                {
                    Color32 c = pSrc[y * pW + x];
                    if (c.a == 0) continue;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); topY = Math.Max(topY, y); bottomY = Math.Min(bottomY, y);
                    int lum = (c.r * 3 + c.g * 6 + c.b) / 10;
                    px[y * pW + x] = IsDark(c) ? Visor : armor[lum > 200 ? 0 : (lum > 150 ? 1 : (lum > 95 ? 2 : 3))];
                }
            if (topY < 0) return px;
            int eyeY = bottomY + (topY - bottomY) / 2;                       // a visor slit across the face (units face left)
            for (int x = minX; x <= maxX - 1; x++)
                if (px[eyeY * pW + x].a > 0) px[eyeY * pW + x] = x == minX + 1 ? VisorGlow : Visor;
            Action<int, int, Color32> put = (x, y, c) => { if (x >= 0 && y >= 0 && x < pW && y < outH) px[y * pW + x] = c; };
            int mid = (minX + maxX) / 2;
            put(minX, topY + 1, trim[2]);                                      // the crown: short spikes at the sides,
            put(maxX, topY + 1, trim[2]);                                      // a tall one in the middle
            put(mid, topY + 1, trim[1]); put(mid, topY + 2, trim[0]); put(mid, topY + 3, trim[0]);
            if (maxX - minX >= 4) { put(mid - 2, topY + 1, trim[1]); put(mid - 2, topY + 2, trim[0]); put(mid + 2, topY + 1, trim[1]); put(mid + 2, topY + 2, trim[0]); }
            return px;
        }

        private static Color32[] RaceRamp(RaceDef pRace, string pPart, string[] pHex)
        {
            if (pHex == null || pHex.Length == 0) return null;
            string key = pRace.Id + "|" + pPart;
            Color32[] ramp;
            if (!_raceRamps.TryGetValue(key, out ramp)) { ramp = Ramp(pHex); _raceRamps[key] = ramp; }
            return ramp;
        }

        /// <summary>A race's armour and skin (RaceDef.Look*): plate in its armour ramp with the kingdom tabard and its trim
        /// colour, its own skin if it has one (vampires are pale), and for the Blood Knights dark hair and leather.</summary>
        private static Color32 RaceColor(Color32 pC, RaceDef pRace)
        {
            if (pC.a == 0) return pC;
            Color32[] armor = RaceRamp(pRace, "armor", pRace.LookArmor) ?? BlackSteel;
            Color32[] trim = RaceRamp(pRace, "trim", pRace.LookTrim) ?? Crimson;
            Color32[] skin = RaceRamp(pRace, "skin", pRace.LookSkin);
            if (IsMagenta(pC))
            {
                int shade = pC.r >= 240 ? 0 : (pC.r >= 200 ? 1 : (pC.r >= 150 ? 2 : 3));
                if (shade == 0) return pC;                       // kingdom tabard
                if (shade == 1) return trim[1];                  // trim and cape
                return armor[Math.Min(3, shade)];
            }
            if (IsSkinMask(pC))
            {
                if (skin == null) return pC;                     // the game paints the normal skin
                int idx = pC.g >= 240 ? (pC.r > 100 ? 0 : 1) : (pC.g >= 160 ? 2 : 3);
                return skin[idx];
            }
            if (!pRace.LookDarkTint) return pC;
            int lum = (pC.r * 3 + pC.g * 6 + pC.b) / 10;
            return new Color32((byte)Math.Min(255, lum * 6 / 10 + 8), (byte)(lum * 45 / 100), (byte)Math.Min(255, lum * 6 / 10 + 14), pC.a);
        }

        // ---- heads ------------------------------------------------------------------------------
        private static int BuildHeads(ActorAsset pAsset, ActorTextureSubAsset pTex)
        {
            int made = 0;
            Sprite male = FirstHead(pTex.texture_heads_male) ?? FirstHead(pTex.texture_heads);
            Sprite female = FirstHead(pTex.texture_heads_female) ?? male;
            Sprite helmet = SafeSpecial(pTex.texture_head_warrior);
            foreach (UnitLook look in _looks.Values)
            {
                if (look.Species != null && Array.IndexOf(look.Species, pAsset.id) < 0) continue;
                foreach (string kind in new[] { "m", "f" })
                {
                    Sprite source = look.Helm && helmet != null ? helmet : (kind == "m" ? male : female);
                    if (source == null) continue;
                    Sprite head = MakeHead(source, look);
                    if (head == null) continue;
                    _heads[pTex.texture_path_base + "|" + look.Id + "|" + kind] = head;
                    made++;
                }
            }
            return made;
        }

        private static Sprite FirstHead(string pPath)
        {
            if (string.IsNullOrEmpty(pPath)) return null;
            try
            {
                Sprite[] heads = SpriteTextureLoader.getSpriteList(pPath, true);
                if (heads == null || heads.Length == 0) return null;
                Array.Sort(heads, (a, b) => string.CompareOrdinal(a.name, b.name));
                return heads[0];
            }
            catch { return null; }
        }

        private static Sprite SafeSpecial(string pPath)
        {
            if (string.IsNullOrEmpty(pPath)) return null;
            try { return ActorAnimationLoader.getHeadSpecial(pPath); }
            catch { return null; }
        }

        private const int Pad = 2;  // extra pixels on each side for brims
        private const int Top = 5;  // extra rows above for hats

        private static Sprite MakeHead(Sprite pSource, UnitLook pLook)
        {
            Color32[] all = Read(pSource.texture);
            if (all == null) return null;
            Rect r = pSource.textureRect;
            int sw = (int)r.width, sh = (int)r.height, tw = pSource.texture.width;
            int W = sw + Pad * 2, H = sh + Top;
            Color32[] px = new Color32[W * H];
            int minX = int.MaxValue, maxX = -1, topY = -1;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    Color32 c = all[((int)r.y + y) * tw + (int)r.x + x];
                    if (c.a == 0) continue;
                    if (pLook.Helm && !IsMagenta(c) && !IsSkinMask(c)) c = Metal(c, pLook.HatColors);
                    px[y * W + x + Pad] = c;
                    minX = Math.Min(minX, x + Pad);
                    maxX = Math.Max(maxX, x + Pad);
                    topY = Math.Max(topY, y);
                }
            if (topY < 0) return null;
            DrawHat(px, W, H, minX, maxX, topY, pLook);
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, false);
            Vector2 pivotPx = pSource.pivot;
            Sprite head = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2((pivotPx.x + Pad) / W, pivotPx.y / H), pSource.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            head.name = "mfe_head_" + pLook.Id;
            return head;
        }

        private static Color32 Metal(Color32 pC, Color32[] pRamp)
        {
            int lum = (pC.r * 3 + pC.g * 6 + pC.b) / 10;
            int idx = lum > 190 ? 0 : (lum > 130 ? 1 : (lum > 80 ? 2 : 3));
            return pRamp[Math.Min(idx, pRamp.Length - 1)];
        }

        private static void Set(Color32[] pPx, int pW, int pH, int pX, int pY, Color32 pC)
        {
            if (pX >= 0 && pY >= 0 && pX < pW && pY < pH) pPx[pY * pW + pX] = pC;
        }

        private static void Row(Color32[] pPx, int pW, int pH, int pX0, int pX1, int pY, Color32 pC)
        {
            for (int x = pX0; x <= pX1; x++) Set(pPx, pW, pH, x, pY, pC);
        }

        private static void DrawHat(Color32[] pPx, int pW, int pH, int pMinX, int pMaxX, int pTopY, UnitLook pLook)
        {
            Color32[] c = pLook.HatColors;
            int mid = (pMinX + pMaxX) / 2;
            switch (pLook.Hat)
            {
                case HatStyle.Pointed:
                    Row(pPx, pW, pH, pMinX - 1, pMaxX + 1, pTopY, c[2]);
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 1, c[1]);
                    Row(pPx, pW, pH, pMinX + 1, pMaxX - 1, pTopY + 2, c[1]);
                    Row(pPx, pW, pH, mid, mid + 1, pTopY + 3, c[0]);
                    Set(pPx, pW, pH, mid + 1, pTopY + 4, c[0]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY + 1, pLook.Accent);
                    break;
                case HatStyle.Brim:
                    Row(pPx, pW, pH, pMinX - 1, pMaxX + 1, pTopY + 1, c[2]);
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 2, c[1]);
                    Row(pPx, pW, pH, pMinX + 1, pMaxX - 1, pTopY + 3, c[0]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, pMaxX, pTopY + 3, pLook.Accent);
                    break;
                case HatStyle.Cap:
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY, c[1]);
                    Row(pPx, pW, pH, pMinX, pMaxX - 1, pTopY + 1, c[0]);
                    Set(pPx, pW, pH, pMaxX + 1, pTopY, c[2]); // visor toward the facing side
                    if (pLook.HasAccent) Set(pPx, pW, pH, pMinX, pTopY + 2, pLook.Accent);
                    break;
                case HatStyle.Hood:
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 1, c[1]);
                    Row(pPx, pW, pH, pMinX - 1, pMaxX, pTopY, c[1]);
                    for (int y = Math.Max(0, pTopY - 2); y <= pTopY; y++) Set(pPx, pW, pH, pMinX - 1, y, c[2]);
                    Set(pPx, pW, pH, pMinX, pTopY + 2, c[0]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, pMaxX, pTopY - 1, pLook.Accent);
                    break;
                case HatStyle.Helmet:
                    if (pLook.HasAccent)
                    {
                        Set(pPx, pW, pH, mid, pTopY + 1, pLook.Accent);
                        Set(pPx, pW, pH, mid - 1, pTopY + 2, pLook.Accent);
                    }
                    break;
                case HatStyle.Band:
                    for (int x = pMinX; x <= pMaxX; x++)
                        if (pPx[pTopY * pW + x].a > 0) pPx[pTopY * pW + x] = c[1];
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY, pLook.Accent);
                    break;
                case HatStyle.Leaf:
                    for (int x = pMinX; x <= pMaxX; x++) Set(pPx, pW, pH, x, pTopY + 1, (x % 2 == 0) ? c[1] : c[2]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY + 2, pLook.Accent);
                    break;
                case HatStyle.Horned:
                {
                    // a horned helm: curved bone horns sweep up from both sides
                    Color32 bone = new Color32(236, 226, 196, 255), boneShade = new Color32(180, 164, 130, 255);
                    Set(pPx, pW, pH, pMinX - 1, pTopY - 1, boneShade); Set(pPx, pW, pH, pMinX - 1, pTopY, bone); Set(pPx, pW, pH, pMinX - 2, pTopY + 1, bone);
                    Set(pPx, pW, pH, pMaxX + 1, pTopY - 1, boneShade); Set(pPx, pW, pH, pMaxX + 1, pTopY, bone); Set(pPx, pW, pH, pMaxX + 2, pTopY + 1, bone);
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY - 2, pLook.Accent);   // war paint
                    break;
                }
                case HatStyle.Feather:
                    Row(pPx, pW, pH, pMinX - 1, pMaxX + 1, pTopY + 1, c[2]);
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 2, c[1]);
                    Row(pPx, pW, pH, pMinX + 1, pMaxX - 1, pTopY + 3, c[0]);
                    {
                        Color32 plume = pLook.HasAccent ? pLook.Accent : c[0];
                        Set(pPx, pW, pH, pMaxX, pTopY + 3, plume); Set(pPx, pW, pH, pMaxX + 1, pTopY + 4, plume); Set(pPx, pW, pH, pMaxX + 1, pTopY + 3, plume);
                    }
                    break;
                case HatStyle.Circlet:
                    for (int x = pMinX; x <= pMaxX; x++)
                        if (pTopY - 1 >= 0 && pPx[(pTopY - 1) * pW + x].a > 0) pPx[(pTopY - 1) * pW + x] = c[1];
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY - 1, pLook.Accent);
                    break;
                case HatStyle.Antlers:
                    Set(pPx, pW, pH, pMinX, pTopY + 1, c[2]); Set(pPx, pW, pH, pMinX - 1, pTopY + 2, c[1]); Set(pPx, pW, pH, pMinX, pTopY + 3, c[0]);
                    Set(pPx, pW, pH, pMinX - 2, pTopY + 3, c[1]);
                    Set(pPx, pW, pH, pMaxX, pTopY + 1, c[2]); Set(pPx, pW, pH, pMaxX + 1, pTopY + 2, c[1]); Set(pPx, pW, pH, pMaxX, pTopY + 3, c[0]);
                    Set(pPx, pW, pH, pMaxX + 2, pTopY + 3, c[1]);
                    if (pLook.HasAccent) { Set(pPx, pW, pH, mid, pTopY + 1, pLook.Accent); Set(pPx, pW, pH, pMinX - 1, pTopY + 4, pLook.Accent); }
                    break;
                case HatStyle.Hair:
                {
                    // long pale hair swept back from the brow and tied at the nape (the back of the head is on the right)
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 1, c[1]);
                    Row(pPx, pW, pH, pMinX + 1, pMaxX - 1, pTopY + 1, c[0]);
                    for (int x = pMinX + 1; x <= pMaxX; x++)
                        if (pPx[pTopY * pW + x].a > 0) pPx[pTopY * pW + x] = x == pMaxX ? c[2] : c[1];
                    for (int y = pTopY; y >= Math.Max(0, pTopY - 4); y--) Set(pPx, pW, pH, pMaxX + 1, y, y == pTopY ? c[1] : c[2]);
                    Set(pPx, pW, pH, pMaxX, pTopY - 1, c[2]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, pMaxX + 1, pTopY - 2, pLook.Accent);   // the hair tie
                    break;
                }
                case HatStyle.Turban:
                    Row(pPx, pW, pH, pMinX, pMaxX, pTopY + 1, c[1]);
                    Row(pPx, pW, pH, pMinX + 1, pMaxX - 1, pTopY + 2, c[0]);
                    if (pLook.HasAccent) Set(pPx, pW, pH, mid, pTopY + 1, pLook.Accent);
                    break;
            }
        }

        // ---- reading game textures -----------------------------------------------------------------
        /// <summary>Pixels of any game texture (used by RaceLibrary for building art at load).</summary>
        public static Color32[] ReadPixels(Texture2D pTex) { return Read(pTex); }

        /// <summary>Pixels of any texture, readable or not (copied through a render texture).</summary>
        private static Color32[] Read(Texture2D pTex)
        {
            if (pTex == null) return null;
            Color32[] cached;
            if (_texCache.TryGetValue(pTex, out cached)) return cached;
            Color32[] result;
            try
            {
                if (pTex.isReadable) result = pTex.GetPixels32();
                else
                {
                    RenderTexture rt = RenderTexture.GetTemporary(pTex.width, pTex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    RenderTexture prev = RenderTexture.active;
                    Graphics.Blit(pTex, rt);
                    RenderTexture.active = rt;
                    Texture2D copy = new Texture2D(pTex.width, pTex.height, TextureFormat.RGBA32, false);
                    copy.ReadPixels(new Rect(0, 0, pTex.width, pTex.height), 0, 0);
                    copy.Apply();
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                    result = copy.GetPixels32();
                    UnityEngine.Object.Destroy(copy);
                }
            }
            catch (Exception e)
            {
                MfeLog.Warn("could not read texture " + pTex.name + ": " + e.Message);
                result = null;
            }
            _texCache[pTex] = result;
            return result;
        }

        // ---- patches ----------------------------------------------------------------------------
        private static bool Wears(Actor pActor, out string pLook)
        {
            pLook = null;
            if (!_ready || pActor == null || pActor.data == null || pActor.asset == null) return false;
            if (pActor.asset.has_override_sprite) return false;
            if (!_actorLook.TryGetValue(pActor.data.id, out pLook)) return false;
            bool divine = pLook.StartsWith("divine_", StringComparison.Ordinal) || pLook.StartsWith("dragonkin_", StringComparison.Ordinal);
            if (pActor.isBaby() || (!divine && (pActor.isKing() || pActor.isCityLeader()))) return false;
            return true;
        }

        [HarmonyPatch(typeof(ActorTextureSubAsset), "getUnitTexturePath")]
        internal static class BodyPatch
        {
            private static void Postfix(Actor pActor, ref string __result)
            {
                if (__result == null) return;
                if (_ready && pActor != null && pActor.asset != null && RaceLibrary.Get(pActor.asset.id) != null)
                {
                    Dictionary<string, string> byRace;
                    string racePath;
                    if (_raceBodies.TryGetValue(__result, out byRace) && byRace.TryGetValue(pActor.asset.id, out racePath)) __result = racePath;
                    return;
                }
                string look;
                if (!Wears(pActor, out look)) return;
                Dictionary<string, string> byLook;
                string path;
                if (_bodies.TryGetValue(__result, out byLook) && byLook.TryGetValue(look, out path)) __result = path;
            }
        }

        [HarmonyPatch(typeof(Actor), "checkSpriteHead")]
        internal static class HeadPatch
        {
            private static void Postfix(Actor __instance)
            {
                if (_ready && __instance != null && __instance.asset != null && RaceLibrary.Get(__instance.asset.id) != null)
                {
                    Dictionary<Sprite, Sprite> heads;
                    Sprite current = __instance.cached_sprite_head, race;
                    if (current != null && _raceHeads.TryGetValue(__instance.asset.id, out heads) && heads.TryGetValue(current, out race))
                        __instance.setHeadSprite(race);
                    return;
                }
                string look;
                if (!Wears(__instance, out look) || !__instance.isSapient()) return;
                ActorTextureSubAsset tex = __instance.getTextureAsset();
                if (tex == null) return;
                Sprite head;
                if (_heads.TryGetValue(tex.texture_path_base + "|" + look + "|" + (__instance.isSexMale() ? "m" : "f"), out head))
                    __instance.setHeadSprite(head);
            }
        }
    }
}
