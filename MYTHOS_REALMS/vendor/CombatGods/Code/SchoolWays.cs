using System;
using System.Collections.Generic;

namespace Sakuga
{
    /// <summary>
    /// WHO MAY LEARN WHAT. Two ways for the player to shape which schools a world's fighters walk:
    ///   the settings   one switch per school ("Iron Fist can be learned"...): a school switched off is
    ///                  never taken up by itself, anywhere in the world
    ///   subspecies     the "Way of ..." subspecies traits (one per school, in the game's subspecies trait
    ///                  editor, group Combat Ways): a people marked with any of them only takes up the
    ///                  schools it is marked with ("dwarves walk only Earth Breaker"). Unmarked peoples
    ///                  take up any school, as before
    /// Both act where the mod picks a school for a fighter by itself (a unit awakening as a Novice, a tier
    /// given with the Combat Gods tab, a fighter from before schools existed). A school given as a trait
    /// is never held back, and fighters keep the school they already walk. When the switches and a
    /// people's marks leave nothing at all, the people's marks win (they are the narrower, more deliberate
    /// choice); when the switches alone leave nothing, the fighter walks no school (it fights with the
    /// techniques of no school). A third subspecies trait, "Never Awakens", keeps a whole people from
    /// awakening as Novices by itself; the player can still make fighters of them.
    /// </summary>
    internal static class SchoolWays
    {
        public const string Group = "sakuga_combat_ways";
        public const string NeverId = "sakuga_never_awakens";

        private static readonly SubspeciesTrait[] _ways = new SubspeciesTrait[Schools.Count + 1];
        private static SubspeciesTrait _never;
        private static readonly bool[] _open = new bool[Schools.Count + 1];
        private static readonly bool[] _mark = new bool[Schools.Count + 1];

        public static string WayId(School s)
        {
            return "sakuga_way_" + Schools.Id(s);
        }

        public static SubspeciesTrait Way(School s)
        {
            int i = (int)s;
            return i > 0 && i <= Schools.Count ? _ways[i] : null;
        }

        public static SubspeciesTrait Never => _never;

        /// <summary>The subspecies trait group and its traits (after the game's own libraries are up).</summary>
        public static void Register()
        {
            if (AssetManager.subspecies_trait_groups.get(Group) == null)
            {
                AssetManager.subspecies_trait_groups.add(new SubspeciesTraitGroupAsset { id = Group, name = "trait_group_" + Group, color = "#E8B24A" });
            }
            for (int i = 1; i <= Schools.Count; i++)
            {
                School s = (School)i;
                _ways[i] = AssetManager.subspecies_traits.get(WayId(s)) ?? AssetManager.subspecies_traits.add(Make(WayId(s), "ui/Icons/sakuga/iconSchool" + Technique.Pascal(Schools.Id(s)), 200 - i));
            }
            _never = AssetManager.subspecies_traits.get(NeverId) ?? AssetManager.subspecies_traits.add(Make(NeverId, "ui/Icons/sakuga/iconNeverAwakens", 100));
        }

        // (the editor lays a group out by priority, highest first: the schools in their usual order, then Dormant)
        private static SubspeciesTrait Make(string id, string icon, int priority)
        {
            return new SubspeciesTrait
            {
                id = id,
                group_id = Group,
                path_icon = icon,
                rarity = Rarity.R2_Epic,
                priority = priority,
                can_be_given = true,
                can_be_removed = true,
                needs_to_be_explored = false,
                // (a player's choice only: never on a new people, never gained or lost by mutation)
                spawn_random_trait_allowed = false,
                in_mutation_pot_add = false,
                in_mutation_pot_remove = false,
                base_stats = new BaseStats(),
                base_stats_meta = new BaseStats(),
                has_description_2 = false
            };
        }

        /// <summary>
        /// The schools 'a' may take up by itself (index by School; a shared array, read it at once): the ones
        /// the settings let be learned, narrowed to its people's "Way of ..." marks if it has any.
        /// </summary>
        public static bool[] Open(Actor a)
        {
            Subspecies sub = Sub(a);
            bool marked = false;
            for (int i = 1; i <= Schools.Count; i++)
            {
                _mark[i] = sub != null && _ways[i] != null && sub.hasTrait(_ways[i]);
                marked |= _mark[i];
            }
            bool any = false;
            for (int i = 1; i <= Schools.Count; i++)
            {
                _open[i] = Settings.Learn[i] && (!marked || _mark[i]);
                any |= _open[i];
            }
            if (!any && marked)
            {
                // (the people's marks are the narrower choice: they win over the switches)
                for (int i = 1; i <= Schools.Count; i++)
                {
                    _open[i] = _mark[i];
                }
            }
            return _open;
        }

        /// <summary>Is 'a' of a people marked "Never Awakens"?</summary>
        public static bool NeverAwakens(Actor a)
        {
            Subspecies sub = Sub(a);
            return sub != null && _never != null && sub.hasTrait(_never);
        }

        private static Subspecies Sub(Actor a)
        {
            try
            {
                return a != null && a.hasSubspecies() ? a.subspecies : null;
            }
            catch
            {
                return null;
            }
        }

