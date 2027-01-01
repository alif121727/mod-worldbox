using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace DivineGodMod
{
    public sealed class DragonkinPowerDef
    {
        public string PowerId;
        public DragonkinRankDef Rank;
        public DragonkinElementDef Element;
        public string DisplayName;
        public Sprite Icon;
        public string Group;
    }

    /// <summary>Registers one summon power per rank/element pair, the brood powers, the two utility powers, and their buttons.</summary>
    public static class DragonkinPowers
    {
        public static readonly List<DragonkinPowerDef> All = new List<DragonkinPowerDef>();
        public static readonly List<string> SkillPowerIds = new List<string>();
        public const string ShapeshiftPowerId = "dragonkin_shapeshift";
        public const string BreedingPowerId = "dragonkin_breeding";
        public const string DragonGodSkillPrefix = "dragon_god_skill_";

        public static void Register()
        {
            All.Clear();
            for (int r = 0; r < DragonkinRanks.All.Count; r++)
            {
                DragonkinRankDef rank = DragonkinRanks.All[r];
                for (int e = 0; e < DragonkinElements.All.Count; e++)
                {
                    DragonkinElementDef element = DragonkinElements.All[e];
                    RegisterOne(rank, element);
                }
            }
            for (int i = 0; i < Broods.All.Count; i++)
            {
                RegisterBrood(Broods.All[i]);
            }
            RegisterUtility(ShapeshiftPowerId, "Dragonkin Shapeshift", delegate(WorldTile tile, string id)
            {
                return DragonkinSummoner.Shapeshift(tile);
            });
            RegisterUtility(BreedingPowerId, "Dragonkin Breeding", delegate(WorldTile tile, string id)
            {
                return DragonkinSummoner.Breed(tile);
            });
            RegisterDragonGodSkills();
            Main.LogInfo("Dragonkin powers ready: " + All.Count + " entries ("
                + (DragonkinRanks.All.Count * DragonkinElements.All.Count) + " Dragonkin + "
                + Broods.All.Count + " Brood) plus 2 utility and 6 Dragon God skills");
        }

        private static void RegisterDragonGodSkills()
        {
            SkillPowerIds.Clear();
            for (int i = 0; i < DragonGodSkills.Ids.Length; i++)
            {
                int index = i + 1;
                string skillId = DragonGodSkills.Ids[i];
                string powerId = DragonGodSkillPrefix + index;
                try
                {
                    if (AssetManager.powers.get(powerId) == null)
                    {
                        GodPower power = new GodPower();
                        power.id = powerId;
                        power.name = "Dragon God Skill " + index + ": " + DragonGodSkills.DisplayNames[i];
                        power.path_icon = "GameResources/icons/summon_dragonkin_dragon_god_fire.png";
                        power.click_special_action = delegate(WorldTile tile, string id)
                        {
                            try
                            {
                                if (tile == null) return false;
                                DivineInteractionEffects.OnPowerUsed(powerId);
                                return DragonGodSkills.TriggerSkill(index,
                                    new Vector2(tile.pos.x, tile.pos.y));
                            }
                            catch (Exception e)
                            {
                                Main.LogError("Dragon God skill " + skillId + " failed: " + e.Message);
                                return false;
                            }
                        };
                        AssetManager.powers.add(power);
                        Main.LogInfo("Registered power: " + powerId);
                    }
                    SkillPowerIds.Add(powerId);
                }
                catch (Exception e)
                {
                    Main.LogError("Failed to register Dragon God skill " + powerId + ": " + e.Message);
                }
            }
        }

        private static void RegisterOne(DragonkinRankDef rank, DragonkinElementDef element)
        {
            string powerId = rank.PowerId(element.Id);
            string display = rank.Id == DragonkinRanks.God
                ? DragonGodVisual.Tooltip + " — " + element.DisplayName
                : rank.DisplayName + " — " + element.DisplayName;
            try
            {
                if (AssetManager.powers.get(powerId) == null)
                {
                    GodPower power = new GodPower();
                    power.id = powerId;
                    power.name = display;
                    power.path_icon = "GameResources/icons/" + powerId + ".png";
                    string rankId = rank.Id;
                    string elementId = element.Id;
                    power.click_special_action = delegate(WorldTile tile, string id)
                    {
                        try
                        {
                            DivineInteractionEffects.OnPowerUsed(powerId);
                            return DragonkinSummoner.Summon(rankId, elementId, tile) != null;
                        }
                        catch (Exception e)
                        {
                            Main.LogError("Dragonkin summon " + powerId + " failed: " + e.Message);
                            return false;
                        }
                    };
                    AssetManager.powers.add(power);
                    Main.LogInfo("Registered power: " + powerId);
                }
                All.Add(new DragonkinPowerDef
                {
                    PowerId = powerId,
                    Rank = rank,
                    Element = element,
                    DisplayName = display,
                    Icon = rank.Id == DragonkinRanks.God
                        ? DragonGodVisual.CreateIcon(element.Id)
                        : DragonkinVisual.CreateButtonIcon(rank.Id, element.Id),
                    Group = rank.DisplayName
                });
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register Dragonkin power " + powerId + ": " + e.Message);
            }
        }

        private static void RegisterBrood(BroodDef brood)
        {
            try
            {
                if (AssetManager.powers.get(brood.PowerId) == null)
                {
                    GodPower power = new GodPower();
                    power.id = brood.PowerId;
                    power.name = brood.DisplayName;
                    power.path_icon = "GameResources/icons/" + brood.PowerId + ".png";
                    string broodId = brood.Id;
                    power.click_special_action = delegate(WorldTile tile, string id)
                    {
                        try { return BroodSummoner.Summon(broodId, tile) != null; }
                        catch (Exception e) { Main.LogError("Brood summon failed: " + e.Message); return false; }
                    };
                    AssetManager.powers.add(power);
                    Main.LogInfo("Registered power: " + brood.PowerId);
                }
                All.Add(new DragonkinPowerDef
                {
                    PowerId = brood.PowerId,
                    DisplayName = brood.DisplayName,
                    Icon = DragonkinVisual.CreateButtonIcon(DragonkinRanks.Adult, brood.Affinity),
                    Group = "Brood"
                });
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register brood power " + brood.Id + ": " + e.Message);
            }
        }

        private static void RegisterUtility(string powerId, string display, Func<WorldTile, string, bool> action)
        {
            try
            {
                if (AssetManager.powers.get(powerId) == null)
                {
                    GodPower power = new GodPower();
                    power.id = powerId;
                    power.name = display;
                    power.path_icon = "ui/Icons/iconDivineLight";
                    power.click_special_action = delegate(WorldTile tile, string id)
                    {
                        try
                        {
                            return action(tile, id);
                        }
                        catch (Exception e)
                        {
                            Main.LogError(powerId + " failed: " + e.Message);
                            return false;
                        }
                    };
                    AssetManager.powers.add(power);
                    Main.LogInfo("Registered power: " + powerId);
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register " + powerId + ": " + e.Message);
            }
        }

        public static void AttachButtons(Sprite fallbackIcon)
        {
            PowersTab tab = DivineTabs.GetDragonkinTab();
            if (tab == null)
            {
                Main.LogWarning("Dragonkin tab unavailable; buttons skipped");
                return;
            }

            int attached = 0;
            for (int i = 0; i < All.Count; i++)
            {
                DragonkinPowerDef def = All[i];
                try
                {
                    Sprite icon = def.Icon != null ? def.Icon : fallbackIcon;
                    PowerButton button = PowerButtonCreator.CreateGodPowerButton(def.PowerId, icon, tab.transform);
                    if (button == null)
                    {
                        continue;
                    }
                    if (DivineTabs.UsingGroupedLayout && DivineTabs.IsCustom(tab))
                    {
                        tab.AddPowerButton(def.Group, button);
                    }
                    else
                    {
                        PowerButtonCreator.AddButtonToTab(button, tab);
                    }
                    attached++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin button failed for " + def.PowerId + ": " + e.Message);
                }
            }

            AttachUtility(tab, ShapeshiftPowerId, "Dragonkin Powers", fallbackIcon, ref attached);
            AttachUtility(tab, BreedingPowerId, "Dragonkin Powers", fallbackIcon, ref attached);
            for (int i = 0; i < SkillPowerIds.Count; i++)
            {
                AttachUtility(tab, SkillPowerIds[i], "Dragon God Skills", fallbackIcon, ref attached);
            }
            Main.LogInfo("Dragonkin buttons attached: " + attached + "/" + (All.Count + 2 + SkillPowerIds.Count));
        }

        private static void AttachUtility(PowersTab tab, string powerId, string group, Sprite icon, ref int attached)
        {
            try
            {
                PowerButton button = PowerButtonCreator.CreateGodPowerButton(powerId, icon, tab.transform);
                if (button != null)
                {
                    if (DivineTabs.UsingGroupedLayout && DivineTabs.IsCustom(tab))
                    {
                        tab.AddPowerButton(group, button);
                    }
                    else
                    {
                        PowerButtonCreator.AddButtonToTab(button, tab);
                    }
                    attached++;
                    Main.LogInfo("Button attached: " + powerId);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin utility button failed for " + powerId + ": " + e.Message);
            }
        }
    }
}
