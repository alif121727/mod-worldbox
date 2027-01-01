using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Per-actor physical and elemental attributes. Values live beside the actor
    /// instead of mutating vanilla trait stats, so a later rank evolution can
    /// rebuild them without compounding the same bonus twice.
    /// </summary>
    public static class DivineAttributes
    {
        public const string Str = "str";
        public const string Agi = "agi";
        public const string Vit = "vit";
        public const string Int = "int";
        public const string Wis = "wis";
        public const string Cha = "cha";

        public static readonly string[] Elements =
        {
            "fire", "ice", "lightning", "earth", "wind", "water", "shadow",
            "light", "poison", "nature", "black", "divine", "arcane", "chaos"
        };

        public sealed class AttributeSet
        {
            public float Str;
            public float Agi;
            public float Vit;
            public float Int;
            public float Wis;
            public float Cha;
            public readonly Dictionary<string, float> Element = new Dictionary<string, float>();
            public string PrimaryElement;
            public string RankId;

            public float GetElement(string id)
            {
                float value;
                return !string.IsNullOrEmpty(id) && Element.TryGetValue(id.ToLowerInvariant(), out value)
                    ? value
                    : 10f;
            }
        }

        private static object _worldRef;
        private static readonly Dictionary<long, AttributeSet> Sets = new Dictionary<long, AttributeSet>();
        private static int _initialized;
        private static int _loggedCount;

        public static bool IsInitialized { get { return _initialized > 0; } }

        public static void Initialize()
        {
            _initialized++;
            Main.LogInfo("Attribute system initialized: 6 physical stats, 14 elemental attributes.");
        }

        public static void Reset()
        {
            Sets.Clear();
            _loggedCount = 0;
        }

        public static void SetAttributes(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null)
            {
                return;
            }
            try
            {
                BindWorld();
                DivineAttributeData.Baseline baseline = DivineAttributeData.ForGodRank(deity.GodRank);
                string primary = DivineAttributeData.PrimaryElement(deity);
                string secondary = DivineAttributeData.SecondaryElement(deity, primary);
                AttributeSet set = NewSet(actor, baseline, primary, deity.GodRank);
                if (!string.IsNullOrEmpty(secondary))
                {
                    set.Element[secondary] = Math.Max(set.GetElement(secondary), baseline.Secondary);
                }
                if (deity.Elements != null)
                {
                    foreach (KeyValuePair<string, float> pair in deity.Elements)
                    {
                        set.Element[pair.Key.ToLowerInvariant()] = pair.Value;
                    }
                }
                if (deity.GodRank == "father_of_gods")
                {
                    set.Element["divine"] = Math.Max(set.GetElement("divine"), 100f);
                }
                if (deity.DeityId == "tiamat_mesopotamian")
                {
                    set.Element["chaos"] = Math.Max(set.GetElement("chaos"), 90f);
                    set.Element["water"] = Math.Max(set.GetElement("water"), 70f);
                }
                Sets[actor.id] = set;
                LogSet(actor, deity.DeityId, set);
            }
            catch (Exception e)
            {
                Main.LogWarning("Attributes skipped for " + deity.DeityId + ": " + e.Message);
            }
        }

        public static void SetDragonkin(Actor actor, string rankId, string elementId)
        {
            if (actor == null)
            {
                return;
            }
            try
            {
                BindWorld();
                DivineAttributeData.Baseline baseline = DivineAttributeData.ForDragonkinRank(rankId);
                AttributeSet set = NewSet(actor, baseline, elementId, rankId);
                if (rankId == DragonkinRanks.God)
                {
                    for (int i = 0; i < Elements.Length; i++)
                    {
                        set.Element[Elements[i]] = Elements[i] == "black" || Elements[i] == "chaos" ? 80f : 100f;
                    }
                }
                Sets[actor.id] = set;
                LogSet(actor, rankId + "_" + (elementId ?? "fire"), set);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin attributes skipped: " + e.Message);
            }
        }

        public static AttributeSet Get(Actor actor)
        {
            if (actor == null)
            {
                return null;
            }
            BindWorld();
            AttributeSet set;
            return Sets.TryGetValue(actor.id, out set) ? set : null;
        }

        public static float GetStat(Actor actor, string id)
        {
            AttributeSet set = Get(actor);
            if (set == null)
            {
                return 10f;
            }
            switch (id)
            {
                case Str: return set.Str;
                case Agi: return set.Agi;
                case Vit: return set.Vit;
                case Int: return set.Int;
                case Wis: return set.Wis;
                case Cha: return set.Cha;
                default: return set.GetElement(id);
            }
        }

        public static float GetElement(Actor actor, string elementId)
        {
            AttributeSet set = Get(actor);
            return set != null ? set.GetElement(elementId) : 10f;
        }

        public static string PrimaryElement(Actor actor)
        {
            AttributeSet set = Get(actor);
            return set != null ? set.PrimaryElement : null;
        }

        public static float RankFactor(Actor actor)
        {
            AttributeSet set = Get(actor);
            string rank = set != null ? set.RankId : null;
            if (string.IsNullOrEmpty(rank))
            {
                rank = DragonkinVisual.RankOf(actor);
            }
            switch (rank)
            {
                case "father_of_gods": return 3f;
                case "outer_god": return 4f;
                case "primordial": return 2.5f;
                case "sovereign": return 2f;
                case "major": return 1.6f;
                case "strong": return 1.3f;
                case "lesser": return 1.1f;
                case "demigod": return 1f;
                case DragonkinRanks.God: return 3f;
                case DragonkinRanks.King: return 2.2f;
                case DragonkinRanks.Superior: return 1.7f;
                case DragonkinRanks.Elder: return 1.4f;
                case DragonkinRanks.Adult: return 1.2f;
                case DragonkinRanks.Half: return 1f;
                default: return 1f;
            }
        }

        /// <summary>
        /// baseDamage x elementFactor x rankFactor x statFactor x criticalFactor x ultimateFactor.
        /// Physical skills use STR; magic and breath skills use INT.
        /// </summary>
        public static float CalculateSkillDamage(Actor attacker, string skillElement, float baseDamage,
            float ultimateFactor = 1f, bool magical = true)
        {
            AttributeSet set = Get(attacker);
            float element = set != null ? set.GetElement(skillElement) : 10f;
            float stat = set != null ? (magical ? set.Int : set.Str) : 10f;
            float agility = set != null ? set.Agi : 10f;
            float elementFactor = 1f + element / 100f;
            float statFactor = 1f + stat / 100f;
            float rankFactor = RankFactor(attacker);
            float critical = UnityEngine.Random.value < Mathf.Clamp01(agility / 100f) ? 2f : 1f;
            float value = baseDamage * elementFactor * rankFactor * statFactor * critical * ultimateFactor;
            if (value < 1f)
            {
                value = 1f;
            }
            return value;
        }

        public static float StatusDuration(Actor attacker, float baseSeconds)
        {
            AttributeSet set = Get(attacker);
            float wis = set != null ? set.Wis : 10f;
            return baseSeconds * (1f + wis / 100f);
        }

        public static float CriticalChance(Actor actor)
        {
            AttributeSet set = Get(actor);
            float agility = set != null ? set.Agi : 10f;
            return Mathf.Clamp01(agility / 100f);
        }

        public static string Describe(Actor actor)
        {
            AttributeSet set = Get(actor);
            if (set == null)
            {
                return "STR 10 | AGI 10 | VIT 10 | INT 10 | WIS 10 | CHA 10";
            }
            return "STR " + Mathf.RoundToInt(set.Str)
                + " | AGI " + Mathf.RoundToInt(set.Agi)
                + " | VIT " + Mathf.RoundToInt(set.Vit)
                + " | INT " + Mathf.RoundToInt(set.Int)
                + " | WIS " + Mathf.RoundToInt(set.Wis)
                + " | CHA " + Mathf.RoundToInt(set.Cha);
        }

        public static string DescribeElements(Actor actor)
        {
            AttributeSet set = Get(actor);
            if (set == null)
            {
                return "No elemental attributes";
            }
            List<string> parts = new List<string>();
            for (int i = 0; i < Elements.Length; i++)
            {
                float value = set.GetElement(Elements[i]);
                if (value > 10f)
                {
                    parts.Add(Elements[i] + " " + Mathf.RoundToInt(value));
                }
            }
            return parts.Count == 0 ? "All elements 10" : string.Join(", ", parts.ToArray());
        }

        private static AttributeSet NewSet(Actor actor, DivineAttributeData.Baseline baseline,
            string primary, string rankId)
        {
            AttributeSet set = new AttributeSet
            {
                Str = baseline.Str,
                Agi = baseline.Agi,
                Vit = baseline.Vit,
                Int = baseline.Int,
                Wis = baseline.Wis,
                Cha = baseline.Cha,
                PrimaryElement = string.IsNullOrEmpty(primary) ? "divine" : primary,
                RankId = rankId
            };
            for (int i = 0; i < Elements.Length; i++)
            {
                set.Element[Elements[i]] = 10f;
            }
            set.Element[set.PrimaryElement] = baseline.Primary;
            return set;
        }

        private static void BindWorld()
        {
            if (ReferenceEquals(_worldRef, World.world))
            {
                return;
            }
            _worldRef = World.world;
            Sets.Clear();
            _loggedCount = 0;
        }

        private static void LogSet(Actor actor, string id, AttributeSet set)
        {
            if (_loggedCount >= 12)
            {
                return;
            }
            _loggedCount++;
            Main.LogInfo("Attributes set for " + id + ": " + Describe(actor)
                + " | " + DescribeElements(actor));
        }
    }
}
