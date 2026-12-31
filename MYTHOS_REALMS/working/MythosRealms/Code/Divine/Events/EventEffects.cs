using System;

namespace DivineGodMod
{
    public static class MythicEventEffects
    {
        public static void Apply(string eventId)
        {
            try
            {
                switch (eventId)
                {
                    case "ragnarok":
                        DivineScreenEffects.PlayScreenShake(1f, 2f);
                        break;
                    case "titanomachy":
                        DivineScreenEffects.PlayScreenShake(0.8f, 1.5f);
                        break;
                    case "fall_of_olympus":
                        DivineScreenEffects.PlayScreenShake(0.8f, 1.5f);
                        break;
                    case "tiamat_awakening":
                        DivineScreenEffects.PlayScreenShake(0.7f, 1.2f);
                        break;
                    case "outer_god_awakening":
                        DivineScreenEffects.PlayScreenShake(1f, 2f);
                        break;
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Event effect " + eventId + " skipped: " + e.Message);
            }
        }
    }
}
