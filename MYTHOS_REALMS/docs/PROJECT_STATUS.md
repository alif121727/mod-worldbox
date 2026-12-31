# PROJECT STATUS — MYTHOS REALMS

Phase: 3 — Published
Status: **RELEASED / RUNTIME BLOCKED**
Last updated: 2027-01-01 (3.3.0 divine effects and full Combat Gods power)

## Completed

- Extracted both source mods into `originals/`.
- Preserved source archives in `backups/`.
- Inventoried code, namespaces, entry points, Harmony patches, locales, assets, config, and licensing.
- Compared IDs and class names.
- Recorded hashes and evidence.
- Wrote `00_SOURCE_AUDIT.md`, `01_FEATURE_INVENTORY.md`, `02_COMPATIBILITY_MATRIX.md`, `03_CONFLICT_REPORT.md`, and `04_INTEGRATION.md`.

## Completed after approval

- One-entry-point refactor: `MedievalFantasy.Main` is the only `BasicMod`.
- Divine `Main` converted to `DivineGodMod.Main.Load()`.
- Patron-to-deity bridge and Temple Order Chronicle.
- Divine Champion at existing level-31 promotion.
- Domain-to-existing-magic-school mapping.
- Divine artifact marking on Legendary/Mythic items.
- Dungeon-clear Chronicle integration.
- Divine kingdom ID persistence and world-reset cleanup.
- Idempotent Divine trait/power registration.
- Merged locale (532 keys).
- Merged PR #1 into `main` at `017a16f`.
- Tagged `v3.0.0`.
- Published GitHub release: https://github.com/alif121727/mod-worldbox/releases/tag/v3.0.0
- Release asset `MythosRealms-3.0.0.zip` (4.9 MB, SHA-256 `7e1f66a3114202c9d48f95eb4b08f7eb918afff634dca63b40f3348fe897a97e`).

## 3.0.1 — WorldBox 0.51.2 compile fix

- User `Player.log` confirmed `CS1061` at `Code/Divine/DragonkinManager.cs` lines 195, 216, and 352: `ActorAsset` has no `race` in 0.51.2.
- Removed compile-time `ActorAsset.race` use; added id-based detection and reflection fallback.
- Rebuilt `MythosRealms-3.0.1.zip`, SHA-256 `18878e1e6d7fd5ff5ac700f0b7b8b8c4b91deec0d209e9830b9312dd12a3fa07`.

## 3.1.0 — Divine presentation and power pass

- Good, Evil, and Neutral tabs replace the binary good/evil split; 18 ambiguous deities moved to Neutral.
- Each tab groups summons by rank (Supreme God through Demigod).
- Every summon tooltip now reports rank, alignment, summon effect, attack effect, HP, damage, armor, and speed.
- Summons without a bespoke effect now create a visible divine arrival shockwave.
- Divine auras apply pressure on every pulse, with lightning pressure and faster wrath.
- Sun Wukong now spawns as a scaled human instead of a plain monkey.
- Tiamat now keeps a dragon form on water and land instead of becoming a snake.

## 3.2.0 — Combat Gods integration

- Bundled Combat Gods 1.0.7 under `vendor/CombatGods`; release archive now contains both `MythosRealms/` and `CombatGods/`.
- `CombatGodsBridge` grants every deity a Combat Gods tier and school based on Divine rank and attack domain.
- Supreme/Elder → Combat God; Greater/Lesser → Grandmaster; Demigod → Master.
- Fallback Divine Combat remains when Combat Gods is absent.
## 3.3.0 — Divine effects and full Combat Gods power

- Added `DivineVisuals` with generated sprite particles, sigils, rings, beams and death bursts.
- Summon colors follow alignment and divine authority, with a stable per-deity hue.
- Added death, wrath, duel, and attack visuals.
- All deities now receive `sakuga_tier_god`, all eight Divine Arts, and Starfall/Zero Moment/Last Light.

## Still not verified

- Real game compile, startup, save/load, UI, and performance.
- Full Fantasy visual asset set (supplied parts remain incomplete/corrupt).
- Runtime validation only; publication is complete.

## Owner confirmations recorded

1. WorldBox target is **0.51.x**.
2. Redistribution permission is confirmed.
3. The asset set is declared complete by the owner, but the supplied parts remain incomplete/corrupt in this workspace.
4. The single-entry-point design is approved.

## Remaining blockers

1. **Runtime**: no WorldBox 0.51.x executable, NML DLLs, Unity assemblies, or save files here. Real compile/startup/save/UI/performance tests are BLOCKED.
2. **Asset completeness**: `FantasyRealms_full.part1` is absent and `part2` is not a standalone ZIP. 6,008 readable assets were imported; the full 8,618-entry set is not proven.
3. **Runtime validation**: publication is complete, but no WorldBox 0.51.x run has been performed.

## Decision

The integration is published as v3.0.0. Do not claim runtime success until a real WorldBox 0.51.x test is available.
