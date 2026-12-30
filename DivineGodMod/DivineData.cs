using System.Collections.Generic;

namespace DivineGodMod
{
    public enum DivineAura
    {
        None,
        Heal,
        Sun,
        Regeneration,
        Madness,
        Vegetation,
        Teleport,
        Lightning,
        Destruction
    }

    public enum DivineSummonEffect
    {
        None,
        Lightning,
        Vegetation,
        Undead,
        Humans,
        Terrain,
        Teleport,
        Madness
    }

    /// <summary>
    /// Pure data record for one deity. All gameplay values are expressed with
    /// WorldBox base stat ids: health, damage, multiplier_damage, armor, speed,
    /// scale, lifespan, multiplier_lifespan.
    /// </summary>
    public sealed class DeityDef
    {
        public string DeityId;
        public string DisplayName;
        public string Mythos;
        public string SpeciesId;
        public List<string> TraitIds;
        public float HealthBonus;
        public float DamageBonus;
        public float DamageMult;
        public float ArmorBonus;
        public float SpeedBonus;
        public float ScaleBonus;
        public float LifespanBonus;
        public float LifespanMult;
        public string SpecialNote;
        public DivineAura Aura;
        public DivineSummonEffect SummonEffect;

        public string TraitId { get { return "divine_" + DeityId; } }
        public string PowerId { get { return "summon_" + DeityId; } }

        public DeityDef(
            string deityId,
            string displayName,
            string mythos,
            string speciesId,
            DivineAura aura,
            DivineSummonEffect summonEffect,
            float healthBonus,
            float damageBonus,
            float damageMult,
            float armorBonus,
            float speedBonus,
            float scaleBonus,
            float lifespanBonus,
            float lifespanMult,
            string specialNote,
            params string[] extraTraits)
        {
            DeityId = deityId;
            DisplayName = displayName;
            Mythos = mythos;
            SpeciesId = speciesId;
            Aura = aura;
            SummonEffect = summonEffect;
            HealthBonus = healthBonus;
            DamageBonus = damageBonus;
            DamageMult = damageMult;
            ArmorBonus = armorBonus;
            SpeedBonus = speedBonus;
            ScaleBonus = scaleBonus;
            LifespanBonus = lifespanBonus;
            LifespanMult = lifespanMult;
            SpecialNote = specialNote;

            TraitIds = new List<string>();
            TraitIds.Add("divine_" + deityId);
            if (extraTraits != null)
            {
                for (int i = 0; i < extraTraits.Length; i++)
                {
                    TraitIds.Add(extraTraits[i]);
                }
            }
        }
    }

    public static class DivineData
    {
        public const string CoreTraitId = "divine_core";

