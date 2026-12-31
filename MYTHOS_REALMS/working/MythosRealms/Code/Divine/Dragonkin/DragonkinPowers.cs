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
    }

    /// <summary>Registers sixty summon powers, the two utility powers, and their buttons.</summary>
    public static class DragonkinPowers
    {
        public static readonly List<DragonkinPowerDef> All = new List<DragonkinPowerDef>();
        public const string ShapeshiftPowerId = "dragonkin_shapeshift";
        public const string BreedingPowerId = "dragonkin_breeding";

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
            RegisterUtility(ShapeshiftPowerId, "Dragonkin Shapeshift", delegate(WorldTile tile, string id)
            {
                return DragonkinSummoner.Shapeshift(tile);
            });
            RegisterUtility(BreedingPowerId, "Dragonkin Breeding", delegate(WorldTile tile, string id)
            {
                return DragonkinSummoner.Breed(tile);
            });
            Main.LogInfo("Dragonkin powers ready: " + All.Count + " entries including 60 summon powers");
        }

        private static void RegisterOne(DragonkinRankDef rank, DragonkinElementDef element)
        {
            string powerId = rank.PowerId(element.Id);
            string display = rank.DisplayName + " — " + element.DisplayName;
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
                    Icon = DragonkinVisual.CreateButtonIcon(rank.Id, element.Id)
                });
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register Dragonkin power " + powerId + ": " + e.Message);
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
                    tab.AddPowerButton(def.Rank.DisplayName, button);
                    attached++;
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin button failed for " + def.PowerId + ": " + e.Message);
                }
            }

            AttachUtility(tab, ShapeshiftPowerId, "Dragonkin Powers", fallbackIcon, ref attached);
            AttachUtility(tab, BreedingPowerId, "Dragonkin Powers", fallbackIcon, ref attached);
            Main.LogInfo("Dragonkin buttons attached: " + attached + "/62");
        }

        private static void AttachUtility(PowersTab tab, string powerId, string group, Sprite icon, ref int attached)
        {
            try
            {
                PowerButton button = PowerButtonCreator.CreateGodPowerButton(powerId, icon, tab.transform);
                if (button != null)
                {
                    tab.AddPowerButton(group, button);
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
