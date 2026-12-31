using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Royal marriages and wars of succession.
    ///  * Marriages: two neighbouring kingdoms at peace, both ruled by a king and neither already in an alliance,
    ///    may join their royal houses; the wedding seals an alliance between them.
    ///  * Succession: when the king of a large kingdom (3+ cities) dies, a powerful lord may refuse the new monarch:
    ///    his city breaks away as a rival kingdom and a war of succession begins.
    /// </summary>
    public sealed class RoyalSystem : IWorldSystem
    {
        public string Id { get { return "royal_politics"; } }
        public float Interval { get { return 15f; } }
        public bool Enabled { get { return MfeConfig.RoyalPolitics; } }

        public static int Weddings { get; private set; }
        public static int Successions { get; private set; }

        private readonly Dictionary<Kingdom, Actor> _kings = new Dictionary<Kingdom, Actor>();
        private readonly List<Kingdom> _kingdoms = new List<Kingdom>();

        public void OnWorldReset() { _kings.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _kingdoms.Clear();
            foreach (Kingdom k in World.world.kingdoms.list)
                if (Mfe.IsAlive(k) && k.isCiv()) _kingdoms.Add(k);
            try { CheckSuccessions(); } catch (Exception e) { MfeLog.Throttled("succession", e); }
            try { if (Mfe.Chance(0.2f)) TryWedding(); } catch (Exception e) { MfeLog.Throttled("royal wedding", e); }
        }

        private void CheckSuccessions()
        {
            List<Kingdom> gone = new List<Kingdom>();
            foreach (Kingdom k in _kings.Keys) if (!Mfe.IsAlive(k)) gone.Add(k);
            foreach (Kingdom k in gone) _kings.Remove(k);
            foreach (Kingdom k in _kingdoms)
            {
                Actor current = k.hasKing() ? k.king : null;
                Actor previous;
                if (_kings.TryGetValue(k, out previous) && previous != null && previous != current && !Mfe.IsAlive(previous))
                    Succession(k, previous);
                _kings[k] = current;
            }
        }

        private static void Succession(Kingdom pKingdom, Actor pOldKing)
        {
            if (pKingdom.countCities() < 3 || !Mfe.Chance(0.35f)) return;
            City claimant = null;
            int best = 0;
            foreach (City c in pKingdom.cities)
            {
                if (!Mfe.IsAlive(c) || c == pKingdom.capital || !Mfe.IsAlive(c.leader)) continue;
                int pop = c.getPopulationPeople();
                if (pop > best) { best = pop; claimant = c; }
            }
            if (claimant == null || best < 15) return;
            Actor lord = claimant.leader;
            Kingdom rival = claimant.makeOwnKingdom(lord, true, false);
            if (!Mfe.IsAlive(rival)) return;
            if (!rival.isEnemy(pKingdom)) World.world.diplomacy.startWar(rival, pKingdom, WarTypeLibrary.rebellion, true);
            Successions++;
            string text = "War of Succession! After the death of " + Mfe.Name(pOldKing) + ", " + Mfe.Name(lord) + " of " + Mfe.Name(claimant)
                          + " claimed the crown of " + Mfe.Name(pKingdom) + " and founded " + Mfe.Name(rival);
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#E05050");
        }

        private void TryWedding()
        {
            if (_kingdoms.Count < 2) return;
            Kingdom a = Mfe.Pick(_kingdoms);
            if (!a.hasKing() || a.hasAlliance() || !a.hasCapital()) return;
            List<Kingdom> suitors = new List<Kingdom>();
            foreach (Kingdom b in _kingdoms)
            {
                if (b == a || !b.hasKing() || b.hasAlliance() || !b.hasCapital() || a.isEnemy(b)) continue;
                WorldTile ta = a.capital.getTile(false), tb = b.capital.getTile(false);
                if (ta == null || tb == null || Mfe.Distance(ta, tb) > 150f) continue;
                suitors.Add(b);
            }
            if (suitors.Count == 0) return;
            Kingdom spouse = Mfe.Pick(suitors);
            Alliance alliance = World.world.alliances.newAlliance(a, spouse);
            if (alliance == null) return;
            Weddings++;
            string text = "Royal wedding: the houses of " + Mfe.Name(a.king) + " of " + Mfe.Name(a) + " and " + Mfe.Name(spouse.king) + " of "
                          + Mfe.Name(spouse) + " are joined, and the two kingdoms swear an alliance";
            Chronicle.Add(text);
            if (MfeConfig.Notifications) Mfe.Notify(text, "#F0A0D0");
        }
    }
}
