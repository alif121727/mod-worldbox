using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public enum DivineRank
    {
        Demigod,
        Lesser,
        Greater,
        Elder,
        Supreme
    }

    public enum DivineAuthority
    {
        Storm,
        War,
        Death,
        Wisdom,
        Life,
        Chaos,
        Shadow,
        Dragon,
        Trickster
    }

    /// <summary>
    /// Divine God's own combat layer. It uses the same broad ideas as Combat
    /// Gods (ranks, fighting styles, duels, and a resource that unlocks a
    /// finisher) but is implemented entirely with Divine God data and vanilla
    /// WorldBox calls. Combat Gods is not required at runtime.
    /// </summary>
    public static class DivineCombat
    {
        public const string DuelistTraitId = "divine_duelist";
        public const string ChampionTraitId = "divine_champion";

        private const float AuraCooldown = 2.0f;
        private const float WrathCooldown = 35.0f;
        private const float DuelCooldown = 45.0f;
        private const float DuelPulse = 3.0f;
        private const float DuelRange = 9.0f;
        private const float DuelBreakRange = 14.0f;
        private const float DuelMaxSeconds = 90.0f;

        private sealed class State
        {
            public DeityDef Deity;
            public double LastAura;
            public double LastWrath;
            public double LastDuel;
            public int Favor;
        }

        private sealed class Duel
        {
            public Actor A;
            public Actor B;
            public double Started;
            public double LastPulse;
        }

        private static readonly Dictionary<long, State> States = new Dictionary<long, State>();
        private static readonly List<Duel> Duels = new List<Duel>();

        public static void Reset()
        {
            States.Clear();
            Duels.Clear();
        }

        public static void Initialize()
        {
            int good = 0;
            int evil = 0;
            int neutral = 0;
            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                if (deity.Alignment == "good")
                {
                    good++;
                }
                else if (deity.Alignment == "evil")
                {
                    evil++;
                }
                else
                {
                    neutral++;
                }
                RankOf(deity);
                AuthorityOf(deity);
            }
            Main.LogInfo("Divine combat layer ready: " + DivineData.All.Count
                + " deities (" + good + " good, " + evil + " evil, " + neutral + " neutral), ranks, authorities, favor, wrath, and divine duels");
        }

        public static void OnSummon(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null)
            {
                return;
            }

            State state = GetState(actor.id);
            state.Deity = deity;
            Main.LogInfo("Divine combat assigned: " + deity.DisplayName
                + " rank=" + RankName(RankOf(deity))
                + " authority=" + AuthorityName(AuthorityOf(deity)));
        }

        public static bool Tick(BaseSimObject target, WorldTile tile)
        {
            try
            {
                Actor actor = target as Actor;
                if (actor == null || !actor.isAlive() || !actor.hasTrait(DivineData.CoreTraitId))
                {
                    return false;
                }

                State state = GetState(actor.id);
                DeityDef deity = state.Deity;
                if (deity == null)
                {
                    deity = DivineData.FindForActor(actor);
                    state.Deity = deity;
                }
                if (deity == null || World.world == null)
                {
                    return false;
                }

                WorldTile center = actor.current_tile != null ? actor.current_tile : tile;
                if (center == null)
                {
                    return false;
                }

                double now = World.world.getCurWorldTime();
                if (now - state.LastAura < AuraCooldown)
                {
                    return false;
                }
                state.LastAura = now;

                int enemies = ApplyAura(actor, deity, center);
                try
                {
                    string element = DivineAttributes.PrimaryElement(actor);
                    DivineVisuals.Aura(actor, DragonkinVisual.GetAuraColor(element), (int)RankOf(deity));
                }
                catch (Exception)
                {
                }
                if (enemies > 0)
                {
                    state.Favor = Math.Min(5, state.Favor + 1);
                }

                TryWrath(actor, deity, state, center, now);
                TryDuel(actor, deity, state, center, now);
                UpdateDuels(now);
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine combat tick skipped: " + e.Message);
                return false;
            }
        }

        private static State GetState(long actorId)
        {
            State state;
            if (!States.TryGetValue(actorId, out state))
            {
                state = new State();
                States[actorId] = state;
            }
            return state;
        }

        public static DivineRank RankOf(DeityDef deity)
        {
            if (deity == null)
            {
                return DivineRank.Demigod;
            }
            if (deity.HealthBonus >= 9000f)
            {
                return DivineRank.Supreme;
            }
            if (deity.HealthBonus >= 7000f)
            {
                return DivineRank.Elder;
            }
            if (deity.HealthBonus >= 5500f)
            {
                return DivineRank.Greater;
            }
            if (deity.HealthBonus >= 4500f)
            {
                return DivineRank.Lesser;
            }
            return DivineRank.Demigod;
        }

        public static string RankName(DivineRank rank)
        {
            switch (rank)
            {
                case DivineRank.Supreme:
                    return "Supreme God";
                case DivineRank.Elder:
                    return "Elder God";
                case DivineRank.Greater:
                    return "Greater God";
                case DivineRank.Lesser:
                    return "Lesser God";
                default:
                    return "Demigod";
            }
        }

        public static DivineAuthority AuthorityOf(DeityDef deity)
        {
            if (deity == null)
            {
                return DivineAuthority.Wisdom;
            }
            if (deity.SummonEffect == DivineSummonEffect.HealArea)
            {
                return DivineAuthority.Life;
            }

            string note = deity.SpecialNote ?? "";
            if (Has(note, "sembuh") || Has(note, "pemulihan") || Has(note, "penyembuhan")
                || Has(note, "cinta") || Has(note, "pencipta manusia"))
            {
                return DivineAuthority.Life;
            }
            if (Has(note, "kebijaksanaan") || Has(note, "strategi") || Has(note, "pengetahuan")
                || Has(note, "keadilan") || Has(note, "penciptaan") || Has(note, "pencipta"))
            {
                return DivineAuthority.Wisdom;
            }
            if (Has(note, "bawah dunia") || Has(note, "kematian") || Has(note, "penghakiman")
                || Has(note, "pemakan jiwa"))
            {
                return DivineAuthority.Death;
            }
            if (Has(note, "tipu") || Has(note, "kekacauan") || Has(note, "kegilaan")
                || Has(note, "teror") || Has(note, "perselisihan"))
            {
                return DivineAuthority.Chaos;
            }
            if (deity.AttackEffect == DivineAttackEffect.None)
            {
                return DivineAuthority.Wisdom;
            }

            switch (deity.AttackEffect)
            {
                case DivineAttackEffect.Lightning:
                    return DivineAuthority.Storm;
                case DivineAttackEffect.Projectile:
                    return DivineAuthority.Trickster;
                case DivineAttackEffect.AreaBlast:
                case DivineAttackEffect.Multi:
                case DivineAttackEffect.BoneSpikes:
                    return DivineAuthority.War;
                case DivineAttackEffect.SoulDrain:
                    return DivineAuthority.Death;
                case DivineAttackEffect.FearWave:
                case DivineAttackEffect.MadnessPulse:
                    return DivineAuthority.Chaos;
                case DivineAttackEffect.DarkCorruption:
                case DivineAttackEffect.PoisonMist:
                case DivineAttackEffect.PlagueCloud:
                case DivineAttackEffect.BlackFlame:
                    return DivineAuthority.Shadow;
                case DivineAttackEffect.DragonBreath:
                    return DivineAuthority.Dragon;
                case DivineAttackEffect.Status:
                    if (deity.StatusId == "undead" || deity.StatusId == "death" || deity.StatusId == "devour")
                    {
                        return DivineAuthority.Death;
                    }
                    return DivineAuthority.Chaos;
                default:
                    return DivineAuthority.Wisdom;
            }
        }

        private static bool Has(string text, string word)
        {
            return text != null && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string AuthorityName(DivineAuthority authority)
        {
            switch (authority)
            {
                case DivineAuthority.Storm:
                    return "Storm";
                case DivineAuthority.War:
                    return "War";
                case DivineAuthority.Death:
                    return "Death";
                case DivineAuthority.Life:
                    return "Life";
                case DivineAuthority.Chaos:
                    return "Chaos";
                case DivineAuthority.Shadow:
                    return "Shadow";
                case DivineAuthority.Dragon:
                    return "Dragon";
                case DivineAuthority.Trickster:
                    return "Trickster";
                default:
                    return "Wisdom";
            }
        }

        private static int ApplyAura(Actor actor, DeityDef deity, WorldTile center)
        {
            int enemies = 0;
            int radius = 5 + (int)RankOf(deity);
            try
            {
                foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
                {
                    if (other == null || other == actor || !other.isAlive())
                    {
                        continue;
                    }

                    if (IsFriendly(actor, other))
                    {
                        if (other.current_tile != null && Randy.randomChance(0.65f))
                        {
                            ActionLibrary.healingAuraEffect(other, other.current_tile);
                        }
                        continue;
                    }

                    enemies++;
                    if (other.current_tile != null)
                    {
                        ApplyAuthority(actor, deity, other);
                        if (Randy.randomChance(0.70f))
                        {
                            MapBox.spawnLightningSmall(other.current_tile, 0.20f, actor);
                        }
                    }
                }

                if (deity.Alignment == "good" && Randy.randomChance(0.65f))
                {
                    ActionLibrary.healingAuraEffect(actor, center);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine aura skipped for " + deity.DeityId + ": " + e.Message);
            }
            return enemies;
        }

        private static void ApplyAuthority(Actor actor, DeityDef deity, Actor other)
        {
            switch (AuthorityOf(deity))
            {
                case DivineAuthority.Storm:
                    MapBox.spawnLightningSmall(other.current_tile, 0.12f, actor);
                    break;
                case DivineAuthority.War:
                    DivineEffects.ApplyStatus(other, "slow");
                    break;
                case DivineAuthority.Death:
                    DivineEffects.ApplyStatus(other, "plague");
                    break;
                case DivineAuthority.Chaos:
                    DivineEffects.ApplyStatus(other, Randy.randomChance(0.5f) ? "fear" : "madness");
                    break;
                case DivineAuthority.Shadow:
                    DivineEffects.ApplyStatus(other, "plague");
                    break;
                case DivineAuthority.Dragon:
                    DivineEffects.ApplyStatus(other, "fear");
                    break;
                case DivineAuthority.Trickster:
                    DivineEffects.ApplyStatus(other, "slow");
                    break;
                case DivineAuthority.Life:
                case DivineAuthority.Wisdom:
                    DivineEffects.ApplyStatus(other, "slow");
                    break;
            }
        }

        private static bool IsFriendly(Actor actor, Actor other)
        {
            if (other == null)
            {
                return false;
            }

            DeityDef selfDeity = DivineData.FindForActor(actor);
            DeityDef otherDeity = DivineData.FindForActor(other);
            if (selfDeity != null && otherDeity != null
                && string.Equals(selfDeity.Alignment, otherDeity.Alignment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return actor.kingdom != null && other.kingdom != null && actor.kingdom == other.kingdom;
        }

        private static void TryWrath(Actor actor, DeityDef deity, State state, WorldTile center, double now)
        {
            float cooldown = Math.Max(12f, WrathCooldown - (int)RankOf(deity) * 4f);
            if (now - state.LastWrath < cooldown)
            {
                return;
            }

            float health = actor.getHealth();
            float maxHealth = actor.getMaxHealth();
            bool lowHealth = maxHealth > 0f && health / maxHealth <= 0.40f;
            if (!lowHealth && state.Favor < 1)
            {
                return;
            }

            Actor target = FindNearestEnemy(actor, center, 10f);
            if (target == null)
            {
                return;
            }

            state.Favor = 0;
            state.LastWrath = now;
            try { DivineVisuals.Wrath(deity, center, actor); } catch (Exception) { }
            MapBox.spawnLightningBig(center, 0.30f, actor);

            if (deity.SummonEffect != DivineSummonEffect.None)
            {
                DivineEffects.RunSummon(deity, center, actor);
            }
            else if (deity.AttackEffect != DivineAttackEffect.None)
            {
                DivineEffects.RunAttack(deity, actor, target, target.current_tile);
            }
            else
            {
                // Some support deities have no attack or summon effect. Their
                // wrath still lands as an authority pressure effect.
                DivineEffects.ApplyStatus(target, "slow");
                if (target.current_tile != null)
                {
                    MapBox.spawnLightningSmall(target.current_tile, 0.18f, actor);
                }
            }

            Main.LogInfo("Divine wrath: " + deity.DisplayName + " unleashed "
                + AuthorityName(AuthorityOf(deity)) + " at (" + center.pos.x + ", " + center.pos.y + ")");
        }

        private static Actor FindNearestEnemy(Actor actor, WorldTile center, float radius)
        {
            Actor nearest = null;
            float best = float.MaxValue;
            foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
            {
                if (other == null || other == actor || !other.isAlive() || IsFriendly(actor, other))
                {
                    continue;
                }

                float distance = (other.current_position - actor.current_position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = other;
                }
            }
            return nearest;
        }

        private static void TryDuel(Actor actor, DeityDef deity, State state, WorldTile center, double now)
        {
            float cooldown = Math.Max(30f, DuelCooldown - (int)RankOf(deity) * 2f);
            if (now - state.LastDuel < cooldown || FindDuel(actor.id) != null)
            {
                return;
            }
            if (actor.getMaxHealth() > 0f && actor.getHealth() / actor.getMaxHealth() < 0.50f)
            {
                return;
            }

            Actor rival = FindRivalDeity(actor, deity, center);
            if (rival == null || FindDuel(rival.id) != null)
            {
                return;
            }

            state.LastDuel = now;
            StartDuel(actor, deity, rival);
        }

        private static Actor FindRivalDeity(Actor actor, DeityDef deity, WorldTile center)
        {
            Actor nearest = null;
            float best = float.MaxValue;
            foreach (Actor other in Finder.getUnitsFromChunk(center, 1, DuelRange))
            {
                if (other == null || other == actor || !other.isAlive())
                {
                    continue;
                }

                DeityDef otherDeity = DivineData.FindForActor(other);
                if (otherDeity == null
                    || string.Equals(deity.Alignment, otherDeity.Alignment, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                float distance = (other.current_position - actor.current_position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = other;
                }
            }
            return nearest;
        }

        private static void StartDuel(Actor actor, DeityDef deity, Actor rival)
        {
            DeityDef rivalDeity = DivineData.FindForActor(rival);
            actor.addTrait(DuelistTraitId);
            rival.addTrait(DuelistTraitId);
            Duels.Add(new Duel
            {
                A = actor,
                B = rival,
                Started = World.world.getCurWorldTime(),
                LastPulse = World.world.getCurWorldTime()
            });

            if (actor.current_tile != null)
            {
                try { DivineVisuals.Duel(deity, actor, actor.current_tile); } catch (Exception) { }
                MapBox.spawnLightningBig(actor.current_tile, 0.24f, actor);
            }
            Main.LogInfo("Divine duel begins: " + deity.DisplayName + " ("
                + RankName(RankOf(deity)) + ") vs "
                + (rivalDeity != null ? rivalDeity.DisplayName : "rival")
                + " (" + (rivalDeity != null ? RankName(RankOf(rivalDeity)) : "unknown") + ")");
        }

        private static Duel FindDuel(long actorId)
        {
            for (int i = 0; i < Duels.Count; i++)
            {
                Duel duel = Duels[i];
                if (duel.A != null && duel.A.id == actorId)
                {
                    return duel;
                }
                if (duel.B != null && duel.B.id == actorId)
                {
                    return duel;
                }
            }
            return null;
        }

        private static void UpdateDuels(double now)
        {
            for (int i = Duels.Count - 1; i >= 0; i--)
            {
                Duel duel = Duels[i];
                Actor a = duel.A;
                Actor b = duel.B;
                bool ended = a == null || b == null || !a.isAlive() || !b.isAlive();
                if (!ended && a.current_tile != null && b.current_tile != null)
                {
                    float distance = (a.current_position - b.current_position).sqrMagnitude;
                    ended = distance > DuelBreakRange * DuelBreakRange;
                }
                if (!ended && now - duel.Started > DuelMaxSeconds)
                {
                    ended = true;
                }

                if (!ended)
                {
                    if (now - duel.LastPulse >= DuelPulse)
                    {
                        duel.LastPulse = now;
                        PulseDuel(a, b);
                    }
                    continue;
                }

                Duels.RemoveAt(i);
                FinishDuel(a, b);
            }
        }

        private static void PulseDuel(Actor a, Actor b)
        {
            try
            {
                WorldTile mid = MidTile(a, b);
                if (mid != null)
                {
                    MapBox.spawnLightningBig(mid, 0.18f, a);
                }
                if (a != null && a.isAlive() && a.current_tile != null)
                {
                    ActionLibrary.healingAuraEffect(a, a.current_tile);
                }
                if (b != null && b.isAlive() && b.current_tile != null)
                {
                    ActionLibrary.healingAuraEffect(b, b.current_tile);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine duel pulse skipped: " + e.Message);
            }
        }

        private static WorldTile MidTile(Actor a, Actor b)
        {
            if (a == null || b == null || a.current_tile == null || b.current_tile == null || World.world == null)
            {
                return null;
            }
            int x = (a.current_tile.pos.x + b.current_tile.pos.x) / 2;
            int y = (a.current_tile.pos.y + b.current_tile.pos.y) / 2;
            return World.world.GetTile(x, y);
        }

        private static void FinishDuel(Actor a, Actor b)
        {
            try
            {
                if (a != null)
                {
                    a.removeTrait(DuelistTraitId);
                }
                if (b != null)
                {
                    b.removeTrait(DuelistTraitId);
                }

                if (a != null && a.isAlive() && (b == null || !b.isAlive()))
                {
                    a.addTrait(ChampionTraitId);
                    Main.LogInfo("Divine duel won: " + a.getName() + " becomes a Divine Champion");
                }
                else if (b != null && b.isAlive() && (a == null || !a.isAlive()))
                {
                    b.addTrait(ChampionTraitId);
                    Main.LogInfo("Divine duel won: " + b.getName() + " becomes a Divine Champion");
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Divine duel cleanup skipped: " + e.Message);
            }
        }
    }
}
