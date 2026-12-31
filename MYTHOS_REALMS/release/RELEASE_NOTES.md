# Mythos Realms 3.0.0 — Divine Civilization

Released 2026-12-31.

## Release

https://github.com/alif121727/mod-worldbox/releases/tag/v3.0.0

## Contents

- `MythosRealms-3.0.0.zip` — install into `WorldBox/Mods/`; NML compiles `Code/` on startup.
- `SHA256SUMS.txt` — archive checksum.
- SHA-256: `7e1f66a3114202c9d48f95eb4b08f7eb918afff634dca63b40f3348fe897a97e`

## Merged content

- Divine God 2.9.1: 75 deities, 32 divine kingdoms, 75 summon powers, Dragonkin, Tiamat forms, Divine combat, 96 traits.
- Fantasy Realms 2.5.0: 10 guilds, 42 buildings, 21 castles, 31 professions, 13 hero classes, 7 magic schools, 104 weapons, 27 armor pieces, 32 goods, 6 rarities, 41 world systems, 39 Harmony patches.
- Integration: patron-to-deity aspects, Temple Order Chronicle, Divine Champion at level 31, domain-to-school mapping, divine artifacts, dungeon Chronicle, persisted divine kingdom IDs, world-reset cleanup, idempotent registration.

## Verification performed

- 119 C# files parse without syntax errors (tree-sitter).
- 75 unique deity IDs; 75 deity icons present.
- 532 locale keys (417 Divine + 115 Fantasy, zero overwrite).
- One `BasicMod` entry point.
- Manifest and locale JSON valid.
- Release ZIP extracts with 119 C# files, 6,008 assets, root `mod.json`, and icon.

## Not verified

- No WorldBox 0.51.x runtime or assemblies in this workspace, so compile against the real game, startup, save/load, UI layout, and performance remain untested.
- The supplied full Fantasy archive is incomplete/corrupt in this workspace (part1 absent, part2 not a standalone ZIP). 6,008 readable assets were imported; the complete visual asset set is not proven.
