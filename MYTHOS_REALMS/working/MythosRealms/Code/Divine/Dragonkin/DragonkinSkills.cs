using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Three attribute-scaled techniques for each Dragonkin affinity. Skill 1 is
    /// the basic breath, skill 2 is a cooldown cast, and skill 3 is the ultimate.
    /// All damage passes through one helper so the scaling formula stays identical.
    /// </summary>
    public static class DragonkinSkills
    {
        private const float Skill2Chance = 0.30f;
        private const float Skill3Chance = 0.10f;
        private const float Skill2Cooldown = 5f;
        private const float Skill3Cooldown = 15f;

        private static object _worldRef;
        private static readonly Dictionary<long, float[]> Cooldowns = new Dictionary<long, float[]>();
        private static int _logged;

        public static void Initialize()
        {
            Main.LogInfo("Dragonkin skills initialized: 33 skills (3 per affinity).");
        }

        public static void Reset()
        {
            Cooldowns.Clear();
            _logged = 0;
        }

        public static void OnAttack(Actor attacker, Actor target, string affinity)
        {
            if (attacker == null || target == null || !target.isAlive() || !DragonkinManager.IsDragonkin(attacker))
            {
                return;
            }
            try
            {
                BindWorld();
                string element = Normalize(affinity);
                DragonkinAnimations.TriggerAttack(attacker, element);
                Skill1(attacker, target, element);

                if (UnityEngine.Random.value < Skill2Chance && Ready(attacker, 2, Skill2Cooldown))
                {
                    DragonkinAnimations.TriggerCast(attacker, element);
                    Skill2(attacker, target, element);
                }
                if (UnityEngine.Random.value < Skill3Chance && Ready(attacker, 3, element == "void" ? 18f : Skill3Cooldown))
                {
                    DragonkinAnimations.TriggerRoar(attacker);
                    DragonkinAnimations.TriggerCast(attacker, element);
                    Ultimate(attacker, target, element);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin skill skipped: " + e.Message);
            }
        }

        private static void Skill1(Actor self, Actor target, string element)
        {
            float damage = Damage(self, element, 50f, 1f);
            Hit(self, target, damage);
            switch (element)
            {
                case "fire":
                    DivineEffects.ApplyStatus(target, "burning");
                    Visual(self, target, element, 0.40f, "DragonBreath");
                    break;
                case "ice":
                    DivineEffects.ApplyStatus(target, "slow");
                    Visual(self, target, element, 0.35f, "FrostBreath");
                    break;
                case "lightning":
                    Chain(self, target, 2, Damage(self, element, 35f, 1f));
                    Visual(self, target, element, 0.50f, "LightningBreath");
                    break;
                case "earth":
                    Push(target, 8f);
                    Visual(self, target, element, 0.45f, "EarthBreath");
                    break;
                case "wind":
                    Push(target, 6f);
                    Visual(self, target, element, 0.30f, "WindBreath");
                    break;
                case "water":
                    Heal(self, 0.05f);
                    Visual(self, target, element, 0.35f, "WaterBreath");
                    break;
                case "shadow":
                    DivineEffects.ApplyStatus(target, "fear");
                    Visual(self, target, element, 0.40f, "ShadowBreath");
                    break;
                case "light":
                    HealAllies(self, 3f, 0.10f);
                    Visual(self, target, element, 0.45f, "LightBreath");
                    break;
                case "poison":
                    DivineEffects.ApplyStatus(target, "poisoned");
                    Visual(self, target, element, 0.30f, "PoisonBreath");
                    break;
                case "nature":
                    DivineEffects.SpawnTerrain(target.current_tile);
                    HealAllies(self, 2f, 0.05f);
                    Visual(self, target, element, 0.30f, "NatureBreath");
                    break;
                case "void":
                    DivineEffects.ApplyStatus(target, "fear");
                    Visual(self, target, element, 0.65f, "VoidBreath");
                    break;
                default:
                    Visual(self, target, "divine", 0.35f, "DivineBreath");
                    break;
            }
            LogSkill(element, 1, damage);
        }

        private static void Skill2(Actor self, Actor target, string element)
        {
            float damage = Damage(self, element, 75f, 1.5f);
            WorldTile center = Center(self, target);
            switch (element)
            {
                case "fire":
                    Area(self, center, 3f, damage);
                    StatusAll(self, center, 3f, "burning");
                    DivineEffects.SpawnTerrain(center);
                    CastVisual(self, center, element, 0.75f, "BurningInferno");
                    break;
                case "ice":
                    Hit(self, target, damage);
                    DivineEffects.ApplyStatus(target, "slow");
                    DivineEffects.ApplyStatus(target, "stun");
                    CastVisual(self, center, element, 0.65f, "AbsoluteZero");
                    break;
                case "lightning":
                    Chain(self, target, 3, Damage(self, element, 40f, 1f));
                    CastVisual(self, center, element, 0.80f, "ChainLightning");
                    break;
                case "earth":
                    Area(self, center, 4f, damage);
                    StatusAll(self, center, 4f, "slow");
                    World.world.applyForceOnTile(center, 16, 3f, true, 0, null, null);
                    CastVisual(self, center, element, 0.85f, "TectonicSlam");
                    break;
                case "wind":
                    Area(self, center, 3f, damage);
                    StatusAll(self, center, 3f, "slow");
                    World.world.applyForceOnTile(center, 10, 2f, false, 0, null, null);
                    CastVisual(self, center, element, 0.55f, "Cyclone");
                    break;
                case "water":
                    Area(self, center, 4f, damage);
                    Heal(self, 0.10f);
                    World.world.applyForceOnTile(center, 12, 2.5f, true, 0, null, null);
                    CastVisual(self, center, element, 0.70f, "TidalWave");
                    break;
                case "shadow":
                    Area(self, center, 5f, damage * 0.5f);
                    StatusAll(self, center, 5f, "fear");
                    CastVisual(self, center, element, 0.70f, "FearAura");
                    break;
                case "light":
                    Area(self, center, 5f, damage);
                    HealAllies(self, 5f, 0.20f);
                    CastVisual(self, center, element, 0.75f, "HolyNova");
                    break;
                case "poison":
                    Area(self, center, 4f, damage);
                    StatusAll(self, center, 4f, "poisoned");
                    CastVisual(self, center, element, 0.60f, "ToxicCloud");
                    break;
                case "nature":
                    Hit(self, target, damage);
                    DivineEffects.ApplyStatus(target, "slow");
                    HealAllies(self, 4f, 0.10f);
                    DivineEffects.SpawnTerrain(center);
                    CastVisual(self, center, element, 0.55f, "Entangle");
                    break;
                case "void":
                    Area(self, center, 3f, damage);
                    StatusAll(self, center, 3f, "fear");
                    CastVisual(self, center, element, 0.90f, "OblivionBlast");
                    break;
            }
            LogSkill(element, 2, damage);
        }

        private static void Ultimate(Actor self, Actor target, string element)
        {
            float damage = Damage(self, element, 150f, 3f);
            WorldTile center = Center(self, target);
            switch (element)
            {
                case "fire":
                    Area(self, center, 5f, damage);
                    StatusAll(self, center, 5f, "burning");
                    DivineEffects.SpawnTerrain(center);
                    UltimateVisual(self, center, element, "MagmaStorm");
                    break;
                case "ice":
                    Area(self, center, 5f, damage);
                    StatusAll(self, center, 5f, "stun");
                    UltimateVisual(self, center, element, "Blizzard");
                    break;
                case "lightning":
                    for (int i = 0; i < 5; i++)
                    {
                        DivineEffects.LightningStrike(center, 1, self);
                    }
                    Area(self, center, 5f, damage);
                    UltimateVisual(self, center, element, "Thunderstorm");
                    break;
                case "earth":
                    Area(self, center, 6f, damage);
                    StatusAll(self, center, 6f, "stun");
                    World.world.applyForceOnTile(center, 25, 4f, true, 0, null, null);
                    UltimateVisual(self, center, element, "Earthquake");
                    break;
                case "wind":
                    Area(self, center, 5f, damage);
                    World.world.applyForceOnTile(center, 20, 3f, false, 0, null, null);
                    UltimateVisual(self, center, element, "Tornado");
                    break;
                case "water":
                    Area(self, center, 6f, damage);
                    HealAllies(self, 6f, 0.10f);
                    World.world.applyForceOnTile(center, 22, 4f, true, 0, null, null);
                    UltimateVisual(self, center, element, "Tsunami");
                    break;
                case "shadow":
                    Area(self, center, 5f, damage);
                    Heal(self, 0.50f);
                    UltimateVisual(self, center, element, "ShadowRealm");
                    break;
                case "light":
                    Area(self, center, 6f, damage);
                    HealAllies(self, 6f, 0.20f);
                    StatusAll(self, center, 6f, "stun");
                    UltimateVisual(self, center, element, "DivineJudgment");
                    break;
                case "poison":
                    Area(self, center, 5f, damage);
                    StatusAll(self, center, 5f, "poisoned");
                    PlagueSpread(self, center, 5);
                    UltimateVisual(self, center, element, "Plague");
                    break;
                case "nature":
                    Area(self, center, 5f, damage);
                    HealAllies(self, 5f, 0.15f);
                    DivineEffects.SpawnTerrain(center);
                    UltimateVisual(self, center, element, "GaiaWrath");
                    break;
                case "void":
                    Area(self, center, 5f, damage);
                    StatusAll(self, center, 5f, "fear");
                    Heal(self, 0.30f);
                    UltimateVisual(self, center, element, "DestructiveAura");
                    break;
            }
            Main.LogInfo("Dragonkin ultimate: " + element + " " + UltimateName(element) + " damage=" + damage.ToString("F0"));
        }

        private static float Damage(Actor self, string element, float baseDamage, float ultimateFactor)
        {
            float stat = 10f;
            try
            {
                if (self != null && self.stats != null && self.stats.hasStat("damage"))
                {
                    stat = self.stats["damage"];
                }
            }
            catch (Exception)
            {
            }
            float scaledBase = Math.Max(baseDamage, stat * 0.5f);
            bool magical = element != "earth" && element != "wind";
            return DivineAttributes.CalculateSkillDamage(self, element, scaledBase, ultimateFactor, magical);
        }

        private static void Hit(Actor self, Actor target, float damage)
        {
            if (self == null || target == null || !target.isAlive())
            {
                return;
            }
            try
            {
                target.getHit(damage, true, AttackType.Divine, self, false, false, true);
                DivineScreenEffects.DamageNumber(target, damage, DragonkinVisual.GetBreathColor(DragonkinVisual.ElementOf(self)));
            }
            catch (Exception)
            {
            }
        }

        private static void Area(Actor self, WorldTile center, float radius, float damage)
        {
            if (center == null)
            {
                return;
            }
            try
            {
                foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
                {
                    if (other == null || other == self || !other.isAlive() || !Hostile(self, other))
                    {
                        continue;
                    }
                    Hit(self, other, damage);
                }
                DivineScreenEffects.PlayScreenShake(Mathf.Clamp(radius / 8f, 0.15f, 1f), 0.2f);
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin area skill skipped: " + e.Message);
            }
        }

        private static void Chain(Actor self, Actor target, int count, float damage)
        {
            if (target == null)
            {
                return;
            }
            List<Actor> hit = new List<Actor>();
            hit.Add(target);
            Hit(self, target, damage);
            if (target.current_tile == null)
            {
                return;
            }
            foreach (Actor other in Finder.getUnitsFromChunk(target.current_tile, 1, 5f))
            {
                if (hit.Count >= count + 1)
                {
                    break;
                }
                if (other == null || other == self || !other.isAlive() || !Hostile(self, other) || hit.Contains(other))
                {
                    continue;
                }
                hit.Add(other);
                Hit(self, other, damage);
                if (other.current_tile != null)
                {
                    DivineEffects.LightningStrike(other.current_tile, 1, self);
                }
            }
        }

        private static void PlagueSpread(Actor self, WorldTile center, int count)
        {
            if (center == null)
            {
                return;
            }
            int spread = 0;
            foreach (Actor other in Finder.getUnitsFromChunk(center, 1, 7f))
            {
                if (spread >= count)
                {
                    break;
                }
                if (other == null || other == self || !other.isAlive() || !Hostile(self, other))
                {
                    continue;
                }
                DivineEffects.ApplyStatus(other, "poisoned");
                spread++;
            }
        }

        private static void StatusAll(Actor self, WorldTile center, float radius, string status)
        {
            if (center == null)
            {
                return;
            }
            foreach (Actor other in Finder.getUnitsFromChunk(center, 1, radius))
            {
                if (other == null || other == self || !other.isAlive() || !Hostile(self, other))
                {
                    continue;
                }
                DivineEffects.ApplyStatus(other, status);
            }
            Main.LogInfo("Status scaling: " + status + " duration=" + DivineAttributes.StatusDuration(self, 5f).ToString("F1") + "s");
        }

        private static void Heal(Actor self, float percent)
        {
            try
            {
                if (self != null && self.isAlive())
                {
                    self.restoreHealthPercent(Mathf.Clamp01(percent));
                }
            }
            catch (Exception)
            {
            }
        }

        private static void HealAllies(Actor self, float radius, float percent)
        {
            if (self == null || self.current_tile == null)
            {
                return;
            }
            foreach (Actor other in Finder.getUnitsFromChunk(self.current_tile, 1, radius))
            {
                if (other == null || !other.isAlive() || !Hostile(self, other) || other.kingdom != self.kingdom)
                {
                    continue;
                }
                try
                {
                    other.restoreHealthPercent(Mathf.Clamp01(percent));
                }
                catch (Exception)
                {
                }
            }
        }

        private static void Push(Actor target, float force)
        {
            try
            {
                if (target != null && target.current_tile != null)
                {
                    World.world.applyForceOnTile(target.current_tile, (int)force, 1.5f, true, 0, null, null);
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool Hostile(Actor self, Actor other)
        {
            if (self == null)
            {
                return true;
            }
            if (other == self)
            {
                return false;
            }
            try
            {
                return self.kingdom == null || other.kingdom == null || self.kingdom != other.kingdom;
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static WorldTile Center(Actor self, Actor target)
        {
            if (target != null && target.current_tile != null)
            {
                return target.current_tile;
            }
            return self != null ? self.current_tile : null;
        }

        private static void Visual(Actor self, Actor target, string element, float shake, string name)
        {
            try
            {
                DragonkinVisual.ApplyAttackVisual(self, target, element);
                DivineScreenEffects.PlayScreenShake(shake, 0.2f);
                if (target != null && target.current_tile != null)
                {
                    DivineVisuals.DragonkinHit(new Vector2(target.current_tile.pos.x, target.current_tile.pos.y),
                        DragonkinVisual.GetBreathColor(element));
                }
                DragonkinAnimations.ObserveAttack(self, target, element, name);
            }
            catch (Exception)
            {
            }
        }

        private static void CastVisual(Actor self, WorldTile center, string element, float shake, string name)
        {
            try
            {
                DivineScreenEffects.PlayScreenShake(shake, 0.25f);
                if (center != null)
                {
                    DivineVisuals.DragonkinHit(new Vector2(center.pos.x, center.pos.y), DragonkinVisual.GetBreathColor(element));
                }
                DragonkinAnimations.ObserveCast(self, center, element, name);
            }
            catch (Exception)
            {
            }
        }

        private static void UltimateVisual(Actor self, WorldTile center, string element, string name)
        {
            try
            {
                if (center != null)
                {
                    EffectsLibrary.spawnAtTile("fx_explosion_wave", center, 0.8f);
                    DivineVisuals.DragonkinHit(new Vector2(center.pos.x, center.pos.y), DragonkinVisual.GetBreathColor(element));
                }
                DivineScreenEffects.PlayScreenShake(1f, 0.4f);
                DragonkinAnimations.ObserveCast(self, center, element, name);
            }
            catch (Exception)
            {
            }
        }

        private static string UltimateName(string element)
        {
            switch (element)
            {
                case "fire": return "MagmaStorm";
                case "ice": return "Blizzard";
                case "lightning": return "Thunderstorm";
                case "earth": return "Earthquake";
                case "wind": return "Tornado";
                case "water": return "Tsunami";
                case "shadow": return "ShadowRealm";
                case "light": return "DivineJudgment";
                case "poison": return "Plague";
                case "nature": return "GaiaWrath";
                default: return "DestructiveAura";
            }
        }

        private static bool Ready(Actor actor, int slot, float cooldown)
        {
            float[] timers;
            if (!Cooldowns.TryGetValue(actor.id, out timers))
            {
                timers = new float[4];
                Cooldowns[actor.id] = timers;
            }
            if (Time.time < timers[slot])
            {
                return false;
            }
            timers[slot] = Time.time + cooldown;
            return true;
        }

        private static void BindWorld()
        {
            if (ReferenceEquals(_worldRef, World.world))
            {
                return;
            }
            _worldRef = World.world;
            Cooldowns.Clear();
        }

        private static string Normalize(string element)
        {
            if (string.IsNullOrEmpty(element))
            {
                return "fire";
            }
            string value = element.ToLowerInvariant();
            return value == "black" ? "void" : value;
        }

        private static void LogSkill(string element, int slot, float damage)
        {
            if (_logged > 24)
            {
                return;
            }
            _logged++;
            Main.LogInfo("Dragonkin skill: " + element + " skill=" + slot + " damage=" + damage.ToString("F0"));
        }
    }
}
