# 03 — Conflict Report

> Post-approval update: C2, H1, H2, H3, and H5 are implemented or bridged in `04_INTEGRATION.md`; C1/C3 were confirmed by the owner. C4 remains partial. This file keeps the original audit record.

Severity: CRITICAL, HIGH, MEDIUM, LOW. Status: OPEN, MITIGATED BY PLAN, ACCEPTED, BLOCKED.

## CRITICAL

### C1 — WorldBox version mismatch (0.21.0 vs 0.51.x)

- Evidence: Fantasy `README.md` requires 0.51.x; code comments reference 0.51 renames; Divine 2.9.1 was built for 0.51.2. The environment note says 0.21.0.
- Impact: APIs, asset IDs, Harmony targets, and NML UI classes may differ; a merge built against the wrong version can compile locally but fail at load or corrupt behaviour.
- Status: **OPEN / BLOCKED**.
- Required action: owner confirms the exact installed WorldBox and NML versions and provides the matching assemblies. No version-dependent integration code until then.

### C2 — Two NML entry points

- Evidence: `DivineGodMod.Main : BasicMod<Main>` and `MedievalFantasy.Main : BasicMod<Main>`.
- Impact: one mod folder can be instantiated twice or NML may pick one unpredictably; duplicate registration and UI are likely.
- Status: **OPEN**.
- Plan: keep `MedievalFantasy.Main` as the single NML entry (it owns config/UI and 103 files), convert Divine `Main` into `DivineGodMod.Bootstrap.Load()`; call it at a defined point after Fantasy races/buildings exist. Preserve all Divine IDs.

### C3 — Redistribution permission absent

- Evidence: no license or permission text in either archive.
- Impact: merged derivative cannot be published or redistributed.
- Status: **BLOCKED**.
- Required action: obtain written permission from `algapriahmed7` (Fantasy) and confirm OpenHand’s own terms for Divine. Until then, local-only.

### C4 — Full Fantasy asset set is incomplete/unverified

- Evidence: source-only has 229 assets; `FantasyRealms_full.part2` is not a ZIP; part1 is absent; part3 is a valid ZIP with 8,618 resources but cannot be proven to be the complete original set.
- Impact: release ZIP may miss sprites/icons; UI and visual QA cannot be trusted.
- Status: **BLOCKED** for release.
- Required action: obtain the original 7.47 MB archive or all three valid parts and verify hashes/contents.

## HIGH

### H1 — Divine static state survives world reset

- Evidence: `DivineCombat.States`, `Duels`, `DivineKingdomManager.ActiveKingdoms`, `TiamatManager.LastTransform/LastKingdom`, `DragonkinManager.LastShift` are static dictionaries keyed by actor id; no reset hook.
- Impact: stale references after world clear/load; hostility may stop, actor IDs may collide, memory grows.
- Status: **OPEN**.
- Plan: add a single `DivineRuntime.Reset()` called from `Scheduler.ResetWorld()` and `WorldHooks` after a world is ready; rebuild state from saved actors/kingdoms where possible.

### H2 — Two god systems

- Evidence: Divine 75 deities and 32 kingdoms; Fantasy 5 `GodDef` patrons and Temple Order blessings.
- Impact: duplicate blessings, conflicting patron selection, two sources of “favor”, confusing UI.
- Status: **OPEN**.
- Plan: one patron layer. Keep Fantasy’s 5 local patrons as aspects/avatars mapped to Divine deity IDs, or replace `GodLibrary.Choose` with a Divine-aware selector. Do not delete either dataset. Use existing `mfe_bless_*` traits for small blessings; reserve `divine_*` traits for summoned gods.

### H3 — Divine kingdom state is not persisted

- Evidence: `ActiveKingdoms` is populated only by `EnsureKingdom`/`CreateKingdom`; no `data.set/get`.
- Impact: after save/load, divine kingdoms exist but the manager no longer knows them; `EnforceAlignmentHostility` and `JoinKingdom` can fail.
- Status: **OPEN**.
- Plan: persist kingdom IDs on `Kingdom.data` with stable keys (for example `mythos_divine_kingdom`), rebuild the dictionary on world-ready, and migrate old worlds.

### H4 — UI fragmentation

