# Mythos Realms 3.0.1 — WorldBox 0.51.2 compile fix

Released 2026-12-31.

## Release

https://github.com/alif121727/mod-worldbox/releases/tag/v3.0.1

## Contents

- `MythosRealms-3.0.1.zip` — install into `WorldBox/Mods/`; NML compiles `Code/` on startup.
- `SHA256SUMS.txt` — archive checksum.
- SHA-256: `18878e1e6d7fd5ff5ac700f0b7b8b8c4b91deec0d209e9830b9312dd12a3fa07`

## Fixed

WorldBox 0.51.2 removed `ActorAsset.race`. The 3.0.0 build failed to compile with:

```text
Code\Divine\DragonkinManager.cs(195,51): error CS1061: 'ActorAsset' does not contain a definition for 'race'
Code\Divine\DragonkinManager.cs(216,63): error CS1061: 'ActorAsset' does not contain a definition for 'race'
Code\Divine\DragonkinManager.cs(352,18): error CS1061: 'ActorAsset' does not contain a definition for 'race'
```

3.0.1:

- Detects dragons by species id, with a reflection fallback for older games that still have `race`.
- Replaces the direct `form.race = "dragon"` assignment with a reflection helper.
- Uses `name_taxonomic_species` when the old `race` member is unavailable.
- Keeps the Dragonkin and Tiamat content; no feature was removed.

## Install

Extract so the final path is exactly:

```text
WorldBox/Mods/MythosRealms/mod.json
```

Do not leave the ZIP wrapper:

```text
WorldBox/Mods/MythosRealms-3.0.1/MythosRealms/mod.json
```

## Merged content

- Divine God 2.9.1: 75 deities, 32 divine kingdoms, 75 summon powers, Dragonkin, Tiamat forms, Divine combat, 96 traits.
- Fantasy Realms 2.5.0: 10 guilds, 42 buildings, 21 castles, 31 professions, 13 hero classes, 7 magic schools, 104 weapons, 27 armor pieces, 32 goods, 6 rarities, 41 world systems, 39 Harmony patches.
- Integration: patron-to-deity aspects, Temple Order Chronicle, Divine Champion at level 31, domain-to-school mapping, divine artifacts, dungeon Chronicle, persisted divine kingdom IDs, world-reset cleanup, idempotent registration.

## Verification performed

- Original 3.0.0 `Player.log` confirmed the exact four `CS1061` errors at `DragonkinManager.cs` lines 195, 216, and 352.
- All direct compile-time uses of `ActorAsset.race` are removed.
- Static check: 119 C# files, 75 deities, 6,008 assets, 0 errors, 0 warnings.
- Archive contains 6,134 entries with root `mod.json` and the fixed `DragonkinManager.cs`.

## Not verified here

- No WorldBox 0.51.2 assemblies are available in this workspace, so the fixed source has not been recompiled locally against the real game.
- Runtime startup, save/load, UI layout, and performance still need an in-game test.
- The supplied Fantasy asset archive is incomplete; 6,008 readable assets were imported.
