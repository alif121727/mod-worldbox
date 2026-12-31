using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// The secret Thieves Guild. Hidden cities with a thieves guild recruit a few citizens as assassins
    /// (flag "mfe_thief") and periodically rob a nearby rival city: gold or a rare good moves from the
    /// victim's stockpile to the guild's city. Occasionally the guild is exposed, which costs it a level
    /// and is announced. Nothing about the guild appears in public lists unless it has been exposed.
    /// </summary>
    public sealed class ThievesSystem : IWorldSystem
    {
        public const string FlagThief = "mfe_thief";
        public const string KeyExposed = "mfe_thieves_exposed";

        public string Id { get { return "thieves"; } }
        public float Interval { get { return 40f; } }
        public bool Enabled { get { return MfeConfig.Guilds; } }

        private readonly List<City> _cities = new List<City>();
        private static readonly string[] Loot = { Goods.Gold, Goods.Gold, Goods.Gold, Goods.Silver, Goods.Gems, Goods.HealingPotion, Goods.Mythril };

        public void OnWorldReset() { _cities.Clear(); }

        public static bool Exposed(City pCity)
        {
            bool exposed;
            pCity.data.get(KeyExposed, out exposed, false);
            return exposed;
        }

        public void Tick()
        {
            _cities.Clear();
            _cities.AddRange(World.world.cities.list);
            foreach (City city in _cities)
            {
                int level = GuildSystem.Level(city, GuildLibrary.Thieves);
                if (level <= 0) continue;
                Recruit(city, level);
                if (Mfe.Chance(0.35f + 0.1f * level)) Heist(city, level);
            }
        }

        private static void Recruit(City pCity, int pLevel)
        {
            int have = ProfessionSystem.Count(pCity, ProfessionLibrary.Assassin);
            if (have >= pLevel * 2) return;
            List<Actor> units = pCity.units;
            for (int i = 0; i < 6 && units.Count > 0; i++)
            {
                Actor actor = units[Mfe.Rand(0, units.Count)];
                if (!Mfe.IsAlive(actor) || actor.isBaby() || actor.isKing() || actor.isCityLeader() || actor.isWarrior()) continue;
                if (actor.data.hasFlag(FlagThief) || actor.data.hasFlag(GuildSystem.FlagGuildMaster) || AdventurerSystem.IsAdventurer(actor)) continue;
                actor.data.addFlag(FlagThief);
                return;
            }
        }

        private static void Heist(City pCity, int pLevel)
        {
            City victim = null;
            foreach (City neighbour in pCity.neighbours_cities)
            {
                if (!Mfe.IsAlive(neighbour) || neighbour == pCity) continue;
                if (victim == null || Mfe.Chance(0.4f)) victim = neighbour;
            }
            if (victim == null) return;
            string good = Mfe.Pick(Loot);
            int take = pLevel * (good == Goods.Gold ? 6 : 1);
            if (CompoundLibrary.Active(pCity, CompoundLibrary.FenceShop)) take += Math.Max(1, take / 2);   // the fence moves more
            int amount = Math.Min(Ledger.Get(victim, good), take);
            if (amount <= 0) return;
            Ledger.Take(victim, good, amount);
            Ledger.Add(pCity, good, amount);
            pCity.data.change("mfe_thieves_haul", amount, 0, int.MaxValue);

            // The guards of the victim might catch the thieves.
            int guards = ProfessionSystem.Count(victim, ProfessionLibrary.Guard) + ProfessionSystem.Count(victim, ProfessionLibrary.RoyalGuard);
            float risk = 0.04f + 0.01f * guards;
            if (CompoundLibrary.Active(pCity, CompoundLibrary.Safehouse)) risk *= 0.5f;
            if (Mfe.Chance(risk))
            {
                pCity.data.set(KeyExposed, true);
                Mfe.Notify("Guards of " + Mfe.Name(victim) + " exposed a Thieves Guild operating from " + Mfe.Name(pCity) + "!", "#C08060");
                int level = GuildSystem.Level(pCity, GuildLibrary.Thieves);
                pCity.data.set("mfe_guild_" + GuildLibrary.Thieves, Math.Max(0, level - 1));
            }
        }
    }
}
