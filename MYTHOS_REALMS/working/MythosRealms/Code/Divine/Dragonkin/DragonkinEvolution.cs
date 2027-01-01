using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>Dragonkin advancement by kills, age, and ritual. The system is
    /// conservative: it only promotes a living Dragonkin whose current rank
    /// trait is present, and it never demotes or changes affinity.</summary>
    public static class DragonkinEvolution
    {
        private static readonly Dictionary<long, int> Kills = new Dictionary<long, int>();
        private static readonly Dictionary<long, float> Born = new Dictionary<long, float>();
        private static readonly Dictionary<long, int> Rituals = new Dictionary<long, int>();
        private static readonly HashSet<long> CreditedKills = new HashSet<long>();
        private static float _next;
        public static bool Enabled = true;

        public static void Reset()
        {
            Kills.Clear();
            Born.Clear();
            Rituals.Clear();
            CreditedKills.Clear();
            _next = 0f;
        }

        public static void Initialize()
        {
            Main.LogInfo("DragonkinEvolution initialized.");
        }

        public static void Register(Actor actor)
        {
            if (actor == null) return;
            if (!Born.ContainsKey(actor.id)) Born[actor.id] = Time.unscaledTime;
        }

        public static Dictionary<long, int> GetKills() { return new Dictionary<long, int>(Kills); }
        public static Dictionary<long, float> GetBorn() { return new Dictionary<long, float>(Born); }
        public static Dictionary<long, int> GetRituals() { return new Dictionary<long, int>(Rituals); }
        public static HashSet<long> GetCreditedKills() { return new HashSet<long>(CreditedKills); }

        public static void SetState(Dictionary<long, int> kills, Dictionary<long, float> born,
            Dictionary<long, int> rituals, HashSet<long> credited)
        {
            Kills.Clear();
            Born.Clear();
            Rituals.Clear();
            CreditedKills.Clear();
            if (kills != null) foreach (KeyValuePair<long, int> p in kills) Kills[p.Key] = p.Value;
            if (born != null) foreach (KeyValuePair<long, float> p in born) Born[p.Key] = p.Value;
            if (rituals != null) foreach (KeyValuePair<long, int> p in rituals) Rituals[p.Key] = p.Value;
            if (credited != null) foreach (long id in credited) CreditedKills.Add(id);
        }

        public static void OnKill(Actor killer, Actor victim)
        {
            if (killer == null || victim == null) return;
            if (!IsEvolvable(killer)) return;
            if (!CreditedKills.Add(victim.id)) return;
            int count;
            Kills.TryGetValue(killer.id, out count);
            Kills[killer.id] = count + 1;
        }

        public static void AddRitual(Actor actor)
        {
            if (!IsEvolvable(actor)) return;
            int count;
            Rituals.TryGetValue(actor.id, out count);
            Rituals[actor.id] = count + 1;
            Main.LogInfo("Dragonkin ritual recorded: " + actor.getName() + " (" + (count + 1) + ")");
        }

        private static bool IsEvolvable(Actor actor)
        {
            return actor != null
                && DragonkinManager.IsDragonkin(actor)
                && !actor.hasTrait(DivineData.TiamatTraitId);
        }

        public static void Tick(float dt)
        {
            if (!Enabled) return;
            _next -= dt;
            if (_next > 0f) return;
            _next = 60f;
            try
            {
                if (World.world == null) return;
                foreach (Actor actor in World.world.units.getSimpleList())
                {
                    if (actor == null || !actor.isAlive() || !IsEvolvable(actor)) continue;
                    Register(actor);
                    TryEvolve(actor);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin evolution tick skipped: " + e.Message);
            }
        }

        private static void TryEvolve(Actor actor)
        {
            string rankId = DragonkinVisual.RankOf(actor);
            string next = NextRank(rankId);
            if (next == null) return;
            int kills;
            Kills.TryGetValue(actor.id, out kills);
            int rituals;
            Rituals.TryGetValue(actor.id, out rituals);
            int needKills = NeedKills(rankId);
            int needRituals = NeedRituals(rankId);
            if (kills < needKills || rituals < needRituals) return;
            string element = DragonkinVisual.ElementOf(actor);
            string oldTrait = DragonkinRanks.Get(rankId).TraitId(element);
            DragonkinRankDef nextRank = DragonkinRanks.Get(next);
            if (nextRank == null) return;
            if (actor.hasTrait(oldTrait)) actor.removeTrait(oldTrait);
            actor.addTrait(nextRank.TraitId(element));
            if (nextRank.Id != DragonkinRanks.Half)
            {
                actor.addTrait(DragonkinTraits.WingsTraitId);
                actor.addTrait(DragonkinTraits.ShapeshiftTraitId);
            }
            if (nextRank.Id == DragonkinRanks.God)
            {
                actor.addTrait(DragonkinTraits.DragonGodDivineTraitId);
                actor.addTrait(DragonkinTraits.DragonGodImmortalTraitId);
                actor.addTrait(DragonkinTraits.DragonGodSkillsTraitId);
                actor.addTrait(DragonkinTraits.DragonGodServantTraitId);
                actor.addTrait(DragonkinTraits.DragonGodImmunityTraitId);
                actor.addTrait(DragonkinTraits.DragonGodBalanceTraitId);
            }
            actor.setActorScale(DragonkinManager.ScaleForCurrentForm(actor, next));
            if (nextRank.Id == DragonkinRanks.God)
            {
                DragonGodStats.Verify(actor);
            }
            DivineAttributes.SetDragonkin(actor, next, element);
            DragonkinAnimations.TriggerEvolve(actor);
            if (actor.current_tile != null)
            {
                Vector2 at = new Vector2(actor.current_tile.pos.x, actor.current_tile.pos.y);
                DivineSummonEffects.Play(at, next, element, nextRank.Stars);
                DivineScreenEffects.PlayScreenShake(0.5f, 0.8f);
            }
            Main.LogInfo("Dragonkin " + actor.getName() + " evolved: " + rankId + " → " + next
                + " (kills=" + kills + ", rituals=" + rituals + "). The Dragonkin rejoice.");
            DragonkinVisualEvolution.OnEvolve(actor, rankId, next, element);
        }

        private static string NextRank(string rankId)
        {
            if (rankId == DragonkinRanks.Half) return DragonkinRanks.Adult;
            if (rankId == DragonkinRanks.Adult) return DragonkinRanks.Elder;
            if (rankId == DragonkinRanks.Elder) return DragonkinRanks.Superior;
            if (rankId == DragonkinRanks.Superior) return DragonkinRanks.King;
            if (rankId == DragonkinRanks.King) return DragonkinRanks.God;
            return null;
        }

        private static int NeedKills(string rankId)
        {
            if (rankId == DragonkinRanks.Half) return 25;
            if (rankId == DragonkinRanks.Adult) return 75;
            if (rankId == DragonkinRanks.Elder) return 150;
            if (rankId == DragonkinRanks.Superior) return 300;
            if (rankId == DragonkinRanks.King) return 1000;
            return int.MaxValue;
        }

        private static int NeedRituals(string rankId)
        {
            if (rankId == DragonkinRanks.Half) return 1;
            if (rankId == DragonkinRanks.Adult) return 2;
            if (rankId == DragonkinRanks.Elder) return 3;
            if (rankId == DragonkinRanks.Superior) return 4;
            if (rankId == DragonkinRanks.King) return 5;
            return int.MaxValue;
        }
    }
}
