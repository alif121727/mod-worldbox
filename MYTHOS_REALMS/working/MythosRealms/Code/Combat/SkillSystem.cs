using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    public enum SkillKind { Bolt, Area, Strike, Volley, Heal, Buff, Blink, Meteor, Rally, Execute }

    /// <summary>
    /// An active skill with three tiers (Novice / Adept / Master). Adventurers move up a tier with their rank
    /// (Beginner-Intermediate → tier 1, Advanced-Expert → tier 2, Master-Legendary → tier 3); casters use their
    /// magic school tier (Novice / Adept / Archmage). Higher tiers hit harder, reach further, fire more projectiles,
    /// recharge faster, play bigger effects and carry a new name.
    /// </summary>
    public sealed class SkillDef
    {
        public string Id;
        public string[] Names;
        public string Description;
        public SkillKind Kind;
        public string Fx;
        public string Projectile;
        public AttackType Damage = AttackType.Weapon;
        public float Power = 1.5f;       // multiplier of the caster's damage at tier 1
        public float Radius = 2f;        // tiles at tier 1
        public float Cooldown = 7f;      // world seconds at tier 1
        public string Status;            // applied to targets (or self for buffs)
        public float StatusTime = 3f;
        public bool HolyBane;            // triple damage against undead and demons

        public string NameAt(int pTier) { return Names[Mathf.Clamp(pTier, 0, Names.Length - 1)]; }
    }

    /// <summary>
    /// Active combat skills with custom animations.
    ///  * Effects: GameResources/MedievalFantasy/FX/* registered as basic-prefab EffectAssets ("fx_mfe_*").
    ///  * Projectiles: clones of vanilla projectiles with our animated frames ("proj_mfe_*") that end in our effect.
    ///  * Triggers: an AttackAction on every adventurer class trait and magic school trait; when the unit attacks and
    ///    its skill is ready, the skill fires (cooldown per unit) and the normal attack still happens.
    ///  * Ultimates (v2.4.0): promoted heroes (level 31+, AdventurerLibrary.PromotionLevel) also carry their advanced
    ///    class's ultimate, on its own long cooldown. It fires when the hero is hurt, faces a strong foe, or now and then.
    /// </summary>
    public static class SkillSystem
    {
        private static readonly Dictionary<string, SkillDef> _classSkills = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<string, SkillDef> _schoolSkills = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<long, double> _ready = new Dictionary<long, double>();
        private static readonly Dictionary<string, SkillDef> _byProjectile = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<string, SkillDef> _ultimates = new Dictionary<string, SkillDef>();
        /// <summary>Skills learned with rank (v2.4.0): slot 2 at level <see cref="Skill2Level"/>, slot 3 at <see cref="Skill3Level"/>.</summary>
        private static readonly Dictionary<string, SkillDef> _skill2 = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<string, SkillDef> _skill3 = new Dictionary<string, SkillDef>();
        public const int Skill2Level = 11, Skill3Level = 21;
        private static readonly Dictionary<long, double> _ultReady = new Dictionary<long, double>();
        public static int Ultimates { get; private set; }
        public static int Casts { get; private set; }

        static SkillSystem()
        {
            C("warrior", SkillKind.Area, "fx_mfe_cleave", null, 1.4f, 2f, 7f, null, "Cleave", "Whirlwind", "Blade Storm",
                "Sweeps the blade around, striking every enemy nearby.");
            C("knight", SkillKind.Strike, "fx_mfe_shield", null, 1.6f, 1f, 8f, "stunned", "Shield Bash", "Guardian Strike", "Bulwark of Kings",
                "Slams the shield into the enemy, stunning it, and raises a protective ward.");
            C("archer", SkillKind.Volley, "fx_mfe_arrows", "proj_mfe_arrow", 0.9f, 2f, 7f, null, "Volley", "Arrow Storm", "Rain of Arrows",
                "Looses a hail of arrows that rains down around the target.");
            C("ranger", SkillKind.Bolt, "fx_mfe_nature", "proj_mfe_arrow", 2.2f, 1f, 8f, "slowness", "Piercing Shot", "Hunter's Mark", "Deadeye",
                "A precise shot that pierces armor and slows the prey.");
            C("mage", SkillKind.Bolt, null, null, 1.8f, 1.5f, 6f, null, "Bolt", "Blast", "Cataclysm",
                "Hurls a bolt of the caster's school of magic.");
            C("wizard", SkillKind.Meteor, "fx_mfe_meteor", "proj_mfe_meteor", 2.4f, 2.5f, 10f, "burning", "Arcane Meteor", "Meteor", "Meteor Storm",
                "Calls a burning meteor down from the sky.");
            C("healer", SkillKind.Heal, "fx_mfe_heal", null, 0.25f, 3f, 8f, null, "Healing Light", "Mending Circle", "Sanctuary",
                "Heals the healer and nearby allies with gentle light.");
            C("priest", SkillKind.Strike, "fx_mfe_holy", null, 1.8f, 1f, 8f, null, "Smite", "Holy Fire", "Divine Judgment",
                "Calls a pillar of holy light onto the enemy. Devastating against the undead.").HolyBane = true;
            C("paladin", SkillKind.Area, "fx_mfe_holy", null, 1.3f, 2f, 8f, null, "Holy Strike", "Consecration", "Avenging Light",
                "Holy light bursts from the paladin, burning foes and healing the paladin.").HolyBane = true;
            C("assassin", SkillKind.Blink, "fx_mfe_smoke", null, 2.5f, 1f, 9f, null, "Shadow Step", "Backstab", "Death Mark",
                "Vanishes in smoke and strikes from behind for a critical blow.");
            C("berserker", SkillKind.Buff, "fx_mfe_rage", null, 1.2f, 1.5f, 10f, "rage", "Blood Rage", "Frenzy", "Unstoppable",
                "Flies into a rage, healing wounds and striking harder.");
            C("bard", SkillKind.Area, "fx_mfe_arcane", null, 0.9f, 2.5f, 9f, "stunned", "Discord", "Dirge of Dread", "Thunder Chord",
                "Strikes a jarring chord: nearby enemies reel, stunned by the sound.");
            C("druid", SkillKind.Bolt, "fx_mfe_nature", "proj_mfe_nature", 1.6f, 1.5f, 6f, "slowness", "Thorn Dart", "Entangle", "Wrath of the Wild",
                "Casts the magic of the wild (the druid's spells are its Nature school).");

            // ---- ultimates of the advanced classes (one name for all tiers) --------------------------
            U("warrior", SkillKind.Area, "fx_mfe_cleave", null, 2.2f, 3f, 25f, "stunned", "Champion's Challenge",
                "A mighty sweeping blow that staggers every enemy around the champion.");
            U("knight", SkillKind.Rally, "fx_mfe_shield", null, 0.15f, 5f, 30f, "shield", "Rally the Line",
                "Every ally nearby is shielded and patched up for the fight.");
            U("archer", SkillKind.Volley, "fx_mfe_arrows", "proj_mfe_arrow", 1.3f, 3f, 22f, null, "Hail of Steel",
                "A storm of arrows blots out the sky over the enemy.");
            U("ranger", SkillKind.Bolt, "fx_mfe_nature", "proj_mfe_arrow", 2.6f, 2.5f, 22f, "slowness", "Hunter's Ambush",
                "Three piercing shots that pin the prey and slow everything around it.");
            U("mage", SkillKind.Area, "fx_mfe_arcane", null, 2.0f, 3.5f, 24f, "burning", "Elemental Nova",
                "Raw elemental power bursts out of the battlemage, scorching all foes close by.");
            U("wizard", SkillKind.Meteor, "fx_mfe_meteor", "proj_mfe_meteor", 2.6f, 3f, 28f, "burning", "Meteor Storm",
                "Calls down a rain of burning stars.");
            U("healer", SkillKind.Rally, "fx_mfe_heal", null, 0.4f, 6f, 30f, "shield", "Sanctuary",
                "A dome of light heals every ally nearby and shields them from harm.");
            U("priest", SkillKind.Strike, "fx_mfe_holy", null, 2.6f, 3f, 26f, "stunned", "Divine Judgment",
                "A column of holy fire falls on the enemy. The undead are scoured away.").HolyBane = true;
            U("paladin", SkillKind.Area, "fx_mfe_holy", null, 2.2f, 3.5f, 26f, null, "Avenging Wings",
                "Wings of light burst from the crusader, burning foes and mending wounds.").HolyBane = true;
            U("assassin", SkillKind.Execute, "fx_mfe_smoke", null, 3.0f, 1f, 24f, "cursed", "Death Mark",
                "Appears behind the target and strikes to kill: triple damage to a wounded foe.");
            U("berserker", SkillKind.Area, "fx_mfe_rage", null, 2.0f, 3f, 24f, null, "Rampage",
                "Spins into a frenzy of axes, raging and cutting down everything around.");
            U("bard", SkillKind.Rally, "fx_mfe_arcane", null, 0.2f, 6f, 30f, "rage", "Anthem of Heroes",
                "A song of old heroes: allies nearby heal and fight with fury (casters with power).");
            U("druid", SkillKind.Area, "fx_mfe_nature", null, 2.0f, 4f, 26f, "slowness", "Wrath of the Wild",
                "Roots and thorns burst from the ground, crushing and tangling every enemy nearby.");

            // ---- skills learned with rank: slot 2 at level 11 (Intermediate), slot 3 at level 21 (Advanced) --------
            K(2, "warrior", SkillKind.Buff, "fx_mfe_shield", null, 1f, 1f, 14f, "shield", "Shield Wall", "Raises the shield and shrugs off blows for a while.");
            K(3, "warrior", SkillKind.Blink, "fx_mfe_cleave", null, 2.2f, 1.5f, 12f, "stunned", "Leaping Strike", "Leaps onto the enemy and stuns it with the landing blow.");
            K(2, "knight", SkillKind.Area, "fx_mfe_shield", null, 0.8f, 2f, 12f, "stunned", "Taunt", "Bellows a challenge that staggers every enemy close by.");
            K(3, "knight", SkillKind.Blink, "fx_mfe_shield", null, 2.4f, 1f, 12f, "stunned", "Lance Charge", "Charges through the enemy line and strikes the target.");
            K(2, "archer", SkillKind.Bolt, "fx_mfe_arrows", "proj_mfe_arrow", 2.0f, 1f, 9f, "slowness", "Crippling Shot", "An arrow to the leg that slows the target.");
            K(3, "archer", SkillKind.Volley, "fx_mfe_fire", "proj_mfe_arrow", 1.1f, 2.5f, 12f, "burning", "Fire Arrows", "A rain of burning arrows that sets the ground alight.");
            K(2, "ranger", SkillKind.Area, "fx_mfe_nature", null, 0.7f, 2.5f, 11f, "slowness", "Snare Trap", "Springs hidden snares that tangle every enemy close by.");
            K(3, "ranger", SkillKind.Volley, "fx_mfe_nature", "proj_mfe_arrow", 1.2f, 2.5f, 12f, "slowness", "Thorn Volley", "A volley of thorn-tipped arrows that slows the whole pack.");
            K(2, "mage", SkillKind.Buff, "fx_mfe_arcane", null, 1f, 1f, 15f, "shield", "Mana Shield", "Wraps the mage in a shield of raw mana.");
            K(3, "mage", SkillKind.Area, "fx_mfe_fire", null, 1.8f, 3f, 12f, "burning", "Elemental Burst", "An explosion of the mage's element all around.");
            K(2, "wizard", SkillKind.Bolt, "fx_mfe_arcane", "proj_mfe_arcane", 1.6f, 1.5f, 8f, "spell_silence", "Arcane Missiles", "A burst of missiles that silences enemy casters.");
            K(3, "wizard", SkillKind.Area, "fx_mfe_frost", null, 1.2f, 3.5f, 16f, "frozen", "Time Stop", "Freezes every enemy around the wizard in place.");
            K(2, "healer", SkillKind.Rally, "fx_mfe_heal", null, 0.2f, 4f, 14f, "shield", "Purify", "Mends the wounds of nearby allies and wards them.");
            K(3, "healer", SkillKind.Heal, "fx_mfe_heal", null, 0.45f, 5f, 12f, null, "Lifebloom", "A great wave of healing for every ally close by.");
            K(2, "priest", SkillKind.Rally, "fx_mfe_holy", null, 0.1f, 5f, 14f, "spell_boost", "Blessing", "Blesses nearby allies: their spells grow stronger.");
            K(3, "priest", SkillKind.Area, "fx_mfe_holy", null, 1.8f, 3f, 12f, null, "Holy Nova", "A burst of holy light that scorches the unholy.").HolyBane = true;
            K(2, "paladin", SkillKind.Heal, "fx_mfe_holy", null, 0.3f, 3f, 14f, null, "Lay on Hands", "Heals the paladin and allies with a touch of light.");
            K(3, "paladin", SkillKind.Buff, "fx_mfe_shield", null, 1f, 1f, 18f, "shield", "Divine Shield", "A shield of light that blocks almost any blow.");
            K(2, "assassin", SkillKind.Strike, "fx_mfe_dark", null, 1.8f, 1f, 9f, "cursed", "Poisoned Blade", "A strike with a poisoned blade that curses the target.");
            K(3, "assassin", SkillKind.Area, "fx_mfe_smoke", null, 1.0f, 2.5f, 14f, "stunned", "Smoke Bomb", "A cloud of smoke that leaves every enemy close by reeling.");
            K(2, "berserker", SkillKind.Area, "fx_mfe_rage", null, 1.4f, 2f, 10f, "stunned", "Ground Slam", "Smashes the ground, knocking down enemies around.");
            K(3, "berserker", SkillKind.Execute, "fx_mfe_rage", null, 2.8f, 1f, 14f, null, "Decapitate", "A brutal blow that finishes off a wounded foe.");
            K(2, "bard", SkillKind.Rally, "fx_mfe_arcane", null, 0.1f, 5f, 14f, "rage", "Song of Courage", "A war song that fills nearby allies with battle fury.");
            K(3, "bard", SkillKind.Area, "fx_mfe_arcane", null, 0.6f, 3.5f, 14f, "slowness", "Lullaby", "A drowsy tune that slows every enemy close by.");
            K(2, "druid", SkillKind.Buff, "fx_mfe_nature", null, 1f, 1f, 15f, "shield", "Barkskin", "The druid's skin hardens like bark.");
            K(3, "druid", SkillKind.Area, "fx_mfe_nature", null, 1.6f, 3f, 12f, "slowness", "Thorn Burst", "Thorns burst from the ground all around the druid.");

            S(MagicLibrary.Fire, "fx_mfe_fire", "proj_mfe_fire", AttackType.Fire, "burning", "Firebolt", "Fireball", "Inferno");
            S(MagicLibrary.Ice, "fx_mfe_frost", "proj_mfe_frost", AttackType.Other, "frozen", "Frost Shard", "Ice Lance", "Blizzard");
            S(MagicLibrary.Lightning, "fx_mfe_lightning", "proj_mfe_lightning", AttackType.Other, "stunned", "Spark", "Lightning Bolt", "Thunderstorm");
            S(MagicLibrary.Holy, "fx_mfe_holy", "proj_mfe_holy", AttackType.Divine, null, "Holy Light", "Radiance", "Divine Wrath").HolyBane = true;
            S(MagicLibrary.Dark, "fx_mfe_dark", "proj_mfe_dark", AttackType.Other, "cursed", "Shadow Bolt", "Soul Drain", "Void Vortex");
            S(MagicLibrary.Nature, "fx_mfe_nature", "proj_mfe_nature", AttackType.Other, "slowness", "Thorn Dart", "Entangle", "Wrath of the Wild");
            S(MagicLibrary.Arcane, "fx_mfe_arcane", "proj_mfe_arcane", AttackType.Other, "spell_silence", "Arcane Missile", "Arcane Barrage", "Arcane Nova");
        }

        private static SkillDef C(string pClass, SkillKind pKind, string pFx, string pProjectile, float pPower, float pRadius, float pCooldown, string pStatus,
            string pN1, string pN2, string pN3, string pDesc)
        {
            SkillDef def = new SkillDef
            {
                Id = "class_" + pClass, Kind = pKind, Fx = pFx, Projectile = pProjectile, Power = pPower, Radius = pRadius, Cooldown = pCooldown,
                Status = pStatus, Names = new[] { pN1, pN2, pN3 }, Description = pDesc
            };
            _classSkills[pClass] = def;
            return def;
        }

        private static SkillDef U(string pClass, SkillKind pKind, string pFx, string pProjectile, float pPower, float pRadius, float pCooldown, string pStatus,
            string pName, string pDesc)
        {
            SkillDef def = new SkillDef
            {
                Id = "ult_" + pClass, Kind = pKind, Fx = pFx, Projectile = pProjectile, Power = pPower, Radius = pRadius, Cooldown = pCooldown,
                Status = pStatus, Names = new[] { pName, pName, pName }, Description = pDesc
            };
            _ultimates[pClass] = def;
            return def;
        }

        private static SkillDef K(int pSlot, string pClass, SkillKind pKind, string pFx, string pProjectile, float pPower, float pRadius,
            float pCooldown, string pStatus, string pName, string pDesc)
        {
            SkillDef def = new SkillDef
            {
                Id = "skill" + pSlot + "_" + pClass, Kind = pKind, Fx = pFx, Projectile = pProjectile, Power = pPower, Radius = pRadius,
                Cooldown = pCooldown, Status = pStatus, Names = new[] { pName, pName, pName }, Description = pDesc
            };
            (pSlot == 2 ? _skill2 : _skill3)[pClass] = def;
            return def;
        }

        /// <summary>The skill a class learns at level 11 (slot 2) or 21 (slot 3); null if none.</summary>
        public static SkillDef RankSkill(string pClass, int pSlot)
        {
            SkillDef def;
            return pClass != null && (pSlot == 2 ? _skill2 : _skill3).TryGetValue(pClass, out def) ? def : null;
        }

        /// <summary>The class's active skill (null for unknown classes).</summary>
        public static SkillDef ClassSkill(string pClass)
        {
            SkillDef def;
            return pClass != null && _classSkills.TryGetValue(pClass, out def) ? def : null;
        }

        /// <summary>The advanced class's ultimate (null for unknown classes).</summary>
        public static SkillDef Ultimate(string pClass)
        {
            SkillDef def;
            return pClass != null && _ultimates.TryGetValue(pClass, out def) ? def : null;
        }

        private static SkillDef S(string pSchool, string pFx, string pProjectile, AttackType pType, string pStatus, string pN1, string pN2, string pN3)
        {
            SkillDef def = new SkillDef
            {
                Id = "school_" + pSchool, Kind = SkillKind.Bolt, Fx = pFx, Projectile = pProjectile, Damage = pType, Status = pStatus,
                Power = 1.6f, Radius = 1.5f, Cooldown = 6f, Names = new[] { pN1, pN2, pN3 }, Description = "A spell of " + pSchool + " magic."
            };
            _schoolSkills[pSchool] = def;
            return def;
        }

        public static IEnumerable<SkillDef> ClassSkills { get { return _classSkills.Values; } }
        public static IEnumerable<SkillDef> SchoolSkills { get { return _schoolSkills.Values; } }

        // ---- registration --------------------------------------------------------------------------
        public static void Register()
        {
            int fx = 0, proj = 0;
            foreach (string id in new[] { "fx_mfe_fire", "fx_mfe_frost", "fx_mfe_lightning", "fx_mfe_holy", "fx_mfe_dark", "fx_mfe_nature", "fx_mfe_arcane",
                         "fx_mfe_meteor", "fx_mfe_cleave", "fx_mfe_whirlwind", "fx_mfe_shield", "fx_mfe_heal", "fx_mfe_smoke", "fx_mfe_rage", "fx_mfe_arrows" })
            {
                if (AssetManager.effects_library.get(id) != null) continue;
                AssetManager.effects_library.add(new EffectAsset
                {
                    id = id, sprite_path = "MedievalFantasy/FX/" + id, sorting_layer_id = "EffectsTop", use_basic_prefab = true,
                    draw_light_area = id != "fx_mfe_smoke" && id != "fx_mfe_cleave" && id != "fx_mfe_whirlwind", draw_light_size = 0.35f,
                    time_between_frames = 0.07f, limit = 80
                });
                fx++;
            }
            // anime-style class signatures and magic circles (Tools/art/fx_anime.py): bigger, brighter, a touch faster
            foreach (string id in AnimeEffectIds())
            {
                if (AssetManager.effects_library.get(id) != null) continue;
                AssetManager.effects_library.add(new EffectAsset
                {
                    id = id, sprite_path = "MedievalFantasy/FX/" + id, sorting_layer_id = "EffectsTop", use_basic_prefab = true,
                    draw_light_area = true, draw_light_size = 0.6f, time_between_frames = 0.06f, limit = 40
                });
                fx++;
            }
            proj += Projectile("proj_mfe_fire", "red_orb", "fx_mfe_fire");
            proj += Projectile("proj_mfe_frost", "freeze_orb", "fx_mfe_frost");
            proj += Projectile("proj_mfe_lightning", "red_orb", "fx_mfe_lightning");
            proj += Projectile("proj_mfe_holy", "red_orb", "fx_mfe_holy");
            proj += Projectile("proj_mfe_dark", "red_orb", "fx_mfe_dark");
            proj += Projectile("proj_mfe_nature", "red_orb", "fx_mfe_nature");
            proj += Projectile("proj_mfe_arcane", "red_orb", "fx_mfe_arcane");
            proj += Projectile("proj_mfe_arrow", "arrow", null);
            proj += Projectile("proj_mfe_meteor", "red_orb", "fx_mfe_meteor");
            foreach (SkillDef s in _schoolSkills.Values) if (s.Projectile != null) _byProjectile[s.Projectile] = s;

            // Attach the skill trigger to every class and school trait.
            int hooked = 0;
            foreach (AdventurerClass cls in AdventurerLibrary.Classes) hooked += Hook(cls.TraitId, ClassAttack);
            foreach (MagicSchool school in MagicLibrary.Schools)
                for (int t = 0; t < 3; t++) hooked += Hook(MagicLibrary.TraitId(school.Id, t), SchoolAttack);
            foreach (SkillDef s in _classSkills.Values)
                for (int t = 0; t < 3; t++) Locale.Add("mfe_skill_" + s.Id + "_" + t, s.NameAt(t));
            foreach (Dictionary<string, SkillDef> table in new[] { _skill2, _skill3 })
                foreach (SkillDef s in table.Values)
                    for (int t = 0; t < 3; t++) Locale.Add("mfe_skill_" + s.Id + "_" + t, s.NameAt(t));
            foreach (SkillDef s in _ultimates.Values) Locale.Add("mfe_skill_" + s.Id, s.NameAt(0));
            MfeLog.Info("skills: " + fx + " effects, " + proj + " projectiles, " + hooked + " traits with skills");
        }

        private static int Projectile(string pId, string pBase, string pEndFx)
        {
            if (AssetManager.projectiles.get(pId) != null) return 0;
            ProjectileAsset template = AssetManager.projectiles.get(pBase);
            if (template == null) return 0;
            ProjectileAsset p = AssetManager.projectiles.clone(pId, pBase);
            Sprite[] frames = null;
            try { frames = SpriteTextureLoader.getSpriteList("MedievalFantasy/Projectiles/" + pId, true); }
            catch (Exception e) { MfeLog.Warn("projectile art " + pId + ": " + e.Message); }
            if (frames != null && frames.Length > 0)
            {
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                p.frames = frames;
                p.animated = frames.Length > 1;
                p.animation_speed = 0.08f;
            }
            else p.frames = template.frames;
            p.texture_shadow = template.texture_shadow;
            p.terraform_option = string.Empty; // the game skips terraforming only for "" (null throws on impact)
            p.end_effect = pEndFx;
            p.end_effect_scale = 0.12f;
            p.impact_actions = OnImpact;
            p.world_actions = null;
            p.look_at_target = true;
            return 1;
        }

        private static int Hook(string pTraitId, AttackAction pAction)
        {
            ActorTrait trait = AssetManager.traits.get(pTraitId);
            if (trait == null) return 0;
            trait.action_attack_target = trait.action_attack_target == null ? pAction : (AttackAction)Delegate.Combine(trait.action_attack_target, pAction);
            return 1;
        }

        // ---- triggers --------------------------------------------------------------------------------
        private static int ClassTier(Actor pActor)
        {
            int rank = AdventurerLibrary.RankIndex(AdventurerSystem.Level(pActor));
            return rank >= 4 ? 2 : (rank >= 2 ? 1 : 0);
        }

        /// <summary>Each skill slot keeps its own cooldown (1-3 class skills, 4 = the spell school), so heroes chain them.</summary>
        private static bool Ready(Actor pActor, SkillDef pSkill, int pTier, int pSlot = 1)
        {
            double now = Mfe.Now;
            double next;
            long key = pActor.data.id * 8 + pSlot;
            if (_ready.TryGetValue(key, out next) && now < next) return false;
            float cooldown = pSkill.Cooldown * (1f - 0.2f * pTier);
            if (_ready.Count > 8000) Prune(now);
            _ready[key] = now + cooldown;
            return true;
        }

        /// <summary>Ultimates keep their own cooldown, so they never delay the class skill.</summary>
        private static bool UltimateReady(Actor pActor, SkillDef pSkill)
        {
            double now = Mfe.Now;
            double next;
            if (_ultReady.TryGetValue(pActor.data.id, out next) && now < next) return false;
            if (_ultReady.Count > 2000)
            {
                List<long> done = new List<long>();
                foreach (KeyValuePair<long, double> kv in _ultReady) if (kv.Value <= now) done.Add(kv.Key);
                foreach (long id in done) _ultReady.Remove(id);
            }
            _ultReady[pActor.data.id] = now + pSkill.Cooldown;
            return true;
        }

        /// <summary>Save the ultimate for when it matters: the hero is hurt, the foe is dangerous, or now and then.</summary>
        private static bool WantsUltimate(Actor pCaster, BaseSimObject pTarget)
        {
            int max = pCaster.getMaxHealth();
            if (max > 0 && pCaster.getHealth() < max * 0.6f) return true;
            if (pTarget != null && pTarget.isActor() && Mfe.IsAlive(pTarget.a))
            {
                Actor t = pTarget.a;
                if (t.data.hasFlag(DungeonSystem.FlagBoss) || t.getMaxHealth() >= max * 0.8f) return true;
            }
            return Mfe.Chance(0.25f);
        }

        /// <summary>Forget finished cooldowns (dead or idle casters) so the table never grows without bound.</summary>
        private static void Prune(double pNow)
        {
            List<long> done = new List<long>();
            foreach (KeyValuePair<long, double> kv in _ready) if (kv.Value <= pNow) done.Add(kv.Key);
            foreach (long id in done) _ready.Remove(id);
        }

        private static bool ClassAttack(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (!Main.ContentReady || pSelf == null || !pSelf.isActor()) return false;
            Actor caster = pSelf.a;
            if (!AdventurerSystem.IsAdventurer(caster)) return false;
            string cls;
            caster.data.get(AdventurerSystem.KeyClass, out cls, null);
            if (cls == null) return false;
            SkillDef ult;
            if (_ultimates.TryGetValue(cls, out ult) && AdventurerLibrary.IsPromoted(caster) && WantsUltimate(caster, pTarget) && UltimateReady(caster, ult))
            {
                Ultimates++;
                Cast(caster, pTarget, ult, 2);
                return true;
            }
            int tier = ClassTier(caster);
            int level = AdventurerSystem.Level(caster);
            // the skills learned with rank first (their cooldowns are longer), then the class skill
            SkillDef s3, s2, skill;
            if (level >= Skill3Level && _skill3.TryGetValue(cls, out s3) && Ready(caster, s3, tier, 3)) { Cast(caster, pTarget, s3, tier); return true; }
            if (level >= Skill2Level && _skill2.TryGetValue(cls, out s2) && Ready(caster, s2, tier, 2)) { Cast(caster, pTarget, s2, tier); return true; }
            if (!_classSkills.TryGetValue(cls, out skill)) return false;
            if (cls == "mage" || cls == "druid") return false; // their first skill is their school spell
            if (!Ready(caster, skill, tier, 1)) return false;
            Cast(caster, pTarget, skill, tier);
            return true;
        }

        private static bool SchoolAttack(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (!Main.ContentReady || !MfeConfig.Magic || pSelf == null || !pSelf.isActor()) return false;
            Actor caster = pSelf.a;
            string school;
            caster.data.get(MagicSystem.KeySchool, out school, null);
            SkillDef skill;
            if (school == null || !_schoolSkills.TryGetValue(school, out skill)) return false;
            int tier;
            caster.data.get(MagicSystem.KeyTier, out tier, 0);
            if (!Ready(caster, skill, tier, 4)) return false;
            Cast(caster, pTarget, skill, tier);
            return true;
        }

        // ---- knight order skills (v2.4.0) ---------------------------------------------------------------------
        /// <summary>Every sworn knight of an order has the order's skill (slot 5); the Grand Master also has the order's
        /// ultimate (slot 6). Each plays its own big animation over an element circle.</summary>
        private static readonly Dictionary<string, SkillDef> _orderSkills = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<string, SkillDef> _orderUlts = new Dictionary<string, SkillDef>();
        private static readonly Dictionary<string, string[]> _orderAnime = new Dictionary<string, string[]>();

        private static SkillDef O(bool pUlt, string pOrder, SkillKind pKind, string pFx, float pPower, float pRadius, float pCooldown,
            string pStatus, string pName, string pDesc, string pAnime, string pElement)
        {
            SkillDef def = new SkillDef
            {
                Id = (pUlt ? "ordergm_" : "order_") + pOrder, Kind = pKind, Fx = pFx, Power = pPower, Radius = pRadius,
                Cooldown = pCooldown, Status = pStatus, Names = new[] { pName, pName, pName }, Description = pDesc
            };
            (pUlt ? _orderUlts : _orderSkills)[pOrder] = def;
            _orderAnime[def.Id] = new[] { pAnime, pElement };
            return def;
        }

        private static void OrderSkills()
        {
            if (_orderSkills.Count > 0) return;
            O(false, "radiant", SkillKind.Area, "fx_mfe_fire", 2.2f, 3f, 10f, "burning", "Dragon's Breath",
                "The knight's dragon helm roars: a cone of dragonfire bursts out and burns every foe near.",
                "fx_anime_eruption", "fire");
            O(true, "radiant", SkillKind.Area, "fx_mfe_fire", 3.4f, 4.5f, 24f, "burning", "Wings of the Wyrm",
                "The Dragon Lord spreads wings of fire and falls on the foe like a dragon: a great firestorm that burns everything around.",
                "fx_anime_wings", "fire");
            O(false, "wyrmbane", SkillKind.Strike, "fx_mfe_cleave", 3.0f, 1.5f, 9f, "poisoned", "Silvered Bane",
                "A quick cut with a silvered blade oiled with bane: it bites deep and poisons the quarry.",
                "fx_anime_bladestorm", "steel");
            O(true, "wyrmbane", SkillKind.Blink, "fx_mfe_cleave", 4.2f, 2f, 22f, "stunned", "The Hunter's Mark",
                "The Grand Master reads the beast's weakness, closes in a blur and strikes the killing blow.",
                "fx_anime_starfall", "steel");
            O(false, "silver_wolf", SkillKind.Blink, "fx_mfe_frost", 2.3f, 1.5f, 9f, "slowness", "Hound's Lunge",
                "Lunges on the quarry like a spectral hound out of the storm, tearing it and chilling it to the bone.",
                "fx_anime_huntmark", "frost");
            O(true, "silver_wolf", SkillKind.Area, "fx_mfe_frost", 2.4f, 4f, 22f, "frozen", "Ride of the Storm",
                "The Huntsman sounds the great horn: a storm of spectral riders sweeps round them, battering every foe and freezing it where it stands.",
                "fx_anime_wings", "frost");
            O(false, "black_rose", SkillKind.Strike, "fx_mfe_shield", 2.6f, 1.5f, 9f, "stunned", "Iron Fist",
                "A gauntleted blow to the head that drops the foe, stunned.",
                "fx_anime_berserk", "blood");
            O(true, "black_rose", SkillKind.Rally, "fx_mfe_rage", 0.25f, 6f, 26f, "rage", "The Crown's Wrath",
                "The Grand Master raises the iron fist: every ally near is patched up and fights in a fury.",
                "fx_anime_aegis", "steel");
            O(false, "deep_anvil", SkillKind.Strike, "fx_mfe_shield", 2.8f, 1.5f, 9f, "stunned", "Rune Hammer",
                "A runed hammer comes down like a rockfall: the blow flashes with the rune's light and leaves the foe stunned.",
                "fx_anime_aegis", "steel");
            O(true, "deep_anvil", SkillKind.Area, "fx_mfe_shield", 3.0f, 4f, 24f, "stunned", "The Mountain's Wrath",
                "The Anvil-Lord strikes the ground: the earth heaves in a ring of stone that batters every foe near and knocks them senseless.",
                "fx_anime_eruption", "fire");
            O(false, "blood_tusk", SkillKind.Strike, "fx_mfe_rage", 2.7f, 1.5f, 8f, "poisoned", "Tusk Gore",
                "A brutal goring cut with a jagged, filth-crusted blade: the wound festers and poisons the foe.",
                "fx_anime_berserk", "blood");
            O(true, "blood_tusk", SkillKind.Rally, "fx_mfe_rage", 0.25f, 6f, 24f, "rage", "Howl of the Red Tusk",
                "The Warchief lets out a terrible howl: every orc near is patched up and throws itself into a blood frenzy.",
                "fx_anime_berserk", "blood");
            O(false, "blood_knight", SkillKind.Strike, "fx_mfe_dark", 2.6f, 1.5f, 9f, "slowness", "Crimson Bite",
                "The vampire knight bites deep: the foe's blood flows into the knight, leaving it weak and slow.",
                "fx_anime_shadowx", "blood");
            O(true, "blood_knight", SkillKind.Area, "fx_mfe_dark", 3.0f, 4.5f, 24f, "slowness", "Blood Moon",
                "The Blood Lord raises a crimson moon: every foe around bleeds into a storm of blood that heals the master.",
                "fx_anime_judgment", "blood");
            foreach (SkillDef d in _orderSkills.Values) Locale.Add("mfe_skill_" + d.Id, d.NameAt(0));
            foreach (SkillDef d in _orderUlts.Values) Locale.Add("mfe_skill_" + d.Id, d.NameAt(0));
        }

        public static SkillDef OrderSkill(string pOrder, bool pUltimate)
        {
            OrderSkills();
            SkillDef def;
            return pOrder != null && (pUltimate ? _orderUlts : _orderSkills).TryGetValue(pOrder, out def) ? def : null;
        }

        /// <summary>Fires the order's skill (or the Grand Master's ultimate) when it is ready. True if one fired.</summary>
        public static bool TryOrderSkill(Actor pKnight, BaseSimObject pTarget, string pOrder, bool pGrandMaster)
        {
            if (!Main.ContentReady || !Mfe.IsAlive(pKnight)) return false;
            if (pGrandMaster)
            {
                SkillDef ult = OrderSkill(pOrder, true);
                if (ult != null && WantsUltimate(pKnight, pTarget) && Ready(pKnight, ult, 0, 6)) { Ultimates++; Cast(pKnight, pTarget, ult, 2); return true; }
            }
            SkillDef skill = OrderSkill(pOrder, false);
            if (skill == null || !Ready(pKnight, skill, 0, 5)) return false;
            Cast(pKnight, pTarget, skill, pGrandMaster ? 2 : 1);
            return true;
        }

        // ---- anime-style animations (v2.4.0) -----------------------------------------------------------------
        /// <summary>Each class's signature animation and the element of its magic circle.</summary>
        private static readonly Dictionary<string, string[]> _anime = new Dictionary<string, string[]>
        {
            { "warrior", new[] { "fx_anime_bladestorm", "steel" } }, { "knight", new[] { "fx_anime_aegis", "holy" } },
            { "archer", new[] { "fx_anime_starfall", "holy" } }, { "ranger", new[] { "fx_anime_huntmark", "nature" } },
            { "mage", new[] { "fx_anime_eruption", "fire" } }, { "wizard", new[] { "fx_anime_meteor", "arcane" } },
            { "healer", new[] { "fx_anime_bloom", "nature" } }, { "priest", new[] { "fx_anime_judgment", "holy" } },
            { "paladin", new[] { "fx_anime_wings", "holy" } }, { "assassin", new[] { "fx_anime_shadowx", "dark" } },
            { "berserker", new[] { "fx_anime_berserk", "blood" } }, { "bard", new[] { "fx_anime_resonance", "arcane" } },
            { "druid", new[] { "fx_anime_thornburst", "nature" } },
        };

        /// <summary>Magic-circle element of each spell school.</summary>
        private static readonly Dictionary<string, string> _schoolCircle = new Dictionary<string, string>
        {
            { MagicLibrary.Fire, "fire" }, { MagicLibrary.Ice, "frost" }, { MagicLibrary.Lightning, "storm" }, { MagicLibrary.Holy, "holy" },
            { MagicLibrary.Dark, "dark" }, { MagicLibrary.Nature, "nature" }, { MagicLibrary.Arcane, "arcane" },
        };

        private static IEnumerable<string> AnimeEffectIds()
        {
            foreach (string[] a in _anime.Values) yield return a[0];
            foreach (string e in new[] { "fire", "frost", "holy", "arcane", "nature", "dark", "blood", "steel", "storm" }) yield return "fx_anime_circle_" + e;
        }

        /// <summary>
        /// The anime moment of a cast: a magic circle opens under the caster in its element; the class's signature skill
        /// and its ultimate (and the school spells of mages and druids) also play the class's big animation, at the
        /// caster for self and area skills, at the target for strikes and shots. Ultimates are drawn bigger.
        /// </summary>
        private static void Anime(Actor pCaster, SkillDef pSkill, int pTier, Vector3 pFrom, Vector3 pTo)
        {
            string id = pSkill.Id ?? string.Empty;
            string[] own;
            if (_orderAnime.TryGetValue(id, out own))
            {
                bool big = id.StartsWith("ordergm_");
                Fx("fx_anime_circle_" + own[1], pFrom + new Vector3(0f, -0.4f, 0f), big ? 0.08f : 0.06f);
                bool selfCast = pSkill.Kind == SkillKind.Area || pSkill.Kind == SkillKind.Rally;
                Fx(own[0], selfCast ? pFrom : pTo, big ? 0.11f : 0.08f);
                return;
            }
            string cls;
            pCaster.data.get(AdventurerSystem.KeyClass, out cls, null);
            string[] look = null;
            if (cls != null) _anime.TryGetValue(cls, out look);
            bool ultimate = id.StartsWith("ult_");
            bool signature = id.StartsWith("class_") || ultimate;
            string element = look != null ? look[1] : null;
            if (id.StartsWith("school_"))
            {
                string school = id.Substring(7);
                _schoolCircle.TryGetValue(school, out element);
                signature = cls == "mage" || cls == "druid";        // casters' signature move is their spell
            }
            if (element != null) Fx("fx_anime_circle_" + element, pFrom + new Vector3(0f, -0.4f, 0f), ultimate ? 0.08f : 0.05f + 0.01f * pTier);
            if (!signature || look == null) return;
            bool self = pSkill.Kind == SkillKind.Area || pSkill.Kind == SkillKind.Buff || pSkill.Kind == SkillKind.Rally || pSkill.Kind == SkillKind.Heal;
            Fx(look[0], self ? pFrom : pTo, ultimate ? 0.11f : 0.06f + 0.015f * pTier);
        }

        // ---- casting ---------------------------------------------------------------------------------
        public static void Cast(Actor pCaster, BaseSimObject pTarget, SkillDef pSkill, int pTier)
        {
            if (!Mfe.IsAlive(pCaster)) return;
            Casts++;
            float scale = 0.1f + 0.03f * pTier;
            WorldTile targetTile = pTarget != null && pTarget.isAlive() ? pTarget.current_tile : pCaster.current_tile;
            Vector3 from = pCaster.current_position;
            Vector3 to = targetTile != null ? (Vector3)(Vector2)targetTile.pos : from;
            if (pTarget != null && pTarget.isAlive()) to = pTarget.current_position;
            try { Anime(pCaster, pSkill, pTier, from, to); }
            catch (Exception e) { MfeLog.Throttled("skill anime", e); }
            switch (pSkill.Kind)
            {
                case SkillKind.Bolt:
                    int bolts = 1 + (pTier >= 2 ? 2 : pTier);
                    for (int i = 0; i < bolts; i++) Launch(pCaster, pTarget, pSkill.Projectile ?? "proj_mfe_arcane", from, to + (Vector3)(UnityEngine.Random.insideUnitCircle * i));
                    if (pSkill.Projectile == null) Hit(pCaster, targetTile, pSkill, pTier, pTarget);
                    break;
                case SkillKind.Volley:
                    int arrows = 3 + pTier * 3;
                    for (int i = 0; i < arrows; i++) Launch(pCaster, null, pSkill.Projectile, from, to + (Vector3)(UnityEngine.Random.insideUnitCircle * (1.5f + pTier)));
                    Fx(pSkill.Fx, to, scale);
                    Hit(pCaster, targetTile, pSkill, pTier, null);
                    break;
                case SkillKind.Meteor:
                    int meteors = 1 + pTier;
                    for (int i = 0; i < meteors; i++)
                    {
                        Vector3 spot = to + (Vector3)(UnityEngine.Random.insideUnitCircle * (pTier * 2f));
                        Launch(pCaster, null, pSkill.Projectile, spot + new Vector3(-3f, 12f, 0f), spot);
                    }
                    break;
                case SkillKind.Area:
                    Fx(pTier >= 1 && pSkill.Fx == "fx_mfe_cleave" ? "fx_mfe_whirlwind" : pSkill.Fx, from, scale + 0.04f * pTier);
                    if (pSkill.Id == "ult_berserker")
                    {
                        Fx("fx_mfe_whirlwind", from, scale + 0.08f);
                        pCaster.addStatusEffect("rage", 8f, true);
                    }
                    Hit(pCaster, pCaster.current_tile, pSkill, pTier, null);
                    if (pSkill.HolyBane) pCaster.restoreHealth(Math.Max(5, pCaster.getMaxHealth() / (12 - pTier * 3)));
                    break;
                case SkillKind.Rally:
                    Fx(pSkill.Fx, from, scale + 0.06f);
                    Rally(pCaster, pSkill, pTier);
                    break;
                case SkillKind.Execute:
                    Fx(pSkill.Fx, from, scale);
                    if (targetTile != null && targetTile.Type != null && !targetTile.Type.liquid && targetTile.isSameIsland(pCaster.current_tile))
                    {
                        pCaster.spawnOn(targetTile, 0f);
                        Fx(pSkill.Fx, to, scale);
                    }
                    Hit(pCaster, targetTile, pSkill, pTier, pTarget);
                    break;
                case SkillKind.Strike:
                    Fx(pSkill.Fx, to, scale);
                    Hit(pCaster, targetTile, pSkill, pTier, pTarget);
                    if (pSkill.Id == "class_knight") pCaster.addStatusEffect("shield", 3f + 2f * pTier, true);
                    break;
                case SkillKind.Heal:
                    Fx(pSkill.Fx, from, scale);
                    Heal(pCaster, pSkill, pTier);
                    break;
                case SkillKind.Buff:
                    Fx(pSkill.Fx, from, scale);
                    pCaster.addStatusEffect(pSkill.Status, 4f + 2f * pTier, true);
                    pCaster.restoreHealth(Math.Max(5, pCaster.getMaxHealth() / (10 - pTier * 2)));
                    break;
                case SkillKind.Blink:
                    Fx(pSkill.Fx, from, scale);
                    if (targetTile != null && targetTile.Type != null && !targetTile.Type.liquid && targetTile.isSameIsland(pCaster.current_tile))
                    {
                        pCaster.spawnOn(targetTile, 0f);
                        Fx(pSkill.Fx, to, scale);
                    }
                    Hit(pCaster, targetTile, pSkill, pTier, pTarget);
                    break;
            }
        }

        private static void Launch(Actor pCaster, BaseSimObject pTarget, string pProjectile, Vector3 pFrom, Vector3 pTo)
        {
            if (pProjectile == null || AssetManager.projectiles.get(pProjectile) == null) return;
            try
            {
                global::Projectile p = World.world.projectiles.spawn(pCaster, pTarget, pProjectile, pFrom, pTo, 0f, 0.5f, null, null);
                if (p != null && pCaster.stats != null) p.setStats(pCaster.stats);
            }
            catch (Exception e) { MfeLog.Throttled("skill projectile", e); }
        }

        private static void Fx(string pId, Vector3 pPos, float pScale)
        {
            if (string.IsNullOrEmpty(pId)) return;
            try { EffectsLibrary.spawnAt(pId, pPos, pScale); }
            catch (Exception e) { MfeLog.Throttled("skill fx", e); }
        }

        /// <summary>Projectile impact: the skill's area damage and status at the landing tile.</summary>
        private static bool OnImpact(BaseSimObject pSelf, BaseSimObject pTarget, WorldTile pTile)
        {
            if (pSelf == null || !pSelf.isActor() || !Mfe.IsAlive(pSelf.a) || pTile == null) return false;
            Actor caster = pSelf.a;
            SkillDef skill = SkillOf(caster);
            if (skill == null) return false;
            int tier = TierOf(caster, skill);
            if (skill.Kind == SkillKind.Volley) return false; // volley damage is dealt once by the cast
            Hit(caster, pTile, skill, tier, pTarget);
            return true;
        }

        private static SkillDef SkillOf(Actor pCaster)
        {
            string school;
            pCaster.data.get(MagicSystem.KeySchool, out school, null);
            SkillDef s;
            if (school != null && _schoolSkills.TryGetValue(school, out s)) return s;
            string cls;
            pCaster.data.get(AdventurerSystem.KeyClass, out cls, null);
            return cls != null && _classSkills.TryGetValue(cls, out s) ? s : null;
        }

        private static int TierOf(Actor pCaster, SkillDef pSkill)
        {
            if (pSkill.Id.StartsWith("school_"))
            {
                int tier;
                pCaster.data.get(MagicSystem.KeyTier, out tier, 0);
                return tier;
            }
            return ClassTier(pCaster);
        }

        private static void Hit(Actor pCaster, WorldTile pTile, SkillDef pSkill, int pTier, BaseSimObject pMain)
        {
            if (pTile == null) return;
            float baseDamage = Math.Max(5f, pCaster.stats != null ? pCaster.stats["damage"] : 10f);
            float damage = baseDamage * pSkill.Power * (1f + 0.5f * pTier) + 2f + AdventurerSystem.Level(pCaster) * 0.6f;
            float radius = pSkill.Radius + pTier;
            foreach (Actor victim in Finder.getUnitsFromChunk(pTile, 1, radius, false))
            {
                if (!Mfe.IsAlive(victim) || victim == pCaster || !pCaster.areFoes(victim)) continue;
                float d = damage * (victim == pMain ? 1f : 0.6f);
                if (pSkill.HolyBane && IsUnholy(victim)) d *= 2.5f;
                if (pSkill.Kind == SkillKind.Execute && victim == pMain && victim.getHealth() < victim.getMaxHealth() * 0.4f) d *= 3f;
                victim.getHit(d, true, pSkill.Damage, pCaster, false, false, true);
                if (!string.IsNullOrEmpty(pSkill.Status) && pSkill.Kind != SkillKind.Buff && Mfe.Chance(0.5f + 0.2f * pTier))
                    victim.addStatusEffect(pSkill.Status, pSkill.StatusTime + pTier, true);
            }
        }

        private static void Heal(Actor pCaster, SkillDef pSkill, int pTier)
        {
            float radius = pSkill.Radius + pTier;
            int healed = 0;
            foreach (Actor ally in Finder.getUnitsFromChunk(pCaster.current_tile, 1, radius, false))
            {
                if (!Mfe.IsAlive(ally) || pCaster.areFoes(ally)) continue;
                ally.restoreHealth(Math.Max(5, (int)(ally.getMaxHealth() * (pSkill.Power + 0.15f * pTier))));
                if (pTier >= 2) ally.finishStatusEffect("burning");
                if (++healed >= 4 + pTier * 4) break;
            }
        }

        /// <summary>Rally ultimates: allies nearby heal (Power = share of max health) and gain the skill's status
        /// ("shield", or "rage" - casters get spell power instead of rage).</summary>
        private static void Rally(Actor pCaster, SkillDef pSkill, int pTier)
        {
            float radius = pSkill.Radius + pTier;
            int helped = 0;
            foreach (Actor ally in Finder.getUnitsFromChunk(pCaster.current_tile, 1, radius, false))
            {
                if (!Mfe.IsAlive(ally) || pCaster.areFoes(ally)) continue;
                ally.restoreHealth(Math.Max(5, (int)(ally.getMaxHealth() * pSkill.Power)));
                if (pSkill.Status == "rage")
                    ally.addStatusEffect(MagicSystem.IsCaster(ally) ? "spell_boost" : "rage", 6f + 2f * pTier, true);
                else if (!string.IsNullOrEmpty(pSkill.Status))
                    ally.addStatusEffect(pSkill.Status, 5f + 2f * pTier, true);
                if (++helped >= 12) break;
            }
        }

        public static bool IsUnholyUnit(Actor pActor) { return IsUnholy(pActor); }

        private static bool IsUnholy(Actor pActor)
        {
            string id = pActor.asset != null ? pActor.asset.id ?? string.Empty : string.Empty;
            return RaceLibrary.IsDarkKnight(pActor) || pActor.hasTrait("undead") || id.Contains("skeleton") || id.Contains("zombie") || id.Contains("ghost") || id.Contains("demon")
                   || id.Contains("lich") || id.Contains("ghoul") || id.Contains("wraith") || id.Contains("bone") || id.Contains("forgotten") || id.Contains("fiend") || id == "mfe_mob_imp";
        }
    }
}
