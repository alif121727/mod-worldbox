# Mythos Realms 3.5.0

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **Divine God 3.2.0 integrated**: 85 deities, 66 Dragonkin, 22 Brood, 176 buttons, 39 kingdoms, 11 affinities.
- **Outer Gods** above Primordial: Azathoth, Cthulhu, Nyarlathotep; 50,000 health, 500 damage, x20 multiplier, sixty-second return.
- **Dragon God**: 38,000 health, 450 damage, x16 multiplier, six unlimited techniques, ten-second unlimited revival, immunity simulation, willing service to Zeus.
- **Mega Zeus**: 64x64 crown icon and gold-blue summon/attack/death presentation.
- **50 visual/audio/UI features** in `Code/Divine/Effects`, with particle/log fallbacks.
- **Ten living systems**: Dragonkin evolution, worship, blessing/curse, temple keeper, mythic events, artifacts, cosmic balance, avatars, divine realms, and prophecies.
- **13 legendary artifact traits** and **19 divine realms** are defined; helper APIs are provided without adding buttons.

## Install

Extract `MythosRealms-3.5.0.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 162 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Archive: 7150 entries, 8055116 bytes.
- SHA-256: `9c88cf94d4671b5e8b536d4807446797d6e93445d6ba68acaf61a842b439dd9a`.
- Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
- Optional systems use reflection, periodic healing, or log/particle fallbacks where the game API is not stable.
