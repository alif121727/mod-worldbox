# MYTHOS REALMS — Divine Civilization

Working area for the audit and integration of **Divine God Mod 2.9.1** and **Fantasy Realms 2.5.0**.

Current status: **v3.7.0 source update — 85 good/evil deities, seven-rank hierarchy with Zeus as Father of Gods, 66 Dragonkin rank-element summons in their own tab, native-animated dragon/reptiloid Dragonkin bodies with elemental tints, Dragonkin vassals of Olympus, elemental auras, and Primordial Combat Gods power. Runtime testing is still blocked without a live WorldBox 0.51.2 install.**

## Install

Extract `MythosRealms-3.7.0.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Combat Gods is bundled because the deities use its tier, school, tactical AI, duel, Divine Arts, and God-ability systems. If Combat Gods is missing, Mythos Realms falls back to its own simpler Divine Combat aura and the new procedural summon/death effects still run.

## Layout

- `originals/DivineGod/DivineGodMod` — untouched Divine source.
- `originals/FantasyRealms/Fantasy Realms` — untouched Fantasy source.
- `backups/` — source archives.
- `docs/` — audit, status, tests, and conflict reports.
- `evidence/` — hashes, API usage, Harmony target list.
- `working/MythosRealms/` — merged mod source and assets.
- `tests/` — static validation.
- `release/` — `MythosRealms-3.7.0.zip`, checksum, and release notes.

## Read first

1. `docs/00_SOURCE_AUDIT.md`
2. `docs/01_FEATURE_INVENTORY.md`
3. `docs/02_COMPATIBILITY_MATRIX.md`
4. `docs/03_CONFLICT_REPORT.md`
5. `docs/PROJECT_STATUS.md`
6. `docs/04_INTEGRATION.md`
7. `docs/NEXT_ACTIONS.md`

Published at https://github.com/alif121727/mod-worldbox/releases/tag/v3.2.0. The 3.3.0 source update is prepared for a new release. No game installation change has been made.
