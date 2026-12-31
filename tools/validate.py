#!/usr/bin/env python3
"""Static checks for DivineData.cs, Locales/en.json, and icon files.

This does not replace the C# compile-check; it catches data-level mistakes
(duplicate ids, missing locale keys, wrong id prefixes, missing icons) that the
compiler cannot see.
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
DATA = ROOT / "DivineGodMod" / "DivineData.cs"
LOCALE = ROOT / "DivineGodMod" / "Locales" / "en.json"
ICONS = ROOT / "DivineGodMod" / "GameResources" / "icons"
TRAITS = ROOT / "DivineGodMod" / "DivineTraits.cs"

EXPECTED_DEITIES = 75
MIN_MYTHOS = 19
DEITY_RE = re.compile(
    r'"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*([0-9.]+)f\s*,\s*"([^"]+)"\s*,'
    r'\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*DivineAttackEffect\.(\w+)\s*,\s*DivineSummonEffect\.(\w+)',
    re.MULTILINE,
)

FEMALE_IDS = {
    "athena_olympian",
    "isis_egyptian",
    "amaterasu_shinto",
    "nuwa_chinese",
    "tiamat_mesopotamian",
    "freya_norse",
    "artemis_greek",
    "inari_shinto",
    "morrigan_celtic",
    "ishtar_mesopotamian",
    "hel_norse",
    "izanami_shinto",
    "eris_greek",
    "ammit_egyptian",
}


def fail(message):
    print("FAIL: " + message)
    return 1


def main():
    source = DATA.read_text(encoding="utf-8")
    deities = DEITY_RE.findall(source)
    if len(deities) != EXPECTED_DEITIES:
        return fail("expected %d deities, found %d" % (EXPECTED_DEITIES, len(deities)))

    ids = [d[0] for d in deities]
    if len(set(ids)) != len(ids):
        return fail("duplicate deity ids")

    mythos = sorted({d[2] for d in deities})
    if len(mythos) < MIN_MYTHOS:
        return fail("expected at least %d mythologies, found %d: %s" % (MIN_MYTHOS, len(mythos), mythos))

    for deity_id, name, mythos_name, species, scale, gender, alignment, attack_anim, summon_anim, attack, summon in deities:
        if not name or not mythos_name or not species:
            return fail("empty name, mythos, or species for " + deity_id)
        if alignment not in ("good", "evil"):
            return fail("invalid alignment for " + deity_id + ": " + alignment)
        if gender not in ("male", "female"):
            return fail("invalid gender for " + deity_id + ": " + gender)
        if not attack_anim or not summon_anim:
            return fail("missing animation id for " + deity_id)
        if attack == "None":
            return fail("deity has no attack effect: " + deity_id)
        if deity_id in FEMALE_IDS and gender != "female":
            return fail("mythological female marked male: " + deity_id)
        if deity_id not in FEMALE_IDS and gender != "male":
            return fail("unexpected female gender: " + deity_id)
        if float(scale) <= 0:
            return fail("invalid scale for " + deity_id)

    good = [d for d in deities if d[6] == "good"]
    evil = [d for d in deities if d[6] == "evil"]
    if len(good) != 41 or len(evil) != 34:
        return fail("expected 41 good + 34 evil, found %d good + %d evil" % (len(good), len(evil)))

    locale = json.loads(LOCALE.read_text(encoding="utf-8"))
    missing = []
    for deity_id, name, mythos_name, species, scale, gender, alignment, attack_anim, summon_anim, attack, summon in deities:
        for key in (
            "trait_divine_" + deity_id,
            "trait_divine_" + deity_id + "_info",
            "summon_" + deity_id,
            "summon_" + deity_id + "_description",
        ):
            if key not in locale:
                missing.append(key)

    if missing:
        return fail("missing locale keys: " + ", ".join(missing))

    for key in (
        "trait_divine_core",
        "trait_divine_core_info",
        "divine_gods_tab",
        "divine_gods_tab_desc",
    ):
        if key not in locale:
            return fail("missing core locale key: " + key)

    icons = list(ICONS.glob("*.png"))
    if len(icons) != EXPECTED_DEITIES:
        return fail("expected %d icons, found %d" % (EXPECTED_DEITIES, len(icons)))
    icon_names = {p.stem for p in icons}
    for deity_id in ids:
        if deity_id not in icon_names:
            return fail("missing icon for " + deity_id)

    trait_source = TRAITS.read_text(encoding="utf-8")
    if "action_attack_target" not in trait_source:
        return fail("DivineTraits.cs never assigns action_attack_target")
    if "DivineEffects.RunAttack" not in trait_source:
        return fail("DivineTraits.cs does not call DivineEffects.RunAttack")

    print("OK: %d deities, %d mythologies, %d locale keys, %d icons" % (
        len(deities), len(mythos), len(locale), len(icons)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
