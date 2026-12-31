using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Turns the weapon and armor catalogues into real EquipmentAssets in AssetManager.items.
    ///
    /// Each asset is cloned from the closest vanilla item ("sword_iron", "bow_mythril", "armor_steel"...),
    /// keeping the vanilla sprites, slash animation, projectile and sounds, then given its own id, name,
    /// stats and on-hit effect. Because sprites are shared with vanilla items, no new art is needed and
    /// held weapons render correctly.
    ///
    /// The assets are NOT added to vanilla crafting pools unless "Integrate with vanilla crafting" is on;
    /// by default only this mod's smiths make them, so vanilla balance is untouched.
    /// </summary>
    public static class EquipmentRegistry
    {
        public const string WeaponPrefix = "mfe_w_";
        public const string ArmorPrefix = "mfe_a_";

        private static readonly Dictionary<string, EquipmentAsset> _weapons = new Dictionary<string, EquipmentAsset>();
        private static readonly Dictionary<string, EquipmentAsset> _armors = new Dictionary<string, EquipmentAsset>();
        private static readonly Dictionary<string, float> _magicResist = new Dictionary<string, float>();
        private static readonly Dictionary<string, string> _baseName = new Dictionary<string, string>();
        /// <summary>Mod item id → the vanilla item it was cloned from (its sprites are borrowed at runtime).</summary>
        private static readonly Dictionary<string, EquipmentAsset> _templates = new Dictionary<string, EquipmentAsset>();
        /// <summary>Mod item id → its custom art name ("long_sword_mythril", "flame_sword").</summary>
        private static readonly Dictionary<string, string> _art = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _displayName = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _description = new Dictionary<string, string>();
        public const string HeldArt = "MedievalFantasy/Weapons/";
        public const string WeaponIcons = "MedievalFantasy/Icons/Weapons/";
        public const string ArmorIcons = "MedievalFantasy/Icons/Armor/";

        public static IEnumerable<EquipmentAsset> Weapons { get { return _weapons.Values; } }
        public static IEnumerable<EquipmentAsset> Armors { get { return _armors.Values; } }
        public static string DisplayName(EquipmentAsset pAsset) { string n; return pAsset != null && _displayName.TryGetValue(pAsset.id, out n) ? n : BaseName(pAsset); }
        public static string Description(EquipmentAsset pAsset) { string n; return pAsset != null && _description.TryGetValue(pAsset.id, out n) ? n : string.Empty; }

        /// <summary>A vanilla held-item sprite set used if a template somehow has no sprites. Filled on the main thread.</summary>
        private static Sprite[] _fallbackSprites;
        private static bool _registered;
        private static bool _vanillaPoolsAdded;

        public static bool Registered { get { return _registered; } }
        public static int WeaponCount { get { return _weapons.Count; } }
        public static int ArmorCount { get { return _armors.Count; } }

        public static string WeaponId(string pType, string pMaterial) { return WeaponPrefix + pType + "_" + pMaterial; }
        public static string ArmorId(string pType, string pMaterial) { return ArmorPrefix + pType + "_" + pMaterial; }

        public static EquipmentAsset Weapon(string pType, string pMaterial)
        {
            EquipmentAsset asset;
            return _weapons.TryGetValue(WeaponId(pType, pMaterial), out asset) ? asset : null;
        }

        public static EquipmentAsset Armor(string pType, string pMaterial)
        {
            EquipmentAsset asset;
            return _armors.TryGetValue(ArmorId(pType, pMaterial), out asset) ? asset : null;
        }

        public static bool IsModItem(EquipmentAsset pAsset)
        {
            return pAsset != null && pAsset.id != null && (pAsset.id.StartsWith(WeaponPrefix) || pAsset.id.StartsWith(ArmorPrefix));
        }

        public static float MagicResist(EquipmentAsset pAsset)
        {
            float value;
            return pAsset != null && _magicResist.TryGetValue(pAsset.id, out value) ? value : 0f;
        }

        public static string BaseName(EquipmentAsset pAsset)
        {
            string name;
            return pAsset != null && _baseName.TryGetValue(pAsset.id, out name) ? name : "Item";
        }

        // ---------------------------------------------------------------------------------------
        public static void Register()
        {
            if (_registered) return;
            int failed = 0;
            foreach (WeaponDef def in WeaponLibrary.All)
                foreach (string material in def.MaterialList)
                    if (!RegisterWeapon(def, material)) failed++;
            foreach (ArmorDef def in ArmorLibrary.All)
                foreach (string material in def.MaterialList)
                    if (!RegisterArmor(def, material)) failed++;
            _registered = true;
            MfeLog.Info("equipment registered: " + _weapons.Count + " weapons, " + _armors.Count + " armors"
                        + (failed > 0 ? " (" + failed + " skipped: no vanilla template)" : ""));
        }

        private static EquipmentAsset Template(string pGroup, MaterialDef pMaterial)
        {
            foreach (string fallback in pMaterial.SpriteFallbacks)
            {
                EquipmentAsset asset = AssetManager.items.get(pGroup + "_" + fallback);
                if (asset != null) return asset;
            }
            // Last resort: any material of the family.
            foreach (string material in Materials.MeleeLadder)
            {
                EquipmentAsset asset = AssetManager.items.get(pGroup + "_" + material);
                if (asset != null) return asset;
            }
            return null;
        }

        private static bool RegisterWeapon(WeaponDef pDef, string pMaterial)
        {
            MaterialDef material = Materials.Get(pMaterial);
            if (material == null) return false;
            EquipmentAsset template = Template(pDef.BaseGroup, material);
            if (template == null) return false;
            string id = WeaponId(pDef.Id, pMaterial);
            if (AssetManager.items.get(id) != null) { _weapons[id] = AssetManager.items.get(id); return true; }

            EquipmentAsset asset = CloneFrom(template, id);
            _templates[id] = template;
            string art = pDef.Fantasy ? pDef.Id : pDef.Id + "_" + pMaterial;
            _art[id] = art;
            asset.path_icon = WeaponIcons + art;
            asset.path_gameplay_sprite = HeldArt + art;
            asset.translation_key = id;
            asset.material = material.VanillaMaterial;
            asset.metallic = material.Metallic;
            asset.is_pool_weapon = false;
            asset.equipment_subtype = template.equipment_subtype;

            float damage = template.base_stats["damage"];
            asset.base_stats["damage"] = Mathf.Max(1f, damage * pDef.DamageMult + (material.Tier - 1) * 1.5f);
            foreach (KeyValuePair<string, float> stat in pDef.Stats)
                asset.base_stats[stat.Key] = asset.base_stats[stat.Key] + stat.Value;
            if (pDef.Class == WeaponClass.Crossbow) asset.base_stats["projectiles"] = 1f;

            asset.durability = Mathf.RoundToInt(Mathf.Max(10, template.durability) * pDef.DurabilityMult);
            asset.equipment_value = Mathf.RoundToInt(template.equipment_value * pDef.DamageMult) + (pDef.Fantasy ? 60 : 2);
            asset.setCost(0, "none", 0, "none", 0); // our smiths pay with the mod ledger, see SmithingSystem

            AttackAction effect = WeaponEffects.Get(pDef.Effect);
            if (effect != null)
                asset.action_attack_target = asset.action_attack_target == null ? effect : (AttackAction)Delegate.Combine(asset.action_attack_target, effect);
            if (pDef.MagicResist > 0f) _magicResist[id] = pDef.MagicResist;

            AssetManager.items.add(asset);
            _weapons[id] = asset;
            _baseName[id] = pDef.Name;
            string name = pDef.Fantasy ? pDef.Name : material.Name + " " + pDef.Name;
            string desc = pDef.Description + (pDef.Fantasy ? " " + EffectText(pDef.Effect) : " Forged from " + material.Name.ToLower() + ".");
            _displayName[id] = name;
            _description[id] = desc;
            Locale.Add(id, name);
            Locale.Add(id + "_description", desc);
            return true;
        }

        private static bool RegisterArmor(ArmorDef pDef, string pMaterial)
        {
            MaterialDef material = Materials.Get(pMaterial);
            if (material == null) return false;
            EquipmentAsset template = Template(pDef.Group, material);
            if (template == null) return false;
            string id = ArmorId(pDef.Id, pMaterial);
            if (AssetManager.items.get(id) != null) { _armors[id] = AssetManager.items.get(id); return true; }

            EquipmentAsset asset = CloneFrom(template, id);
            _templates[id] = template;
            _art[id] = pDef.Id + "_" + pMaterial;
            asset.path_icon = ArmorIcons + pDef.Id + "_" + pMaterial;
            asset.translation_key = id;
            asset.material = material.VanillaMaterial;
            asset.metallic = material.Metallic;
            float armor = template.base_stats["armor"];
            if (armor > 0f) asset.base_stats["armor"] = Mathf.Max(1f, armor * pDef.ArmorMult + (material.Tier - 1));
            foreach (KeyValuePair<string, float> stat in pDef.Stats)
                asset.base_stats[stat.Key] = asset.base_stats[stat.Key] + stat.Value;
            asset.equipment_value = Mathf.RoundToInt(template.equipment_value * pDef.ArmorMult) + 2;
            asset.setCost(0, "none", 0, "none", 0);
            if (pDef.MagicResist > 0f) _magicResist[id] = pDef.MagicResist;

            AssetManager.items.add(asset);
            _armors[id] = asset;
            _baseName[id] = pDef.Name;
            bool single = pDef.MaterialList.Length == 1 && (pMaterial == Materials.Cloth || pMaterial == Materials.Leather || pDef.Name.Contains(material.Name));
            string name = single ? pDef.Name : material.Name + " " + pDef.Name;
            string desc = pDef.Description + (pDef.MagicResist > 0f ? " Resists " + (int)(pDef.MagicResist * 100) + "% of magic damage." : "");
            _displayName[id] = name;
            _description[id] = desc;
            Locale.Add(id, name);
            Locale.Add(id + "_description", desc);
            return true;
        }

        internal static EquipmentAsset CloneFrom(EquipmentAsset pTemplate, string pId)
        {
            EquipmentAsset asset;
            AssetManager.items.clone(out asset, pTemplate);
            asset.id = pId;
            asset.base_stats = pTemplate.base_stats != null ? (BaseStats)pTemplate.base_stats.Clone() : new BaseStats();
            // Non-serialized runtime fields are not copied by clone(): carry the vanilla art over explicitly.
            asset.gameplay_sprites = pTemplate.gameplay_sprites;
            asset.path_gameplay_sprite = pTemplate.path_gameplay_sprite;
            asset.path_icon = pTemplate.path_icon;
            asset.cached_sprite = pTemplate.cached_sprite;
            asset.action_attack_target = pTemplate.action_attack_target;
            asset.item_modifiers = pTemplate.item_modifiers;
            asset.show_in_knowledge_window = false;
            asset.show_for_unlockables_ui = false;
            asset.unlocked_with_achievement = false;
            asset.has_locales = true;
            asset.spells = pTemplate.spells;
            asset.combat_actions = pTemplate.combat_actions;
            return asset;
        }

        private static string EffectText(string pEffect)
        {
            string text;
            return pEffect != null && WeaponEffects.Names.TryGetValue(pEffect, out text) ? text + "." : string.Empty;
        }

        // ---- sprites ---------------------------------------------------------------------------
        /// <summary>
        /// Give every mod item the held-item sprites of the vanilla item it was cloned from.
        ///
        /// Why this is needed: mods load before the game loads weapon sprites (ItemLibrary.loadSprites, run by
        /// HandRendererTexturePreloader after mod loading), and loadSprites only loads "pool weapons". At clone
        /// time the templates' gameplay_sprites are still null, so without this every unit holding a mod weapon
        /// throws a NullReferenceException inside the game's parallel actor renderer (ItemRendering line 15),
        /// which aborts that whole render batch. Runs on the main thread; safe to call repeatedly.
        /// </summary>
        public static int LinkSprites()
        {
            if (_fallbackSprites == null || _fallbackSprites.Length == 0)
            {
                foreach (string id in new[] { "sword_iron", "sword_wood", "axe_iron", "spear_iron" })
                {
                    EquipmentAsset vanilla = AssetManager.items.get(id);
                    if (vanilla != null && vanilla.gameplay_sprites != null && vanilla.gameplay_sprites.Length > 0)
                    {
                        _fallbackSprites = vanilla.gameplay_sprites;
                        break;
                    }
                }
            }
            int linked = 0, fallback = 0, custom = 0;
            foreach (KeyValuePair<string, EquipmentAsset> pair in _templates)
            {
                EquipmentAsset asset = AssetManager.items.get(pair.Key);
                if (asset == null) continue;
                if (LinkCustom(asset)) { custom++; continue; }
                EquipmentAsset template = pair.Value;
                if (template.gameplay_sprites == null && !string.IsNullOrEmpty(template.path_gameplay_sprite))
                {
                    try { template.gameplay_sprites = SpriteTextureLoader.getSpriteList(template.path_gameplay_sprite); }
                    catch (Exception e) { MfeLog.Warn("sprite load failed for " + template.id + ": " + e.Message); }
                }
                if (template.gameplay_sprites != null && template.gameplay_sprites.Length > 0)
                {
                    asset.gameplay_sprites = template.gameplay_sprites;
                    linked++;
                }
                else if (asset.equipment_type == EquipmentType.Weapon && (asset.gameplay_sprites == null || asset.gameplay_sprites.Length == 0))
                {
                    asset.gameplay_sprites = _fallbackSprites;
                    fallback++;
                }
                if (asset.cached_sprite == null) asset.cached_sprite = template.cached_sprite;
            }
            MfeLog.Info("equipment sprites linked: " + custom + " custom" + (linked > 0 ? ", " + linked + " vanilla" : "") + (fallback > 0 ? ", fallback art: " + fallback : ""));
            return linked + custom;
        }

        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();

        /// <summary>Custom held sprites and icon for a mod item. Returns false when the art is missing.</summary>
        private static bool LinkCustom(EquipmentAsset pAsset)
        {
            string art;
            if (!_art.TryGetValue(pAsset.id, out art)) return false;
            Sprite icon = Icon(pAsset);
            if (icon != null) pAsset.cached_sprite = icon;
            if (pAsset.equipment_type != EquipmentType.Weapon) return icon != null;
            Sprite[] held = null;
            try { held = SpriteTextureLoader.getSpriteList(HeldArt + art, true); }
            catch (Exception e) { MfeLog.Warn("held art missing for " + pAsset.id + ": " + e.Message); }
            if (held == null || held.Length == 0) return false;
            Array.Sort(held, (a, b) => string.CompareOrdinal(a.name, b.name));
            pAsset.gameplay_sprites = held;
            return true;
        }

        /// <summary>The mod's custom icon for an item (also used by the spawn menu).</summary>
        public static Sprite Icon(EquipmentAsset pAsset)
        {
            if (pAsset == null || string.IsNullOrEmpty(pAsset.path_icon)) return null;
            Sprite sprite;
            if (_iconCache.TryGetValue(pAsset.path_icon, out sprite)) return sprite;
            try { sprite = SpriteTextureLoader.getSprite(pAsset.path_icon); }
            catch { sprite = null; }
            _iconCache[pAsset.path_icon] = sprite;
            return sprite;
        }

        /// <summary>Runs right after the game loads item sprites and before it packs them into the hand atlas.</summary>
        [HarmonyPatch(typeof(ItemLibrary), "loadSprites")]
        internal static class LoadSpritesPatch
        {
            private static void Postfix() { LinkSprites(); }
        }

        /// <summary>
        /// Safety net for the game's renderer: an equipment asset with no sprites (from this mod or any other)
        /// gets a vanilla sprite instead of throwing inside the parallel render job. No allocation, no loading:
        /// only reads arrays prepared on the main thread.
        /// </summary>
        [HarmonyPatch(typeof(ItemRendering), "getItemMainSpriteFrame")]
        internal static class RenderGuardPatch
        {
            private static bool Prefix(IHandRenderer pHandRendererAsset, ref Sprite __result)
            {
                if (pHandRendererAsset == null) return true;
                Sprite[] sprites = pHandRendererAsset.getSprites();
                if (sprites != null && sprites.Length > 0) return true;
                __result = _fallbackSprites != null && _fallbackSprites.Length > 0 ? _fallbackSprites[0] : null;
                return __result == null; // no fallback yet: let vanilla handle it as before
            }
        }

        /// <summary>
        /// Optional: let vanilla smiths craft this mod's mundane equipment too. Applied once when enabled.
        /// </summary>
        public static void ApplyVanillaPools()
        {
            if (_vanillaPoolsAdded || !_registered || !MfeConfig.VanillaCrafting) return;
            _vanillaPoolsAdded = true;
            Dictionary<string, List<EquipmentAsset>> subtypes = AssetManager.items.equipment_by_subtypes;
            foreach (EquipmentAsset asset in _weapons.Values)
            {
                WeaponDef def = WeaponLibrary.Get(TypeOf(asset));
                if (def == null || def.Fantasy) continue;
                AddToPool(subtypes, asset);
            }
            foreach (EquipmentAsset asset in _armors.Values) AddToPool(subtypes, asset);
            MfeLog.Info("mod equipment added to vanilla crafting pools");
        }

        private static void AddToPool(Dictionary<string, List<EquipmentAsset>> pSubtypes, EquipmentAsset pAsset)
        {
            if (string.IsNullOrEmpty(pAsset.equipment_subtype)) return;
            List<EquipmentAsset> list;
            if (!pSubtypes.TryGetValue(pAsset.equipment_subtype, out list)) return;
            if (!list.Contains(pAsset))
            {
                // Vanilla crafting pays with these costs: what the item is made of
                VanillaCost(pAsset);
                list.Add(pAsset);
            }
        }

        /// <summary>The game's crafting cost of one of this mod's items, from what it is made of (the game's own
        /// resources): wood for wood, metal for metal, silver, gold, mythril, adamantine, leather for leather and
        /// cloth. Staves, like the game's own, also need a gem to focus their magic; armour takes one more of its main
        /// material than a weapon.</summary>
        private static void VanillaCost(EquipmentAsset pAsset)
        {
            string id = pAsset.id;
            string material = id.Substring(id.LastIndexOf('_') + 1);
            bool armor = id.StartsWith(ArmorPrefix);
            WeaponDef def = armor ? null : WeaponLibrary.Get(TypeOf(pAsset));
            bool staff = def != null && def.Class == WeaponClass.Staff;
            string r1, r2 = "none"; int a1, a2 = 0;
            switch (material)
            {
                case Materials.Wood: r1 = "wood"; a1 = 3; break;
                case Materials.Stone: r1 = "stone"; a1 = 3; r2 = "wood"; a2 = 1; break;
                case Materials.Copper: case Materials.Iron: r1 = "common_metals"; a1 = 2; r2 = "wood"; a2 = 1; break;
                case Materials.Bronze: case Materials.Steel: r1 = "common_metals"; a1 = 3; r2 = "wood"; a2 = 1; break;
                case Materials.Silver: r1 = "silver"; a1 = 2; r2 = "common_metals"; a2 = 1; break;
                case Materials.Gold: r1 = "gold"; a1 = 3; r2 = "common_metals"; a2 = 1; break;
                case Materials.Mythril: r1 = "mythril"; a1 = 2; r2 = "common_metals"; a2 = 1; break;
                case Materials.Adamantine: r1 = "adamantine"; a1 = 2; r2 = "mythril"; a2 = 1; break;
                case Materials.Arcane: r1 = "adamantine"; a1 = 1; r2 = "gems"; a2 = 2; break;
                case Materials.Leather: r1 = "leather"; a1 = 2; break;
                case Materials.Cloth: r1 = "leather"; a1 = 1; break;
                default: r1 = "common_metals"; a1 = 2; break;
            }
            if (armor) a1++;
            if (staff)
            {
                // a staff is a shaft of its material with a gem set in its head
                if (r2 != "gems") { r2 = "gems"; a2 = 1; }
                if (material != Materials.Wood && material != Materials.Arcane) a1 = Math.Max(1, a1 - 1);
            }
            if (r2 == "none") pAsset.setCost(0, r1, a1);
            else pAsset.setCost(0, r1, a1, r2, a2);
        }

        /// <summary>"mfe_w_long_sword_iron" → "long_sword".</summary>
        public static string TypeOf(EquipmentAsset pAsset)
        {
            if (!IsModItem(pAsset)) return null;
            string rest = pAsset.id.Substring(pAsset.id.StartsWith(WeaponPrefix) ? WeaponPrefix.Length : ArmorPrefix.Length);
            int cut = rest.LastIndexOf('_');
            return cut > 0 ? rest.Substring(0, cut) : rest;
        }
    }
}
