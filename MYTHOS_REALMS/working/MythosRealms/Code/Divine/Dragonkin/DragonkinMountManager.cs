using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>
    /// Lightweight bond between a Dragonkin and a humanoid rider. It does not
    /// replace WorldBox movement; it records the pair, keeps the rider marked,
    /// and makes the Dragonkin retaliate when its rider is attacked.
    /// </summary>
    public static class DragonkinMountManager
    {
        public const string MountTraitId = "dragonkin_mount";
        public const string RiderTraitId = "dragonkin_rider";
        private const float ScanInterval = 5f;
        private const float BondRange = 6f;

        private static readonly Dictionary<long, long> Bonds = new Dictionary<long, long>();
        private static float _next;
        private static object _boundWorld;

        public static void Initialize()
        {
            Main.LogInfo("Mount system initialized: Dragonkin can bond with nearby humanoid riders");
        }

        public static void Reset()
        {
            Bonds.Clear();
            _next = 0f;
            _boundWorld = null;
        }

        public static Dictionary<long, long> GetBonds()
        {
            return new Dictionary<long, long>(Bonds);
        }

        public static void SetBonds(Dictionary<long, long> bonds)
        {
            Bonds.Clear();
            if (bonds == null) return;
            foreach (KeyValuePair<long, long> pair in bonds)
            {
                Bonds[pair.Key] = pair.Value;
            }
        }

        public static void Tick(float dt)
        {
            _next -= dt;
            if (_next > 0f)
            {
                return;
            }
            _next = ScanInterval;
            if (!MedievalFantasy.MfeConfig.DragonkinMount || World.world == null || World.world.units == null)
            {
                return;
            }
            if (!ReferenceEquals(_boundWorld, World.world))
            {
                _boundWorld = World.world;
                Bonds.Clear();
            }

            try
            {
                CleanDeadBonds();
                int bonded = 0;
                foreach (Actor dragon in World.world.units.getSimpleList())
                {
                    if (!IsEligibleMount(dragon) || BondedDragon(dragon.id))
                    {
                        continue;
                    }
                    Actor rider = FindRider(dragon);
                    if (rider == null)
                    {
                        continue;
                    }
                    Bonds[rider.id] = dragon.id;
                    rider.addTrait(RiderTraitId);
                    dragon.addTrait(MountTraitId);
                    if (rider.kingdom != null)
                    {
                        try
                        {
                            dragon.joinKingdom(rider.kingdom);
                        }
                        catch (Exception)
                        {
                        }
                    }
                    Main.LogInfo(rider.getName() + " mounts " + dragon.getName() + "; bond established.");
                    bonded++;
                    if (bonded >= 2)
                    {
                        break;
                    }
                }

                DefendRiders();
            }
            catch (Exception e)
            {
                Main.LogWarning("Mount scan skipped: " + e.Message);
            }
        }

        private static bool IsEligibleMount(Actor actor)
        {
            if (actor == null || !actor.isAlive() || !DragonkinManager.IsDragonkin(actor))
            {
                return false;
            }
            string rank = DragonkinVisual.RankOf(actor);
            return !string.IsNullOrEmpty(rank) && rank != DragonkinRanks.Half;
        }

        private static bool BondedDragon(long dragonId)
        {
            foreach (long value in Bonds.Values)
            {
                if (value == dragonId)
                {
                    return true;
                }
            }
            return false;
        }

        private static Actor FindRider(Actor dragon)
        {
            if (dragon.current_tile == null)
            {
                return null;
            }
            foreach (Actor candidate in World.world.units.getSimpleList())
            {
                if (candidate == null || candidate == dragon || !candidate.isAlive())
                {
                    continue;
                }
                if (candidate.current_tile == null || candidate.asset == null
                    || DragonkinManager.IsDragonkin(candidate) || candidate.hasTrait(RiderTraitId)
                    || Bonds.ContainsKey(candidate.id))
                {
                    continue;
                }
                string species = candidate.asset.id;
                if (species != "human" && species != "elf" && species != "orc" && species != "dwarf")
                {
                    continue;
                }
                if (candidate.current_tile.distanceTo(dragon.current_tile) <= BondRange)
                {
                    return candidate;
                }
            }
            return null;
        }

        private static void DefendRiders()
        {
            List<long> broken = null;
            foreach (KeyValuePair<long, long> pair in Bonds)
            {
                Actor rider = World.world.units.get(pair.Key);
                Actor dragon = World.world.units.get(pair.Value);
                if (rider == null || dragon == null || !rider.isAlive() || !dragon.isAlive())
                {
                    if (broken == null)
                    {
                        broken = new List<long>();
                    }
                    broken.Add(pair.Key);
                    ReleasePair(pair.Key, pair.Value);
                    continue;
                }

                try
                {
                    BaseSimObject attacker = rider.attackedBy;
                    if (attacker != null && attacker.isActor() && attacker.a != null)
                    {
                        dragon.addAggro(attacker.a);
                    }
                }
                catch (Exception)
                {
                }
            }
            if (broken != null)
            {
                for (int i = 0; i < broken.Count; i++)
                {
                    Bonds.Remove(broken[i]);
                }
            }
        }

        private static void ReleasePair(long riderId, long dragonId)
        {
            try
            {
                Actor rider = World.world != null ? World.world.units.get(riderId) : null;
                Actor dragon = World.world != null ? World.world.units.get(dragonId) : null;
                if (rider != null)
                {
                    rider.removeTrait(RiderTraitId);
                }
                if (dragon != null)
                {
                    dragon.removeTrait(MountTraitId);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void CleanDeadBonds()
        {
            List<long> broken = null;
            foreach (KeyValuePair<long, long> pair in Bonds)
            {
                Actor rider = World.world.units.get(pair.Key);
                Actor dragon = World.world.units.get(pair.Value);
                if (rider == null || dragon == null || !rider.isAlive() || !dragon.isAlive())
                {
                    if (broken == null)
                    {
                        broken = new List<long>();
                    }
                    broken.Add(pair.Key);
                    ReleasePair(pair.Key, pair.Value);
                }
            }
            if (broken != null)
            {
                for (int i = 0; i < broken.Count; i++)
                {
                    Bonds.Remove(broken[i]);
                }
            }
        }
    }
}
