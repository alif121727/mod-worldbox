using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Creates items through the game's own ItemManager.generateItem (so they are normal WorldBox items:
    /// saved, repaired, inherited, shown in the item window), then stamps this mod's rarity on them.
    /// </summary>
    public static class Forge
    {
        public const string KeyForgedBy = "mfe_smith";

        public static Item Create(EquipmentAsset pAsset, City pCity, Actor pSmith, int pRarity)
        {
            if (pAsset == null || World.world == null || World.world.items == null) return null;
            Kingdom kingdom = pCity != null ? pCity.kingdom : (pSmith != null ? pSmith.kingdom : null);
            string by = pSmith != null ? pSmith.getName() : (pCity != null ? Mfe.Name(pCity) : null);
            int tries = 1 + pRarity; // better items roll more vanilla modifiers too
            Item item = World.world.items.generateItem(pAsset, kingdom, by, tries, pSmith);
            if (item == null) return null;
            ApplyRarity(item, pRarity);
            MythosRealms.MythosDivineBridge.MarkArtifact(item, pCity);
            return item;
        }

        public static void ApplyRarity(Item pItem, int pRarity)
        {
            if (pItem == null || pItem.data == null) return;
            pRarity = Mfe.Clamp(pRarity, RarityTiers.Common, RarityTiers.Mythic);
            pItem.data.set(RarityTiers.Key, pRarity);
            string unique = RarityTiers.UniqueName(pRarity, EquipmentRegistry.BaseName(pItem.getAsset()));
            if (unique != null) pItem.data.name = unique;
            pItem.calculateValues();
            pItem.data.durability = (int)(pItem.data.durability * (1f + 0.25f * pRarity));
        }

        /// <summary>Give an item straight to a unit, sending what it replaces to the city storage.</summary>
        public static bool Equip(Actor pActor, Item pItem)
        {
            if (!Mfe.IsAlive(pActor) || pItem == null || !pActor.hasEquipment()) return false;
            ActorEquipmentSlot slot = pActor.equipment.getSlot(pItem.getAsset().equipment_type);
            if (slot == null || !slot.canChangeSlot()) return false;
            if (!slot.isEmpty())
            {
                Item old = slot.getItem();
                if (old.isCursed()) return false;
                slot.takeAwayItem();
                if (pActor.hasCity()) pActor.city.tryToPutItem(old);
            }
            slot.setItem(pItem, pActor);
            if (pItem.getAsset().equipment_type == EquipmentType.Weapon) pActor.checkAttackTypes();
            pActor.setStatsDirty();
            return true;
        }

        /// <summary>Value of what the unit wears in a slot (0 if empty).</summary>
        public static int SlotValue(Actor pActor, EquipmentType pType)
        {
            if (!pActor.hasEquipment()) return int.MaxValue;
            ActorEquipmentSlot slot = pActor.equipment.getSlot(pType);
            if (slot == null) return int.MaxValue;
            return slot.isEmpty() ? 0 : slot.getItem().getValue();
        }

        /// <summary>
        /// Rarity on top of vanilla stats. Runs after vanilla computed the item's stats/value/quality.
        /// Only items stamped by this mod (data "mfe_rar") are affected.
        /// </summary>
        [HarmonyPatch(typeof(Item), "calculateValues")]
        internal static class RarityPatch
        {
            private static void Postfix(Item __instance)
            {
                int tier = RarityTiers.Of(__instance);
                if (tier <= 0) return;
                EquipmentAsset asset = __instance.getAsset();
                if (asset == null || asset.base_stats == null) return;
                float extra = RarityTiers.StatMultiplier[tier] - 1f;
                __instance._total_stats.mergeStats(asset.base_stats, extra);
                __instance._item_value = (int)(__instance._item_value * RarityTiers.StatMultiplier[tier]) + tier * 5;
                Rarity vanilla = RarityTiers.ToVanilla(tier);
                if (vanilla > __instance._quality) __instance._quality = vanilla;
            }
        }
    }
}
