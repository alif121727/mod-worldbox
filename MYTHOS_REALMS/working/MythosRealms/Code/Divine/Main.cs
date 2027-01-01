using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace DivineGodMod
{
    public static class Main
    {
        private static bool _buttonsRegistered;
        private static bool _loaded;

        public static bool DebugMode { get; set; }

        public static void Load()
        {
            if (_loaded)
            {
                LogInfo("Divine God Mod already loaded; skipping duplicate bootstrap");
                return;
            }
            _loaded = true;

            LogInfo("Divine God Mod 3.7.2 module loading inside Mythos Realms 3.7.2");
            DivineConfig.Load();
            try
            {
                DivineAttributes.Initialize();
                DragonkinAnimations.Initialize();
                DragonkinSkills.Initialize();
            }
            catch (Exception e)
            {
                LogWarning("Attribute/animation initialization skipped: " + e.Message);
            }
            try
            {
                DivineLooks.Register();
            }
            catch (Exception e)
            {
                LogWarning("Divine look registration skipped: " + e.Message);
            }

            try
            {
                DivineForms.RegisterDeities();
            }
            catch (Exception e)
            {
                LogWarning("Divine form registration skipped: " + e.Message);
            }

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
                // Register the Dragonkin race and rank traits before existing
                // dragons are adopted; addTrait cannot attach an unknown trait.
                DragonkinTraits.Register();
                DragonkinManager.Initialize();
                DragonkinManager.SetNeutralDiplomacy();
                DragonkinMountManager.Initialize();
                DivineForms.RegisterDragonkin();
            }
            catch (Exception e)
            {
                LogError("Dragonkin initialization failed: " + e.Message);
            }

            try
            {
                DivineCombat.Initialize();
            }
            catch (Exception e)
            {
                LogError("Divine combat initialization failed: " + e.Message);
            }

            try
            {
                DivinePowers.Register();
            }
            catch (Exception e)
            {
                LogError("Power registration failed: " + e.Message);
            }

            try
            {
                DragonkinPowers.Register();
            }
            catch (Exception e)
            {
                LogError("Dragonkin power registration failed: " + e.Message);
            }

            try
            {
                DivineAttributeUI.Register();
            }
            catch (Exception e)
            {
                LogWarning("Attribute tooltip registration skipped: " + e.Message);
            }

            RegisterButtons();
            LogInfo("Divine God Mod loaded: " + DivineData.All.Count + " deities");
        }

        public static void LogInfo(string pMessage) { Debug.Log("[DivineGodMod] " + pMessage); }
        public static void LogWarning(string pMessage) { Debug.LogWarning("[DivineGodMod] " + pMessage); }
        public static void LogError(string pMessage) { Debug.LogError("[DivineGodMod] " + pMessage); }

        public static void LogDebug(string pMessage)
        {
            if (DebugMode) Debug.Log("[DivineGodMod][DEBUG] " + pMessage);
        }

        private static void RegisterButtons()
        {
            if (_buttonsRegistered)
            {
                return;
            }

            Sprite fallbackIcon = SpriteTextureLoader.getSprite("ui/Icons/iconDivineLight");
            if (fallbackIcon == null)
            {
                fallbackIcon = SpriteTextureLoader.getSprite("ui/Icons/actor_traits/iconDivineScar");
            }

            DivineTabs.Initialize(fallbackIcon);
            int attached = 0;
            List<DeityDef> ordered = DivineTabs.SortedDeities();
            for (int i = 0; i < ordered.Count; i++)
            {
                DeityDef deity = ordered[i];
                try
                {
                    Sprite icon = deity.DeityId == "zeus_olympian"
                        ? ZeusVisual.CreateIcon()
                        : SpriteTextureLoader.getSprite(deity.IconPath);
                    if (icon == null)
                    {
                        icon = CreateProceduralIcon(deity.DeityId);
                    }

                    if (icon == null)
                    {
                        icon = fallbackIcon;
                    }

                    PowersTab tab = DivineTabs.GetTab(deity.Alignment + "_default");
                    if (tab == null)
                    {
                        tab = DivineTabs.GetTab(deity);
                    }
                    if (tab == null)
                    {
                        Main.LogWarning("No tab for " + deity.DeityId);
                        continue;
                    }

                    string group = DivineTabs.GetGroup(deity);

                    PowerButton button = PowerButtonCreator.CreateGodPowerButton(deity.PowerId, icon, tab.transform);
                    if (button == null)
                    {
                        Main.LogWarning("Button creation returned null for " + deity.PowerId);
                        continue;
                    }

                    if (DivineTabs.UsingGroupedLayout && DivineTabs.IsCustom(tab))
                    {
                        tab.AddPowerButton(group, button);
                    }
                    else
                    {
                        PowerButtonCreator.AddButtonToTab(button, tab);
                    }

                    attached++;
                    Main.LogInfo("Button attached: " + deity.PowerId);
                }
                catch (Exception e)
                {
                    Main.LogWarning("Failed to attach button for " + deity.PowerId + ": " + e.Message);
                }
            }

            try
            {
                PowersTab goodTab = DivineTabs.GetTab("good_default");
                if (goodTab != null)
                {
                    PowerButton judgment = PowerButtonCreator.CreateGodPowerButton(
                        "zeus_divine_judgment", fallbackIcon, goodTab.transform);
                    if (judgment != null)
                    {
                        if (DivineTabs.UsingRankGroups && DivineTabs.IsCustom(goodTab))
                        {
                            goodTab.AddPowerButton("Father of Gods", judgment);
                        }
                        else
                        {
                            PowerButtonCreator.AddButtonToTab(judgment, goodTab);
                        }
                        Main.LogInfo("Button attached: zeus_divine_judgment");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Zeus judgment button failed: " + e.Message);
            }

            PowersTab otherTab = null;
            try
            {
                otherTab = PowerButtonCreator.GetTab(PowerTabNames.Other);
                if (otherTab != null)
                {
                    PowerButton holyWarButton = PowerButtonCreator.CreateGodPowerButton(
                        "divine_holy_war", fallbackIcon, otherTab.transform);
                    if (holyWarButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(holyWarButton, otherTab);
                        Main.LogInfo("Button attached: divine_holy_war");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to attach Holy War button: " + e.Message);
            }

            try
            {
                if (otherTab != null && AssetManager.powers.get("show_mod_guide") != null)
                {
                    Sprite guideIcon = SpriteTextureLoader.getSprite("ui/Icons/iconDivineLight");
                    if (guideIcon == null) guideIcon = fallbackIcon;
                    PowerButton button = PowerButtonCreator.CreateGodPowerButton(
                        "show_mod_guide", guideIcon, otherTab.transform);
                    if (button != null)
                    {
                        Main.LogInfo("Button attached: show_mod_guide");
                    }
                    else
                    {
                        Main.LogWarning("Button creation returned null for show_mod_guide");
                    }
                }
                else
                {
                    Main.LogWarning("Guide button skipped: Other Powers tab or power unavailable");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Failed to attach Guide button: " + e.Message);
            }

            try
            {
                DragonkinPowers.AttachButtons(fallbackIcon);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin button attachment failed: " + e.Message);
            }

            DivineTabs.UpdateLayouts();
            _buttonsRegistered = true;
            Main.LogInfo("Buttons attached: " + attached + "/" + DivineData.All.Count);
        }

        private static Sprite CreateProceduralIcon(string deityId)
        {
            try
            {
                const int size = 32;
                uint hash = 2166136261u;
                for (int i = 0; i < deityId.Length; i++)
                {
                    hash = (hash ^ deityId[i]) * 16777619u;
                }

                Color32 background = new Color32(
                    (byte)(48 + (hash & 0x7f)),
                    (byte)(48 + ((hash >> 8) & 0x7f)),
                    (byte)(48 + ((hash >> 16) & 0x7f)),
                    255);
                Color32 glow = new Color32(
                    (byte)Math.Min(255, background.r + 90),
                    (byte)Math.Min(255, background.g + 90),
                    (byte)Math.Min(255, background.b + 90),
                    255);
                Color32 dark = new Color32(12, 14, 20, 255);
                Color32 rune = new Color32(245, 245, 220, 255);

                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - 15.5f;
                        float dy = y - 15.5f;
                        float distance = dx * dx + dy * dy;
                        Color32 color;
                        if (distance > 13.5f * 13.5f)
                        {
                            color = dark;
                        }
                        else if (distance >= 12.0f * 12.0f)
                        {
                            color = glow;
                        }
                        else if ((x + y + (hash % 7)) % 9 == 0 || (x - y + ((hash >> 3) % 7)) % 11 == 0)
                        {
                            color = rune;
                        }
                        else if (distance <= 4.0f * 4.0f)
                        {
                            color = new Color32(255, 255, 255, 255);
                        }
                        else
                        {
                            color = background;
                        }

                        pixels[y * size + x] = color;
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            }
            catch (Exception e)
            {
                LogWarning("Procedural icon failed for " + deityId + ": " + e.Message);
                return null;
            }
        }
    }
}
