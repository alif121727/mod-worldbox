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
    }
}
