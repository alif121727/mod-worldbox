using System;
using NeoModLoader.api;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace DivineGodMod
{
    public class Main : BasicMod<Main>
    {
        private static bool _buttonsRegistered;

        protected override void OnModLoad()
        {
            LogInfo("Divine God Mod 1.0.0 loading");
            try
            {
                DivineTraits.Register();
            }
            catch (Exception e)
            {
                LogError("Trait registration failed: " + e.Message);
            }

            try
            {
                DivinePowers.Register();
            }
            catch (Exception e)
            {
                LogError("Power registration failed: " + e.Message);
            }

            RegisterButtons();
            LogInfo("Divine God Mod loaded: " + DivineData.All.Count + " deities");
        }

        private static void RegisterButtons()
        {
            if (_buttonsRegistered)
            {
                return;
            }

            Sprite icon = SpriteTextureLoader.getSprite("ui/Icons/iconDivineLight");
            if (icon == null)
            {
                icon = SpriteTextureLoader.getSprite("ui/Icons/actor_traits/iconDivineScar");
            }

            if (icon == null)
            {
                LogWarning("Divine icon not found; buttons will use a blank icon");
            }

            PowersTab tab = null;
            bool customTab = false;
            try
            {
                tab = TabManager.CreateTab("DivineGods", "divine_gods_tab", "divine_gods_tab_desc", icon);
                customTab = tab != null;
            }
            catch (Exception e)
            {
                LogWarning("Custom Divine Gods tab failed: " + e.Message);
            }

            if (tab == null)
            {
                try
                {
                    tab = PowerButtonCreator.GetTab(PowerTabNames.Other);
                }
                catch (Exception e)
                {
                    LogWarning("Fallback powers tab failed: " + e.Message);
                }
            }

            if (tab == null)
            {
                LogWarning("Powers tab not found; buttons skipped");
                return;
            }

            int attached = 0;
            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                try
                {
                    PowerButton button = PowerButtonCreator.CreateGodPowerButton(deity.PowerId, icon, tab.transform);
                    if (button == null)
                    {
                        LogWarning("Button creation returned null for " + deity.PowerId);
                        continue;
                    }

                    if (customTab)
                    {
                        tab.AddPowerButton("Default", button);
                    }
                    else
                    {
                        PowerButtonCreator.AddButtonToTab(button, tab);
                    }

                    attached++;
                    LogInfo("Button attached: " + deity.PowerId);
                }
                catch (Exception e)
                {
                    LogWarning("Failed to attach button for " + deity.PowerId + ": " + e.Message);
                }
            }

            try
            {
                tab.UpdateLayout();
            }
            catch (Exception e)
            {
                LogWarning("Powers tab layout update failed: " + e.Message);
            }

            _buttonsRegistered = true;
            LogInfo("Buttons attached: " + attached + "/" + DivineData.All.Count);
        }
    }
}
