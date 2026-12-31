# Mythos Realms 3.4.0

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **85 deities**: 46 Good + 39 Evil. The former neutral tab is gone; every deity now belongs to Good or Evil.
- **Seven-rank divine hierarchy**: Father of Gods, Primordial, Pantheon Sovereign, Major God, Strong God, Lesser God, Demigod.
- **Zeus, Father of Gods**: the only `father_of_gods`, with +35,000 health, +450 damage, +12.0 damage multiplier, rank aura, immunity, judgment, chain lightning, and a five-minute revival guard.
- **Dragonkin tab**: 6 ranks x 10 elements = 60 summon powers, plus Shapeshift and Dragonkin Breeding.
- **Dragonkin vassals of Olympus**: Dragonkin kingdoms register a pending vassal link and ally with Olympus when Zeus is summoned.
- **Unique Dragonkin appearance**: procedural rank silhouettes, ten elemental aura/breath palettes, and summon/attack/death effects.
- **Primordial Combat Gods**: every deity receives the Primordial tier and all Divine Arts/Primordial powers; World's End is suppressed for `divine_core` actors.

## Install

Extract `MythosRealms-3.4.0.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 131 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Archive: 7,119 entries, 8,021,603 bytes.
- SHA-256: `ebcdd1823a082235e475217fcf5b7c3a986641da5b2f7f2b32b055a54f1977a4`.

Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
