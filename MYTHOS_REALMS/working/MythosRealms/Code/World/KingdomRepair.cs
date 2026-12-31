using System;
using System.Collections.Generic;
using ai.behaviours;
using HarmonyLib;

namespace MedievalFantasy
{
    /// <summary>
    /// Keeps every village tied to a living kingdom (v2.4.2). A unit without a city whose kingdom has been destroyed
    /// could still found a village "for" that dead kingdom: the village then had no king, was missing from the kingdom
    /// list and could not be at war until the world was saved and loaded again.
    ///  * Such units now become nomads instead (as the game does for a fallen kingdom's survivors), and this mod's own
    ///    creatures (cavalry, war wagons, siege engines, beasts) never found villages.
    ///  * Any village still left on a dead kingdom becomes a kingdom of its own, ruled by its leader or an adult of it.
    /// </summary>
    public sealed class KingdomRepairSystem : IWorldSystem
    {
        public string Id { get { return "kingdom_repair"; } }
        public float Interval { get { return 4f; } }
        public bool Enabled { get { return true; } }

        public static int Repaired { get; private set; }

        private readonly List<City> _broken = new List<City>();

        public void OnWorldReset() { _broken.Clear(); Repaired = 0; }

        public void Tick()
        {
            if (!Main.ContentReady || World.world == null || World.world.cities == null) return;
            _broken.Clear();
            foreach (City c in World.world.cities.list)
                if (Mfe.IsAlive(c) && Broken(c.kingdom)) _broken.Add(c);
            foreach (City c in _broken)
            {
                try { Repair(c); }
                catch (Exception e) { MfeLog.Throttled("kingdom repair", e); }
            }
        }

        /// <summary>
        /// A village's kingdom that the game does not treat as a kingdom: gone, dropped from the kingdom list, or not a
        /// civilised kingdom at all (wild creatures, nomads, mobs). Such a village gets no king, no diplomacy and no
        /// place in the kingdom list.
        /// </summary>
        internal static bool Broken(Kingdom pKingdom)
        {
            if (IsDead(pKingdom)) return true;
            if (!pKingdom.isCiv()) return true;
            return World.world.kingdoms != null && !World.world.kingdoms.list.Contains(pKingdom);
        }

        /// <summary>No kingdom, or one the game has already removed.</summary>
        internal static bool IsDead(Kingdom pKingdom)
        {
            return pKingdom == null || pKingdom.data == null || !pKingdom.isAlive();
        }

        private static void Repair(City pCity)
        {
            Actor ruler = CanRule(pCity.leader) ? pCity.leader : null;
            if (ruler == null)
                foreach (Actor a in pCity.units)
                    if (CanRule(a) && !a.isBaby()) { ruler = a; break; }
            if (ruler == null) return;                     // nobody left: the game abandons the village as usual
            Kingdom fresh = pCity.makeOwnKingdom(ruler, false, false);
            if (!Mfe.IsAlive(fresh)) return;
            Repaired++;
            MfeLog.Info("Kingdom repair: " + Mfe.Name(pCity) + " had no living kingdom and became " + Mfe.Name(fresh));
        }

        /// <summary>Alive and not the king of some other, living kingdom (a dead kingdom's crown does not count).</summary>
        private static bool CanRule(Actor pActor)
        {
            return Mfe.IsAlive(pActor) && (!pActor.isKing() || IsDead(pActor.kingdom));
        }

        /// <summary>The vanilla "build a city here" step of a unit without a city.</summary>
        [HarmonyPatch(typeof(BehCheckBuildCity), "execute")]
        internal static class NoOrphanVillagePatch
        {
            private static bool Prefix(Actor pActor, ref BehResult __result)
            {
                if (!Main.ContentReady || pActor == null) return true;
                try
                {
                    bool dead = IsDead(pActor.kingdom);
                    bool creature = pActor.asset != null && MonsterLibrary.Get(pActor.asset.id) != null;
                    // a unit of a wild or mob kingdom (not nomads, who found a proper kingdom) never founds a village for it
                    bool uncivil = !dead && !pActor.kingdom.isCiv() && !pActor.kingdom.isNomads();
                    if (!dead && !creature && !uncivil) return true;
                    if (dead && !creature && pActor.city == null) pActor.setDefaultKingdom();  // a nomad again; nomads found a proper kingdom of their own
                    __result = BehResult.Stop;
                    return false;
                }
                catch (Exception e)
                {
                    MfeLog.Throttled("orphan village", e);
                    return true;
                }
            }
        }
    }
}
