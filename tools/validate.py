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
KINGDOMS = ROOT / "DivineGodMod" / "DivineKingdomData.cs"

EXPECTED_DEITIES = 75
MIN_MYTHOS = 19
EXPECTED_GOOD = 46
EXPECTED_EVIL = 29
DEITY_RE = re.compile(
    r'"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*([0-9.]+)f\s*,\s*"([^"]+)"\s*,'
    r'\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*DivineAttackEffect\.(\w+)\s*,\s*DivineSummonEffect\.(\w+)',
    re.MULTILINE,
)

KINGDOM_RE = re.compile(
    r'new KingdomDef\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*new\[\]\s*\{([^}]*)\}\)',
    re.S,
)
RESOLVE_RE = re.compile(r'if \(target == "([^"]+)"\) return "([^"]+)";')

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
        if attack == "None" and deity_id not in {"isis_egyptian", "nuwa_chinese"}:
            return fail("deity has no attack effect: " + deity_id)
        if deity_id in FEMALE_IDS and gender != "female":
            return fail("mythological female marked male: " + deity_id)
        if deity_id not in FEMALE_IDS and gender != "male":
            return fail("unexpected female gender: " + deity_id)
        if float(scale) <= 0:
            return fail("invalid scale for " + deity_id)

    good = [d for d in deities if d[6] == "good"]
    evil = [d for d in deities if d[6] == "evil"]
    if len(good) != EXPECTED_GOOD or len(evil) != EXPECTED_EVIL:
        return fail("expected %d good + %d evil, found %d good + %d evil" % (EXPECTED_GOOD, EXPECTED_EVIL, len(good), len(evil)))

    kingdom_source = KINGDOMS.read_text(encoding="utf-8")
    kingdom_rows = KINGDOM_RE.findall(kingdom_source)
    if len(kingdom_rows) != 32:
        return fail("expected 32 divine kingdoms, found %d" % len(kingdom_rows))
    kingdom_by_id = {}
    member_to_kingdom = {}
    for kingdom_id, display, mythos_name, alignment, capital, members_text in kingdom_rows:
        members = re.findall(r'"([^"]+)"', members_text)
        if not members:
            return fail("kingdom has no members: " + kingdom_id)
        if capital not in members:
            return fail("capital not in members: " + kingdom_id)
        if kingdom_id in kingdom_by_id:
            return fail("duplicate kingdom id: " + kingdom_id)
        kingdom_by_id[kingdom_id] = (alignment, mythos_name, capital, members)
        for member in members:
            if member in member_to_kingdom:
                return fail("deity in multiple kingdoms: " + member)
            member_to_kingdom[member] = kingdom_id

    if len(member_to_kingdom) != EXPECTED_DEITIES:
        return fail("kingdoms cover %d deities, expected %d" % (len(member_to_kingdom), EXPECTED_DEITIES))
    for deity_id in ids:
        if deity_id not in member_to_kingdom:
            return fail("deity missing from kingdom table: " + deity_id)

    resolve = dict(RESOLVE_RE.findall(kingdom_source))
    for deity_id, name, mythos_name, species, scale, gender, alignment, attack_anim, summon_anim, attack, summon in deities:
        target = (alignment + "|" + mythos_name).lower()
        if target not in resolve:
            return fail("kingdom resolver missing target: " + target)
        kingdom_id = resolve[target]
        if kingdom_id not in kingdom_by_id:
            return fail("resolver points to unknown kingdom: " + kingdom_id)
        if member_to_kingdom.get(deity_id) != kingdom_id:
            return fail("deity mapped to wrong kingdom: " + deity_id)

    if "public string KingdomId;" not in source:
        return fail("DeityDef has no KingdomId field")

    expected_good = {
        "ares_greek": "kingdom_olympus",
        "veles_slavic": "kingdom_slavic_good",
        "hel_norse": "kingdom_asgard",
        "mictlantecuhtli_aztec": "kingdom_tollan",
        "ammit_egyptian": "kingdom_duat",
    }
    for deity_id, kingdom_id in expected_good.items():
        row = next((d for d in deities if d[0] == deity_id), None)
        if row is None:
            return fail("missing reclassified deity: " + deity_id)
        if row[6] != "good":
            return fail("expected good alignment for " + deity_id)
        if member_to_kingdom.get(deity_id) != kingdom_id:
            return fail("wrong kingdom for " + deity_id + ": " + str(member_to_kingdom.get(deity_id)))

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
        "divine_good_tab",
        "divine_good_tab_desc",
        "divine_evil_tab",
        "divine_evil_tab_desc",
        "divine_holy_war",
        "divine_holy_war_description",
        "dragonkin",
        "dragonkin_hybrid",
        "trait_dragonkin_core",
        "trait_dragonkin_core_info",
        "trait_dragonkin_hybrid",
        "trait_dragonkin_hybrid_info",
        "trait_dragonkin_tiamat_lineage",
        "trait_dragonkin_tiamat_lineage_info",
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

    combat = ROOT / "DivineGodMod" / "DivineCombat.cs"
    if not combat.exists():
        return fail("missing DivineCombat.cs")
    combat_source = combat.read_text(encoding="utf-8")
    for marker in ("enum DivineRank", "enum DivineAuthority", "TryWrath", "TryDuel", "divine_duelist"):
        if marker not in combat_source:
            return fail("Divine combat layer missing marker: " + marker)
    if "Sakuga" in combat_source or "CombatGods" in combat_source:
        return fail("Divine combat layer must not depend on Combat Gods")
    core_source = (ROOT / "DivineGodMod" / "DivineTraits.cs").read_text(encoding="utf-8")
    if "DivineCombat.Tick" not in core_source:
        return fail("divine_core does not run DivineCombat.Tick")
    if "DivineCombat.OnSummon" not in (ROOT / "DivineGodMod" / "DivineSummoner.cs").read_text(encoding="utf-8"):
        return fail("DivineSummoner does not call DivineCombat.OnSummon")

    dragonkin = ROOT / "DivineGodMod" / "DragonkinManager.cs"
    if not dragonkin.exists():
        return fail("missing DragonkinManager.cs")
    dragonkin_source = dragonkin.read_text(encoding="utf-8")
    for marker in ("TraitId = \"dragonkin_core\"", "LineageTraitId = \"dragonkin_tiamat_lineage\"", "race = \"dragon\"", "ShiftTo", "FormId"):
        if marker not in dragonkin_source:
            return fail("Dragonkin manager missing marker: " + marker)
    tiamat_source = (ROOT / "DivineGodMod" / "TiamatManager.cs").read_text(encoding="utf-8")
    if "DragonkinManager.ShiftTo" not in tiamat_source:
        return fail("TiamatManager does not use DragonkinManager.ShiftTo")
    if "hasTrait(DivineData.TiamatId)" in tiamat_source or "hasTrait(DivineData.TiamatId)" in dragonkin_source:
        return fail("Tiamat is checked with a deity id instead of TiamatTraitId")
    if "TiamatTraitId" not in source:
        return fail("DivineData has no TiamatTraitId")
    main_source = (ROOT / "DivineGodMod" / "Main.cs").read_text(encoding="utf-8")
    if "DragonkinManager.Initialize" not in main_source:
        return fail("Main does not initialize DragonkinManager")
    if "DragonkinManager.Tick" not in core_source:
        return fail("dragonkin_core does not run DragonkinManager.Tick")

    bridge = ROOT / "DivineGodMod" / "CombatGodsBridge.cs"
    if not bridge.exists():
        return fail("missing CombatGodsBridge.cs")
    bridge_source = bridge.read_text(encoding="utf-8")
    for marker in ("sakuga_tier_god", "sakuga_school_", "public static void Apply"):
        if marker not in bridge_source:
            return fail("Combat Gods bridge missing marker: " + marker)
    summoner_source = (ROOT / "DivineGodMod" / "DivineSummoner.cs").read_text(encoding="utf-8")
    if "CombatGodsBridge.Apply" not in summoner_source:
        return fail("DivineSummoner does not call CombatGodsBridge.Apply")
    companion = ROOT / "CombatGods" / "mod.json"
    if companion.exists() and "TURBO_SAKUGA" not in companion.read_text(encoding="utf-8"):
        return fail("CombatGods/mod.json is not the expected companion")

    trait_source = TRAITS.read_text(encoding="utf-8")
    if "action_attack_target" not in trait_source:
        return fail("DivineTraits.cs never assigns action_attack_target")
    if "DivineEffects.RunAttack" not in trait_source:
        return fail("DivineTraits.cs does not call DivineEffects.RunAttack")

    print("OK: %d deities (%d good + %d evil), %d mythologies, 32 kingdoms, %d locale keys, %d icons" % (
        len(deities), len(good), len(evil), len(mythos), len(locale), len(icons)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
