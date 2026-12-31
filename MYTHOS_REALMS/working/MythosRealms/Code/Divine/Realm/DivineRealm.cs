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
            Main.LogInfo("Divine Realm entered: " + mythos + " by its pantheon.");
        }

        public static void Exit(string mythos)
        {
            Main.LogInfo("Divine Realm exited: " + mythos);
        }
    }
}
