# 01 — Feature Inventory

Status legend: PASS = inspected in source; PARTIAL = present but not runtime-tested; BLOCKED = cannot verify here.

## Divine God 2.9.1

| Feature | Source | Status | Integration note |
|---|---|---|---|
| 75 deities across 19 mythologies | `DivineData.cs` | PASS (source) | Keep IDs; do not rename. |
| 32 divine kingdoms | `DivineKingdomData.cs` | PASS (source) | Kingdom IDs `kingdom_*`; no collision found with Fantasy. |
| 75 summon powers | `DivinePowers.cs` | PASS (source) | IDs `summon_<deity>`; register through one guarded registry. |
| 75 deity traits + `divine_core` | `DivineTraits.cs` | PASS (source) | Prefix `divine_`; no locale collision. |
| Dragonkin race and forms | `DragonkinManager.cs` | PARTIAL | Uses `actor_library.clone`, `ActorAsset.race`, `setAsset`; runtime not tested. |
| Tiamat forms and lineage | `TiamatManager.cs`, `DivineTraits.cs` | PARTIAL | Trait action ticks; needs world-reset cleanup. |
| Divine combat layer (ranks, authority, favor, wrath, duels) | `DivineCombat.cs` | PARTIAL | Static dictionaries keyed by actor id; needs reset/save strategy. |
| Summon effects and animations | `DivineEffects.cs`, `DivineAnimations.cs` | PARTIAL | Animation uses reflection over `World.world` methods. |
| Good/Evil tab UI | `DivineTabs.cs` | PARTIAL | Custom NML tabs; needs consolidation with Fantasy tabs. |
| Kingdom hostility | `DivineKingdomManager.cs` | PARTIAL | `ActiveKingdoms` is in-memory only; not rebuilt on load. |
| Persistence | none found | BLOCKED | No custom data writes; divine state is memory-only. |
| Harmony patches | none found | PASS | No cross-mod Harmony collision from Divine. |

Trait count observed in registration code: 1 core + 75 deity + 3 Dragonkin + 6 Tiamat forms + 2 combat + 9 visual forms = **96 traits**. This is a source count, not a runtime count.

## Fantasy Realms 2.5.0

Counts below are the README's published feature counts, checked against the source structure. Exact runtime registration counts require an in-game load.

| Feature | Source | Published/observed | Status |
|---|---|---|---|
| Guilds | `Code/Guilds/GuildLibrary.cs` | 10 types, 4 levels | PASS (source) |
| Buildings | `Code/Buildings/FantasyBuildings.cs` | 42 buildings, plus racial/level variants | PASS (source) |
| Castles | `Code/Castles/CastleLibrary.cs` | 21 castle/palace assets | PASS (source) |
| Professions | `Code/Professions/ProfessionLibrary.cs` | 31 | PASS (source) |
| Adventurer classes | `Code/Adventurers/AdventurerLibrary.cs` | 13, promotion at level 31 | PASS (source) |
| Ranks | `Code/Adventurers/AdventurerLibrary.cs` | 6 | PASS (source) |
| Magic schools | `Code/Magic/MagicLibrary.cs` | 7 × 3 tiers | PASS (source) |
| Weapons | `Code/Crafting/WeaponLibrary.cs` | 104 | PASS (source) |
| Armor | `Code/Armor/ArmorLibrary.cs` | 27 | PASS (source) |
| Goods | `Code/Economy/Goods.cs` | 32 | PASS (source) |
| Rarity tiers | `Code/Crafting/RarityTiers.cs` | 6 (Common–Mythic) | PASS (source) |
| Gods / Temple Order patrons | `Code/Guilds/GodLibrary.cs` | 5 local gods | PASS (source) |
| Playable races | `Code/Races/RaceLibrary.cs` | 2 (Blood Knight, Wild Hunt) | PASS (source) |
| World systems | `Code/Core/Main.cs` | 41 `Scheduler.Register` calls | PASS (source) |
| Unit visitors | `Code/Core/Scheduler.cs` | shared incremental pass | PASS (source) |
| Harmony patch attributes | `Code/**` | 39 attributes | PASS (source) |
| Spawn tabs | `Code/UI/SpawnTabs.cs` | 3 (`FR Buildings`, `FR Units & Monsters`, `FR Knight Orders`) | PASS (source) |
| Main Fantasy tab | `Code/UI/MfeTab.cs` | optional; off by default in v2.4.0 | PARTIAL |
| Config | `default_config.json` | NML settings groups | PASS (source) |
| Locale | `Locales/en.json` | 115 base keys + generated keys | PASS (source) |
| Assets | `GameResources` | 229 in source-only; 8,618 in full part3 | PARTIAL (full set unverified) |
| Save data | `Code/**` | 167 `mfe_` data keys/prefixes | PASS (source), runtime BLOCKED |

## Cross-mod feature overlaps that are not ID collisions

These are conceptual overlaps, not duplicate string IDs:

1. **Gods**: Divine has 75 deities; Fantasy has 5 local gods (`valorn`, `lumina`, `mortis`, `sylvara`, `sanguis`). Both grant blessings and influence cities.
2. **Hero advancement**: Fantasy has 13 classes and promotion at level 31; Divine has Divine Champion/Duelist traits.
3. **Kingdoms**: Divine creates 32 divine kingdoms; Fantasy modifies existing kingdoms with guilds, orders, castles, and economy.
4. **Magic**: Fantasy has 7 schools and spell effects; Divine has 9 authorities/domains.
5. **Dungeons/equipment**: Fantasy owns both systems; Divine has no equivalent but needs a mapping layer.
6. **UI**: Divine creates 2 main tabs; Fantasy creates 3 spawn tabs and an optional main tab.

## Feature-preservation rule

No feature should be deleted to make compilation easier. If a feature cannot be preserved, record the technical reason and a replacement in `KNOWN_ISSUES.md`. New integration features must be labelled as new, not as original features of either mod.
