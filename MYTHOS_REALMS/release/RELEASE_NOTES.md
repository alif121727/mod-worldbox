# Mythos Realms 3.1.0 — Divine presentation and power pass

Released 2027-01-01.

## Release

https://github.com/alif121727/mod-worldbox/releases/tag/v3.1.0

## Contents

- `MythosRealms-3.1.0.zip` — install into `WorldBox/Mods/`; NML compiles `Code/` on startup.
- `SHA256SUMS.txt` — archive checksum.
- SHA-256: `534b3daf7994cf411672a050f967e2b1e607fbbbaa7751b9fc806d866250f181`

## Changed

- Added three separate summon tabs: **Dewa Baik**, **Dewa Jahat**, and **Dewa Netral**.
- Moved 18 ambiguous deities to Neutral: death, war, trickster, and primordial figures no longer sit in the good tab by default.
- Replaced the 19 mythos groups with five rank groups: Supreme God, Elder God, Greater God, Lesser God, Demigod.
- Removed the old mythos text separators that made the power strip uneven.
- Every summon tooltip now shows rank, alignment, summon effect, attack effect, HP, damage, armor, and speed.
- Every summon now has a visible arrival: deities without a bespoke summon effect create a divine shockwave.
- Divine auras apply pressure on every pulse, add lightning pressure to most enemy contacts, heal allies more often, and trigger wrath sooner.
- Sun Wukong now spawns as a scaled human deity instead of a plain animal monkey.
- Tiamat now keeps a dragon form on water and land instead of becoming a snake.

## Preserved

- 75 deities, 75 summon powers, 32 divine kingdoms, 19 mythologies.
- Dragonkin, Tiamat forms, divine combat, divine duels, divine artifacts.
- Fantasy Realms 2.5.0: guilds, buildings, castles, professions, heroes, magic schools, weapons, armor, goods, dungeons, knight orders, Temple Order, and world systems.

## Install

Extract so the final path is exactly:

```text
WorldBox/Mods/MythosRealms/mod.json
```

Do not leave the ZIP wrapper:

```text
WorldBox/Mods/MythosRealms-3.1.0/MythosRealms/mod.json
```

Clear the NML compiled cache after replacing the folder:

```text
WorldBox/worldbox_Data/StreamingAssets/mods/NML/CompiledMods
```

## Verification performed

- Static check: 119 C# files, 75 deities, 6,008 assets, 0 errors, 0 warnings.
- Locale JSON parses and contains the new neutral tab keys plus 75 updated summon tooltips.
- Archive contains 6,134 entries with root `mod.json` and the 3.1.0 source.
- No game installation change is made by this workspace.

## Not verified here

- No WorldBox 0.51.2 assemblies are available in this workspace, so the changed source has not been recompiled locally against the real game.
- Real in-game tab layout, summon behavior, save/load, and performance still need a test on the game machine.
