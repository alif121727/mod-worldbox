# WORK LOG — MYTHOS REALMS

## 2026-12-31 — Phase 0 audit

### Completed

- Created `MYTHOS_REALMS/` workspace with `originals/`, `working/`, `backups/`, `docs/`, `tests/`, `evidence/`, `release/`.
- Copied `DivineGodMod-2.9.1.zip` and `FantasyRealms_source_only.zip` into `backups/`.
- Extracted Divine God to `originals/DivineGod/DivineGodMod` (14 C# files).
- Extracted Fantasy Realms to `originals/FantasyRealms/Fantasy Realms` (103 C# files, 229 source assets).
- Recorded archive hashes in `evidence/archive_sha256.txt`.
- Recorded Divine API usage and Fantasy Harmony targets in `evidence/`.
- Audited entry points, load order, namespaces, IDs, locales, config, assets, reflection, and licensing.
- Wrote audit documents 00–03 and project status documents.

### Findings

- Both mods are 0.51.x-era source; 0.21.0 is not a supported target.
- Two `BasicMod<Main>` entry points must be reduced to one.
- No exact ID or locale collisions found.
- Conceptual duplicate god systems must be unified, not deleted.
- Divine static state is not reset on world clear/load.
- Fantasy has no license text; full asset parts are incomplete.
- No runtime or game DLLs available, so compile/runtime/save/UI tests are BLOCKED.

### Not done

- No integration code.
- No commit, push, release, or deployment.
- No changes to either original mod or to a WorldBox installation.


## 2026-12-31 — Integration implementation

### Completed

- Created `working/MythosRealms/` from Fantasy Realms 2.5.0, full readable assets, Divine God 2.9.1 code and assets.
- Replaced the Fantasy manifest with `Mythos Realms — Divine Civilization` 3.0.0.
- Kept one `BasicMod<Main>` entry point; converted Divine `Main` to a static module loader.
- Added `MythosDivineBridge` and `MythosRuntime`.
- Wired Divine load, world-ready rebuild, and world-reset cleanup into Fantasy core.
- Added patron aspects, Divine Champion, domain-to-school, divine artifacts, and dungeon Chronicle hooks.
- Added Divine kingdom persistence key and index rebuild.
- Added duplicate guards to Divine traits/powers.
- Merged locales without overwriting either set.
- Added `THIRD_PARTY_NOTICES.md`, `CHANGELOG.md`, static check, release notes, and package.
- Packaged `release/MythosRealms-3.0.0.zip` (4.9 MB).

### Verification

- 119 C# files parse without syntax errors.
- 75 deity IDs, 75 icons, 532 locale keys.
- One `BasicMod` entry point.
- ZIP extracts with 119 C# files and 6,008 assets.

### Still blocked

- No real WorldBox/NML assemblies, so compile/runtime/save/UI tests cannot run.
- Full Fantasy archive is incomplete in this workspace.
- No commit, push, publication, or release upload.


## 2026-12-31 — Publication

- Pushed branch `mythos-realms-3.0.0` and opened PR #1.
- Merged PR #1 into `main` at `017a16f`.
- Tagged and pushed `v3.0.0`.
- Published GitHub release with `MythosRealms-3.0.0.zip`.
- Verified the uploaded asset digest matches `7e1f66a3114202c9d48f95eb4b08f7eb918afff634dca63b40f3348fe897a97e`.

## 2026-12-31 — 3.0.1 compile fix

- User log: `CS1061` at `DragonkinManager.cs` 195, 216, 352 — `ActorAsset.race` absent in WorldBox 0.51.2.
- Replaced direct race access with id detection and reflection compatibility.
- Rebuilt `MythosRealms-3.0.1.zip`; SHA-256 `18878e1e6d7fd5ff5ac700f0b7b8b8c4b91deec0d209e9830b9312dd12a3fa07`.

## 2027-01-01 — 3.1.0 divine presentation and power pass

- User feedback: power tabs messy, powers did not feel divine, good/evil mixed, Wukong spawned as animal monkey, Tiamat became a snake.
- Added Good, Evil, and Neutral tabs; moved 18 ambiguous deities to Neutral.
- Switched each tab from 19 mythos groups to 5 rank groups.
- Removed mythos text separators; added rank/alignment/effect/stat details to all summon tooltips.
- Added SummonShockwave for deities without a bespoke summon effect.
- Strengthened aura pressure, lightning, ally healing, and wrath frequency.
- Wukong now uses a scaled human species; Tiamat uses dragon on water and land.
- Rebuilt `MythosRealms-3.1.0.zip`; SHA-256 `534b3daf7994cf411672a050f967e2b1e607fbbbaa7751b9fc806d866250f181`.

## 2027-01-01 — 3.2.0 Combat Gods integration

- Added `vendor/CombatGods` (Combat Gods 1.0.7, 963 files) and bundled it as a separate `CombatGods` mod folder in the release.
- Updated `CombatGodsBridge` to use Divine rank for tiers: Supreme/Elder → Combat God, Greater/Lesser → Grandmaster, Demigod → Master.
- Mapped deity attack domains to Combat Gods schools; verified ids against `Tiers.cs` and `Schools.cs`.
- Built `MythosRealms-3.2.0.zip` with both `MythosRealms/` and `CombatGods/` roots; SHA-256 `a3e5521f49d020af2aa41ca83335190ec367465256271ae0ad66fc02525584c2`.

## 2027-01-01 — 3.3.0 divine effects and full Combat Gods power

- Added `Code/Divine/DivineVisuals.cs`: generated pixel sigil, rings, beams, stars, slashes, motes, and a Harmony death burst.
- Wired summon, attack, wrath, duel, death, and world-reset paths.
- All deities now receive `sakuga_tier_god`, eight Divine Arts, and Starfall/Zero Moment/Last Light.
- Built `MythosRealms-3.3.0.zip`; SHA-256 `f4555100fa2020241aa6927e14f701a548a0781034542d2023383bd38b5b1879`.
