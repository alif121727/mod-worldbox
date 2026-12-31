# Mythos Realms 3.2.0 — Combat Gods integration

Released 2027-01-01.

## Release

https://github.com/alif121727/mod-worldbox/releases/tag/v3.2.0

## Contents

- `MythosRealms-3.2.0.zip` contains **two mod folders**:
  - `MythosRealms/` — deities, divine identities, alignment tabs, kingdoms, and Fantasy Realms.
  - `CombatGods/` — bundled Combat Gods 1.0.7, used for deity combat.
- SHA-256: `a3e5521f49d020af2aa41ca83335190ec367465256271ae0ad66fc02525584c2`

## Install

Extract into `WorldBox/Mods` so both final paths exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Then clear:

```text
WorldBox/worldbox_Data/StreamingAssets/mods/NML/CompiledMods
```

## Deity combat now uses Combat Gods

Every summoned deity is handed a Combat Gods tier and school by `CombatGodsBridge`:

| Divine rank | Combat Gods tier |
|---|---|
| Supreme God | Combat God |
| Elder God | Combat God |
| Greater God | Grandmaster |
| Lesser God | Grandmaster |
| Demigod | Master |

Attack domains map to schools:

- Lightning → Tempest Leg
- Projectile → Hunter's Way
- Area blast / bone spikes → Earth Breaker
- Multi-strike → Thousand Blades
- Status / fear / madness / soul drain → Phantom Step
- Poison mist → Phantom Step
- Black flame → Earth Breaker
- Dragon breath / plague / support → Spirit Pact

The result is that deities use Combat Gods' tactical move selection, anime techniques, duels, pressure auras, and God abilities instead of only the fallback aura. The fallback Divine Combat layer remains available if Combat Gods is missing, but the intended experience is both folders installed.

## Retained from 3.1.0

- Good, Evil, and Neutral tabs; 18 ambiguous deities in Neutral.
- Five rank groups per tab.
- Summon tooltips with rank, alignment, effects, HP, damage, armor, and speed.
- Divine arrival shockwave and stronger fallback aura.
- Sun Wukong uses a scaled human species.
- Tiamat remains a dragon on water and land.

## Verification performed

- Static check: 119 C# files, 75 deities, 6,008 assets, 0 errors, 0 warnings.
- Combat Gods bundle: 963 files, including its own `mod.json`, code, locales, and assets.
- Archive: 7,097 entries with both `MythosRealms/` and `CombatGods/` roots.
- `CombatGodsBridge` tier and school ids verified against Combat Gods 1.0.7 source.

## Not verified here

- WorldBox 0.51.2 assemblies are not present in this workspace, so the combined source has not been compiled by the real game.
- In-game tab layout, Combat Gods load order, deity move behavior, save/load, and performance still need a game-machine test.
