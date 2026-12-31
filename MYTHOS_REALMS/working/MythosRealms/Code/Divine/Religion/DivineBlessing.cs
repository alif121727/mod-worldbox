using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Automatic blessing and curse of nearby mortals. The template
    /// traits are intentionally simple; stacking is avoided by the trait id.</summary>
    public static class DivineBlessing
    {
        private static float _next;

        public static void Reset()
        {
            _next = 0f;
        }

        public static void Initialize()
        {
            Register("divine_blessing", 500f, 20f, 2f);
            Register("divine_curse", -200f, -10f, -1f);
            Main.LogInfo("DivineBlessing initialized. Blessing and curse templates ready.");
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f) return;
            _next = 30f;
            try
            {
                if (World.world == null) return;
                foreach (Actor deity in World.world.units.getSimpleList())
                {
                    if (deity == null || !deity.isAlive() || deity.current_tile == null || !deity.hasTrait("divine_core")) continue;
                    DeityDef def = DivineData.FindForActor(deity);
                    if (def == null) continue;
                    int count = 0;
                    foreach (Actor mortal in Finder.getUnitsFromChunk(deity.current_tile, 1, 10f))
                    {
                        if (mortal == null || !mortal.isAlive() || mortal.hasTrait("divine_core")) continue;
                        mortal.addTrait(def.Alignment == "good" ? "divine_blessing" : "divine_curse");
                        count++;
                    }
                    if (count > 0)
                    {
                        Main.LogInfo(def.DisplayName + (def.Alignment == "good" ? " blessed " : " cursed ")
                            + count + " followers");
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Blessing tick skipped: " + e.Message);
            }
        }

        private static void Register(string id, float health, float damage, float speed)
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
                trait.base_stats["speed"] = speed;
                trait.can_be_given = true;
                AssetManager.traits.add(trait);
                Main.LogInfo("Registered trait: " + id);
            }
            catch (Exception e)
            {
                Main.LogWarning("Religion trait " + id + " skipped: " + e.Message);
            }
        }
    }
}
