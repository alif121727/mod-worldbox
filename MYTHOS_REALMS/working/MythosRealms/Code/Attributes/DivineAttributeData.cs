using System;
using System.Collections.Generic;

namespace DivineGodMod
{
    /// <summary>Rank baselines and mythos/name affinity lookup for the attribute system.</summary>
    public static class DivineAttributeData
    {
        public sealed class Baseline
        {
            public float Str;
            public float Agi;
            public float Vit;
            public float Int;
            public float Wis;
            public float Cha;
            public float Primary;
            public float Secondary;

            public Baseline(float str, float agi, float vit, float intel, float wis, float cha,
                float primary, float secondary)
            {
                Str = str;
                Agi = agi;
                Vit = vit;
                Int = intel;
                Wis = wis;
                Cha = cha;
                Primary = primary;
                Secondary = secondary;
            }
        }

        private static readonly Dictionary<string, Baseline> GodRanks = new Dictionary<string, Baseline>
        {
            { "father_of_gods", new Baseline(100f, 90f, 100f, 95f, 90f, 100f, 100f, 100f) },
            { "outer_god", new Baseline(85f, 70f, 100f, 100f, 100f, 60f, 100f, 80f) },
            { "primordial", new Baseline(95f, 70f, 95f, 95f, 90f, 80f, 95f, 60f) },
            { "sovereign", new Baseline(80f, 75f, 80f, 80f, 80f, 85f, 85f, 45f) },
            { "major", new Baseline(70f, 70f, 70f, 70f, 70f, 70f, 75f, 35f) },
            { "strong", new Baseline(60f, 60f, 60f, 60f, 60f, 60f, 65f, 30f) },
            { "lesser", new Baseline(45f, 45f, 45f, 45f, 45f, 45f, 50f, 25f) },
            { "demigod", new Baseline(35f, 35f, 35f, 35f, 35f, 35f, 40f, 20f) }
        };

        private static readonly Dictionary<string, Baseline> DragonkinBaselines = new Dictionary<string, Baseline>
        {
            { DragonkinRanks.God, new Baseline(100f, 90f, 100f, 90f, 85f, 90f, 100f, 80f) },
            { DragonkinRanks.King, new Baseline(85f, 80f, 85f, 80f, 75f, 85f, 90f, 50f) },
            { DragonkinRanks.Superior, new Baseline(75f, 70f, 75f, 70f, 65f, 70f, 80f, 40f) },
            { DragonkinRanks.Elder, new Baseline(65f, 60f, 65f, 70f, 70f, 65f, 70f, 35f) },
            { DragonkinRanks.Adult, new Baseline(55f, 55f, 55f, 55f, 55f, 55f, 60f, 30f) },
            { DragonkinRanks.Half, new Baseline(40f, 45f, 40f, 40f, 40f, 40f, 45f, 20f) }
        };

        // The lookup is deliberately name-based so every deity already present in
        // DivineData receives a themed affinity without adding one constructor field per deity.
        private static readonly Dictionary<string, string> DeityElement = BuildDeityElements();

