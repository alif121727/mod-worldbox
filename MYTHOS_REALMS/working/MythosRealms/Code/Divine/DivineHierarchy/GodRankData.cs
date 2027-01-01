using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>The v2.9 seven-rank hierarchy. A fallback keeps every future deity ranked.</summary>
    public static class GodRankData
    {
        private static readonly Dictionary<string, GodRank> Ranks = new Dictionary<string, GodRank>(StringComparer.OrdinalIgnoreCase);

        static GodRankData()
        {
            Set(GodRank.FatherOfGods, "zeus_olympian");

            Set(GodRank.OuterGod,
                "azathoth_outer", "cthulhu_lovecraft", "nyarlathotep_outer");

            Set(GodRank.Primordial,
                "pangu_chinese", "brahma_hindu", "ahura_mazda_persian",
                "tiamat_mesopotamian", "kronos_greek");

            Set(GodRank.Sovereign,
                "odin_asgard", "ra_egyptian", "shiva_hindu", "vishnu_hindu",
                "jade_emperor_chinese", "emperor_mankind_warhammer40k", "jupiter_roman",
                "marduk_mesopotamian", "melkor_valar", "angra_mainyu_persian",
                "surtr_norse", "horus_lupercal_warhammer40k", "morgoth_middleearth", "ahriman_persian",
                "poseidon_olympian", "hera_olympian", "demeter_olympian", "frigg_norse", "enlil_mesopotamian" );

            Set(GodRank.Major,
                "hades_olympian", "thor_asgard", "anubis_egyptian", "amaterasu_shinto",
                "susanoo_shinto", "quetzalcoatl_aztec", "sun_wukong_chinese_fiction", "osiris_egyptian",
                "typhon_greek", "apophis_egyptian", "ravana_hindu",
                "khorne_chaos", "sauron_middleearth", "tezcatlipoca_aztec", "palpatine_starwars",
                "apollo_olympian", "aphrodite_olympian", "hephaestus_olympian", "echidna_greek", "baldur_norse", "njord_norse", "fenrir_norse", "horus_egyptian", "thoth_egyptian", "tsukuyomi_shinto", "ganesha_hindu", "durga_hindu", "enki_mesopotamian", "cernunnos_celtic" );

            Set(GodRank.Strong,
                "athena_olympian", "perun_slavic", "baron_samedi_vodou", "freya_norse",
                "tyr_norse", "helios_greek", "ares_greek", "hachiman_shinto",
                "guan_yu_chinese_fiction", "nezha_chinese_fiction", "erlang_shen_chinese_fiction",
                "lugh_celtic", "dazbog_slavic", "mictlantecuhtli_aztec",
                "darth_sidious_starwars", "balor_celtic", "jormungandr_norse",
                "yamata_no_orochi_shinto", "demon_bull_king_chinese_fiction", "lu_bu_chinese_fiction",
                "chernobog_slavic", "kali_hindu", "lilith_mesopotamian", "pazuzu_mesopotamian",
                "nurgle_chaos", "slaanesh_chaos",
                "dionysus_olympian", "heimdall_norse", "skadi_norse", "nidhogg_norse", "hathor_egyptian", "sekhmet_egyptian", "raijin_shinto", "fujin_shinto", "hanuman_hindu", "lakshmi_hindu", "saraswati_hindu", "ninhursag_mesopotamian", "brigid_celtic" );

            Set(GodRank.Lesser,
                "isis_egyptian", "artemis_greek", "hermes_greek", "inari_shinto",
                "morrigan_celtic", "dagda_celtic", "ishtar_mesopotamian", "veles_slavic",
                "hel_norse", "ammit_egyptian", "loki_asgard",
                "set_egyptian", "izanami_shinto", "eris_greek", "gonggong_chinese",
                "shuten_douji_shinto", "nkai_african", "great_horned_rat_chaos",
                "hestia_olympian", "ebisu_shinto" );

            Set(GodRank.Demigod, "izanagi_shinto", "nuwa_chinese", "tzeentch_chaos");
        }

        private static void Set(GodRank rank, params string[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                Ranks[ids[i]] = rank;
            }
        }

        public static GodRank Of(string deityId)
        {
            GodRank rank;
            if (!string.IsNullOrEmpty(deityId) && Ranks.TryGetValue(deityId, out rank))
            {
                return rank;
            }
            return GodRank.Lesser;
        }

        public static string DisplayName(string deityId)
        {
            return GodRanks.Get(Of(deityId)).DisplayName;
        }

        public static int Order(string deityId)
        {
            return (int)Of(deityId);
        }
    }
}
