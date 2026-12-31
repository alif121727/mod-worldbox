# 00 — Source Audit

Project: MYTHOS REALMS — Divine Civilization  
Audit date: 2026-12-31  
Status: PHASE 0 COMPLETE; integration not started  
Scope: static source audit only. No WorldBox installation or game DLLs are present in this workspace.

## Inputs and hashes

| Input | Size | SHA-256 |
|---|---:|---|
| DivineGodMod-2.9.1.zip | 127,899 B | `c1a2aeaf2bda8323e92abb3a36b4830c01041abf1eb4c348d2ed87d5da285892` |
| FantasyRealms_source_only.zip | 460,742 B | `f8628551cd4aa60632af6ffc133731d825a09b92e72b1d59a4df753e4820c718` |
| FantasyRealms_full.part2 | 2,500,000 B | `ff7d802bf6ea4a09d1af53450a8a821e9c1608f27b689b7781d92cbaae9c454b` |
| FantasyRealms_full.part3 | 2,471,625 B | `13b9570418b4612b6c4d5846da26ce1d7b67afb52bca71f0ff5c5e769dac8d12` |

Originals were extracted into `originals/DivineGod/DivineGodMod` and `originals/FantasyRealms/Fantasy Realms`. Copies of the two source archives are in `backups/`.

## Source inventory

| Item | Divine God 2.9.1 | Fantasy Realms 2.5.0 |
|---|---|---|
| C# files | 14 | 103 |
| Namespaces | `DivineGodMod` | `MedievalFantasy`, `GrandKingdoms` |
| Entry point | `DivineGodMod.Main : BasicMod<Main>` | `MedievalFantasy.Main : BasicMod<Main>` |
| Secondary loader | none | `GrandKingdoms.Main` static module, called by `MedievalFantasy.Main` |
| Harmony | none found | 39 `[HarmonyPatch]` attributes |
| Config | none | `default_config.json` with NML settings and `MedievalFantasy.MfeConfig` callbacks |
| Locale | `Locales/en.json`, 417 keys | `Locales/en.json`, 115 base keys plus generated keys |
| Assets in source archive | icons, effects, `icon.png` | 229 files under `GameResources` (2.1 MB) |
| Full asset archive | not applicable | `FantasyRealms_full.part3` is a valid ZIP with 8,726 entries; part2 is not a ZIP; part1 is absent |
| License file | none found | none found |
| README in archive | none | yes, 47,305 B |

## Entry points and load order

### Divine God

`DivineGodMod.Main.OnModLoad()`:

1. `DivineTraits.Register()` — `divine_core`, 75 deity traits, Dragonkin traits, Tiamat forms, visual forms, combat traits.
2. `DragonkinManager.Initialize()` — creates `dragonkin` and form species, adopts dragons.
3. `DivineCombat.Initialize()` — rank/authority table and duel state.
4. `DivinePowers.Register()` — 75 `summon_<deity>` powers plus `divine_holy_war`.
5. `RegisterButtons()` — creates Good/Evil tabs and 75 summon buttons plus Holy War.

No Harmony patches. Runtime behaviour is attached through `ActorTrait.action_special_effect` and `action_attack_target`, plus GodPower click delegates.

### Fantasy Realms

`MedievalFantasy.Main.OnModLoad()` runs 40 named steps through `Step(name, action)`: buildings snapshot, locales, professions, adventurer ranks, magic, equipment, races, buildings, jobs, crops, roads, castles, dungeons, skills, knight orders, quests, adventure task, bounties, ferries, town life, gods, Hall of Heroes, sieges, blood moon, Grand Kingdoms, cheaper buildings, Harmony patch pass, scheduler systems, UI, locale apply. Every step is individually try/caught.

`GrandKingdoms.Main.Load()` is a static module called from that sequence. It registers buildings, decorations, roads, its own ticker, and its own Harmony patches.

## Declared and observed version requirements