        private static Dictionary<string, string> BuildDeityElements()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            Add(result, "zeus", "lightning"); Add(result, "jupiter", "lightning");
            Add(result, "thor", "lightning"); Add(result, "perun", "lightning");
            Add(result, "raijin", "lightning"); Add(result, "indra", "lightning");
            Add(result, "shango", "lightning"); Add(result, "marduk", "lightning");
            Add(result, "sigmar", "divine"); Add(result, "poseidon", "water");
            Add(result, "neptune", "water"); Add(result, "njord", "water");
            Add(result, "varuna", "water"); Add(result, "tlaloc", "water");
            Add(result, "enki", "water"); Add(result, "sobek", "water");
            Add(result, "anahita", "water"); Add(result, "manannan", "water");
            Add(result, "tiamat", "water"); Add(result, "hades", "shadow");
            Add(result, "pluto", "shadow"); Add(result, "hel", "shadow");
            Add(result, "anubis", "shadow"); Add(result, "izanami", "shadow");
            Add(result, "tsukuyomi", "light"); Add(result, "tezcatlipoca", "shadow");
            Add(result, "ereshkigal", "shadow"); Add(result, "morrigan", "shadow");
            Add(result, "chernobog", "shadow"); Add(result, "angra_mainyu", "shadow");
            Add(result, "baron_samedi", "shadow"); Add(result, "vader", "shadow");
            Add(result, "sauron", "shadow"); Add(result, "loki", "shadow");
            Add(result, "athena", "divine"); Add(result, "minerva", "divine");
            Add(result, "jade_emperor", "divine"); Add(result, "brahma", "divine");
            Add(result, "izanagi", "divine"); Add(result, "horus", "divine");
            Add(result, "tyr", "divine"); Add(result, "guan_yu", "divine");
            Add(result, "durga", "divine"); Add(result, "ahura_mazda", "divine");
            Add(result, "emperor_mankind", "divine"); Add(result, "apollo", "light");
            Add(result, "amaterasu", "light"); Add(result, "baldr", "light"); Add(result, "baldur", "light");
            Add(result, "isis", "light"); Add(result, "osiris", "light");
            Add(result, "brigid", "fire"); Add(result, "lugh", "light");
            Add(result, "mithra", "light"); Add(result, "erzulie", "light");
            Add(result, "luke", "light"); Add(result, "yoda", "light");
            Add(result, "galadriel", "light"); Add(result, "vishnu", "light");
            Add(result, "huitzilopochtli", "fire"); Add(result, "ares", "fire");
            Add(result, "hephaestus", "fire"); Add(result, "surtur", "fire");
            Add(result, "agni", "fire"); Add(result, "sekhemet", "fire"); Add(result, "sekhmet", "fire");
            Add(result, "shiva", "fire"); Add(result, "khorne", "fire");
            Add(result, "smaug", "fire"); Add(result, "ogun", "fire");
            Add(result, "vulcan", "fire"); Add(result, "svarog", "fire");
            Add(result, "nezha", "fire"); Add(result, "seth", "chaos");
            Add(result, "azathoth", "chaos"); Add(result, "nyarlathotep", "chaos");
            Add(result, "melkor", "chaos"); Add(result, "morgoth", "chaos");
            Add(result, "tzeentch", "arcane"); Add(result, "odin", "arcane");
            Add(result, "thoth", "arcane"); Add(result, "papa_legba", "arcane");
            Add(result, "eshu", "chaos"); Add(result, "cthulhu", "chaos");
            Add(result, "dagon", "water"); Add(result, "yog_sothoth", "arcane");
            Add(result, "shub_niggurath", "nature"); Add(result, "nyx", "shadow");
            Add(result, "erebus", "shadow"); Add(result, "gaia", "nature");
            Add(result, "demeter", "nature"); Add(result, "artemis", "nature");
            Add(result, "diana", "nature"); Add(result, "freya", "nature");
            Add(result, "freyr", "nature"); Add(result, "skadi", "ice");
            Add(result, "inari", "nature"); Add(result, "nuwa", "nature");
            Add(result, "xipe_totec", "nature"); Add(result, "dagda", "nature");
            Add(result, "cernunnos", "nature"); Add(result, "oshun", "water");
            Add(result, "damballa", "wind"); Add(result, "hermes", "wind");
            Add(result, "mercury", "wind"); Add(result, "susanoo", "wind");
            Add(result, "fujin", "wind"); Add(result, "enlil", "wind");
            Add(result, "quetzalcoatl", "wind"); Add(result, "sun_wukong", "wind");
            Add(result, "hanuman", "wind"); Add(result, "pangu", "earth");
            Add(result, "geb", "earth"); Add(result, "jormungandr", "poison");
            Add(result, "nurgle", "poison"); Add(result, "slaanesh", "shadow");
            Add(result, "dionysus", "nature"); Add(result, "aphrodite", "light");
            Add(result, "hera", "divine"); Add(result, "chandra", "light");
            Add(result, "vayu", "wind"); Add(result, "yama", "shadow");
            Add(result, "kali", "shadow"); Add(result, "ganesha", "earth");
            Add(result, "mitra", "light"); Add(result, "surya", "fire");
            Add(result, "the_morrigan", "shadow"); Add(result, "ceridwen", "arcane");
            Add(result, "frigg", "light"); Add(result, "heimdall", "light");
            Add(result, "hathor", "light"); Add(result, "lakshmi", "light");
            Add(result, "saraswati", "arcane"); Add(result, "ninhursag", "earth");
            Add(result, "nidhogg", "poison"); Add(result, "fenrir", "chaos");
            Add(result, "echidna", "poison"); Add(result, "enlil", "wind");
            Add(result, "njord", "water"); Add(result, "skadi", "ice");
            Add(result, "fujin", "wind"); Add(result, "raijin", "lightning");
            Add(result, "hanuman", "wind"); Add(result, "durga", "divine");
            Add(result, "dionysus", "nature"); Add(result, "aphrodite", "light");
            Add(result, "hera", "divine"); Add(result, "hephaestus", "fire");
            Add(result, "apollo", "light"); Add(result, "hestia", "fire");
            Add(result, "demeter", "nature"); Add(result, "poseidon", "water");
            Add(result, "cernunnos", "nature"); Add(result, "enki", "water");
            Add(result, "horus", "light"); Add(result, "thoth", "arcane");
            Add(result, "mabon", "nature");
            return result;
        }