        [SakugaInit]
        private static void Init()
        {
            // dev: "ways" shows the performer's people's marks and the schools open to it; "way <school|never>"
            // toggles a mark on its people; "way clear" takes them all off
            Dev.Commands["ways"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null)
                {
                    Dev.Log("ways: no performer");
                    return;
                }
                Dev.Log("ways: " + Describe(p));
            };
            Dev.Commands["way"] = args =>
            {
                Actor p = Dev.Performer;
                Subspecies sub = Sub(p);
                if (sub == null)
                {
                    Dev.Log("way: no performer or no subspecies");
                    return;
                }
                string want = Dev.Arg(args, 1, "");
                List<SubspeciesTrait> all = new List<SubspeciesTrait>(_ways);
                all.Add(_never);
                foreach (SubspeciesTrait t in all)
                {
                    if (t == null)
                    {
                        continue;
                    }
                    if (want == "clear")
                    {
                        sub.removeTrait(t);
                    }
                    else if (t.id == "sakuga_way_" + want || (want == "never" && t == _never))
                    {
                        if (sub.hasTrait(t))
                        {
                            sub.removeTrait(t);
                        }
                        else
                        {
                            sub.addTrait(t);
                        }
                    }
                }
                Dev.Log("way: " + Describe(p));
            };
            // dev: "subwindow" opens the performer's people's window (its traits editor is a button in it)
            Dev.Commands["subwindow"] = args =>
            {
                Subspecies sub = Sub(Dev.Performer);
                if (sub == null)
                {
                    Dev.Log("subwindow: no performer or no subspecies");
                    return;
                }
                SelectedMetas.selected_subspecies = sub;
                ScrollWindow.showWindow("subspecies");
                Dev.Log("subwindow: " + sub.name);
            };
            // dev: "waytest [n]" calls n adults of the performer's own people next to it, makes each a Novice the
            // way the Combat Gods tab does, and two seconds later counts the schools they took up
            Dev.Commands["waytest"] = args =>
            {
                Actor p = Dev.Performer;
                Subspecies sub = Sub(p);
                if (p == null || sub == null)
                {
                    Dev.Log("waytest: no performer or no subspecies");
                    return;
                }
                int n = UnityEngine.Mathf.Clamp((int)Dev.ArgF(args, 1, 40f), 1, 200);
                int awake = 0;
                foreach (Actor old in _test)
                {
                    if (old != null && old.isAlive())
                    {
                        old.die(true, AttackType.Other, false, false);
                    }
                }
                _test.Clear();
                for (int i = 0; i < n; i++)
                {
                    WorldTile t = Combat.TileAt(p.current_position + UnityEngine.Random.insideUnitCircle * 6f) ?? p.current_tile;
                    Actor u = World.world.units.spawnNewUnit(p.asset.id, t, false, false, 0f, sub, false, true);
                    if (u == null)
                    {
                        continue;
                    }
                    if (p.kingdom != null)
                    {
                        u.setKingdom(p.kingdom);
                    }
                    if (Progression.CanAwaken(u))
                    {
                        awake++;
                    }
                    Progression.Promote(u, Tier.Novice, false);
                    _test.Add(u);
                }
                _testAt = 2f;
                Dev.Log("waytest: " + _test.Count + " of " + Describe(p) + "; " + awake + " of them could awaken by themselves");
            };
            Hooks.FrameTick += dt =>
            {
                if (_testAt <= 0f)
                {
                    return;
                }
                _testAt -= UnityEngine.Time.unscaledDeltaTime;
                if (_testAt > 0f)
                {
                    return;
                }
                int[] count = new int[Schools.Count + 1];
                foreach (Actor u in _test)
                {
                    if (u != null && u.isAlive())
                    {
                        count[(int)Schools.PrimaryOf(u)]++;
                    }
                }
                List<string> parts = new List<string>();
                for (int i = 0; i <= Schools.Count; i++)
                {
                    if (count[i] > 0)
                    {
                        parts.Add(Schools.Id((School)i) + " " + count[i]);
                    }
                }
                Dev.Log("waytest result: " + string.Join(", ", parts));
            };
        }

        private static readonly List<Actor> _test = new List<Actor>();
        private static float _testAt;

        private static string Describe(Actor p)
        {
            Subspecies sub = Sub(p);
            List<string> marks = new List<string>();
            for (int i = 1; i <= Schools.Count; i++)
            {
                if (sub != null && _ways[i] != null && sub.hasTrait(_ways[i]))
                {
                    marks.Add(Schools.Id((School)i));
                }
            }
            bool[] open = Open(p);
            List<string> opens = new List<string>();
            for (int i = 1; i <= Schools.Count; i++)
            {
                if (open[i])
                {
                    opens.Add(Schools.Id((School)i));
                }
            }
            return p.asset.id + "#" + p.Sid() + " of " + (sub != null ? sub.name + " (" + sub.id + ")" : "no subspecies") + ": marks [" + string.Join(", ", marks) + "]"
                + (NeverAwakens(p) ? ", never awakens" : "") + "; open [" + string.Join(", ", opens) + "]; can awaken " + Progression.CanAwaken(p);
        }
    }
}