        public static readonly List<DeityDef> All = new List<DeityDef>
        {
            new DeityDef("zeus_olympian", "Zeus", "Greek", "human", DivineAura.None, DivineSummonEffect.Lightning,
                10000f, 130f, 3.0f, 30f, 4f, 0.10f, 2000f, 8f,
                "Petir dan raja; saat summon menurunkan kilat di sekitar."),

            new DeityDef("hades_olympian", "Hades", "Greek", "human", DivineAura.Regeneration, DivineSummonEffect.None,
                12000f, 110f, 2.8f, 40f, 3f, 0.08f, 3000f, 10f,
                "Penguasa bawah dunia; abadi dan afinitas undead.", "immortal"),

            new DeityDef("athena_olympian", "Athena", "Greek", "human", DivineAura.Heal, DivineSummonEffect.None,
                7000f, 90f, 2.4f, 30f, 3f, 0.06f, 1500f, 6f,
                "Strategi dan kebijaksanaan; sekutu sekitar mendapat pemulihan."),

            new DeityDef("odin_asgard", "Odin", "Norse", "human", DivineAura.None, DivineSummonEffect.None,
                10000f, 130f, 3.0f, 30f, 5f, 0.08f, 2500f, 9f,
                "Bapak para dewa; pengetahuan dan perang."),

            new DeityDef("thor_asgard", "Thor", "Norse", "human", DivineAura.None, DivineSummonEffect.Lightning,
                6000f, 125f, 3.0f, 22f, 3f, 0.07f, 1500f, 6f,
                "Dewa petir; damage ekstra dan kilat saat summon."),

            new DeityDef("loki_asgard", "Loki", "Norse", "human", DivineAura.Teleport, DivineSummonEffect.Teleport,
                3000f, 55f, 2.0f, 12f, 10f, 0.04f, 1200f, 5f,
                "Tipu daya dan metamorfosis; saat summon teleport acak."),

            new DeityDef("ra_egyptian", "Ra", "Egyptian", "human", DivineAura.Sun, DivineSummonEffect.None,
                10000f, 145f, 3.2f, 30f, 4f, 0.08f, 2500f, 9f,
                "Dewa matahari; atribut berlipat saat siang."),

            new DeityDef("anubis_egyptian", "Anubis", "Egyptian", "skeleton", DivineAura.None, DivineSummonEffect.Undead,
                7000f, 110f, 2.7f, 25f, 3f, 0.06f, 2000f, 8f,
                "Penghakiman kematian; memanggil tulang-belulang saat summon.", "immortal"),

            new DeityDef("isis_egyptian", "Isis", "Egyptian", "human", DivineAura.Heal, DivineSummonEffect.None,
                6500f, 50f, 1.8f, 18f, 2f, 0.04f, 1500f, 6f,
                "Sihir dan penyembuhan; menyembuhkan sekutu sekitar secara periodik."),

            new DeityDef("amaterasu_shinto", "Amaterasu", "Japanese", "human", DivineAura.Heal, DivineSummonEffect.None,
                6000f, 70f, 2.1f, 20f, 3f, 0.05f, 2000f, 7f,
                "Dewi matahari; moral sekutu dalam jangkauan cahaya tidak runtuh."),

            new DeityDef("susanoo_shinto", "Susanoo", "Japanese", "human", DivineAura.None, DivineSummonEffect.Lightning,
                6500f, 115f, 2.8f, 22f, 5f, 0.06f, 1500f, 6f,
                "Badai dan pembunuh ular; damage ekstra ke unit raksasa."),

            new DeityDef("izanagi_shinto", "Izanagi", "Japanese", "human", DivineAura.None, DivineSummonEffect.Terrain,
                9000f, 60f, 2.0f, 25f, 2f, 0.06f, 2500f, 9f,
                "Dewa penciptaan; saat summon menghasilkan sepetak tanah."),

            new DeityDef("pangu_chinese", "Pangu", "Chinese", "human", DivineAura.None, DivineSummonEffect.Terrain,
                14000f, 130f, 3.0f, 35f, 2f, 0.20f, 4000f, 12f,
                "Pencipta langit dan bumi; ukuran dan health sangat besar."),

            new DeityDef("nuwa_chinese", "Nuwa", "Chinese", "human", DivineAura.Vegetation, DivineSummonEffect.Humans,
                5500f, 50f, 1.8f, 18f, 3f, 0.05f, 2000f, 7f,
                "Pencipta manusia dan penambal langit; saat summon menghasilkan manusia."),

            new DeityDef("jade_emperor_chinese", "Jade Emperor", "Chinese", "human", DivineAura.None, DivineSummonEffect.None,
                8000f, 80f, 2.2f, 25f, 3f, 0.05f, 2500f, 9f,
                "Penguasa istana langit; menekan unit tingkat rendah."),

            new DeityDef("brahma_hindu", "Brahma", "Hindu", "human", DivineAura.Vegetation, DivineSummonEffect.Vegetation,
                6000f, 65f, 2.0f, 18f, 2f, 0.05f, 2000f, 7f,
                "Penciptaan; tanaman sekitar tumbuh liar."),

            new DeityDef("shiva_hindu", "Shiva", "Hindu", "human", DivineAura.Destruction, DivineSummonEffect.None,
                9000f, 150f, 3.4f, 28f, 4f, 0.08f, 3000f, 10f,
                "Kehancuran dan tarian; gelombang damage area periodik."),

            new DeityDef("vishnu_hindu", "Vishnu", "Hindu", "human", DivineAura.Regeneration, DivineSummonEffect.None,
                8500f, 95f, 2.5f, 25f, 3f, 0.06f, 3000f, 10f,
                "Pemeliharaan dan avatar; regenerasi penuh saat nyaris mati.", "immortal"),

            new DeityDef("azathoth_outer", "Azathoth", "Cthulhu", "human", DivineAura.Madness, DivineSummonEffect.Madness,
                14000f, 120f, 3.0f, 30f, 1f, 0.18f, 5000f, 15f,
                "Dewa buta dan bodoh; unit sekitar menjadi gila.", "immortal"),

            new DeityDef("nyarlathotep_outer", "Nyarlathotep", "Cthulhu", "human", DivineAura.Teleport, DivineSummonEffect.Teleport,
                5000f, 75f, 2.2f, 15f, 8f, 0.05f, 2000f, 8f,
                "Kekacauan merayap; berubah bentuk dan menyerang mental."),

            new DeityDef("melkor_valar", "Melkor", "Middle-earth", "human", DivineAura.Destruction, DivineSummonEffect.None,
                13000f, 145f, 3.3f, 35f, 3f, 0.10f, 4000f, 12f,
                "Valar yang jatuh; korosi dan kehancuran.", "immortal"),

            new DeityDef("khorne_chaos", "Khorne", "Warhammer", "human", DivineAura.Regeneration, DivineSummonEffect.None,
                8000f, 130f, 3.0f, 25f, 3f, 0.07f, 2000f, 8f,
                "Dewa darah; setiap pertempuran memulihkan tubuhnya."),

            new DeityDef("tzeentch_chaos", "Tzeentch", "Warhammer", "human", DivineAura.Teleport, DivineSummonEffect.Madness,
                5500f, 80f, 2.5f, 18f, 5f, 0.05f, 2000f, 8f,
                "Penguasa jalan tipu; efek sihir acak dan teleportasi."),

            new DeityDef("jupiter_roman", "Jupiter", "Roman", "human", DivineAura.Lightning, DivineSummonEffect.Lightning,
                10000f, 140f, 3.2f, 32f, 4f, 0.09f, 2500f, 9f,
                "Raja para dewa dan langit; otoritas atas badai dan hukum."),

            new DeityDef("perun_slavic", "Perun", "Slavic", "human", DivineAura.Lightning, DivineSummonEffect.Lightning,
                6500f, 130f, 3.0f, 22f, 4f, 0.06f, 1500f, 6f,
                "Dewa petir dan perang; menghancurkan musuh dengan kilat."),

            new DeityDef("quetzalcoatl_aztec", "Quetzalcoatl", "Aztec", "human", DivineAura.Vegetation, DivineSummonEffect.Vegetation,
                6000f, 70f, 2.1f, 18f, 4f, 0.06f, 2000f, 7f,
                "Ular berbulu; dewa angin dan pencipta; menumbuhkan tanaman."),

            new DeityDef("tiamat_mesopotamian", "Tiamat", "Mesopotamian", "human", DivineAura.None, DivineSummonEffect.Lightning,
                14000f, 135f, 3.1f, 35f, 2f, 0.18f, 4000f, 12f,
                "Ibu naga purba; tubuh raksasa dan nafas badai."),

            new DeityDef("sun_wukong_chinese_fiction", "Sun Wukong", "Chinese Fiction", "human", DivineAura.Teleport, DivineSummonEffect.None,
                6000f, 115f, 2.9f, 20f, 12f, 0.05f, 2000f, 8f,
                "Kera sakti; kecepatan ekstrem dan kemampuan menghindar."),

            new DeityDef("sauron_middleearth", "Sauron", "Middle-earth", "human", DivineAura.Madness, DivineSummonEffect.Madness,
                13000f, 140f, 3.2f, 35f, 3f, 0.09f, 4000f, 12f,
                "Penguasa Kegelapan; korupsi dan dominasi kehendak.", "immortal"),

            new DeityDef("cthulhu_lovecraft", "Cthulhu", "Lovecraft", "human", DivineAura.Madness, DivineSummonEffect.Madness,
                14000f, 135f, 3.1f, 32f, 2f, 0.16f, 5000f, 15f,
                "Pendeta Besar Purba; kehadirannya merusak kewarasan.", "immortal"),

            new DeityDef("baron_samedi_vodou", "Baron Samedi", "Vodou", "human", DivineAura.Regeneration, DivineSummonEffect.Undead,
                7500f, 90f, 2.4f, 22f, 3f, 0.06f, 3000f, 10f,
                "Penguasa kematian; membangkitkan dan memanggil yang mati.", "immortal"),

            new DeityDef("darth_sidious_starwars", "Darth Sidious", "Star Wars", "human", DivineAura.Madness, DivineSummonEffect.None,
                5000f, 100f, 2.6f, 15f, 5f, 0.04f, 1500f, 6f,
                "Kaisar Sith; manipulasi dan kekuatan gelap."),

            new DeityDef("emperor_mankind_warhammer40k", "Emperor of Mankind", "Warhammer 40k", "human", DivineAura.Heal, DivineSummonEffect.None,
                12000f, 130f, 3.0f, 40f, 3f, 0.08f, 4000f, 12f,
                "Kaisar umat manusia; pelindung dan ancaman sekaligus.", "immortal")
        };

        private static Dictionary<string, DeityDef> _byId;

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

        public static List<string> AllPowerIds()
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < All.Count; i++)
            {
                ids.Add(All[i].PowerId);
            }

            return ids;
        }
    }
}
