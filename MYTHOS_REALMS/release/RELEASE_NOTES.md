# Mythos Realms 3.3.0 — Divine effects and full Combat Gods power

Released 2027-01-01.

## Release

https://github.com/alif121727/mod-worldbox/releases/tag/v3.3.0

## Contents

- `MythosRealms-3.3.0.zip` contains **two mod folders**:
  - `MythosRealms/` — deities, divine identities, alignment tabs, kingdoms, and Fantasy Realms.
  - `CombatGods/` — bundled Combat Gods 1.0.7, used for deity combat.
- SHA-256: `f4555100fa2020241aa6927e14f701a548a0781034542d2023383bd38b5b1879`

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

## New divine visual layer

`DivineVisuals` draws generated pixel effects without adding new game files:

- A rotating summon **sigil** under the deity.
- Expanding **rings**, vertical **light pillars**, star bursts, slashes, and orbiting motes.
- Good summoning is gold and white; evil summoning is crimson and violet; neutral summoning is teal and silver.
- Every deity gets a stable extra hue from its id, so Zeus, Odin, Anubis, and Cthulhu do not share one flat color.
- A visible **divine death burst** with a light pillar and colored remains when a deity dies.
- New **wrath** and **duel** bursts, plus small colored sparks on divine attacks.

## Combat strength

Every deity now enters Combat Gods at **Combat God** tier. In addition to its school, every deity explicitly receives:

- **Divine Arts:** Genesis Fist, Judgment Rain, Heaven's Hand, Avatar Ascendant, Primordial Roar, Eclipse, World Tree Pillar, Heaven's Gate.
- **God abilities:** Starfall, Zero Moment, Last Light.

Combat Gods remains the source of the large skill choreography and anime effects; the new layer wraps around it with a clear arrival and death.

## Retained

- Good, Evil, and Neutral tabs; 18 ambiguous deities in Neutral.
- Five rank groups per tab.
- Summon tooltips with rank, alignment, effects, and stats.
- Sun Wukong uses a scaled human species.
- Tiamat remains a dragon on water and land.
- Fantasy Realms civilizations, guilds, heroes, castles, dungeons, and the Temple Order.

## Verification performed

- Static check: 120 C# files, 75 deities, 6,008 assets, 0 errors, 0 warnings.
- Combat Gods trait ids used by the bridge checked against the bundled 1.0.7 source.
- Archive: 7,098 entries with both `MythosRealms/` and `CombatGods/` roots.
- `DivineVisuals` is isolated with try/catch around every effect entry point.

## Not verified here

- WorldBox 0.51.2 assemblies are not present in this workspace, so the visual layer has not been compiled or viewed in game.
- In-game sprite sorting, effect scale, tab layout, Combat Gods load order, save/load, and performance still need a game-machine test.
