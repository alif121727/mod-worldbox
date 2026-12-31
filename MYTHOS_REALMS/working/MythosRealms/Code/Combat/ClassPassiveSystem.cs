using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Class passives (v2.4.0): the always-on third of every class kit (AdventurerLibrary: PassiveName/PassiveText).
    /// Every 3 seconds each hero applies its class passive. Combat auras only work while the hero is fighting;
    /// the healing auras of healers, paladins, druids and the priest's hallowed ground work all the time.
    ///   Warrior    Battle Hardened   below half health in a fight: a shield (20 s cooldown)
    ///   Knight     Protector         shields up to 3 allies within 4 tiles while fighting
    ///   Archer     Hawk Eye          (stats only: range and accuracy)
    ///   Ranger     Snare             slows up to 4 enemies within 3 tiles while fighting
    ///   Mage       Mana Surge        spell power while fighting
    ///   Wizard     Counterspell      silences up to 3 enemy casters within 5 tiles while fighting
    ///   Healer     Soothing Presence allies within 4 tiles recover 2% health
    ///   Priest     Hallowed Ground   the unholy within 4 tiles take holy damage
    ///   Paladin    Aura of Devotion  allies within 3 tiles recover 2% health and lose curses
    ///   Assassin   Vanish            below 35% health in a fight: vanishes a few tiles away in smoke (25 s cooldown)
    ///   Berserker  Bloodlust         below half health in a fight: rage
    ///   Bard       Inspiring Song    up to 6 allies within 5 tiles fight with rage (casters with spell power)
    ///   Druid      Wild Growth       allies within 4 tiles recover 2%; in a fight enemies within 3 are slowed
    /// Promoted heroes (advanced classes) get a bigger radius (+1) and twice the healing.
    /// Companions (v2.4.0): from level 11 rangers keep a wolf and druids a bear at their side. The beast joins the hero's
    /// kingdom, follows the hero, fights with it, comes back a minute after it falls and leaves when its hero dies.
    /// </summary>
    public sealed class ClassPassiveSystem : IWorldSystem
    {
        public string Id { get { return "class_passives"; } }
        public float Interval { get { return 3f; } }
        public bool Enabled { get { return MfeConfig.Adventurers && AdventurerLibrary.Registered; } }

        public static int Triggered { get; private set; }

        private readonly Dictionary<long, double> _cooldown = new Dictionary<long, double>();
        private readonly List<Actor> _heroes = new List<Actor>();
        private readonly List<Actor> _near = new List<Actor>();
        /// <summary>hero id -> companion beast, and when a fallen companion may return.</summary>
        private static readonly Dictionary<long, Actor> _pets = new Dictionary<long, Actor>();
        private static readonly Dictionary<long, Actor> _petOwner = new Dictionary<long, Actor>();
        private static readonly Dictionary<long, double> _petReturn = new Dictionary<long, double>();
        public const string FlagPet = "mfe_pet";

        public static int Companions { get { return _pets.Count; } }

        /// <summary>The companion beast a class keeps from level 11 ("wolf", "bear"), or null.</summary>
        public static string CompanionOf(string pClass)
        {
            switch (pClass)
            {
                case "ranger": return "wolf";
                case "druid": return "bear";
                default: return null;
            }
        }

        public void OnWorldReset() { _cooldown.Clear(); _heroes.Clear(); _near.Clear(); _pets.Clear(); _petOwner.Clear(); _petReturn.Clear(); Triggered = 0; }

        public void Tick()
        {
            if (!Main.ContentReady) return;
            _heroes.Clear();
            _heroes.AddRange(AdventurerSystem.All);
            if (_cooldown.Count > 3000) _cooldown.Clear();
            foreach (Actor hero in _heroes)
            {
                if (!Mfe.IsAlive(hero) || hero.current_tile == null || hero.isInsideSomething()) continue;
                try { Apply(hero); }
                catch (Exception e) { MfeLog.Throttled("class passive", e); }
                try { Companion(hero); }
                catch (Exception e) { MfeLog.Throttled("class companion", e); }
            }
            ReleaseOrphans();
        }

        // ---- companions ------------------------------------------------------------------------------------------
        private static void Companion(Actor pHero)
        {
            AdventurerClass cls = AdventurerLibrary.ClassOf(pHero);
            string kind = cls != null ? CompanionOf(cls.Id) : null;
            if (kind == null || AdventurerSystem.Level(pHero) < SkillSystem.Skill2Level || pHero.kingdom == null) return;
            long id = pHero.data.id;
            Actor pet;
            if (_pets.TryGetValue(id, out pet) && Mfe.IsAlive(pet))
            {
                // keep close to the hero (unless busy fighting)
                if (!pet.isFighting() && !pet.is_moving && pet.current_tile != null && pHero.current_tile.isSameIsland(pet.current_tile)
                    && Mfe.Distance(pet.current_tile, pHero.current_tile) > 6f)
                    pet.goTo(pHero.current_tile);
                if (pet.kingdom != pHero.kingdom) pet.setKingdom(pHero.kingdom);
                return;
            }
            if (pet != null) { _pets.Remove(id); if (pet.data != null) _petOwner.Remove(pet.data.id); _petReturn[id] = Mfe.Now + 60.0; }
            double back;
            if (_petReturn.TryGetValue(id, out back) && Mfe.Now < back) return;
            if (AssetManager.actor_library.get(kind) == null || pHero.current_tile == null || pHero.current_tile.Type == null || pHero.current_tile.Type.liquid) return;
            Actor beast = World.world.units.spawnNewUnit(kind, pHero.current_tile, false, true, 0f, null, false, true);
            if (!Mfe.IsAlive(beast)) return;
            beast.setKingdom(pHero.kingdom);
            beast.data.addFlag(FlagPet);
            _pets[id] = beast;
            _petOwner[beast.data.id] = pHero;
            Triggered++;
        }

        /// <summary>Companions leave the world with their hero.</summary>
        private static void ReleaseOrphans()
        {
            List<long> gone = null;
            foreach (KeyValuePair<long, Actor> kv in _pets)
            {
                Actor owner;
                _petOwner.TryGetValue(kv.Value != null && kv.Value.data != null ? kv.Value.data.id : -1, out owner);
                if (Mfe.IsAlive(owner)) continue;
                (gone ?? (gone = new List<long>())).Add(kv.Key);
                if (Mfe.IsAlive(kv.Value)) kv.Value.die(true, AttackType.Other, false, false);
            }
            if (gone == null) return;
            foreach (long id in gone)
            {
                Actor pet;
                if (_pets.TryGetValue(id, out pet) && pet != null && pet.data != null) _petOwner.Remove(pet.data.id);
                _pets.Remove(id);
                _petReturn.Remove(id);
            }
        }

        private void Apply(Actor pHero)
        {
            AdventurerClass cls = AdventurerLibrary.ClassOf(pHero);
            if (cls == null) return;
            bool fighting = pHero.isFighting();
            bool promoted = AdventurerLibrary.IsPromoted(pHero);
            int bonus = promoted ? 1 : 0;
            float heal = promoted ? 0.04f : 0.02f;
            int max = Math.Max(1, pHero.getMaxHealth());
            float health = pHero.getHealth() / (float)max;
            switch (cls.Id)
            {
                case "warrior":
                    if (fighting && health < 0.5f && Off(pHero, 20f)) { pHero.addStatusEffect("shield", 4f + 2f * bonus, true); Triggered++; }
                    break;
                case "knight":
                    if (fighting) Allies(pHero, 4 + bonus, 3, a => a.addStatusEffect("shield", 3.5f, true));
                    break;
                case "ranger":
                    if (fighting) Foes(pHero, 3 + bonus, 4, f => f.addStatusEffect("slowness", 2.5f, true));
                    break;
                case "mage":
                    if (fighting) { pHero.addStatusEffect("spell_boost", 3.5f, true); Triggered++; }
                    break;
                case "wizard":
                    if (fighting) Foes(pHero, 5 + bonus, 3, f => { if (MagicSystem.IsCaster(f)) f.addStatusEffect("spell_silence", 3f, true); });
                    break;
                case "healer":
                    Allies(pHero, 4 + bonus, 6, a => Mend(a, heal), true);
                    break;
                case "priest":
                {
                    float dmg = 4f + AdventurerSystem.Level(pHero) * 0.5f;
                    Foes(pHero, 4 + bonus, 5, f => { if (SkillSystem.IsUnholyUnit(f)) f.getHit(dmg, true, AttackType.Divine, pHero, false, false, true); });
                    break;
                }
                case "paladin":
                    Allies(pHero, 3 + bonus, 6, a => { Mend(a, heal); if (a.hasStatus("cursed")) a.finishStatusEffect("cursed"); }, true);
                    break;
                case "assassin":
                    if (fighting && health < 0.35f && Off(pHero, 25f)) Vanish(pHero);
                    break;
                case "berserker":
                    if (fighting && health < 0.5f) { pHero.addStatusEffect("rage", 3.5f, true); Triggered++; }
                    break;
                case "bard":
                    if (fighting) Allies(pHero, 5 + bonus, 6, a => a.addStatusEffect(MagicSystem.IsCaster(a) ? "spell_boost" : "rage", 3.5f, true), true);
                    break;
                case "druid":
                    Allies(pHero, 4 + bonus, 5, a => Mend(a, heal), true);
                    if (fighting) Foes(pHero, 3 + bonus, 4, f => f.addStatusEffect("slowness", 2.5f, true));
                    break;
            }
        }

        /// <summary>A per-hero cooldown: true (and restarted) when it has run out.</summary>
        private bool Off(Actor pHero, float pSeconds)
        {
            double now = Mfe.Now, next;
            if (_cooldown.TryGetValue(pHero.data.id, out next) && now < next) return false;
            _cooldown[pHero.data.id] = now + pSeconds;
            return true;
        }

        private static void Mend(Actor pAlly, float pShare)
        {
            int max = pAlly.getMaxHealth();
            if (max <= 0 || pAlly.getHealth() >= max) return;
            pAlly.restoreHealth(Math.Max(1, (int)(max * pShare)));
        }

        private void Allies(Actor pHero, float pRadius, int pMax, Action<Actor> pDo, bool pSelf = false)
        {
            Near(pHero, pRadius);
            int n = 0;
            foreach (Actor a in _near)
            {
                if (n >= pMax) break;
                if (!Mfe.IsAlive(a) || pHero.areFoes(a) || (a == pHero && !pSelf)) continue;
                pDo(a);
                n++;
            }
            if (n > 0) Triggered++;
        }

        private void Foes(Actor pHero, float pRadius, int pMax, Action<Actor> pDo)
        {
            Near(pHero, pRadius);
            int n = 0;
            foreach (Actor f in _near)
            {
                if (n >= pMax) break;
                if (!Mfe.IsAlive(f) || f == pHero || !pHero.areFoes(f)) continue;
                pDo(f);
                n++;
            }
            if (n > 0) Triggered++;
        }

        private void Near(Actor pHero, float pRadius)
        {
            _near.Clear();
            foreach (Actor a in Finder.getUnitsFromChunk(pHero.current_tile, 1, pRadius, false)) _near.Add(a);
        }

        /// <summary>The assassin slips into the shadows a few tiles away.</summary>
        private static void Vanish(Actor pHero)
        {
            WorldTile from = pHero.current_tile;
            for (int i = 0; i < 8; i++)
            {
                WorldTile to = Mfe.Tile(from.x + Mfe.Rand(-4, 5), from.y + Mfe.Rand(-4, 5));
                if (to == null || to == from || to.Type == null || to.Type.liquid || !to.isSameIsland(from)) continue;
                try { EffectsLibrary.spawnAt("fx_mfe_smoke", pHero.current_position, 0.1f); } catch { }
                pHero.spawnOn(to, 0f);
                try { EffectsLibrary.spawnAt("fx_mfe_smoke", (Vector3)(Vector2)to.pos, 0.1f); } catch { }
                pHero.addStatusEffect("shield", 2f, true);
                Triggered++;
                return;
            }
        }
    }
}
