#!/usr/bin/env python3
"""Static checks for DivineData.cs and Locales/en.json.

This does not replace the C# compile-check; it catches data-level mistakes
(duplicate ids, missing locale keys, wrong id prefixes) that the compiler
cannot see.
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
DATA = ROOT / "DivineGodMod" / "DivineData.cs"
LOCALE = ROOT / "DivineGodMod" / "Locales" / "en.json"

EXPECTED_DEITIES = 33
MIN_MYTHOS = 16


def fail(message):
    print("FAIL: " + message)
    return 1


def main():
    source = DATA.read_text(encoding="utf-8")
    blocks = source.split("new DeityDef(")[1:]
    deities = []
    for block in blocks:
        match = re.match(r'\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"', block)
        if match:
            deities.append(match.groups())

    if len(deities) != EXPECTED_DEITIES:
        return fail("expected %d deities, found %d" % (EXPECTED_DEITIES, len(deities)))

    ids = [d[0] for d in deities]
    if len(set(ids)) != len(ids):
        return fail("duplicate deity ids")

    mythos = sorted({d[2] for d in deities})
    if len(mythos) < MIN_MYTHOS:
        return fail("expected at least %d mythologies, found %d: %s" % (MIN_MYTHOS, len(mythos), mythos))

    locale = json.loads(LOCALE.read_text(encoding="utf-8"))
    missing = []
    for deity_id, name, mythos_name in deities:
        for key in (
            "trait_divine_" + deity_id,
            "trait_divine_" + deity_id + "_info",
            "summon_" + deity_id,
            "summon_" + deity_id + "_description",
        ):
            if key not in locale:
                missing.append(key)
        if not name or not mythos_name:
            return fail("empty name or mythos for " + deity_id)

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

    print("OK: %d deities, %d mythologies, %d locale keys" % (len(deities), len(mythos), len(locale)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
