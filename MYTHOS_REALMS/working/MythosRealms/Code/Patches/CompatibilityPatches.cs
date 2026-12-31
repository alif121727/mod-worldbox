using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Small guards against crashes that come from other mods or from renamed vanilla content.
    /// They only act in cases where the game would otherwise throw.
    /// </summary>
    internal static class CompatibilityPatches
    {
        /// <summary>
        /// Actor.createNewWeapon(id) passes AssetManager.items.get(id) straight into Item.setAsset, which throws a
        /// NullReferenceException when the id doesn't exist. WorldBox 0.51 renamed "stick" to "stick_wood", and some
        /// mods (for example CoreBox's RPG jobs) still ask for "stick", which spams the error log every tick.
        /// Map a missing id to its "_wood" variant when one exists, otherwise skip the call.
        /// </summary>
        [HarmonyPatch(typeof(Actor), "createNewWeapon")]
        internal static class MissingWeaponIdPatch
        {
            private static bool Prefix(ref string pItemId, ref bool __result)
            {
                if (string.IsNullOrEmpty(pItemId)) { __result = false; return false; }
                if (AssetManager.items.get(pItemId) != null) return true;
                string wood = pItemId + "_wood";
                if (AssetManager.items.get(wood) != null)
                {
                    pItemId = wood;
                    return true;
                }
                MfeLog.Throttled("createNewWeapon", new System.Exception("unknown weapon id '" + pItemId + "' requested; skipped"));
                __result = false;
                return false;
            }
        }
    }
}
