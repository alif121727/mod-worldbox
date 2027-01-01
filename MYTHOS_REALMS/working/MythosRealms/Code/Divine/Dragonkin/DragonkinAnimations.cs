using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public enum DragonkinAnimState
    {
        Idle,
        Walk,
        Fly,
        Attack,
        Cast,
        Hurt,
        Death,
        Evolve,
        TakeOff,
        Land,
        Roar,
        Sleep
    }

    /// <summary>
    /// Per-actor animation state machine. It is deliberately static instead of a
    /// MonoBehaviour: WorldBox overrides the body sprite from calculateMainSprite,
    /// so returning a frame from the current state is the only path that is
    /// guaranteed to reach the renderer every frame.
    /// </summary>
    public static class DragonkinAnimations
    {
        private sealed class State
        {
            public DragonkinAnimState Current;
            public DragonkinAnimState Logged;
            public float Until;
            public float StateStart;
            public float LastHealth;
            public bool WasFlying;
            public bool Initialized;
        }

        private static object _worldRef;
        private static readonly Dictionary<long, State> States = new Dictionary<long, State>();
        private static int _stateLogs;

        public static void Initialize()
        {
            Main.LogInfo("Dragonkin animation system initialized: state machine active.");
        }

        public static void Reset()
        {
            States.Clear();
            _stateLogs = 0;
        }

        public static void TriggerAttack(Actor actor, string element)
        {
            Force(actor, DragonkinAnimState.Attack, 0.55f);
        }

        public static void TriggerCast(Actor actor, string element)
        {
            Force(actor, DragonkinAnimState.Cast, 0.70f);
        }

        public static void TriggerHurt(Actor actor)
        {
            Force(actor, DragonkinAnimState.Hurt, 0.30f);
        }

        public static void TriggerEvolve(Actor actor)
        {
            Force(actor, DragonkinAnimState.Evolve, 1.10f);
        }

        public static void TriggerRoar(Actor actor)
        {
            Force(actor, DragonkinAnimState.Roar, 0.80f);
        }

        public static void ObserveAttack(Actor actor, Actor target, string element, string skill)
        {
            Main.LogInfo("Combat animation: " + element + " state=Attack skill=" + skill
                + ", particles=8, shake=" + Shake(actor).ToString("F2"));
        }

        public static void ObserveCast(Actor actor, WorldTile center, string element, string skill)
        {
            Main.LogInfo("Combat animation: " + element + " state=Cast skill=" + skill + ", particles=12");
        }

        internal static Sprite Frame(Actor actor, DragonkinBodies.FrameSet set)
        {
            if (set == null)
            {
                return null;
            }
            BindWorld();
            if (actor == null)
            {
                return Pick(set.Idle, set.Walk);
            }

            State state;
            if (!States.TryGetValue(actor.id, out state))
            {
                state = new State();
                state.LastHealth = SafeHealth(actor);
                state.Initialized = true;
                States[actor.id] = state;
            }

            float now = Time.time;
            float health = SafeHealth(actor);
            if (state.LastHealth > 0.01f && health < state.LastHealth - 0.01f && actor.isAlive())
            {
                TriggerHurt(actor);
            }
            state.LastHealth = health;

            DragonkinAnimState next = Choose(actor, set, state, now);
            if (state.Current != next)
            {
                state.Current = next;
                state.StateStart = now;
                if (state.Logged != next && _stateLogs < 80)
                {
                    state.Logged = next;
                    _stateLogs++;
                    Main.LogInfo("Dragonkin animation: " + SafeRank(actor) + "_" + SafeElement(actor)
                        + " state=" + next + " frame=0/" + FrameCount(Frames(set, next)));
                }
            }

            Sprite[] frames = Frames(set, next);
            if (Empty(frames))
            {
                return null;
            }
            float speed = Speed(next, actor);
            if (next == DragonkinAnimState.Death)
            {
                if (now - state.StateStart < 1.6f)
                {
                    return AnimationHelper.getSpriteFromList(actor.GetHashCode(), frames, 8f);
                }
                return PickLast(frames);
            }
            return AnimationHelper.getSpriteFromList(actor.GetHashCode(), frames, speed);
        }

        private static DragonkinAnimState Choose(Actor actor, DragonkinBodies.FrameSet set, State state, float now)
        {
            if (!actor.isAlive())
            {
                return DragonkinAnimState.Death;
            }
            if (state.Until > now && state.Current != DragonkinAnimState.Death)
            {
                return state.Current;
            }

            bool flying = SafeFlying(actor);
            if (flying && !state.WasFlying)
            {
                state.WasFlying = true;
                if (!Empty(set.TakeOff))
                {
                    state.Until = now + 0.30f;
                    state.Current = DragonkinAnimState.TakeOff;
                    return state.Current;
                }
            }
            else if (!flying && state.WasFlying)
            {
                state.WasFlying = false;
                if (!Empty(set.Land))
                {
                    state.Until = now + 0.30f;
                    state.Current = DragonkinAnimState.Land;
                    return state.Current;
                }
            }

            if (SafeLying(actor) && !Empty(set.Sleep))
            {
                return DragonkinAnimState.Sleep;
            }
            if (flying)
            {
                return DragonkinAnimState.Fly;
            }
            if (actor.is_moving)
            {
                return DragonkinAnimState.Walk;
            }
            return DragonkinAnimState.Idle;
        }

        private static Sprite[] Frames(DragonkinBodies.FrameSet set, DragonkinAnimState state)
        {
            switch (state)
            {
                case DragonkinAnimState.Attack: return First(set.Attack, set.Breath, set.Roar, set.Walk);
                case DragonkinAnimState.Cast: return First(set.Cast, set.Breath, set.Roar, set.Attack, set.Walk);
                case DragonkinAnimState.Hurt: return First(set.Hurt, set.Roar, set.Idle);
                case DragonkinAnimState.Death: return First(set.Death, set.Idle);
                case DragonkinAnimState.Evolve: return First(set.Evolve, set.Roar, set.Idle);
                case DragonkinAnimState.TakeOff: return First(set.TakeOff, set.Fly, set.Walk);
                case DragonkinAnimState.Land: return First(set.Land, set.Idle);
                case DragonkinAnimState.Roar: return First(set.Roar, set.Attack, set.Idle);
                case DragonkinAnimState.Sleep: return First(set.Sleep, set.Idle);
                case DragonkinAnimState.Fly: return First(set.Fly, set.Walk);
                case DragonkinAnimState.Walk: return First(set.Walk, set.Idle);
                default: return First(set.Idle, set.Walk);
            }
        }

        private static Sprite[] First(params Sprite[][] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (!Empty(values[i]))
                {
                    return values[i];
                }
            }
            return null;
        }

        private static bool Empty(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0)
            {
                return true;
            }
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null) return false;
            }
            return true;
        }

        private static Sprite Pick(Sprite[] first, Sprite[] second)
        {
            Sprite[] frames = Empty(first) ? second : first;
            return PickLast(frames);
        }

        private static Sprite PickLast(Sprite[] frames)
        {
            if (Empty(frames))
            {
                return null;
            }
            for (int i = frames.Length - 1; i >= 0; i--)
            {
                if (frames[i] != null) return frames[i];
            }
            return null;
        }

        private static int FrameCount(Sprite[] frames)
        {
            return frames != null ? frames.Length : 0;
        }

        private static float Speed(DragonkinAnimState state, Actor actor)
        {
            switch (state)
            {
                case DragonkinAnimState.Walk: return 8f;
                case DragonkinAnimState.Fly: return 8f;
                case DragonkinAnimState.Attack: return 14f;
                case DragonkinAnimState.Cast: return 10f;
                case DragonkinAnimState.Hurt: return 18f;
                case DragonkinAnimState.Death: return 6f;
                case DragonkinAnimState.Evolve: return 8f;
                case DragonkinAnimState.TakeOff: return 12f;
                case DragonkinAnimState.Land: return 12f;
                case DragonkinAnimState.Roar: return 8f;
                case DragonkinAnimState.Sleep: return 2f;
                default: return 3f;
            }
        }

        private static void Force(Actor actor, DragonkinAnimState state, float seconds)
        {
            if (actor == null)
            {
                return;
            }
            BindWorld();
            State value;
            if (!States.TryGetValue(actor.id, out value))
            {
                value = new State { LastHealth = SafeHealth(actor), Initialized = true };
                States[actor.id] = value;
            }
            value.Current = state;
            value.Until = Time.time + seconds;
            value.StateStart = Time.time;
            value.Logged = state;
        }

        private static float Shake(Actor actor)
        {
            string rank = SafeRank(actor);
            switch (rank)
            {
                case DragonkinRanks.God: return 1f;
                case DragonkinRanks.King: return 0.8f;
                case DragonkinRanks.Superior: return 0.6f;
                case DragonkinRanks.Elder: return 0.4f;
                case DragonkinRanks.Adult: return 0.25f;
                default: return 0.15f;
            }
        }

        private static bool SafeFlying(Actor actor)
        {
            try
            {
                if (actor.isFlying()) return true;
            }
            catch (Exception)
            {
            }
            string rank = SafeRank(actor);
            return rank == DragonkinRanks.God || rank == DragonkinRanks.King;
        }

        private static bool SafeLying(Actor actor)
        {
            try
            {
                return actor.isLying();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static float SafeHealth(Actor actor)
        {
            try
            {
                return actor.getHealth();
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private static string SafeRank(Actor actor)
        {
            try
            {
                string rank = DragonkinVisual.RankOf(actor);
                return string.IsNullOrEmpty(rank) ? "dragonkin" : rank;
            }
            catch (Exception)
            {
                return "dragonkin";
            }
        }

        private static string SafeElement(Actor actor)
        {
            try
            {
                string element = DragonkinVisual.ElementOf(actor);
                return string.IsNullOrEmpty(element) ? "fire" : element;
            }
            catch (Exception)
            {
                return "fire";
            }
        }

        private static void BindWorld()
        {
            if (ReferenceEquals(_worldRef, World.world))
            {
                return;
            }
            _worldRef = World.world;
            States.Clear();
            _stateLogs = 0;
        }
    }
}
