# Mythos Realms 3.6.4

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **This is the first build checked against the real WorldBox assembly.** The previous release passed only the repository stubs; compiling against `Assembly-CSharp-Publicized.dll` exposed four API mistakes.
- Removed `ActorTrait.name` assignments from artifact, blessing, temple, and realm traits. WorldBox 0.51.2 has no `name` member on `ActorTrait`.
- Corrected the Dragon God aid callback to accept `BaseSimObject` from `Actor.attack_target`.
- Added the missing three-colour `Particle.Color` overload used by summon effects.
- Kept `ActorAsset.race` access reflection-safe in both the merged mod and the standalone root mod.
- Verified: 164 merged C# files compile with 0 errors against the publicized game assembly, NML, and Unity 2022.3 references.

## Install

Extract `MythosRealms-3.6.4.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 164 C# files, 85 deities, 6,018 assets, 0 errors, 1 tooling warning (tree-sitter not installed).
- Real-assembly compilation: merged 164-file source tree and standalone mod, 0 errors (15 harmless warnings).
- Runtime behavior still needs a live WorldBox launch; the compile step now uses the real publicized assembly and NML.
- Generated forms depend on the game accepting `ActorAsset` sprite overrides for cloned species; if it does not, the original species and the 3.5.1 look remain.