        private static void Add(Dictionary<string, string> target, string key, string value)
        {
            if (!target.ContainsKey(key))
            {
                target[key] = value;
            }
        }


        private static readonly Dictionary<string, string> MythosFallback = new Dictionary<string, string>
        {
            { "Greek", "divine" }, { "Norse", "arcane" }, { "Egyptian", "light" },
            { "Japanese", "light" }, { "Chinese", "divine" }, { "Hindu", "divine" },
            { "Cthulhu", "chaos" }, { "Lovecraft", "chaos" }, { "Middle-earth", "shadow" },
            { "Warhammer", "fire" }, { "Roman", "divine" }, { "Slavic", "lightning" },
            { "Aztec", "wind" }, { "Mesopotamian", "water" }, { "Chinese Fiction", "wind" },
            { "Celtic", "nature" }, { "Persian", "light" }, { "Star Wars", "lightning" },
            { "Vodou", "shadow" }, { "African", "lightning" }, { "Warhammer 40k", "divine" }
        };

        public static Baseline ForGodRank(string rankId)
        {
            Baseline value;
            return !string.IsNullOrEmpty(rankId) && GodRanks.TryGetValue(rankId, out value)
                ? value
                : GodRanks["demigod"];
        }

        public static Baseline ForDragonkinRank(string rankId)
        {
            Baseline value;
            return !string.IsNullOrEmpty(rankId) && DragonkinBaselines.TryGetValue(rankId, out value)
                ? value
                : DragonkinBaselines[DivineGodMod.DragonkinRanks.Half];
        }

        public static string PrimaryElement(DeityDef deity)
        {
            if (deity == null)
            {
                return "divine";
            }
            string id = (deity.DeityId ?? string.Empty).ToLowerInvariant();
            foreach (KeyValuePair<string, string> pair in DeityElement)
            {
                if (id.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                {
                    return pair.Value;
                }
            }
            string fallback;
            if (!string.IsNullOrEmpty(deity.Mythos) && MythosFallback.TryGetValue(deity.Mythos, out fallback))
            {
                return fallback;
            }
            return ElementFromAttack(deity.AttackEffect);
        }

        public static string SecondaryElement(DeityDef deity, string primary)
        {
            if (deity == null)
            {
                return string.Empty;
            }
            string id = (deity.DeityId ?? string.Empty).ToLowerInvariant();
            if (id.IndexOf("tiamat", StringComparison.Ordinal) >= 0) return "chaos";
            if (id.IndexOf("shiva", StringComparison.Ordinal) >= 0) return "chaos";
            if (id.IndexOf("zeus", StringComparison.Ordinal) >= 0) return "divine";
            if (id.IndexOf("ra_", StringComparison.Ordinal) >= 0) return "light";
            if (id.IndexOf("odin", StringComparison.Ordinal) >= 0) return "lightning";
            if (id.IndexOf("athena", StringComparison.Ordinal) >= 0) return "arcane";
            if (id.IndexOf("hades", StringComparison.Ordinal) >= 0) return "chaos";
            if (id.IndexOf("thor", StringComparison.Ordinal) >= 0) return "earth";
            if (id.IndexOf("poseidon", StringComparison.Ordinal) >= 0) return "earth";
            if (id.IndexOf("sauron", StringComparison.Ordinal) >= 0) return "fire";
            if (id.IndexOf("melkor", StringComparison.Ordinal) >= 0) return "shadow";
            if (id.IndexOf("cthulhu", StringComparison.Ordinal) >= 0) return "shadow";
            if (id.IndexOf("azathoth", StringComparison.Ordinal) >= 0) return "shadow";
            if (id.IndexOf("emperor_mankind", StringComparison.Ordinal) >= 0) return "light";
            if (primary == "light") return "fire";
            return "arcane";
        }

        private static string ElementFromAttack(DivineAttackEffect effect)
        {
            switch (effect)
            {
                case DivineAttackEffect.Lightning: return "lightning";
                case DivineAttackEffect.PoisonMist:
                case DivineAttackEffect.PlagueCloud: return "poison";
                case DivineAttackEffect.FearWave:
                case DivineAttackEffect.MadnessPulse:
                case DivineAttackEffect.SoulDrain:
                case DivineAttackEffect.DarkCorruption: return "shadow";
                case DivineAttackEffect.BlackFlame: return "black";
                case DivineAttackEffect.DragonBreath: return "fire";
                case DivineAttackEffect.BoneSpikes: return "earth";
                default: return "divine";
            }
        }
    }
}
