# Mythos Realms 3.6.3

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## Highlights

- **Dragonkin spawns now work end to end**: race and rank traits register before existing dragons are adopted, and manual Dragonkin, Brood, and Half-Dragon spawns receive `dragonkin_core`. Their terrain shapeshift tick is no longer inert.
- **Tiamat stays Tiamat**: trait checks use `divine_tiamat_mesopotamian`, and her true form returns to the native `dragon` asset instead of the humanoid Dragonkin base.
- **No duplicate summon leftovers**: a failed species spawn is destroyed before the human fallback, including when the requested species was already human.
- **Dragonkin progression is honest**: kill counts only increase when the target is actually dead.
- **Buttons survive fallback layouts**: Dragonkin powers use the flat-tab attachment path when grouped layout is unavailable.
- **Every deity and Dragonkin still has a drawn 32x32 form**, except Tiamat, who keeps her native dragon body.

## Install

Extract `MythosRealms-3.6.3.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Static checks: 164 C# files, 85 deities, 6,018 assets, 0 errors, 0 warnings.
- Targeted C# compilation with the repository stubs: DragonkinPowers, DragonkinSummoner, BroodSummoner, and the root mod compile-check pass.
- Runtime compilation in WorldBox 0.51.2 is still required; the repository does not contain the game assemblies.
- Generated forms depend on the game accepting `ActorAsset` sprite overrides for cloned species; if it does not, the original species and the 3.5.1 look remain.
