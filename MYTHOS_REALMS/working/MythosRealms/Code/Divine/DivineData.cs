using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivineGodMod
{
    public enum DivineAttackEffect
    {
        None, Lightning, Projectile, AreaBlast, Status, Multi, DragonBreath, DarkCorruption, PoisonMist, FearWave, MadnessPulse, BoneSpikes, SoulDrain, PlagueCloud, BlackFlame
    }

    public enum DivineSummonEffect
    {
        None, LightningStorm, Explosion, SpawnMinions, HealArea, SpawnTerrain, DragonRoar, PoisonMist
    }

    /// <summary>
    /// Pure data record for one deity. Trait stats are expressed with
    /// vanilla BaseStats ids: health, damage, multiplier_damage, armor, speed, scale, lifespan.
    /// </summary>
    public sealed class DeityDef
    {
        public string DeityId;
        public string DisplayName;
        public string Mythos;
        public string SpeciesId;
        public float Scale;
        public string Gender;
        public string Alignment;
        public string GodRank;
        public string KingdomId;
        public string AttackAnimationId;
        public string SummonAnimationId;
        public float AttackAnimationFps;
        public float SummonAnimationFps;
        public List<string> TraitIds;
        public string IconPath;
        public DivineAttackEffect AttackEffect;
        public DivineSummonEffect SummonEffect;
        public string StatusId;
        public string ProjectileId;
        public string MinionSpecies;
        public int MinionCount;
        public string VisualFormTrait;
        public bool VisualFormOnlyOnFallback;
        public float HealthBonus;
        public float DamageBonus;
        public float DamageMult;
        public float ArmorBonus;
        public float SpeedBonus;
        public float LifespanBonus;
        public string SpecialNote;
        public string RaceId = "race_god";
        public Color AffinityColor = Color.white;
        public Dictionary<string, float> Elements = new Dictionary<string, float>();
        public string DeathAnimationId;
        public string[] OverlayIds = new string[0];

        public string TraitId { get { return "divine_" + DeityId; } }
        public string PowerId { get { return "summon_" + DeityId; } }

        public DeityDef(string deityId, string displayName, string mythos, string speciesId, float scale, string gender,
            string alignment,
            string attackAnimationId, string summonAnimationId,
            DivineAttackEffect attackEffect, DivineSummonEffect summonEffect, string statusId, string projectileId,
            string minionSpecies, string visualFormTrait, bool visualFormOnlyOnFallback,
            float healthBonus, float damageBonus, float damageMult, float armorBonus, float speedBonus,
            float lifespanBonus, string specialNote, params string[] extraTraits)
        {
            DeityId = deityId;
            DisplayName = displayName;
            Mythos = mythos;
            SpeciesId = speciesId;
            Scale = scale;
            Gender = gender;
            Alignment = alignment;
            AttackAnimationId = attackAnimationId;
            SummonAnimationId = string.IsNullOrEmpty(summonAnimationId) ? deityId + "_summon" : summonAnimationId;
            AttackAnimationFps = 12f;
            SummonAnimationFps = 10f;
            AttackEffect = attackEffect;
            SummonEffect = summonEffect;
            StatusId = statusId;
            ProjectileId = string.IsNullOrEmpty(projectileId) ? "arrow" : projectileId;
            MinionSpecies = string.IsNullOrEmpty(minionSpecies) ? "skeleton" : minionSpecies;
            MinionCount = 4;
            VisualFormTrait = visualFormTrait;
            VisualFormOnlyOnFallback = visualFormOnlyOnFallback;
            HealthBonus = healthBonus;
            DamageBonus = damageBonus;
            DamageMult = damageMult;
            ArmorBonus = armorBonus;
            SpeedBonus = speedBonus;
            LifespanBonus = lifespanBonus;
            SpecialNote = specialNote;
            IconPath = "GameResources/icons/" + deityId + ".png";
            DeathAnimationId = deityId + "_death";

            TraitIds = new List<string>();
            TraitIds.Add("divine_" + deityId);
            if (extraTraits != null)
            {
                for (int i = 0; i < extraTraits.Length; i++)
                {
                    if (!string.IsNullOrEmpty(extraTraits[i]))
                    {
                        TraitIds.Add(extraTraits[i]);
                    }
                }
            }
        }
    }

    public static class DivineData
    {
        public const string CoreTraitId = "divine_core";
        public const string TiamatId = "tiamat_mesopotamian";
        public const string TiamatTraitId = "divine_" + TiamatId;
        public const string ZeusId = "zeus_olympian";
        public const string ZeusTraitId = "divine_" + ZeusId;

        public static readonly List<DeityDef> All = new List<DeityDef>
        {
            new DeityDef(
                "zeus_olympian", "Zeus", "Greek", "human", 1.0f, "male", "good", "zeus_father_of_gods_slash", "zeus_olympian_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                10000.0f, 150.0f, 4.0f, 30.0f, 4.0f, 8.0f,
                "Petir dan raja; setiap serangan memanggil kilat."),
            new DeityDef(
                "hades_olympian", "Hades", "Greek", "human", 1.0f, "male", "good", "hades_shadow_grasp", "hades_olympian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnMinions, "", "arrow",
                "skeleton", "", false,
                8000.0f, 110.0f, 2.8f, 35.0f, 3.0f, 7.0f,
                "Penguasa bawah dunia; meledakkan area dan memanggil tulang-belulang.", "immortal"),
            new DeityDef(
                "athena_olympian", "Athena", "Greek", "human", 1.0f, "female", "good", "athena_spear_thrust", "athena_olympian_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 90.0f, 2.4f, 30.0f, 3.0f, 7.0f,
                "Strategi dan kebijaksanaan; melempar tombak ilahi."),
            new DeityDef(
                "odin_asgard", "Odin", "Norse", "human", 1.0f, "male", "good", "odin_spear_throw", "odin_asgard_summon",
                DivineAttackEffect.Multi, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                10000.0f, 130.0f, 3.0f, 30.0f, 5.0f, 8.0f,
                "Bapak para dewa; petir dan proyektil menghantam musuh."),
            new DeityDef(
                "thor_asgard", "Thor", "Norse", "dwarf", 1.0f, "male", "good", "thor_hammer_smash", "thor_asgard_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                7000.0f, 120.0f, 2.9f, 22.0f, 3.0f, 7.0f,
                "Dewa petir; palu memanggil badai."),
            new DeityDef(
                "loki_asgard", "Loki", "Norse", "elf", 1.0f, "male", "evil", "loki_dagger_feint", "loki_asgard_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "fear", "arrow",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Tipu daya; menyebarkan fear dan ledakan tipuan."),
            new DeityDef(
                "ra_egyptian", "Ra", "Egyptian", "human", 1.0f, "male", "good", "ra_sun_burst", "ra_egyptian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                10000.0f, 145.0f, 3.2f, 30.0f, 4.0f, 8.0f,
                "Dewa matahari; cahaya membakar area."),
            new DeityDef(
                "anubis_egyptian", "Anubis", "Egyptian", "human", 1.0f, "male", "good", "anubis_scythe_sweep", "anubis_egyptian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "death_mark", "bone",
                "skeleton", "", false,
                5500.0f, 70.0f, 2.2f, 25.0f, 3.0f, 7.0f,
                "Penghakiman kematian; menandai dan memanggil undead.", "immortal"),
            new DeityDef(
                "isis_egyptian", "Isis", "Egyptian", "human", 1.0f, "female", "good", "isis_heal_light", "isis_egyptian_summon",
                DivineAttackEffect.None, DivineSummonEffect.HealArea, "", "green_orb",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Sihir penyembuhan; menembak dan memulihkan sekutu."),
            new DeityDef(
                "amaterasu_shinto", "Amaterasu", "Japanese", "human", 1.0f, "female", "good", "amaterasu_sun_flare", "amaterasu_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                6000.0f, 70.0f, 2.1f, 20.0f, 3.0f, 7.0f,
                "Dewi matahari; ledakan cahaya dan kehangatan."),
            new DeityDef(
                "susanoo_shinto", "Susanoo", "Japanese", "human", 1.0f, "male", "good", "susanoo_storm_slash", "susanoo_shinto_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Badai dan pembunuh ular; kilat memecah medan."),
            new DeityDef(
                "izanagi_shinto", "Izanagi", "Japanese", "human", 1.0f, "male", "good", "izanagi_creation_pulse", "izanagi_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnTerrain, "", "arrow",
                "", "", false,
                9000.0f, 60.0f, 2.0f, 25.0f, 2.0f, 7.0f,
                "Dewa penciptaan; gelombang penciptaan dan tanah baru."),
            new DeityDef(
                "pangu_chinese", "Pangu", "Chinese", "human", 3.0f, "male", "good", "pangu_axe_cleave", "pangu_chinese_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "rock",
                "", "divine_pangu_form", false,
                12000.0f, 130.0f, 3.0f, 35.0f, 2.0f, 8.0f,
                "Pencipta langit dan bumi; raksasa dengan gelombang kiamat."),
            new DeityDef(
                "nuwa_chinese", "Nuwa", "Chinese", "human", 1.0f, "female", "good", "nuwa_mend_light", "nuwa_chinese_summon",
                DivineAttackEffect.None, DivineSummonEffect.SpawnMinions, "", "green_orb",
                "human", "", false,
                5500.0f, 50.0f, 1.8f, 18.0f, 3.0f, 6.0f,
                "Pencipta manusia; pulsa penciptaan dan manusia baru."),
            new DeityDef(
                "jade_emperor_chinese", "Jade Emperor", "Chinese", "human", 1.0f, "male", "good", "jade_emperor_decree", "jade_emperor_chinese_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "suppression", "arrow",
                "", "", false,
                8000.0f, 80.0f, 2.2f, 25.0f, 3.0f, 7.0f,
                "Penguasa istana langit; menekan dan menghukum."),
            new DeityDef(
                "brahma_hindu", "Brahma", "Hindu", "human", 1.0f, "male", "good", "brahma_lotus_burst", "brahma_hindu_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnTerrain, "", "green_orb",
                "", "", false,
                6000.0f, 65.0f, 2.0f, 18.0f, 2.0f, 7.0f,
                "Penciptaan; meledakkan area dan menumbuhkan tanah."),
            new DeityDef(
                "shiva_hindu", "Shiva", "Hindu", "human", 1.0f, "male", "good", "shiva_destruction_dance", "shiva_hindu_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                9000.0f, 150.0f, 3.4f, 28.0f, 4.0f, 8.0f,
                "Kehancuran dan tarian; gelombang damage area."),
            new DeityDef(
                "vishnu_hindu", "Vishnu", "Hindu", "human", 1.0f, "male", "good", "vishnu_chakra_throw", "vishnu_hindu_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.HealArea, "", "red_orb",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Pemeliharaan; cakra berputar dan aura pemulihan.", "immortal"),
            new DeityDef(
                "azathoth_outer", "Azathoth", "Cthulhu/Lovecraft", "human", 2.0f, "male", "evil", "azathoth_madness_pulse", "azathoth_outer_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "madness", "madness_ball",
                "", "divine_azathoth_form", false,
                14000.0f, 120.0f, 3.0f, 30.0f, 1.0f, 8.0f,
                "Dewa buta dan bodoh; madness menyebar dari pusat kiamat.", "immortal"),
            new DeityDef(
                "nyarlathotep_outer", "Nyarlathotep", "Cthulhu/Lovecraft", "human", 1.0f, "male", "evil", "nyarlathotep_void_tendril", "nyarlathotep_outer_summon",
                DivineAttackEffect.Status, DivineSummonEffect.None, "madness", "madness_ball",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Kekacauan merayap; serangan mental dan teleportasi."),
            new DeityDef(
                "melkor_valar", "Melkor", "Middle-earth", "human", 1.0f, "male", "evil", "melkor_corruption_wave", "melkor_valar_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                13000.0f, 145.0f, 3.3f, 35.0f, 3.0f, 8.0f,
                "Valar yang jatuh; korosi dan kehancuran.", "immortal"),
            new DeityDef(
                "khorne_chaos", "Khorne", "Warhammer", "demon", 1.0f, "male", "evil", "khorne_blood_cleave", "khorne_chaos_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa darah; setiap pukulan meledak menjadi gelombang darah."),
            new DeityDef(
                "tzeentch_chaos", "Tzeentch", "Warhammer", "human", 1.0f, "male", "evil", "tzeentch_chaos_bolt", "tzeentch_chaos_summon",
                DivineAttackEffect.Multi, DivineSummonEffect.Explosion, "", "plasma_ball",
                "", "", false,
                5500.0f, 80.0f, 2.5f, 18.0f, 5.0f, 7.0f,
                "Penguasa jalan tipu; efek acak, proyektil, dan ledakan."),
            new DeityDef(
                "jupiter_roman", "Jupiter", "Roman", "human", 1.0f, "male", "good", "jupiter_thunder_spear", "jupiter_roman_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Raja para dewa; badai dan kilat tanpa henti."),
            new DeityDef(
                "perun_slavic", "Perun", "Slavic", "human", 1.0f, "male", "good", "perun_axe_lightning", "perun_slavic_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa petir dan perang; menghancurkan musuh dengan kilat."),
            new DeityDef(
                "quetzalcoatl_aztec", "Quetzalcoatl", "Aztec", "human", 1.0f, "male", "good", "quetzalcoatl_wind_slash", "quetzalcoatl_aztec_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.SpawnTerrain, "", "green_orb",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Ular berbulu; angin, proyektil, dan vegetasi."),
            new DeityDef(
                "tiamat_mesopotamian", "Tiamat", "Mesopotamian", "dragon", 2.5f, "female", "evil", "tiamat_dragon_breath", "tiamat_mesopotamian_summon",
                DivineAttackEffect.DragonBreath, DivineSummonEffect.DragonRoar, "", "fireball",
                "human", "divine_tiamat_dragon_form", true,
                10000.0f, 120.0f, 3.0f, 35.0f, 2.0f, 8.0f,
                "Ibu naga purba; nafas api, raungan, dan wujud yang berubah.", "immortal"),
            new DeityDef(
                "sun_wukong_chinese_fiction", "Sun Wukong", "Chinese Fiction", "human", 1.15f, "male", "good", "wukong_staff_spin", "sun_wukong_chinese_fiction_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "", "rock",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Kera sakti; tongkat ilahi dan ledakan awan."),
            new DeityDef(
                "sauron_middleearth", "Sauron", "Middle-earth", "human", 1.0f, "male", "evil", "sauron_mace_slam", "sauron_middleearth_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "fear", "fireball",
                "", "", false,
                13000.0f, 140.0f, 3.2f, 35.0f, 3.0f, 8.0f,
                "Penguasa Kegelapan; fear dan ledakan korupsi.", "immortal"),
            new DeityDef(
                "cthulhu_lovecraft", "Cthulhu", "Cthulhu/Lovecraft", "human", 2.0f, "male", "evil", "cthulhu_tentacle_slam", "cthulhu_lovecraft_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "madness", "madness_ball",
                "", "divine_cthulhu_form", false,
                14000.0f, 135.0f, 3.1f, 32.0f, 2.0f, 8.0f,
                "Pendeta Besar Purba; madness dan kiamat laut.", "immortal"),
            new DeityDef(
                "baron_samedi_vodou", "Baron Samedi", "Vodou", "human", 1.0f, "male", "good", "baron_samedi_bone_slash", "baron_samedi_vodou_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Penguasa kematian; membangkitkan dan memanggil yang mati.", "immortal"),
            new DeityDef(
                "darth_sidious_starwars", "Darth Sidious", "Star Wars", "human", 1.0f, "male", "evil", "sidious_force_lightning", "darth_sidious_starwars_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "plasma_ball",
                "", "", false,
                5000.0f, 85.0f, 2.5f, 15.0f, 5.0f, 6.0f,
                "Kaisar Sith; kilat gelap dan manipulasi mental."),
            new DeityDef(
                "emperor_mankind_warhammer40k", "Emperor of Mankind", "Warhammer 40k", "human", 1.0f, "male", "good", "emperor_golden_blade", "emperor_mankind_warhammer40k_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                12000.0f, 130.0f, 3.0f, 40.0f, 3.0f, 8.0f,
                "Kaisar umat manusia; gelombang keemasan dan perlindungan.", "immortal"),
            new DeityDef(
                "osiris_egyptian", "Osiris", "Egyptian", "human", 1.0f, "male", "good", "osiris_bandage_whip", "osiris_egyptian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa kebangkitan; undead dan pasukan tulang.", "immortal"),
            new DeityDef(
                "set_egyptian", "Set", "Egyptian", "human", 1.0f, "male", "evil", "set_sandstorm_slash", "set_egyptian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "rock",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewa badai gurun; ledakan pasir dan petir."),
            new DeityDef(
                "freya_norse", "Freya", "Norse", "elf", 1.0f, "female", "good", "freya_falcon_strike", "freya_norse_summon",
                DivineAttackEffect.Status, DivineSummonEffect.HealArea, "charm", "green_orb",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi cinta dan perang; charm dan pemulihan."),
            new DeityDef(
                "tyr_norse", "Tyr", "Norse", "human", 1.0f, "male", "good", "tyr_sword_cleave", "tyr_norse_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa keadilan; pedang ilahi menghantam target."),
            new DeityDef(
                "helios_greek", "Helios", "Greek", "human", 1.0f, "male", "good", "helios_sun_chariot", "helios_greek_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa matahari; ledakan surya."),
            new DeityDef(
                "artemis_greek", "Artemis", "Greek", "elf", 1.0f, "female", "good", "artemis_moon_arrow", "artemis_greek_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi perburuan; panah ilahi."),
            new DeityDef(
                "ares_greek", "Ares", "Greek", "human", 1.0f, "male", "good", "ares_spear_charge", "ares_greek_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa perang; gelombang pertempuran."),
            new DeityDef(
                "hermes_greek", "Hermes", "Greek", "human", 1.0f, "male", "good", "hermes_wind_dash", "hermes_greek_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewa pesan; proyektil angin."),
            new DeityDef(
                "hachiman_shinto", "Hachiman", "Japanese", "human", 1.0f, "male", "good", "hachiman_arrow_volley", "hachiman_shinto_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa perang dan panahan; panah ilahi."),
            new DeityDef(
                "inari_shinto", "Inari", "Japanese", "human", 1.0f, "female", "good", "inari_fox_fire", "inari_shinto_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "charm", "green_orb",
                "fox", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi rubah; charm dan rubah penjaga."),
            new DeityDef(
                "guan_yu_chinese_fiction", "Guan Yu", "Chinese Fiction", "human", 1.0f, "male", "good", "guanyu_glaive_sweep", "guan_yu_chinese_fiction_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Jenderal setia; pedang bulan menghantam."),
            new DeityDef(
                "nezha_chinese_fiction", "Nezha", "Chinese Fiction", "human", 1.0f, "male", "good", "nezha_fire_wheel", "nezha_chinese_fiction_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Pangeran api; ledakan api."),
            new DeityDef(
                "erlang_shen_chinese_fiction", "Erlang Shen", "Chinese Fiction", "human", 1.0f, "male", "good", "erlang_third_eye_beam", "erlang_shen_chinese_fiction_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "plasma_ball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa bermata tiga; sinar mata ketiga."),
            new DeityDef(
                "morrigan_celtic", "Morrigan", "Celtic", "human", 1.0f, "female", "good", "morrigan_crow_swarm", "morrigan_celtic_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "fear", "bone",
                "fox", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi gagak; fear dan burung gagak."),
            new DeityDef(
                "lugh_celtic", "Lugh", "Celtic", "human", 1.0f, "male", "good", "lugh_spear_throw", "lugh_celtic_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa tombak; tombak cahaya."),
            new DeityDef(
                "dagda_celtic", "Dagda", "Celtic", "human", 1.0f, "male", "good", "dagda_club_smash", "dagda_celtic_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "rock",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewa klub; gelombang kehancuran."),
            new DeityDef(
                "ahura_mazda_persian", "Ahura Mazda", "Persian", "human", 1.0f, "male", "good", "ahura_light_burst", "ahura_mazda_persian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                10000.0f, 135.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Dewa cahaya; ledakan terang."),
            new DeityDef(
                "angra_mainyu_persian", "Angra Mainyu", "Persian", "demon", 1.0f, "male", "evil", "angra_dark_flame", "angra_mainyu_persian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                12000.0f, 145.0f, 3.2f, 32.0f, 4.0f, 8.0f,
                "Dewa kegelapan; ledakan korupsi."),
            new DeityDef(
                "marduk_mesopotamian", "Marduk", "Mesopotamian", "human", 1.0f, "male", "good", "marduk_storm_bolt", "marduk_mesopotamian_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa badai; kilat dan badai."),
            new DeityDef(
                "ishtar_mesopotamian", "Ishtar", "Mesopotamian", "human", 1.0f, "female", "good", "ishtar_star_strike", "ishtar_mesopotamian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.None, "charm", "green_orb",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi cinta dan perang; charm dan serangan mental."),
            new DeityDef(
                "dazbog_slavic", "Dazbog", "Slavic", "human", 1.0f, "male", "good", "dazbog_sun_hammer", "dazbog_slavic_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa matahari; ledakan surya."),
            new DeityDef(
                "veles_slavic", "Veles", "Slavic", "human", 1.0f, "male", "good", "veles_serpent_bite", "veles_slavic_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewa bawah tanah; undead dan pasukan tulang.", "immortal"),
            new DeityDef(
                "typhon_greek", "Typhon", "Greek", "human", 2.0f, "male", "evil", "typhon_storm_blast", "typhon_greek_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "arrow",
                "", "divine_typhon_form", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Musuh terbesar Zeus; badai api dan racun.", "immortal"),
            new DeityDef(
                "kronos_greek", "Kronos", "Greek", "human", 1.0f, "male", "evil", "kronos_time_slash", "kronos_greek_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "arrow",
                "", "", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Titan waktu; tebasan waktu menghancurkan area.", "immortal"),
            new DeityDef(
                "surtr_norse", "Surtr", "Norse", "demon", 1.5f, "male", "evil", "surtr_fire_sword", "surtr_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Raksasa api yang membakar dunia."),
            new DeityDef(
                "apophis_egyptian", "Apophis", "Egyptian", "human", 2.0f, "male", "evil", "apophis_chaos_coil", "apophis_egyptian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "arrow",
                "", "divine_apophis_form", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Ular kekacauan yang menyerang Ra setiap malam.", "immortal"),
            new DeityDef(
                "ravana_hindu", "Ravana", "Hindu", "demon", 1.0f, "male", "evil", "ravana_ten_heads", "ravana_hindu_summon",
                DivineAttackEffect.Multi, DivineSummonEffect.SpawnMinions, "", "fireball",
                "demon", "", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Raja iblis sepuluh kepala; pasukan demon."),
            new DeityDef(
                "horus_lupercal_warhammer40k", "Horus Lupercal", "Warhammer 40k", "human", 1.0f, "male", "evil", "horus_warmaster_strike", "horus_lupercal_warhammer40k_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Warmaster yang berkhianat; kegelapan dan palu perang."),
            new DeityDef(
                "tezcatlipoca_aztec", "Tezcatlipoca", "Aztec", "human", 1.0f, "male", "evil", "tezcatlipoca_smoking_mirror", "tezcatlipoca_aztec_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "madness", "madness_ball",
                "", "", false,
                10000.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Cermin Berasap; kegilaan dan teror."),
            new DeityDef(
                "balor_celtic", "Balor", "Celtic", "human", 1.5f, "male", "evil", "balor_evil_eye", "balor_celtic_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "divine_balor_form", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Raksasa bermata jahat; tatapan membakar."),
            new DeityDef(
                "jormungandr_norse", "Jörmungandr", "Norse", "human", 2.0f, "male", "evil", "jormungandr_venom", "jormungandr_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "green_orb",
                "", "divine_jormungandr_form", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Ular dunia; racun dan badai.", "immortal"),
            new DeityDef(
                "yamata_no_orochi_shinto", "Yamata no Orochi", "Japanese", "human", 2.0f, "male", "evil", "orochi_eight_heads", "yamata_no_orochi_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "divine_orochi_form", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Ular delapan kepala; api hitam."),
            new DeityDef(
                "demon_bull_king_chinese_fiction", "Demon Bull King", "Chinese Fiction", "demon", 1.2f, "male", "evil", "bull_king_axe_smash", "demon_bull_king_chinese_fiction_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "rock",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Raja Banteng Iblis; kekuatan menghancurkan."),
            new DeityDef(
                "lu_bu_chinese_fiction", "Lü Bu", "Chinese Fiction", "human", 1.0f, "male", "evil", "lubu_halberd_sweep", "lu_bu_chinese_fiction_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "", "arrow",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Pendekar terkuat; halberd ilahi."),
            new DeityDef(
                "chernobog_slavic", "Chernobog", "Slavic", "demon", 1.0f, "male", "evil", "chernobog_black_curse", "chernobog_slavic_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "fireball",
                "", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Dewa hitam; kutukan dan kegelapan."),
            new DeityDef(
                "mictlantecuhtli_aztec", "Mictlantecuhtli", "Aztec", "human", 1.0f, "male", "good", "mictlan_bone_claw", "mictlantecuhtli_aztec_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnMinions, "", "bone",
                "skeleton", "", false,
                7000.0f, 95.0f, 2.6f, 25.0f, 4.0f, 7.0f,
                "Penguasa bawah dunia; tulang dan undead.", "immortal"),
            new DeityDef(
                "hel_norse", "Hel", "Norse", "human", 1.0f, "female", "good", "hel_death_touch", "hel_norse_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Ratu kematian; menyedot jiwa dan memanggil undead.", "immortal"),
            new DeityDef(
                "izanami_shinto", "Izanami", "Japanese", "human", 1.0f, "female", "evil", "izanami_curse_flame", "izanami_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi kematian; kutukan dan undead.", "immortal"),
            new DeityDef(
                "eris_greek", "Eris", "Greek", "elf", 1.0f, "female", "evil", "eris_discord_bolt", "eris_greek_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "fear", "madness_ball",
                "", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Dewi perselisihan; teror dan kekacauan."),
            new DeityDef(
                "gonggong_chinese", "Gonggong", "Chinese", "human", 1.5f, "male", "evil", "gonggong_flood_slam", "gonggong_chinese_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "", "green_orb",
                "", "divine_gonggong_form", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Iblis air; banjir dan palu air."),
            new DeityDef(
                "shuten_douji_shinto", "Shuten-douji", "Japanese", "demon", 1.2f, "male", "evil", "shuten_oni_fire", "shuten_douji_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnMinions, "", "fireball",
                "demon", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Raja oni; api oni dan demon."),
            new DeityDef(
                "ammit_egyptian", "Ammit", "Egyptian", "human", 1.0f, "female", "good", "ammit_soul_devour", "ammit_egyptian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "undead", "bone",
                "skeleton", "", false,
                4800.0f, 60.0f, 2.0f, 18.0f, 4.0f, 6.0f,
                "Pemakan jiwa; menyedot nyawa dan undead.", "immortal"),
            new DeityDef(
                "kali_hindu", "Kali", "Hindu", "human", 1.0f, "female", "evil", "kali_blood_scythe", "kali_hindu_summon",
                DivineAttackEffect.BoneSpikes, DivineSummonEffect.SpawnMinions, "fear", "bone",
                "skeleton", "", false,
                9000.0f, 120.0f, 2.8f, 28.0f, 5.0f, 8.0f,
                "Dewi waktu dan pembalasan; tulang, darah, dan ketakutan."),
            new DeityDef(
                "ahriman_persian", "Ahriman", "Persian", "human", 1.1f, "male", "evil", "ahriman_void_spear", "ahriman_persian_summon",
                DivineAttackEffect.DarkCorruption, DivineSummonEffect.Explosion, "corruption", "arrow",
                "", "", false,
                9500.0f, 125.0f, 3.0f, 30.0f, 4.0f, 8.0f,
                "Raja kegelapan Persia; korupsi dan kehancuran."),
            new DeityDef(
                "lilith_mesopotamian", "Lilith", "Mesopotamian", "human", 1.0f, "female", "evil", "lilith_night_caress", "lilith_mesopotamian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.SpawnMinions, "charm", "arrow",
                "skeleton", "", false,
                6500.0f, 85.0f, 2.4f, 22.0f, 6.0f, 7.0f,
                "Ratu malam; pesona, darah, dan bayangan."),
            new DeityDef(
                "pazuzu_mesopotamian", "Pazuzu", "Mesopotamian", "demon", 1.1f, "male", "evil", "pazuzu_plague_wind", "pazuzu_mesopotamian_summon",
                DivineAttackEffect.PlagueCloud, DivineSummonEffect.PoisonMist, "plague", "green_orb",
                "", "", false,
                7000.0f, 90.0f, 2.5f, 24.0f, 4.0f, 7.0f,
                "Raja angin wabah; racun dan penyakit."),
            new DeityDef(
                "nkai_african", "Nkai", "African", "human", 1.0f, "female", "evil", "nkai_storm_judgement", "nkai_african_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "fear", "arrow",
                "", "", false,
                8000.0f, 110.0f, 2.7f, 26.0f, 4.0f, 8.0f,
                "Dewa badai dan penghakiman; kilat membelah bumi."),
            new DeityDef(
                "morgoth_middleearth", "Morgoth", "Middle-earth", "human", 1.3f, "male", "evil", "morgoth_iron_crown", "morgoth_middleearth_summon",
                DivineAttackEffect.DarkCorruption, DivineSummonEffect.Explosion, "corruption", "fireball",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 4.0f, 9.0f,
                "Valar yang jatuh; korosi dan kehancuran dunia."),
            new DeityDef(
                "nurgle_chaos", "Nurgle", "Warhammer", "demon", 1.2f, "male", "evil", "nurgle_plague_gift", "nurgle_chaos_summon",
                DivineAttackEffect.PlagueCloud, DivineSummonEffect.SpawnMinions, "plague", "green_orb",
                "skeleton", "", false,
                10000.0f, 115.0f, 2.9f, 32.0f, 3.0f, 8.0f,
                "Dewa wabah; hadiah penyakit dan undead."),
            new DeityDef(
                "slaanesh_chaos", "Slaanesh", "Warhammer", "demon", 1.1f, "female", "evil", "slaanesh_bliss_whip", "slaanesh_chaos_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "charm", "madness_ball",
                "", "", false,
                8500.0f, 105.0f, 2.7f, 25.0f, 6.0f, 8.0f,
                "Pangeran kesenangan; pesona dan nyeri."),
            new DeityDef(
                "great_horned_rat_chaos", "The Great Horned Rat", "Warhammer", "rat", 1.3f, "male", "evil", "horned_rat_plague", "great_horned_rat_chaos_summon",
                DivineAttackEffect.PoisonMist, DivineSummonEffect.SpawnMinions, "poisoned", "green_orb",
                "rat", "", false,
                8000.0f, 100.0f, 2.6f, 24.0f, 5.0f, 7.0f,
                "Dewa tikus bertanduk; wabah dan gerombolan."),
            new DeityDef(
                "palpatine_starwars", "Palpatine", "Star Wars", "human", 1.0f, "male", "evil", "palpatine_force_lightning", "palpatine_starwars_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.Explosion, "fear", "arrow",
                "", "", false,
                7500.0f, 115.0f, 2.8f, 22.0f, 4.0f, 7.0f,
                "Kaisar Sith; kilat gelap dan manipulasi."),
        };

        private static readonly List<DeityDef> NewDeities = new List<DeityDef>
        {
            new DeityDef(
                "poseidon_olympian", "Poseidon", "Greek", "human", 1.20f, "male", "good", "poseidon_olympian_attack", "poseidon_olympian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "slow", "water_ball",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 5.0f, 9.0f,
                "Earthshaker, Lord of the Sea, pemilik Poseidon's Trident")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"water", 95f}, {"earth", 60f} },
                AffinityColor = new Color(0.000f, 0.470f, 0.750f),
                OverlayIds = new[] { "crown_silver", "halo_silver", "robe_blue_white", "weapon_trident" }
            },
            new DeityDef(
                "hera_olympian", "Hera", "Greek", "human", 1.10f, "female", "good", "hera_olympian_attack", "hera_olympian_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "charm", "light_orb",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 5.0f, 9.0f,
                "Queen of Olympus, Marriage Goddess")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"divine", 85f}, {"arcane", 60f} },
                AffinityColor = new Color(1.000f, 0.840f, 0.000f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_white_gold", "weapon_staff" }
            },
            new DeityDef(
                "demeter_olympian", "Demeter", "Greek", "human", 1.10f, "female", "good", "demeter_olympian_attack", "demeter_olympian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnTerrain, "slow", "green_orb",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 5.0f, 9.0f,
                "Harvest Mother, Bringer of Seasons")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"nature", 90f}, {"earth", 70f} },
                AffinityColor = new Color(0.400f, 0.750f, 0.250f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_green", "weapon_sickle" }
            },
            new DeityDef(
                "apollo_olympian", "Apollo", "Greek", "human", 1.15f, "male", "good", "apollo_olympian_attack", "apollo_olympian_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "burning", "fireball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "God of Sun, Music, Prophecy")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"fire", 85f}, {"light", 90f} },
                AffinityColor = new Color(1.000f, 0.650f, 0.150f),
                OverlayIds = new[] { "crown_gold", "robe_white_gold", "weapon_bow" }
            },
            new DeityDef(
                "aphrodite_olympian", "Aphrodite", "Greek", "human", 1.15f, "female", "good", "aphrodite_olympian_attack", "aphrodite_olympian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "charm", "light_orb",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "Goddess of Love and Beauty")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 70f}, {"divine", 90f} },
                AffinityColor = new Color(1.000f, 0.550f, 0.750f),
                OverlayIds = new[] { "crown_gold", "robe_pink", "weapon_staff" }
            },
            new DeityDef(
                "hephaestus_olympian", "Hephaestus", "Greek", "human", 1.15f, "male", "good", "hephaestus_olympian_attack", "hephaestus_olympian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "burning", "fireball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "Divine Blacksmith, Forge of Olympus")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"fire", 90f}, {"earth", 70f} },
                AffinityColor = new Color(0.900f, 0.350f, 0.100f),
                OverlayIds = new[] { "crown_bronze", "robe_brown", "weapon_hammer" }
            },
            new DeityDef(
                "dionysus_olympian", "Dionysus", "Greek", "human", 1.10f, "male", "good", "dionysus_olympian_attack", "dionysus_olympian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.Explosion, "madness", "madness_ball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "God of Wine and Madness")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"nature", 70f}, {"chaos", 80f} },
                AffinityColor = new Color(0.650f, 0.250f, 0.650f),
                OverlayIds = new[] { "crown_ivy", "robe_purple", "weapon_staff" }
            },
            new DeityDef(
                "hestia_olympian", "Hestia", "Greek", "human", 1.05f, "female", "good", "hestia_olympian_attack", "hestia_olympian_summon",
                DivineAttackEffect.None, DivineSummonEffect.HealArea, "burning", "light_orb",
                "", "", false,
                3500.0f, 40.0f, 1.5f, 20.0f, 3.0f, 6.0f,
                "Keeper of Hearth, Guardian of Home")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"fire", 60f}, {"divine", 70f} },
                AffinityColor = new Color(1.000f, 0.550f, 0.200f),
                OverlayIds = new[] { "halo_gold", "robe_white", "weapon_torch" }
            },
            new DeityDef(
                "echidna_greek", "Echidna", "Greek", "human", 1.20f, "female", "evil", "echidna_greek_attack", "echidna_greek_summon",
                DivineAttackEffect.PoisonMist, DivineSummonEffect.SpawnMinions, "poisoned", "green_orb",
                "snake", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "Mother of All Monsters")
            {
                RaceId = "race_monster",
                Elements = new Dictionary<string, float> { {"poison", 85f}, {"shadow", 70f} },
                AffinityColor = new Color(0.450f, 0.550f, 0.200f),
                OverlayIds = new[] { "crown_bone", "robe_dark_green", "weapon_claw" }
            },
            new DeityDef(
                "frigg_norse", "Frigg", "Norse", "human", 1.10f, "female", "good", "frigg_norse_attack", "frigg_norse_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "light_orb",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 5.0f, 9.0f,
                "Queen of Asgard, Goddess of Foresight")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 70f}, {"arcane", 70f} },
                AffinityColor = new Color(0.950f, 0.900f, 1.000f),
                OverlayIds = new[] { "crown_silver", "halo_silver", "robe_white", "weapon_staff" }
            },
            new DeityDef(
                "baldur_norse", "Baldur", "Norse", "human", 1.15f, "male", "good", "baldur_norse_attack", "baldur_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "burning", "light_orb",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "The Bright One, God of Light")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 90f}, {"divine", 70f} },
                AffinityColor = new Color(1.000f, 1.000f, 0.750f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_white_gold", "weapon_sword" }
            },
            new DeityDef(
                "njord_norse", "Njord", "Norse", "human", 1.15f, "male", "good", "njord_norse_attack", "njord_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "slow", "water_ball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "God of Sea and Winds")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"water", 90f}, {"wind", 60f} },
                AffinityColor = new Color(0.100f, 0.550f, 0.650f),
                OverlayIds = new[] { "crown_silver", "robe_blue", "weapon_trident" }
            },
            new DeityDef(
                "heimdall_norse", "Heimdall", "Norse", "human", 1.10f, "male", "good", "heimdall_norse_attack", "heimdall_norse_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "slow", "light_orb",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Watchman of the Gods, Guardian of Bifrost")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 80f}, {"divine", 70f} },
                AffinityColor = new Color(0.900f, 0.950f, 1.000f),
                OverlayIds = new[] { "helmet_gold", "robe_gold", "weapon_horn" }
            },
            new DeityDef(
                "skadi_norse", "Skadi", "Norse", "elf", 1.10f, "female", "good", "skadi_norse_attack", "skadi_norse_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "arrow",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Goddess of Winter and Mountains")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"ice", 90f}, {"wind", 60f} },
                AffinityColor = new Color(0.650f, 0.850f, 1.000f),
                OverlayIds = new[] { "crown_ice", "robe_white_blue", "weapon_bow" }
            },
            new DeityDef(
                "fenrir_norse", "Fenrir", "Norse", "demon", 1.50f, "male", "evil", "fenrir_norse_attack", "fenrir_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "fear", "bone",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "The Devouring Wolf")
            {
                RaceId = "race_monster",
                Elements = new Dictionary<string, float> { {"chaos", 80f}, {"shadow", 70f} },
                AffinityColor = new Color(0.250f, 0.150f, 0.250f),
                OverlayIds = new[] { "crown_bone", "robe_dark", "weapon_claw" }
            },
            new DeityDef(
                "nidhogg_norse", "Nidhogg", "Norse", "demon", 1.80f, "male", "evil", "nidhogg_norse_attack", "nidhogg_norse_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnMinions, "poisoned", "green_orb",
                "skeleton", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "The Corpse-Gnawer, Dragon of the Roots")
            {
                RaceId = "race_monster",
                Elements = new Dictionary<string, float> { {"poison", 85f}, {"shadow", 70f} },
                AffinityColor = new Color(0.300f, 0.450f, 0.200f),
                OverlayIds = new[] { "crown_bone", "robe_dark_green", "weapon_claw" }
            },
            new DeityDef(
                "horus_egyptian", "Horus", "Egyptian", "human", 1.15f, "male", "good", "horus_egyptian_attack", "horus_egyptian_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "burning", "light_orb",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "The Avenger, Falcon-headed God of Sky")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 90f}, {"divine", 70f} },
                AffinityColor = new Color(1.000f, 0.800f, 0.200f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_white_gold", "weapon_spear" }
            },
            new DeityDef(
                "thoth_egyptian", "Thoth", "Egyptian", "human", 1.15f, "male", "good", "thoth_egyptian_attack", "thoth_egyptian_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "arcane_ball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "God of Wisdom and Writing")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"arcane", 90f}, {"light", 60f} },
                AffinityColor = new Color(0.550f, 0.700f, 1.000f),
                OverlayIds = new[] { "crown_silver", "halo_silver", "robe_blue_white", "weapon_staff" }
            },
            new DeityDef(
                "hathor_egyptian", "Hathor", "Egyptian", "human", 1.10f, "female", "good", "hathor_egyptian_attack", "hathor_egyptian_summon",
                DivineAttackEffect.Status, DivineSummonEffect.HealArea, "charm", "light_orb",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Goddess of Love, Music, and Joy")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 80f}, {"nature", 60f} },
                AffinityColor = new Color(1.000f, 0.650f, 0.750f),
                OverlayIds = new[] { "crown_gold", "robe_turquoise", "weapon_sistrum" }
            },
            new DeityDef(
                "sekhmet_egyptian", "Sekhmet", "Egyptian", "human", 1.10f, "female", "good", "sekhmet_egyptian_attack", "sekhmet_egyptian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "burning", "fireball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Warrior Goddess, Lady of Slaughter")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"fire", 80f}, {"light", 70f} },
                AffinityColor = new Color(0.900f, 0.150f, 0.100f),
                OverlayIds = new[] { "crown_gold", "robe_red", "weapon_claw" }
            },
            new DeityDef(
                "tsukuyomi_shinto", "Tsukuyomi", "Japanese", "human", 1.15f, "male", "good", "tsukuyomi_shinto_attack", "tsukuyomi_shinto_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "light_orb",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "God of the Moon")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 90f}, {"arcane", 60f} },
                AffinityColor = new Color(0.750f, 0.800f, 1.000f),
                OverlayIds = new[] { "crown_silver", "halo_silver", "robe_white_blue", "weapon_sword" }
            },
            new DeityDef(
                "raijin_shinto", "Raijin", "Japanese", "human", 1.10f, "male", "good", "raijin_shinto_attack", "raijin_shinto_summon",
                DivineAttackEffect.Lightning, DivineSummonEffect.LightningStorm, "slow", "lightning_ball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "God of Thunder and Drums")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"lightning", 90f}, {"wind", 60f} },
                AffinityColor = new Color(0.700f, 0.600f, 1.000f),
                OverlayIds = new[] { "crown_gold", "robe_blue", "weapon_drum" }
            },
            new DeityDef(
                "fujin_shinto", "Fujin", "Japanese", "human", 1.10f, "male", "good", "fujin_shinto_attack", "fujin_shinto_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "slow", "wind_ball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "God of Wind")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"wind", 90f}, {"lightning", 50f} },
                AffinityColor = new Color(0.700f, 0.900f, 0.800f),
                OverlayIds = new[] { "crown_green", "robe_green", "weapon_bag" }
            },
            new DeityDef(
                "ebisu_shinto", "Ebisu", "Japanese", "human", 1.05f, "male", "good", "ebisu_shinto_attack", "ebisu_shinto_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.None, "slow", "water_ball",
                "", "", false,
                3500.0f, 40.0f, 1.5f, 20.0f, 3.0f, 6.0f,
                "God of Fishermen and Fortune")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"water", 80f}, {"light", 50f} },
                AffinityColor = new Color(0.300f, 0.600f, 0.850f),
                OverlayIds = new[] { "crown_fisher", "robe_blue", "weapon_fishing_rod" }
            },
            new DeityDef(
                "ganesha_hindu", "Ganesha", "Hindu", "human", 1.15f, "male", "good", "ganesha_hindu_attack", "ganesha_hindu_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "slow", "earth_ball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "Remover of Obstacles, God of Wisdom")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"earth", 70f}, {"divine", 70f} },
                AffinityColor = new Color(0.900f, 0.550f, 0.200f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_orange", "weapon_axe" }
            },
            new DeityDef(
                "durga_hindu", "Durga", "Hindu", "human", 1.15f, "female", "good", "durga_hindu_attack", "durga_hindu_summon",
                DivineAttackEffect.Multi, DivineSummonEffect.Explosion, "burning", "arrow",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "Warrior Goddess, Slayer of Evil")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"divine", 80f}, {"fire", 70f} },
                AffinityColor = new Color(0.950f, 0.200f, 0.200f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_red_gold", "weapon_trident" }
            },
            new DeityDef(
                "hanuman_hindu", "Hanuman", "Hindu", "monkey", 1.10f, "male", "good", "hanuman_hindu_attack", "hanuman_hindu_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "mace",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "The Devoted Monkey God")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"wind", 70f}, {"divine", 60f} },
                AffinityColor = new Color(0.900f, 0.550f, 0.200f),
                OverlayIds = new[] { "crown_gold", "robe_orange", "weapon_mace" }
            },
            new DeityDef(
                "lakshmi_hindu", "Lakshmi", "Hindu", "human", 1.10f, "female", "good", "lakshmi_hindu_attack", "lakshmi_hindu_summon",
                DivineAttackEffect.Status, DivineSummonEffect.HealArea, "charm", "light_orb",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Goddess of Fortune and Prosperity")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"light", 80f}, {"divine", 70f} },
                AffinityColor = new Color(1.000f, 0.750f, 0.350f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_pink_gold", "weapon_lotus" }
            },
            new DeityDef(
                "saraswati_hindu", "Saraswati", "Hindu", "human", 1.10f, "female", "good", "saraswati_hindu_attack", "saraswati_hindu_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "slow", "arcane_ball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Goddess of Knowledge, Music, and Art")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"arcane", 80f}, {"light", 70f} },
                AffinityColor = new Color(0.900f, 0.900f, 1.000f),
                OverlayIds = new[] { "crown_silver", "halo_silver", "robe_white_blue", "weapon_veena" }
            },
            new DeityDef(
                "enlil_mesopotamian", "Enlil", "Mesopotamian", "human", 1.10f, "male", "good", "enlil_mesopotamian_attack", "enlil_mesopotamian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.LightningStorm, "slow", "wind_ball",
                "", "", false,
                12000.0f, 150.0f, 3.5f, 35.0f, 5.0f, 9.0f,
                "Lord of the Storm, King of the Gods")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"wind", 90f}, {"light", 70f} },
                AffinityColor = new Color(0.600f, 0.800f, 1.000f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_blue_white", "weapon_staff" }
            },
            new DeityDef(
                "enki_mesopotamian", "Enki", "Mesopotamian", "human", 1.15f, "male", "good", "enki_mesopotamian_attack", "enki_mesopotamian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.Explosion, "slow", "water_ball",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "God of Wisdom and Fresh Water")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"water", 90f}, {"arcane", 70f} },
                AffinityColor = new Color(0.100f, 0.500f, 0.700f),
                OverlayIds = new[] { "crown_silver", "robe_blue", "weapon_staff" }
            },
            new DeityDef(
                "ninhursag_mesopotamian", "Ninhursag", "Mesopotamian", "human", 1.10f, "female", "good", "ninhursag_mesopotamian_attack", "ninhursag_mesopotamian_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnTerrain, "slow", "earth_ball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Mother of the Mountain, Earth Goddess")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"earth", 90f}, {"nature", 80f} },
                AffinityColor = new Color(0.550f, 0.400f, 0.250f),
                OverlayIds = new[] { "crown_gold", "robe_brown_green", "weapon_staff" }
            },
            new DeityDef(
                "cernunnos_celtic", "Cernunnos", "Celtic", "human", 1.15f, "male", "good", "cernunnos_celtic_attack", "cernunnos_celtic_summon",
                DivineAttackEffect.AreaBlast, DivineSummonEffect.SpawnTerrain, "slow", "green_orb",
                "", "", false,
                8000.0f, 100.0f, 2.5f, 30.0f, 4.0f, 8.0f,
                "The Horned God, Lord of the Wild")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"nature", 90f}, {"earth", 70f} },
                AffinityColor = new Color(0.300f, 0.650f, 0.200f),
                OverlayIds = new[] { "crown_antler", "robe_green_brown", "weapon_staff" }
            },
            new DeityDef(
                "brigid_celtic", "Brigid", "Celtic", "human", 1.10f, "female", "good", "brigid_celtic_attack", "brigid_celtic_summon",
                DivineAttackEffect.Projectile, DivineSummonEffect.Explosion, "burning", "fireball",
                "", "", false,
                5000.0f, 70.0f, 2.0f, 25.0f, 4.0f, 7.0f,
                "Goddess of Fire, Poetry, and Healing")
            {
                RaceId = "race_god",
                Elements = new Dictionary<string, float> { {"fire", 80f}, {"light", 70f} },
                AffinityColor = new Color(1.000f, 0.500f, 0.150f),
                OverlayIds = new[] { "crown_gold", "halo_gold", "robe_white_red", "weapon_staff" }
            },

        };

        static DivineData()
        {
            All.AddRange(NewDeities);
            for (int i = 0; i < All.Count; i++)
            {
                All[i].KingdomId = DivineKingdomData.Resolve(All[i].Alignment, All[i].Mythos);
                All[i].GodRank = GodRanks.Get(GodRankData.Of(All[i].DeityId)).Id;
            }
        }

        public static List<DeityDef> AllDeities()
        {
            return All;
        }

        public static List<string> AllPowerIds()
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < All.Count; i++)
            {
                ids.Add(All[i].PowerId);
            }
            return ids;
        }

        public static List<DeityDef> GetByAlignment(string alignment)
        {
            List<DeityDef> result = new List<DeityDef>();
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Alignment, alignment, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(All[i]);
                }
            }
            return result;
        }

        public static List<DeityDef> GetByMythos(string mythos)
        {
            List<DeityDef> result = new List<DeityDef>();
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Mythos, mythos, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(All[i]);
                }
            }
            return result;
        }

        public static List<DeityDef> GetByAlignmentAndMythos(string alignment, string mythos)
        {
            List<DeityDef> result = new List<DeityDef>();
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Alignment, alignment, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(All[i].Mythos, mythos, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(All[i]);
                }
            }
            return result;
        }

        private static Dictionary<string, DeityDef> _byId;

        public static DeityDef FindForActor(Actor actor)
        {
            if (actor == null)
            {
                return null;
            }

            for (int i = 0; i < All.Count; i++)
            {
                if (actor.hasTrait(All[i].TraitId))
                {
                    return All[i];
                }
            }
            return null;
        }

        public static DeityDef Get(string deityId)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, DeityDef>();
                for (int i = 0; i < All.Count; i++)
                {
                    _byId[All[i].DeityId] = All[i];
                }
            }
            DeityDef result;
            return _byId.TryGetValue(deityId, out result) ? result : null;
        }
    }
}
