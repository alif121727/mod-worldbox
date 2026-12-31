using System;

namespace DivineGodMod
{
    public static class RealmTraits
    {
        public static void Register()
        {
            Register("divine_realm_blessing", 5000f, 100f);
            Register("foreign_realm", -2000f, -40f);
        }

        private static void Register(string id, float health, float damage)
        {
            try
            {
                if (AssetManager.traits.get(id) != null) return;
                ActorTrait trait = new ActorTrait();
                trait.id = id;
                trait.name = id;
                trait.type = health < 0f ? TraitType.Negative : TraitType.Positive;
                trait.base_stats["health"] = health;
                trait.base_stats["damage"] = damage;
                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + id);
            }
            catch (Exception e)
            {
                Main.LogWarning("Realm trait " + id + " skipped: " + e.Message);
            }
        }
    }
}