- Fantasy Realms `README.md` line 11: **Requires WorldBox 0.51.x**.
- Fantasy Realms code comment: `WorldBox 0.51 renamed "stick" to "stick_wood"` (`Code/Patches/CompatibilityPatches.cs`).
- Fantasy Realms code comment: density patches “verified in the game's IL, WorldBox 0.51”.
- Divine God 2.9.1 was built and released for WorldBox 0.51.2 / NML 1.2.x per project history.
- The user-supplied environment note says the previous installation was **0.21.0**. That version is not compatible with these source trees. No local installation or game DLLs are available here, so the actual installed version cannot be verified.

Conclusion: **0.21.0 is not a supported target for this merge.** Integration that depends on game APIs must stop until the owner confirms a 0.51.x installation and supplies the matching game/NML assemblies for compile verification.

## API and reflection surface

Divine God uses game APIs directly for `AssetManager.traits`, `AssetManager.powers`, `AssetManager.actor_library`, `World.world.units`, `World.world.kingdoms`, `World.world.cities`, `World.world.projectiles`, and `Finder.getUnitsFromChunk`. It also uses reflection for:

- `World.world` animation methods (`DivineAnimations.cs`);
- `DiplomacyManager.startWar` (`DivineKingdomManager.cs`);
- `Actor.target_scale`, `Actor.data.sex`, and `Actor.setGender` (`DivineSummoner.cs`).

Fantasy Realms uses `AssetManager.actor_library`, `AssetManager.architecture_library`, `AssetManager.buildings`, `AssetManager.traits`, `AssetManager.powers`, `MapBox.clearWorld`, `World.world.units.getSimpleList()`, and reflection for copying `ActorAsset`/`ArchitectureAsset` fields (`RaceLibrary.cs`) and road fields (`GrandKingdoms/Roads/RoadLibrary.cs`).

All of these are version-sensitive. None can be marked runtime-PASS without a matching game installation.

## Asset audit

- Fantasy source-only contains 229 `GameResources` files (2.1 MB). That is enough for code analysis, not necessarily for a complete release.
- `FantasyRealms_full.part3` opens as a ZIP with 8,726 entries, including 8,618 `GameResources` entries, 103 C# files, `mod.json`, `README.md`, `Locales/en.json`, and `icon.png`. It is a candidate full asset source.
- `FantasyRealms_full.part2` is not a ZIP (raw split segment). Part 1 is not present. The three-part set is therefore incomplete and cannot be treated as a verified original archive.
- No asset path collision was found between `DivineGodMod/GameResources` and `Fantasy Realms/GameResources` at the top level (`icons`/`effects` vs `MedievalFantasy`/`GrandKingdoms`/`actors`).

## Licensing and redistribution

No `LICENSE`, `COPYING`, or explicit redistribution permission was found in either archive. Fantasy Realms credits its author and AI assistance in the README; Divine God credits OpenHand in `mod.json`. Under the project rules, the merged result must remain **local-only** and must not be published or redistributed until the owner obtains and records permission from both authors.

## Build and test status

| Check | Status | Evidence |
|---|---|---|
| Divine source static inventory | PASS | 14 C# files, 75 deity records |
| Divine compile with local stubs | BLOCKED | `mcs` is not installed in this workspace; no compile was run here |
| Fantasy source static inventory | PASS | 103 C# files, 39 Harmony attributes |
| Fantasy compile against real game | BLOCKED | No WorldBox/NML assemblies in workspace |
| Merged compile | NOT STARTED | No integration code yet |
| Runtime | BLOCKED | No WorldBox executable/installation |
| Save/load | BLOCKED | No runtime |
| Visual/UI | BLOCKED | No runtime |
| License review | BLOCKED | No license text |

## Evidence files

- `evidence/archive_sha256.txt`
- `evidence/divine_api_usage.txt`
- `evidence/fantasy_harmony_patches.txt`
- `originals/` extracted source trees
- `backups/` source archives