- Evidence: Divine creates Good/Evil tabs; Fantasy creates three spawn tabs plus optional main tab.
- Impact: power bar clutter, duplicate-looking entries, poor 1280×720 layout.
- Status: **OPEN**.
- Plan: one `MYTHOS REALMS` navigation surface; keep Fantasy’s spawn tabs as sub-pages or one tab with groups; keep Divine summon buttons in a dedicated “Divine” group. Do not create duplicate buttons for the same power.

### H5 — Registration is not idempotent in Divine

- Evidence: Divine `AssetManager.traits.add`/`powers.add` calls lack a `get(id) != null` guard in several paths; Fantasy usually guards.
- Impact: duplicate registration on reload or repeated bootstrap.
- Status: **OPEN**.
- Plan: central `ContentRegistry` wrapper with `AddTrait`, `AddPower`, `CloneActorAsset` that checks existing IDs and logs skips.

## MEDIUM

### M1 — Multiple Harmony patches on the same targets inside Fantasy

- Targets with more than one patch include `Actor.getHit`, `Actor.newKillAction`, `CityBehBuild.canUseBuildAsset`, `CityBehBuild.upgradeBuilding`, `MapAction.createRoadTile`, and `CityBehCheckCitizenTasks.execute`.
- Impact: patch order can change combat, farming, building, or road behaviour. This is existing Fantasy complexity, not a cross-mod collision, but integration changes can expose it.
- Status: **OPEN**.
- Plan: preserve patch classes and order; add integration patches in a separate class with explicit priority and tests.

### M2 — Two ticking philosophies

- Divine uses `ActorTrait.action_special_effect` (4 s core, 20 s Dragonkin, 60 s Tiamat) and `action_attack_target`; Fantasy uses a central `Scheduler` with 1.5 ms frame budget and a shared unit pass.
- Impact: duplicate scans, inconsistent pause/time-scale behaviour, harder profiling.
- Status: **OPEN**.
- Plan: keep trait actions for per-actor divine behaviour; use `Scheduler` only for world-level divine kingdom/Temple Order tasks. Do not add a third update loop.

### M3 — Reflection-dependent APIs

- Divine: `World.world` animation method lookup, `DiplomacyManager.startWar`, `Actor.target_scale`, `Actor.data.sex`, `Actor.setGender`.
- Fantasy: `CopyFields` over `ActorAsset`/`ArchitectureAsset`, road fields.
- Impact: silent failure after a game update; features degrade without compile errors.
- Status: **ACCEPTED WITH GUARD**.
- Plan: keep try/catch and fallback logging; add a startup self-check that logs missing reflection targets once.

### M4 — Full asset path assumptions

- Fantasy uses generated/recoloured art from installed game textures; missing vanilla textures produce fallbacks.
- Divine uses `GameResources/icons` and `effects` plus fallback icons.
- Impact: visual differences on a nonstandard installation.
- Status: **NOT TESTED**.
- Plan: asset probe and visual QA after runtime is available.

## LOW

### L1 — Repeated simple class names

`Main` exists in `DivineGodMod`, `MedievalFantasy`, and `GrandKingdoms`; `Duel` is a private nested class in Divine and Fantasy. Distinct namespaces make this safe, but logs should use full names.

### L2 — Shared generic string literals

Common strings such as `human`, `dragon`, `elf`, `orc`, `armor`, and `damage` appear in both trees; they are not content IDs and do not collide.

### L3 — Locale volume

532 total base keys (417 + 115) plus generated Fantasy keys. No duplicate keys found, but translation and 1280×720 layout need a pass.

### L4 — Configuration ownership

Fantasy’s `default_config.json` callbacks point to `MedievalFantasy.MfeConfig`. If the namespace or class is renamed, settings break. Keep the class or update callbacks atomically.

## Prioritized fix order

1. Resolve C1 (version) and C3/C4 (permission/assets) with the owner.
2. Refactor C2 into one entry point.
3. Add H1/H3 reset and persistence bridges.
4. Resolve H2 god-system ownership and H4 UI ownership.
5. Add H5 registry guards.
6. Preserve M1 patch order and add M2 scheduler boundaries.
7. Only then write integration code and run compile/runtime tests.
