using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Adventurer Guilds post bounties of their own (on top of the player's reward flags, BountySystem): every so often
    /// each city with an Adventurer Guild looks for the most pressing threat on its island and pays a reward from the
    /// city's gold for it. Adventurers answer the guild's bounties exactly like the player's (BountySystem: they decide
    /// whether the gold is worth the danger, travel there and fight; the hero who lands the killing blow is paid).
    ///   * targets: a dungeon (its boss, the bounty flag on the lair), else a monster (dungeon creatures, great beasts,
    ///     the undead and demons, roaming monsters). Never a pet.
    ///   * reach: anywhere on the map (any island); the nearer and the more dangerous, the sooner it is posted; one open
    ///     bounty per guild level.
    ///   * reward: by danger (a dungeon by its level, a monster by its health), more at higher guild levels, paid from
    ///     the city's gold when posted (a poorer city posts a smaller reward, or none).
    /// </summary>
    public sealed class GuildBountySystem : IWorldSystem
    {
        public string Id { get { return "guild_bounties"; } }
        public float Interval { get { return 10f; } }
        public bool Enabled { get { return MfeConfig.Adventurers && Main.ContentReady; } }
        public void OnWorldReset() { _next.Clear(); }

        public static int Posted { get; private set; }
        private static readonly Dictionary<long, double> _next = new Dictionary<long, double>();

        public void Tick()
        {
            double now = Mfe.Now;
            foreach (City city in World.world.cities.list)
            {
                if (!Mfe.IsAlive(city)) continue;
                int level = GuildSystem.Level(city, GuildLibrary.Adventurer);
                if (level <= 0) continue;
                double next;
                if (_next.TryGetValue(city.data.id, out next) && now < next) continue;
                _next[city.data.id] = now + 30.0 + Mfe.Rand(0, 20);
                try { Post(city, level); }
                catch (Exception e) { MfeLog.Throttled("guild bounty", e); }
            }
            if (_next.Count > 4000) _next.Clear();
        }

        private static void Post(City pCity, int pLevel)
        {
            int slots = pLevel;                                                   // one open bounty per guild level
            if (BountySystem.PostedBy(pCity) >= slots) return;
            WorldTile home = pCity.getTile(false);
            if (home == null) return;
            float span = Math.Max(MapBox.width, MapBox.height);              // the whole map is the guild's hunting ground

            // a dungeon first (its boss): anywhere on the map, the nearest first
            Dungeon dungeon = null;
            float bestDist = float.MaxValue;
            foreach (Dungeon d in DungeonSystem.Active)
            {
                if (d == null || !Mfe.IsAlive(d.Boss) || d.Lair == null || BountySystem.HasBounty(d.Boss)) continue;
                float dist = Mfe.Distance(d.Lair, home);
                if (dist < bestDist) { bestDist = dist; dungeon = d; }
            }
            Actor target = dungeon != null ? dungeon.Boss : null;
            // else a monster anywhere on the map: the most dangerous, the nearer the better
            if (target == null)
            {
                float bestScore = 0f;
                foreach (Actor a in World.world.units.getSimpleList())
                {
                    if (!Eligible(a, pLevel)) continue;
                    float dist = Mfe.Distance(a.current_tile, home);
                    float score = a.getMaxHealth() * (1.2f - dist / (span * 1.5f));
                    if (score > bestScore) { bestScore = score; target = a; }
                }
            }
            if (target == null) return;
            int reward = Reward(target, dungeon, pLevel);
            int gold = Ledger.Get(pCity, Goods.Gold);
            if (gold < reward) reward = Math.Min(reward, gold / 2);
            if (reward < 30 || !Ledger.Take(pCity, Goods.Gold, reward)) return;
            if (BountySystem.PostGuild(pCity, target, dungeon, reward))
            {
                Posted++;
                if (dungeon != null)
                    Mfe.Notify("The Adventurer Guild of " + Mfe.Name(pCity) + " offers " + reward + " gold for " + (dungeon != null ? "the " + dungeon.Name : Mfe.Name(target)) + "!", "#E8C34A");
            }
        }

        private static bool Eligible(Actor a, int pLevel)
        {
            if (!Mfe.IsAlive(a) || a.current_tile == null || a.asset == null || a.asset.is_boat) return false;
            if (a.kingdom != null && a.kingdom.isCiv()) return false;                       // people are not monsters
            if (a.data.hasFlag(ClassPassiveSystem.FlagPet)) return false;
            if (BountySystem.HasBounty(a) || AdventurerSystem.IsAdventurer(a)) return false;
            return KnightOrderSystem.IsMonster(a) && (a.has_attack_target || a.data.hasFlag(DungeonSystem.FlagMinion) || a.getMaxHealth() >= 300);
        }

        private static int Reward(Actor pTarget, Dungeon pDungeon, int pLevel)
        {
            float r = pDungeon != null ? 150f + 100f * pDungeon.Level : 50f + pTarget.getMaxHealth() / 20f;
            r *= 1f + 0.25f * (pLevel - 1);
            return (int)Math.Min(1500f, r);
        }
    }
}
