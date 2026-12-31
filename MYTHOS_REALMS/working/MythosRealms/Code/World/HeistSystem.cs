using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Grand heists and guild rivalries.
    ///  * Heists: a city with a Thieves' Den sends its best assassin to rob the treasury of a rich city of another
    ///    kingdom. The thief really travels there; on arrival the odds depend on the target's guards and towers and on
    ///    the thief's level. Success moves up to 30% of the target's gold (and sometimes a rare good) home; failure
    ///    ends at the gallows. (The guild's small everyday thefts stay in ThievesSystem.)
    ///  * Rivalries: guilds of the same kind in neighbouring kingdoms settle their feud in a champions' duel: the
    ///    winner gains fame and experience for their guild, the loser limps home badly hurt.
    /// </summary>
    public sealed class HeistSystem : IWorldSystem
    {
        private sealed class Heist
        {
            public Actor Thief;
            public City From, Target;
            public double Start;
        }

        private static readonly string[] RivalGuilds = { GuildLibrary.Adventurer, GuildLibrary.Warrior, GuildLibrary.Mage, GuildLibrary.Hunter };

        public string Id { get { return "heists"; } }
        public float Interval { get { return 12f; } }
        public bool Enabled { get { return MfeConfig.Heists && MfeConfig.Guilds; } }

        public static int Heists { get; private set; }
        public static int Duels { get; private set; }

        private readonly List<Heist> _heists = new List<Heist>();

        public void OnWorldReset() { _heists.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            try { Progress(); } catch (Exception e) { MfeLog.Throttled("heist", e); }
            try { if (_heists.Count < 3 && Mfe.Chance(0.2f)) Plan(); } catch (Exception e) { MfeLog.Throttled("heist plan", e); }
            try { if (Mfe.Chance(0.08f)) Rivalry(); } catch (Exception e) { MfeLog.Throttled("guild rivalry", e); }
        }

        // ---- heists ------------------------------------------------------------------------------------------
        private void Plan()
        {
            List<City> dens = new List<City>();
            foreach (City c in World.world.cities.list)
                if (Mfe.IsAlive(c) && c.kingdom != null && FantasyBuildings.Count(c, FantasyBuildings.ThievesDen) > 0) dens.Add(c);
            if (dens.Count == 0) return;
            City from = Mfe.Pick(dens);
            Actor thief = null;
            foreach (Actor a in AdventurerSystem.RosterOf(from))
            {
                string cls;
                a.data.get(AdventurerSystem.KeyClass, out cls, null);
                if (cls == "assassin" && AdventureSystem.Idle(a, false) && !Busy(a)) { thief = a; break; }
            }
            if (thief == null) return;
            WorldTile home = from.getTile(false);
            City target = null;
            int richest = 59;
            foreach (City c in World.world.cities.list)
            {
                if (!Mfe.IsAlive(c) || c.kingdom == null || c.kingdom == from.kingdom) continue;
                if (from.kingdom.hasAlliance() && c.kingdom.getAlliance() == from.kingdom.getAlliance()) continue;
                WorldTile t = c.getTile(false);
                if (t == null || home == null || !t.isSameIsland(home) || Mfe.Distance(t, home) > 150f) continue;
                int gold = Ledger.Get(c, Goods.Gold);
                if (gold > richest) { richest = gold; target = c; }
            }
            if (target == null) return;
            _heists.Add(new Heist { Thief = thief, From = from, Target = target, Start = Mfe.Now });
            AdventureSystem.Go(thief, target.getTile(false));
        }

        private bool Busy(Actor pActor) { foreach (Heist h in _heists) if (h.Thief == pActor) return true; return false; }

        private void Progress()
        {
            for (int i = _heists.Count - 1; i >= 0; i--)
            {
                Heist h = _heists[i];
                WorldTile goal = Mfe.IsAlive(h.Target) ? h.Target.getTile(false) : null;
                if (!Mfe.IsAlive(h.Thief) || goal == null || !Mfe.IsAlive(h.From) || Mfe.Now - h.Start > 300) { _heists.RemoveAt(i); continue; }
                if (h.Thief.current_tile == null) continue;
                if (Mfe.Distance(h.Thief.current_tile, goal) > 6f)
                {
                    if (!h.Thief.is_moving && !h.Thief.isFighting()) AdventureSystem.Go(h.Thief, goal);
                    continue;
                }
                Resolve(h);
                _heists.RemoveAt(i);
            }
        }

        private static void Resolve(Heist pHeist)
        {
            City target = pHeist.Target;
            int guards = ProfessionSystem.Count(target, ProfessionLibrary.Guard) + 2 * FantasyBuildings.Count(target, FantasyBuildings.GuardTower)
                         + FantasyBuildings.Count(target, FantasyBuildings.WallTower);
            float odds = Mfe.Clamp(0.65f - guards * 0.04f + AdventurerSystem.Level(pHeist.Thief) * 0.005f, 0.15f, 0.85f);
            Heists++;
            if (Mfe.Chance(odds))
            {
                int loot = Math.Min(250, Ledger.Get(target, Goods.Gold) * 3 / 10);
                if (loot > 0 && Ledger.Take(target, Goods.Gold, loot)) Ledger.Add(pHeist.From, Goods.Gold, loot);
                string bonus = null;
                foreach (string rare in new[] { Goods.Gems, Goods.Mythril, Goods.Silver })
                {
                    if (Ledger.Get(target, rare) >= 3 && Mfe.Chance(0.4f) && Ledger.Take(target, rare, 3)) { Ledger.Add(pHeist.From, rare, 3); bonus = Goods.NameOf(rare).ToLower(); break; }
                }
                AdventurerSystem.GrantXp(pHeist.Thief, 120, "heist");
                AdventureSystem.Go(pHeist.Thief, pHeist.From.getTile(false));
                string text = "Heist! " + Mfe.Name(pHeist.Thief) + " of the " + Mfe.Name(pHeist.From) + " Thieves' Den emptied the treasury of "
                              + Mfe.Name(target) + " (" + loot + " gold" + (bonus != null ? " and " + bonus : "") + ")";
                Chronicle.Add(text);
                if (MfeConfig.Notifications) Mfe.Notify(text, "#9AA0B0");
            }
            else
            {
                Chronicle.Add(Mfe.Name(pHeist.Thief) + " was caught robbing the treasury of " + Mfe.Name(target) + " and hanged");
                pHeist.Thief.die(true, AttackType.Other, false, false);
            }
        }

        // ---- rivalries ---------------------------------------------------------------------------------------
        private static void Rivalry()
        {
            string guild = Mfe.Pick(RivalGuilds);
            List<City> halls = new List<City>();
            foreach (City c in World.world.cities.list)
                if (Mfe.IsAlive(c) && c.kingdom != null && GuildSystem.Level(c, guild) > 0) halls.Add(c);
            if (halls.Count < 2) return;
            City a = Mfe.Pick(halls);
            City b = null;
            foreach (City c in halls)
                if (c.kingdom != a.kingdom && a.neighbours_kingdoms != null && a.neighbours_kingdoms.Contains(c.kingdom)) { b = c; break; }
            if (b == null) return;
            Actor ca = Champion(a), cb = Champion(b);
            if (ca == null || cb == null) return;
            int sa = AdventurerSystem.Level(ca) * 3 + Mfe.Rand(0, 30), sb = AdventurerSystem.Level(cb) * 3 + Mfe.Rand(0, 30);
            Actor winner = sa >= sb ? ca : cb, loser = winner == ca ? cb : ca;
            City wc = winner == ca ? a : b, lc = winner == ca ? b : a;
            AdventurerSystem.GrantXp(winner, 120, "guild duel");
            GuildSystem.AddXp(wc, guild, 20f);
            loser.setHealth(Math.Max(1, loser.getMaxHealth() / 10), true);
            Duels++;
            GuildDef def = GuildLibrary.Get(guild);
            Chronicle.Add("The " + (def != null ? def.Name : "guild") + "s of " + Mfe.Name(wc) + " and " + Mfe.Name(lc) + " settled their feud: "
                          + Mfe.Name(winner) + " defeated " + Mfe.Name(loser) + " in a champions' duel");
        }

        private static Actor Champion(City pCity)
        {
            Actor best = null;
            int lvl = -1;
            foreach (Actor a in AdventurerSystem.RosterOf(pCity))
            {
                if (!AdventureSystem.Idle(a, false)) continue;
                int l = AdventurerSystem.Level(a);
                if (l > lvl) { lvl = l; best = a; }
            }
            return best;
        }
    }
}
