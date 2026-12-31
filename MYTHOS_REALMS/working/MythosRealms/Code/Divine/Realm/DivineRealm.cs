using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public static class DivineRealm
    {
        public static readonly string[] Mythoi =
        {
            "Greek", "Norse", "Egyptian", "Japanese", "Chinese", "Hindu", "Cthulhu",
            "Middle-earth", "Warhammer", "Roman", "Slavic", "Aztec", "Mesopotamian",
            "Chinese Fiction", "Vodou", "Star Wars", "Warhammer 40k", "Persian", "Celtic"
        };

        public static void Initialize()
        {
            RealmTraits.Register();
            Main.LogInfo("DivineRealm initialized. 19 realms registered.");
        }

        public static void Enter(string mythos)
        {
            try
            {
                int count = 0;
                if (World.world != null)
                {
                    foreach (Actor actor in World.world.units.getSimpleList())
                    {
                        if (actor == null || !actor.isAlive() || !actor.hasTrait("divine_core")) continue;
                        DeityDef def = DivineData.FindForActor(actor);
                        if (def == null || def.Mythos != mythos) continue;
                        actor.addTrait("divine_realm_blessing");
                        count++;
                    }
                }
                Main.LogInfo("Divine Realm entered: " + mythos + " by " + count + " gods.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine Realm enter skipped: " + e.Message);
            }
        }

        public static void Exit(string mythos)
        {
            try
            {
                int count = 0;
                if (World.world != null)
                {
                    foreach (Actor actor in World.world.units.getSimpleList())
                    {
                        if (actor == null || !actor.isAlive() || !actor.hasTrait("divine_realm_blessing")) continue;
                        DeityDef def = DivineData.FindForActor(actor);
                        if (def == null || def.Mythos != mythos) continue;
                        actor.removeTrait("divine_realm_blessing");
                        count++;
                    }
                }
                Main.LogInfo("Divine Realm exited: " + mythos + " by " + count + " gods.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine Realm exit skipped: " + e.Message);
            }
        }
    }
}
