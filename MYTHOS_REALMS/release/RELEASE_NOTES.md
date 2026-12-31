# Mythos Realms 3.6.1

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **Centered pivots**: custom character sheets use the same centered pivot as CoreBox, so units stand on the clicked tile.
- **Drawn deity characters**: every deity except Tiamat is summoned as a generated 32x32 character with its own silhouette, palette, headgear, and weapon. Tiamat keeps her dragon body because her transformation cycle depends on it.
- **Drawn Dragonkin bodies**: all 6 ranks x 11 elements get generated 32x32 bodies. Rank controls body size, wings, horns, and tail; element controls scale colour, glow, and breath.
- **Normal unit logic still runs**: custom forms use `ActorAsset` sprite overrides, so WorldBox movement, combat, kingdom membership, and reproduction are unchanged.
- **Safe fallback**: if a custom form cannot be created, the summon falls back to the original species and the 3.5.1 generated look.
- **CoreBox is not bundled**: CoreBox has its own NML entry point and UI, so merging it would conflict. Mythos Realms uses the same sprite-override technique, and CoreBox can stay installed separately.

## Install

Extract `MythosRealms-3.6.1.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 164 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Archive: 7152 entries, 8066935 bytes.
- SHA-256: `b0159cbaca4cfca65429ca091aa93617cf0c13f4dada9cae9bbda3e189cfca91`.
- Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
- Generated forms depend on the game accepting `ActorAsset` sprite overrides for cloned species; if it does not, the original species and the 3.5.1 look remain.
