using System;

namespace DivineGodMod
{
    /// <summary>
    /// Registers one GodPower per deity. Every click delegates to the single
    /// DivineSummoner.Summon path so spawn logic is never duplicated.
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
                    GodPower power = new GodPower();
                    power.id = deity.PowerId;
                    power.name = "Summon " + deity.DisplayName;
                    power.path_icon = "iconDivineLight";

                    string deityId = deity.DeityId;
                    power.click_special_action = delegate(WorldTile tile, string powerId)
                    {
                        DivineSummoner.Summon(deityId, tile);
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
        }
    }
}
