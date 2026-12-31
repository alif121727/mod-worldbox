# Mythos Realms 3.6.2

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **Tiamat transforms again**: the transformation checks now use the Tiamat trait id instead of the deity id, so the terrain-driven dragon <-> humanoid <-> Dragonkin cycle actually runs.
- **Native dragon restored**: Tiamat's true form returns to the native `dragon` asset. Humanoid and Dragonkin forms keep `race = dragon`, and her deity death path still runs.
- **Every Dragonkin has a drawn body**: the Dragonkin base asset and Half-Dragon summons now use generated 32x32 sheets; Brood summons receive a rank/element trait so they render with the correct elemental body.
- **Rank and trait checks fixed**: Dragonkin interaction ranks and the Zeus trait lookup used ids that were never registered. Both now use the real ids.
- **Regression checks added**: static checks cover Tiamat trait routing, native dragon restoration, mythos palettes, GodRank ids, and Dragonkin element coverage.

## Install

Extract `MythosRealms-3.6.2.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 164 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Archive: 7,152 entries, 8,098,397 bytes.
- SHA-256: `bfaf2f7b4a29184afb69c7f0f2831a795972bbda15c1aa89068a919a82171867`.
- Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
- Generated forms depend on the game accepting `ActorAsset` sprite overrides for cloned species; if it does not, the original species and the 3.5.1 look remain.
