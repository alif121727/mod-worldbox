# Mythos Realms 3.5.1

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **Individual looks for all 85 deities**: each deity gets a stable generated body palette and headgear based on its id, mythos, rank, and alignment.
- **Dragonkin rank looks**: Dragon God, King, Superior, Elder, Adult, and Half-Dragon each get a distinct body palette and rank headgear.
- **Elemental identity stays visible**: Dragonkin keep their element aura, breath colour, icon, and attack colour; the aura now pulses while they are alive.
- **Coverage everywhere**: deity avatars, Dragonkin summons, brood summons, and shapeshifted Dragonkin receive their generated look.
- **Native art only**: looks recolour the installed body sheets and add generated headgear; no external model files are required.

## Install

Extract `MythosRealms-3.5.1.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 163 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Archive: 7151 entries, 8059222 bytes.
- SHA-256: `8e41ac923e688fec495585c33db84908760f5d31e7d147166dae8dd91eb0f66f`.
- Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
- Generated looks depend on the installed game's advanced body/head textures; unsupported species keep their native body and still use their aura, icon, and effects.
