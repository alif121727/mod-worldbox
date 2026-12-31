using System;
using System.Collections.Generic;
using HarmonyLib;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Vanilla-style spawn bars. Like the Creatures tab, every spawnable piece of mod content is a god-power button,
    /// grouped by kind: pick a button, then click (or hold) on the map. Three tabs:
    ///   FR Buildings         guild halls · town · military · defences · farms · castles by style
    ///   FR Units & Monsters  professions by group · adventurer heroes · guild founding · dungeons and bosses
    ///   FR Knight Orders     a Grand Master per order (founds the order's base) · Chapter Houses
    /// (Items are spawned from the searchable Spawn Menu window.)
    /// Buttons are generated from <see cref="FantasyContentRegistry"/>, so new content appears automatically.
    /// Racial versions of guilds and farms are not separate buttons: placed inside a city, a building takes the
    /// architecture of that city's race (all versions stay available in the searchable Spawn Menu).
    /// </summary>
    public static class SpawnTabs
    {
        public const string PowerPrefix = "mfe_sp_";
        private static readonly Dictionary<string, ContentEntry> _byPower = new Dictionary<string, ContentEntry>();

        private sealed class Group
        {
            public string Id;
            public readonly List<ContentEntry> Entries = new List<ContentEntry>();
        }

        public static void Install()
        {
            BuildTab("mfe_tab_buildings", "FR Buildings", "Fantasy Realms buildings, farms and castles. Pick one, then click the map.",
                "MedievalFantasy/Icons/Categories/buildings", BuildingGroups());
            BuildTab("mfe_tab_units", "FR Units & Monsters", "Fantasy Realms professions, heroes, guilds and dungeon monsters.",
                "MedievalFantasy/Icons/Categories/units", UnitGroups());
            BuildTab("mfe_tab_orders", "FR Knight Orders", "Fantasy Realms knight orders. Place a Grand Master on empty land to found the order's base.",
                "MedievalFantasy/Icons/Orders/radiant", OrderGroups());
            // No items tab: weapons, armor and goods stay available in the searchable Spawn Menu window.
            MfeLog.Info("spawn tabs: " + _byPower.Count + " spawn buttons");
        }

        // ---- groups ------------------------------------------------------------------------------
        private static Group G(List<Group> pList, string pId)
        {
            Group g = new Group { Id = "mfe_grp_" + pId };
            pList.Add(g);
            return g;
        }

        private static void Add(Group pGroup, string pEntryId)
        {
            ContentEntry e = FantasyContentRegistry.Get(pEntryId);
            if (e != null) pGroup.Entries.Add(e);
        }

        private static List<Group> BuildingGroups()
        {
            List<Group> list = new List<Group>();
            // plain designs (inside a city a guild hall or farm takes that city's racial style)
            Dictionary<BuildingCategory, Group> byCat = new Dictionary<BuildingCategory, Group>();
            foreach (BuildingCategory cat in new[] { BuildingCategory.Guild })
                byCat[cat] = G(list, cat.ToString().ToLowerInvariant());
            Group guild2 = G(list, "guild_level_2"), guild3 = G(list, "guild_level_3");
            byCat[BuildingCategory.Annex] = G(list, "guild_annex");   // guild compound annexes
            foreach (BuildingCategory cat in new[] { BuildingCategory.Town, BuildingCategory.Military, BuildingCategory.Defense, BuildingCategory.Farm })
                byCat[cat] = G(list, cat.ToString().ToLowerInvariant());
            foreach (FantasyBuildingDef def in FantasyBuildings.All)
            {
                Group g;
                if (byCat.TryGetValue(def.Category, out g)) Add(g, "building_" + def.Key);
                if (def.HasLevels) { Add(guild2, "building_" + def.Key + "_l2"); Add(guild3, "building_" + def.Key + "_l3"); }
            }
            Group special = G(list, "special");
            Add(special, "building_hero_statue");
            // racial versions of every building, per style: guild halls (all levels), town, defence, farms
            foreach (string style in FantasyBuildings.RaceStyles)
            {
                Group guilds = G(list, "guilds_" + style), town = G(list, "townb_" + style),
                      defense = G(list, "defense_" + style), farms = G(list, "farms_" + style);
                foreach (FantasyBuildingDef def in FantasyBuildings.All)
                {
                    if (!def.HasRaceStyles) continue;
                    if (def.HasLevels)
                        for (int level = 1; level <= FantasyBuildings.MaxHallLevel; level++)
                            Add(guilds, "building_" + def.Key + "_" + style + (level > 1 ? "_l" + level : string.Empty));
                    else if (def.Category == BuildingCategory.Annex) Add(guilds, "building_" + def.Key + "_" + style);
                    else if (def.Category == BuildingCategory.Farm) Add(farms, "building_" + def.Key + "_" + style);
                    else if (def.Category == BuildingCategory.Defense) Add(defense, "building_" + def.Key + "_" + style);
                    else Add(town, "building_" + def.Key + "_" + style);
                }
            }
            // v2.4.0: the Blood Knight race is no longer spawned on its own (it lives on as the Order of the Blood Knights),
            // so its town buildings are not listed either
            foreach (CastleStyle style in CastleLibrary.Styles)
            {
                Group g = G(list, "castles_" + style.Id);
                for (int tier = 1; tier <= 4; tier++)
                {
                    CastleDef def = CastleLibrary.Get(style.Id, tier);
                    if (def != null) Add(g, "castle_" + def.Id);
                }
                Add(g, "castle_" + CastleLibrary.PalaceFor(style.Id).Id);
            }
            return list;
        }

        private static List<Group> UnitGroups()
        {
            List<Group> list = new List<Group>();
            // v2.4.0: no race entries: the Blood Knights are spawned as an order (Grand Master: Order of the Blood Knights)
            Group work = G(list, "workers"), craft = G(list, "crafters"), army = G(list, "army"), elite = G(list, "elite"),
                magic = G(list, "magic"), other = G(list, "society"), heroes = G(list, "heroes"), guilds = G(list, "guilds"), monsters = G(list, "monsters");
            foreach (ProfessionDef def in ProfessionLibrary.All)
            {
                Group g;
                switch (def.Category)
                {
                    case ProfessionCategory.Labor: g = work; break;
                    case ProfessionCategory.Craft: g = craft; break;
                    case ProfessionCategory.Military: g = army; break;
                    case ProfessionCategory.Elite: g = elite; break;
                    case ProfessionCategory.Magic:
                    case ProfessionCategory.Faith: g = magic; break;
                    default: g = other; break;
                }
                Add(g, "unit_" + def.Id);
            }
            foreach (AdventurerClass cls in AdventurerLibrary.Classes) Add(heroes, "hero_" + cls.Id);
            Add(heroes, "hero_legendary");
            foreach (GuildDef def in GuildLibrary.All) Add(guilds, "guild_" + def.Id);
            Group lairs = G(list, "dungeons");
            foreach (DungeonDef def in DungeonLibrary.All) Add(lairs, "dungeon_" + def.Id);
            foreach (MonsterDef m in MonsterLibrary.All) if (!(SiegeSystem.Removed && SiegeSystem.IsWeapon(m))) Add(monsters, "monster_" + m.Id);
            return list;
        }

        /// <summary>The knight orders: one Grand Master per order, and the Chapter House in every style.</summary>
        private static List<Group> OrderGroups()
        {
            List<Group> list = new List<Group>();
            Group masters = G(list, "order_masters"), houses = G(list, "order_houses");
            foreach (KnightOrderDef order in KnightOrderSystem.Orders) Add(masters, "order_" + order.Id);
            Add(houses, "building_" + FantasyBuildings.ChapterHouse);
            foreach (string style in FantasyBuildings.RaceStyles) Add(houses, "building_" + FantasyBuildings.ChapterHouse + "_" + style);
            return list;
        }

        // ---- tabs and buttons ---------------------------------------------------------------------
        private static void BuildTab(string pId, string pName, string pDescription, string pIcon, List<Group> pGroups)
        {
            Locale.Add(pId, pName);
            Locale.Add(pId + "_description", pDescription);
            PowersTab tab = TabManager.CreateTab(pId, pId, pId + "_description", UiKit.Sprite(pIcon), pId + "_description");
            List<string> ids = new List<string>();
            foreach (Group g in pGroups) if (g.Entries.Count > 0) ids.Add(g.Id);
            tab.SetLayout(ids);
            foreach (Group g in pGroups)
            {
                foreach (ContentEntry entry in g.Entries)
                {
                    try
                    {
                        // the game draws the button icon under the cursor every frame: it must never be null
                        Sprite icon = entry.Icon ?? Fallback;
                        if (icon == null) continue;
                        PowerButton button = PowerButtonCreator.CreateGodPowerButton(Power(entry), icon, null, Vector2.zero);
                        tab.AddPowerButton(g.Id, button);
                    }
                    catch (Exception e)
                    {
                        MfeLog.Warn("spawn button for " + entry.Id + " failed: " + e.Message);
                    }
                }
            }
            tab.UpdateLayout();
        }

        private static Sprite _fallback;
        private static Sprite Fallback
        {
            get
            {
                if (_fallback == null) _fallback = UiKit.Sprite("MedievalFantasy/Icons/Categories/spawn") ?? UiKit.Sprite("ui/Icons/iconQuestionMark");
                return _fallback;
            }
        }

        private static string Power(ContentEntry pEntry)
        {
            string id = PowerPrefix + pEntry.Id.ToLowerInvariant();
            if (AssetManager.powers.get(id) != null) return id;
            GodPower power = new GodPower
            {
                id = id,
                name = id,
                path_icon = "MedievalFantasy/spawn_tool",
                can_drag_map = true,
                set_used_camera_drag_on_long_move = true,
                multiple_spawn_tip = true,
                click_action = new PowerActionWithID(OnClick)
            };
            AssetManager.powers.add(power);
            _byPower[id] = pEntry;
            Locale.Add(id, pEntry.Name);
            Locale.Add(id + "_description", (string.IsNullOrEmpty(pEntry.Tooltip) ? pEntry.Description : pEntry.Tooltip) + " " + pEntry.Target + ".");
            return id;
        }

        private static bool OnClick(WorldTile pTile, string pPowerId)
        {
            ContentEntry entry;
            if (pPowerId == null || !_byPower.TryGetValue(pPowerId, out entry)) return false;
            return SpawnTool.Run(entry, pTile, 1, RarityTiers.Rare, false);
        }

        public static ContentEntry EntryOf(string pPowerId)
        {
            ContentEntry entry;
            return pPowerId != null && _byPower.TryGetValue(pPowerId, out entry) ? entry : null;
        }

        /// <summary>Selected-power icon in the toolbar: our icons don't live under ui/Icons, so supply them directly.</summary>
        [HarmonyPatch(typeof(GodPower), "getIconSprite")]
        internal static class IconPatch
        {
            private static bool Prefix(GodPower __instance, ref Sprite __result)
            {
                ContentEntry entry = __instance != null ? EntryOf(__instance.id) : null;
                if (entry == null) return true;
                __result = entry.Icon ?? Fallback;
                if (__result == null) return true;
                return false;
            }
        }
    }
}
