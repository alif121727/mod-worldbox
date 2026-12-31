using System;

namespace DivineGodMod
{
    public static class ProphecyEffects
    {
        public static void Apply(string prophecyId)
        {
            try
            {
                if (prophecyId == "balance_collapse")
                {
                    CosmicBalance.Value += UnityEngine.Random.value < 0.5f ? -50f : 50f;
                }
                if (prophecyId == "dragonkin_dominion")
                {
                    DivineScreenEffects.PlayScreenShake(0.3f, 1f);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Prophecy effect " + prophecyId + " skipped: " + e.Message);
            }
        }
    }
}
