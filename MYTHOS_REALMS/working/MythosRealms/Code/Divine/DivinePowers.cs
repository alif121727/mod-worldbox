using System;

namespace DivineGodMod
{
    /// <summary>
    /// Registers one summon power per deity. Every click goes through the same
    /// summon path and then fires that deity's one-shot summon effect.
    /// </summary>
    public static class DivinePowers
    {
        public static void Register()
        {
            RegisterGuidePower();

            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                try
                {
                    if (AssetManager.powers.get(deity.PowerId) != null)
                    {
                        Main.LogInfo("Power already registered, skipping: " + deity.PowerId);
                        continue;
                    }

                    GodPower power = new GodPower();
                    power.id = deity.PowerId;
                    power.name = "Summon " + deity.DisplayName;
                    power.path_icon = deity.IconPath;

                    DeityDef captured = deity;
                    power.click_special_action = delegate(WorldTile tile, string powerId)
                    {
                        try
                        {
                            DivineAnimations.PlayAnimation(captured.SummonAnimationId, tile, null);
                            Actor actor = DivineSummoner.Summon(captured.DeityId, tile);
                            DivineEffects.RunSummon(captured, tile, actor);
                        }
                        catch (Exception e)
                        {
                            Main.LogError("Summon " + captured.DeityId + " failed: " + e.Message);
                        }

                        return true;
                    };

                    AssetManager.powers.add(power);
                    Main.LogInfo("Registered power: " + deity.PowerId);
                }
                catch (Exception e)
                {
                    Main.LogError("Failed to register power " + deity.PowerId + ": " + e.Message);
                }
            }

            try
            {
                if (AssetManager.powers.get("zeus_divine_judgment") == null)
                {
                    GodPower judgment = new GodPower();
                    judgment.id = "zeus_divine_judgment";
                    judgment.name = "Penghakiman Zeus";
                    judgment.path_icon = "GameResources/icons/zeus_olympian.png";
                    judgment.click_special_action = delegate(WorldTile tile, string powerId)
                    {
                        DivineInteractionEffects.OnPowerUsed("zeus_divine_judgment");
                        return ZeusFatherOfGods.Judgment(tile);
                    };
                    AssetManager.powers.add(judgment);
                    Main.LogInfo("Registered power: zeus_divine_judgment");
                }
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register zeus_divine_judgment: " + e.Message);
            }

            try
            {
                if (AssetManager.powers.get("divine_holy_war") != null)
                {
                    Main.LogInfo("Power already registered, skipping: divine_holy_war");
                    return;
                }

                GodPower holyWar = new GodPower();
                holyWar.id = "divine_holy_war";
                holyWar.name = "Perang Suci";
                holyWar.path_icon = "ui/Icons/iconDivineLight";
                holyWar.click_special_action = delegate(WorldTile tile, string powerId)
                {
                    try
                    {
                        DivineKingdomManager.EnforceAlignmentHostility();
                    }
                    catch (Exception e)
                    {
                        Main.LogWarning("Holy War failed: " + e.Message);
                    }

                    return true;
                };

                AssetManager.powers.add(holyWar);
                Main.LogInfo("Registered power: divine_holy_war");
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register divine_holy_war: " + e.Message);
            }
        }

        private static void RegisterGuidePower()
        {
            try
            {
                if (AssetManager.powers.get("show_mod_guide") != null)
                {
                    Main.LogInfo("Power already registered, skipping: show_mod_guide");
                    return;
                }

                GodPower guide = new GodPower();
                guide.id = "show_mod_guide";
                guide.name = "Panduan Mod";
                guide.path_icon = "ui/Icons/iconDivineLight";
                guide.click_special_action = delegate(WorldTile tile, string powerId)
                {
                    string text = "=== DIVINE GOD MOD v3.7.2 ===\n"
                        + "119 dewa (77 good + 42 evil), 66 Dragonkin, 22 Brood, 39 kingdoms\n"
                        + "3 tabs: Dewa Baik, Dewa Jahat, Dragonkin\n"
                        + "8 god ranks: Father of Gods > Outer God > Primordial > Sovereign > Major > Strong > Lesser > Demigod\n"
                        + "6 Dragonkin ranks: Dragon God > Dragon King > Dragon Superior > Dragon Elder > Dragon Adult > Half-Dragon\n"
                        + "11 affinities: Fire, Ice, Lightning, Earth, Wind, Water, Shadow, Light, Poison, Nature, Black\n"
                        + "GodPower utama: summon_<deity>, summon_dragonkin_<rank>_<affinity>, summon_brood_guards\n"
                        + "Config: config.json (enable_visuals, enable_persistence, debug_mode, performance_budget_ms)\n"
                        + "Guide lengkap: README.md";
                    Main.LogInfo("Guide displayed: 119 gods, 66 Dragonkin, 22 Brood, 39 kingdoms, 100 features.");
                    try
                    {
                        WorldTip.showNow(text, false, "center", 10f, "#F3961F");
                    }
                    catch (Exception e)
                    {
                        Main.LogWarning("Guide on-screen display unavailable: " + e.Message);
                    }
                    return true;
                };

                AssetManager.powers.add(guide);
                Main.LogInfo("Registered power: show_mod_guide");
            }
            catch (Exception e)
            {
                Main.LogError("Failed to register show_mod_guide: " + e.Message);
            }
        }
    }
}
