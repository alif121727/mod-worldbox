#!/usr/bin/env python3
"""Static checks for the merged Mythos Realms source tree."""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "working" / "MythosRealms"
ERRORS = []
WARNINGS = []


def fail(msg):
    ERRORS.append(msg)


def warn(msg):
    WARNINGS.append(msg)


def read_all():
    files = list((ROOT / "Code").rglob("*.cs"))
    return {p: p.read_text(encoding="utf-8", errors="replace") for p in files}


def check_manifest():
    data = json.loads((ROOT / "mod.json").read_text())
    for key in ("name", "GUID", "author", "version", "description", "iconPath"):
        if not data.get(key):
            fail("mod.json missing " + key)
    if data.get("version") != "3.7.1":
        fail("mod.json version is not 3.7.1")
    if not (ROOT / data.get("iconPath", "")).is_file():
        fail("mod.json iconPath does not exist")


def check_syntax(sources):
    try:
        import tree_sitter
        import tree_sitter_c_sharp
    except Exception:
        warn("tree-sitter not installed; syntax check skipped")
        return
    parser = tree_sitter.Parser(tree_sitter.Language(tree_sitter_c_sharp.language()))
    for path, text in sources.items():
        tree = parser.parse(text.encode("utf-8"))
        if tree.root_node.has_error:
            fail("C# syntax error in " + str(path.relative_to(ROOT)))


def check_entry_points(sources):
    joined = "\n".join(sources.values())
    count = joined.count("BasicMod<")
    if count != 1:
        fail("expected exactly one BasicMod entry point, found %d" % count)
    for needle in ("DivineGodMod.Main.Load", "MythosRuntime.Initialize", "MythosRuntime.Reset"):
        if needle not in joined:
            fail("missing integration wiring: " + needle)


def check_deities(sources):
    data = sources[ROOT / "Code" / "Divine" / "DivineData.cs"]
    ids = re.findall(r'new DeityDef\(\s*\n\s*"([^"]+)"', data)
    if len(ids) != 119:
        fail("expected 119 deities, found %d" % len(ids))
    if len(set(ids)) != len(ids):
        fail("duplicate deity ids found")
    rows = re.findall(r'new DeityDef\(\s*\n\s*"([^"]+)",\s*"[^"]+",\s*"[^"]+",\s*"[^"]+",\s*[\d.]+f,\s*"([^"]+)",\s*"([^"]+)"', data)
    aligns = [row[2] for row in rows]
    if aligns.count("good") != 77 or aligns.count("evil") != 42:
        fail("expected 77 good + 42 evil deities, found %d good + %d evil" % (aligns.count("good"), aligns.count("evil")))
    required_new = {"poseidon_olympian", "hera_olympian", "demeter_olympian", "apollo_olympian", "aphrodite_olympian",
        "hephaestus_olympian", "dionysus_olympian", "hestia_olympian", "echidna_greek", "frigg_norse", "baldur_norse",
        "njord_norse", "heimdall_norse", "skadi_norse", "fenrir_norse", "nidhogg_norse", "horus_egyptian",
        "thoth_egyptian", "hathor_egyptian", "sekhmet_egyptian", "tsukuyomi_shinto", "raijin_shinto", "fujin_shinto",
        "ebisu_shinto", "ganesha_hindu", "durga_hindu", "hanuman_hindu", "lakshmi_hindu", "saraswati_hindu",
        "enlil_mesopotamian", "enki_mesopotamian", "ninhursag_mesopotamian", "cernunnos_celtic", "brigid_celtic"}
    missing_new = sorted(required_new - set(ids))
    if missing_new:
        fail("missing new v3.7.1 deities: " + ", ".join(missing_new))
    icons = ROOT / "GameResources" / "icons"
    missing = [i for i in ids if not (icons / (i + ".png")).is_file()]
    if missing:
        warn("missing deity icons: " + ", ".join(missing[:8]) + ("..." if len(missing) > 8 else ""))
    return ids


def check_guards(sources):
    joined = "\n".join(sources.values())
    for forbidden in ("health_multiplier", "damage_multiplier"):
        if forbidden in joined:
            fail("forbidden NML field used: " + forbidden)
    for marker in ("TODO", "FIXME", "PLACEHOLDER"):
        if marker in joined:
            warn("placeholder marker present: " + marker)
    traits = sources[ROOT / "Code" / "Divine" / "DivineTraits.cs"]
    powers = sources[ROOT / "Code" / "Divine" / "DivinePowers.cs"]
    if "AssetManager.traits.get" not in traits:
        fail("DivineTraits has no duplicate guard")
    if "AssetManager.powers.get" not in powers:
        fail("DivinePowers has no duplicate guard")


