using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    public sealed class KingdomDef
    {
        public string KingdomId;
        public string DisplayName;
        public string Mythos;
        public string Alignment;
        public string CapitalDeityId;
        public string[] DeityIds;

        public string SuzerainKingdomId
        {
            get { return KingdomId.StartsWith("kingdom_dragonkin", StringComparison.Ordinal) ? "kingdom_olympus" : null; }
        }

        public bool IsDragonkinVassal
        {
            get { return KingdomId.StartsWith("kingdom_dragonkin", StringComparison.Ordinal); }
        }

        public KingdomDef(string kingdomId, string displayName, string mythos, string alignment, string capitalDeityId, string[] deityIds)
        {
            KingdomId = kingdomId;
            DisplayName = displayName;
            Mythos = mythos;
            Alignment = alignment;
            CapitalDeityId = capitalDeityId;
            DeityIds = deityIds;
        }
    }

    /// <summary>
    /// One divine kingdom per alignment and mythos. A mythos with only one
    /// alignment gets one kingdom; the other side is not created.
    /// </summary>
    public static class DivineKingdomData
    {
        private static readonly List<KingdomDef> Kingdoms = new List<KingdomDef>
        {
            new KingdomDef("kingdom_olympus", "Olympus", "Greek", "good", "zeus_olympian",
                new[] { "zeus_olympian", "hades_olympian", "athena_olympian", "helios_greek", "ares_greek", "artemis_greek", "hermes_greek", "poseidon_olympian", "hera_olympian", "demeter_olympian", "apollo_olympian", "aphrodite_olympian", "hephaestus_olympian", "dionysus_olympian", "hestia_olympian"}),
            new KingdomDef("kingdom_asgard", "Asgard", "Norse", "good", "odin_asgard",
                new[] { "odin_asgard", "thor_asgard", "freya_norse", "tyr_norse", "hel_norse", "frigg_norse", "baldur_norse", "njord_norse", "heimdall_norse", "skadi_norse"}),
            new KingdomDef("kingdom_duat", "Duat", "Egyptian", "good", "ra_egyptian",
                new[] { "ra_egyptian", "anubis_egyptian", "isis_egyptian", "osiris_egyptian", "ammit_egyptian", "horus_egyptian", "thoth_egyptian", "hathor_egyptian", "sekhmet_egyptian"}),
            new KingdomDef("kingdom_takamagahara", "Takamagahara", "Japanese", "good", "amaterasu_shinto",
                new[] { "amaterasu_shinto", "susanoo_shinto", "izanagi_shinto", "hachiman_shinto", "inari_shinto", "tsukuyomi_shinto", "raijin_shinto", "fujin_shinto", "ebisu_shinto"}),
            new KingdomDef("kingdom_tiandiguo", "Tiandiguo", "Chinese", "good", "jade_emperor_chinese",
                new[] { "pangu_chinese", "nuwa_chinese", "jade_emperor_chinese" }),
            new KingdomDef("kingdom_swarga", "Swarga", "Hindu", "good", "brahma_hindu",
                new[] { "brahma_hindu", "shiva_hindu", "vishnu_hindu", "ganesha_hindu", "durga_hindu", "hanuman_hindu", "lakshmi_hindu", "saraswati_hindu"}),
            new KingdomDef("kingdom_roman_pantheon", "Roman Pantheon", "Roman", "good", "jupiter_roman",
                new[] { "jupiter_roman" }),
            new KingdomDef("kingdom_slavic_good", "Prav", "Slavic", "good", "perun_slavic",
                new[] { "perun_slavic", "dazbog_slavic", "veles_slavic" }),
            new KingdomDef("kingdom_tollan", "Tollan", "Aztec", "good", "quetzalcoatl_aztec",
                new[] { "quetzalcoatl_aztec", "mictlantecuhtli_aztec" }),
            new KingdomDef("kingdom_babylon", "Babylon", "Mesopotamian", "good", "marduk_mesopotamian",
                new[] { "marduk_mesopotamian", "ishtar_mesopotamian", "enlil_mesopotamian", "enki_mesopotamian", "ninhursag_mesopotamian"}),
            new KingdomDef("kingdom_shuilian", "Shuilian", "Chinese Fiction", "good", "sun_wukong_chinese_fiction",
                new[] { "sun_wukong_chinese_fiction", "guan_yu_chinese_fiction", "nezha_chinese_fiction", "erlang_shen_chinese_fiction" }),
            new KingdomDef("kingdom_vodou_good", "Ginen", "Vodou", "good", "baron_samedi_vodou",
                new[] { "baron_samedi_vodou" }),
            new KingdomDef("kingdom_tuatha", "Tuatha Dé Danann", "Celtic", "good", "lugh_celtic",
                new[] { "lugh_celtic", "dagda_celtic", "morrigan_celtic", "cernunnos_celtic", "brigid_celtic"}),
            new KingdomDef("kingdom_persian_good", "Asha", "Persian", "good", "ahura_mazda_persian",
                new[] { "ahura_mazda_persian" }),
            new KingdomDef("kingdom_imperium", "Imperium", "Warhammer 40k", "good", "emperor_mankind_warhammer40k",
                new[] { "emperor_mankind_warhammer40k" }),

            new KingdomDef("kingdom_tartarus", "Tartarus", "Greek", "evil", "typhon_greek",
                new[] { "typhon_greek", "kronos_greek", "eris_greek", "echidna_greek"}),
            new KingdomDef("kingdom_jotunheim", "Jotunheim", "Norse", "evil", "surtr_norse",
                new[] { "surtr_norse", "jormungandr_norse", "loki_asgard", "fenrir_norse", "nidhogg_norse"}),
            new KingdomDef("kingdom_duat_evil", "Duat (Kegelapan)", "Egyptian", "evil", "apophis_egyptian",
                new[] { "apophis_egyptian", "set_egyptian" }),
            new KingdomDef("kingdom_yomi", "Yomi", "Japanese", "evil", "izanami_shinto",
                new[] { "yamata_no_orochi_shinto", "izanami_shinto", "shuten_douji_shinto" }),
            new KingdomDef("kingdom_youdu", "Youdu", "Chinese", "evil", "gonggong_chinese",
                new[] { "gonggong_chinese" }),
            new KingdomDef("kingdom_lanka", "Lanka", "Hindu", "evil", "ravana_hindu",
                new[] { "ravana_hindu" }),
            new KingdomDef("kingdom_void", "The Void", "Cthulhu/Lovecraft", "evil", "azathoth_outer",
                new[] { "azathoth_outer", "nyarlathotep_outer", "cthulhu_lovecraft" }),
            new KingdomDef("kingdom_angband", "Angband", "Middle-earth", "evil", "melkor_valar",
                new[] { "melkor_valar", "sauron_middleearth" }),
            new KingdomDef("kingdom_immaterium", "Immaterium", "Warhammer", "evil", "khorne_chaos",
                new[] { "khorne_chaos", "tzeentch_chaos" }),
            new KingdomDef("kingdom_chernobog", "Chernobog", "Slavic", "evil", "chernobog_slavic",
                new[] { "chernobog_slavic" }),
            new KingdomDef("kingdom_mictlan", "Mictlan", "Aztec", "evil", "tezcatlipoca_aztec",
                new[] { "tezcatlipoca_aztec" }),
            new KingdomDef("kingdom_huoyun", "Huoyun", "Chinese Fiction", "evil", "demon_bull_king_chinese_fiction",
                new[] { "demon_bull_king_chinese_fiction", "lu_bu_chinese_fiction" }),
            new KingdomDef("kingdom_fomoir", "Fomoir", "Celtic", "evil", "balor_celtic",
                new[] { "balor_celtic" }),
            new KingdomDef("kingdom_druj", "Druj", "Persian", "evil", "angra_mainyu_persian",
                new[] { "angra_mainyu_persian" }),
            new KingdomDef("kingdom_sith", "Sith Empire", "Star Wars", "evil", "darth_sidious_starwars",
                new[] { "darth_sidious_starwars" }),
            new KingdomDef("kingdom_heresy", "Horus Heresy", "Warhammer 40k", "evil", "horus_lupercal_warhammer40k",
                new[] { "horus_lupercal_warhammer40k" }),
            new KingdomDef("kingdom_tiamat", "Tiamat's Domain", "Mesopotamian", "evil", "tiamat_mesopotamian",
                new[] { "tiamat_mesopotamian" }),
            new KingdomDef("kingdom_african_evil", "Nkai's Storm", "African", "evil", "nkai_african",
                new[] { "nkai_african" }),
            new KingdomDef("kingdom_dragonkin_god", "Dragonkin Divine Empire", "Dragonkin", "neutral", "dragon_god",
                new string[0]),
            new KingdomDef("kingdom_dragonkin_king", "Dragonkin Kingdom", "Dragonkin", "neutral", "dragon_king",
                new string[0]),
            new KingdomDef("kingdom_dragonkin_war", "Dragonkin Warband", "Dragonkin", "neutral", "dragon_superior",
                new string[0]),
            new KingdomDef("kingdom_dragonkin_sanctuary", "Dragonkin Sanctuary", "Dragonkin", "neutral", "dragon_elder",
                new string[0]),
            new KingdomDef("kingdom_dragonkin_settlement", "Dragonkin Settlement", "Dragonkin", "neutral", "dragon_adult",
                new string[0]),
            new KingdomDef("kingdom_dragonkin_village", "Half-Dragon Village", "Dragonkin", "neutral", "half_dragon",
                new string[0])
        };

        private static Dictionary<string, KingdomDef> _byId;

        public static KingdomDef Get(string kingdomId)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, KingdomDef>();
                for (int i = 0; i < Kingdoms.Count; i++)
                {
                    _byId[Kingdoms[i].KingdomId] = Kingdoms[i];
                }
            }

            KingdomDef result;
            return _byId.TryGetValue(kingdomId, out result) ? result : null;
        }

        public static List<KingdomDef> All()
        {
            return Kingdoms;
        }

        public static List<KingdomDef> GetByAlignment(string alignment)
        {
            List<KingdomDef> result = new List<KingdomDef>();
            for (int i = 0; i < Kingdoms.Count; i++)
            {
                if (string.Equals(Kingdoms[i].Alignment, alignment, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(Kingdoms[i]);
                }
            }
            return result;
        }

        public static List<KingdomDef> GetByMythos(string mythos)
        {
            List<KingdomDef> result = new List<KingdomDef>();
            for (int i = 0; i < Kingdoms.Count; i++)
            {
                if (string.Equals(Kingdoms[i].Mythos, mythos, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(Kingdoms[i]);
                }
            }
            return result;
        }

        public static string Resolve(string alignment, string mythos)
        {
            string target = (alignment + "|" + mythos).ToLowerInvariant();
            if (target == "good|greek") return "kingdom_olympus";
            if (target == "evil|greek") return "kingdom_tartarus";
            if (target == "good|norse") return "kingdom_asgard";
            if (target == "evil|norse") return "kingdom_jotunheim";
            if (target == "good|egyptian") return "kingdom_duat";
            if (target == "evil|egyptian") return "kingdom_duat_evil";
            if (target == "good|japanese") return "kingdom_takamagahara";
            if (target == "evil|japanese") return "kingdom_yomi";
            if (target == "good|chinese") return "kingdom_tiandiguo";
            if (target == "evil|chinese") return "kingdom_youdu";
            if (target == "good|hindu") return "kingdom_swarga";
            if (target == "evil|hindu") return "kingdom_lanka";
            if (target == "evil|cthulhu/lovecraft") return "kingdom_void";
            if (target == "evil|middle-earth") return "kingdom_angband";
            if (target == "evil|warhammer") return "kingdom_immaterium";
            if (target == "good|roman") return "kingdom_roman_pantheon";
            if (target == "good|slavic") return "kingdom_slavic_good";
            if (target == "evil|slavic") return "kingdom_chernobog";
            if (target == "good|aztec") return "kingdom_tollan";
            if (target == "evil|aztec") return "kingdom_mictlan";
            if (target == "good|mesopotamian") return "kingdom_babylon";
            if (target == "evil|mesopotamian") return "kingdom_tiamat";
            if (target == "good|chinese fiction") return "kingdom_shuilian";
            if (target == "evil|chinese fiction") return "kingdom_huoyun";
            if (target == "good|vodou") return "kingdom_vodou_good";
            if (target == "evil|star wars") return "kingdom_sith";
            if (target == "good|celtic") return "kingdom_tuatha";
            if (target == "evil|celtic") return "kingdom_fomoir";
            if (target == "good|persian") return "kingdom_persian_good";
            if (target == "evil|persian") return "kingdom_druj";
            if (target == "good|warhammer 40k") return "kingdom_imperium";
            if (target == "evil|warhammer 40k") return "kingdom_heresy";
            if (target == "evil|african") return "kingdom_african_evil";
            return "";
        }
    }
}
