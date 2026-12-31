using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// Blood Knight Order extras:
    ///   Blood Moon     every 8-14 years a Blood Moon rises for one year. Vampire knights gain the Blood Moon trait
    ///                  (stronger, faster), slain foes rise as vampire knights twice as often, and every Order city
    ///                  sends a blood hunt of knights against the nearest enemy city.
    ///   Vampire Lord   the king of a Blood Knight Order kingdom becomes a Vampire Lord (a powerful trait).
    /// </summary>
    public sealed class BloodMoonSystem : IWorldSystem
    {
        public const string MoonTrait = "mfe_blood_moon";
        public const string LordTrait = "mfe_vampire_lord";

        public string Id { get { return "blood_moon"; } }
        public float Interval { get { return 6f; } }
        public bool Enabled { get { return RaceLibrary.Registered > 0; } }

        public static bool Active { get; private set; }
        private static double _next, _until;
        private static readonly HashSet<City> _hunted = new HashSet<City>();

        public static void RegisterContent()
        {
            if (AssetManager.traits.get(MoonTrait) == null)
            {
                ActorTrait moon = TraitFactory.Create(MoonTrait, "MedievalFantasy/Icons/Races/dark_knight", AdventurerLibrary.Group, 90);
                moon.base_stats["damage"] = 6f;
                moon.base_stats["speed"] = 4f;
                moon.base_stats["health"] = 30f;
                moon.can_be_given = false;
                TraitFactory.Add(moon, "Blood Moon", "The Blood Moon is up: the thirst of the Blood Knight Order is unstoppable.");
            }
            if (AssetManager.traits.get(LordTrait) == null)
            {
                ActorTrait lord = TraitFactory.Create(LordTrait, "MedievalFantasy/Icons/Races/dark_knight", AdventurerLibrary.Group, 95);
                lord.base_stats["health"] = 150f;
                lord.base_stats["damage"] = 12f;
                lord.base_stats["armor"] = 6f;
                lord.base_stats["speed"] = 3f;
                TraitFactory.Add(lord, "Vampire Lord", "Undying ruler of the Blood Knight Order. Centuries of blood have made them terrible.");
            }
        }

        public void OnWorldReset() { Active = false; _next = 0; _until = 0; _hunted.Clear(); }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            double now = Mfe.Now;
            List<Actor> knights = new List<Actor>();
            ActorAsset asset = AssetManager.actor_library.get(RaceLibrary.DarkKnight);
            if (asset != null && asset.units != null)
                foreach (Actor a in asset.units) if (Mfe.IsAlive(a)) knights.Add(a);
            if (knights.Count == 0) { if (Active) End(knights); return; }

            Lords(knights);
            BloodFarms(knights);
            if (_next <= 0) _next = now + Mfe.SecondsPerYear * Mfe.Rand(8, 13);
            if (!Active && now >= _next)
            {
                Active = true;
                _until = now + Mfe.SecondsPerYear;
                _next = now + Mfe.SecondsPerYear * Mfe.Rand(10, 15);
                _hunted.Clear();
                Chronicle.Add("A Blood Moon rises! The Blood Knight Order hungers.");
            }
            if (!Active) return;
            if (now >= _until) { End(knights); return; }
            foreach (Actor k in knights) if (!k.hasTrait(MoonTrait)) k.addTrait(MoonTrait);
            BloodHunts(knights);
        }

        /// <summary>Blood Farms feed the knights of their city and mend their wounds.</summary>
        private static void BloodFarms(List<Actor> pKnights)
        {
            Dictionary<City, int> farms = new Dictionary<City, int>();
            foreach (Actor k in pKnights)
            {
                if (!k.hasCity()) continue;
                int n;
                if (!farms.TryGetValue(k.city, out n)) farms[k.city] = n = FantasyBuildings.Count(k.city, FantasyBuildings.BloodFarm);
                if (n <= 0) continue;
                try { k.addNutritionFromEating(6 * n, false, false); } catch { }
                if (k.getHealth() < k.getMaxHealth()) k.restoreHealthPercent(0.02f * n);
            }
        }

        private static void End(List<Actor> pKnights)
        {
            Active = false;
            foreach (Actor k in pKnights) if (k.hasTrait(MoonTrait)) k.removeTrait(MoonTrait);
            Chronicle.Add("The Blood Moon wanes.");
        }

        private static void Lords(List<Actor> pKnights)
        {
            foreach (Actor k in pKnights)
            {
                if (k.isKing() && !k.hasTrait(LordTrait))
                {
                    k.addTrait(LordTrait);
                    Chronicle.Add(Mfe.Name(k) + " rose as Vampire Lord of " + Mfe.Name(k.kingdom));
                }
                else if (!k.isKing() && k.hasTrait(LordTrait)) k.removeTrait(LordTrait);
            }
        }

        /// <summary>Each Order city sends a few knights against the nearest enemy city once per Blood Moon.</summary>
        private static void BloodHunts(List<Actor> pKnights)
        {
            Dictionary<City, List<Actor>> byCity = new Dictionary<City, List<Actor>>();
            foreach (Actor k in pKnights)
            {
                if (!k.hasCity() || _hunted.Contains(k.city) || k.isKing() || k.isCityLeader() || k.isFighting()) continue;
                List<Actor> list;
                if (!byCity.TryGetValue(k.city, out list)) byCity[k.city] = list = new List<Actor>();
                list.Add(k);
            }
            foreach (KeyValuePair<City, List<Actor>> kv in byCity)
            {
                City home = kv.Key;
                WorldTile from = home.getTile(false);
                if (from == null || home.kingdom == null) continue;
                City prey = null;
                float best = 160f;
                foreach (City c in World.world.cities.list)
                {
                    if (!Mfe.IsAlive(c) || c.kingdom == null || c.kingdom == home.kingdom || !home.kingdom.isEnemy(c.kingdom)) continue;
                    WorldTile t = c.getTile(false);
                    if (t == null || !t.isSameIsland(from)) continue;
                    float d = Mfe.Distance(t, from);
                    if (d < best) { best = d; prey = c; }
                }
                _hunted.Add(home);
                if (prey == null) continue;
                WorldTile goal = prey.getTile(false);
                int sent = 0;
                foreach (Actor k in kv.Value)
                {
                    if (sent >= 3) break;
                    AdventureSystem.Go(k, goal);
                    sent++;
                }
                if (sent > 0) Chronicle.Add("Under the Blood Moon, " + sent + " vampire knights of " + Mfe.Name(home) + " went hunting in " + Mfe.Name(prey));
            }
        }
    }
}