def check_forms(sources):
    forms = sources[ROOT / "Code" / "Divine" / "DivineForms.cs"]
    data = sources[ROOT / "Code" / "Divine" / "DivineData.cs"]
    tiamat = sources[ROOT / "Code" / "Divine" / "TiamatManager.cs"]
    joined = "\n".join(sources.values())
    if "hasTrait(DivineData.TiamatId)" in joined:
        fail("TiamatId is a deity id, not a trait id")
    if "TiamatTraitId" not in data or "TiamatTraitId" not in forms:
        fail("Divine forms do not use the Tiamat trait id")
    mythos = set(re.findall(r'new DeityDef\(\s*\n\s*"[^"]+",\s*"[^"]+",\s*"([^"]+)"', data))
    missing = sorted(m for m in mythos if '"' + m + '"' not in forms)
    if missing:
        fail("DivineForms has no palette for: " + ", ".join(missing))
    for rank in ("primordial", "outer_god", "father_of_gods"):
        if '"' + rank + '"' not in forms:
            fail("DivineForms does not recognise GodRank id: " + rank)
    for element in ("wind",):
        if '"' + element + '"' not in forms:
            fail("DivineForms has no visual for Dragonkin element: " + element)
    if "DragonkinManager.ShiftToDragon" not in tiamat:
        fail("TiamatManager does not use the native dragon form")

    main = sources[ROOT / "Code" / "Divine" / "Main.cs"]
    traits_at = main.find("DragonkinTraits.Register()")
    manager_at = main.find("DragonkinManager.Initialize()")
    if traits_at < 0 or manager_at < 0 or traits_at > manager_at:
        fail("Dragonkin traits must register before existing dragons are adopted")

    visual = sources[ROOT / "Code" / "Divine" / "Dragonkin" / "DragonkinVisual.cs"]
    if "DragonkinEvolution.OnKill(attacker, target)" in visual and "if (!target.isAlive())" not in visual:
        fail("Dragonkin kill counter is not guarded by target death")

    for path in (
        ROOT / "Code" / "Divine" / "Dragonkin" / "DragonkinSummoner.cs",
        ROOT / "Code" / "Divine" / "Dragonkin" / "BroodSummoner.cs",
    ):
        if "DragonkinManager.TraitId" not in sources[path]:
            fail("Dragonkin spawn path does not add the shapeshift core: " + path.name)

    tabs = sources[ROOT / "Code" / "Divine" / "DivineTabs.cs"]
    if "DragonkinRanks.GroupNames()" not in tabs:
        fail("Dragonkin tab does not use the rank/brood/utility group layout")
    ranks = sources[ROOT / "Code" / "Divine" / "Dragonkin" / "DragonkinRank.cs"]
    for group in ("Brood", "Dragonkin Powers"):
        if '"' + group + '"' not in ranks:
            fail("Dragonkin group layout is missing group: " + group)


def check_locale():
    locale = json.loads((ROOT / "Locales" / "en.json").read_text())
    if len(locale) < 532:
        fail("merged locale has fewer than 532 keys: %d" % len(locale))


def check_bridge():
    bridge = (ROOT / "Code" / "Integration" / "MythosDivineBridge.cs").read_text()
    for deity in ("thor_asgard", "amaterasu_shinto", "anubis_egyptian", "artemis_greek", "khorne_chaos"):
        if deity not in bridge:
            fail("bridge missing patron deity: " + deity)
    for hook in ("TryElevate", "MarkArtifact", "OnDungeonCleared"):
        if hook not in bridge:
            fail("bridge missing hook: " + hook)


def main():
    if not ROOT.is_dir():
        print("FAIL: merged tree not found at " + str(ROOT))
        return 1
    sources = read_all()
    check_manifest()
    check_syntax(sources)
    check_entry_points(sources)
    ids = check_deities(sources)
    check_guards(sources)
    check_forms(sources)
    check_locale()
    check_bridge()

    print("files:", len(sources))
    print("deities:", len(ids))
    print("assets:", len(list((ROOT / "GameResources").rglob("*.*"))))
    print("errors:", len(ERRORS))
    print("warnings:", len(WARNINGS))
    for e in ERRORS:
        print("ERROR:", e)
    for w in WARNINGS:
        print("WARN:", w)
    return 1 if ERRORS else 0


if __name__ == "__main__":
    sys.exit(main())
