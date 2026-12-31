# PROJECT STATUS — MYTHOS REALMS

Phase: 2 — Integration
Status: **RELEASE CANDIDATE / RUNTIME BLOCKED**
Last updated: 2026-12-31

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
- Local release candidate `MythosRealms-3.0.0.zip` (4.9 MB, SHA-256 `7e1f66a3114202c9d48f95eb4b08f7eb918afff634dca63b40f3348fe897a97e`).

## Still not verified

- Real game compile, startup, save/load, UI, and performance.
- Full Fantasy visual asset set (supplied parts remain incomplete/corrupt).
- Commit, push, publication, or release upload.

## Owner confirmations recorded

1. WorldBox target is **0.51.x**.
2. Redistribution permission is confirmed.
3. The asset set is declared complete by the owner, but the supplied parts remain incomplete/corrupt in this workspace.
4. The single-entry-point design is approved.

## Remaining blockers

1. **Runtime**: no WorldBox 0.51.x executable, NML DLLs, Unity assemblies, or save files here. Real compile/startup/save/UI/performance tests are BLOCKED.
2. **Asset completeness**: `FantasyRealms_full.part1` is absent and `part2` is not a standalone ZIP. 6,008 readable assets were imported; the full 8,618-entry set is not proven.
3. **Commit/push/release upload**: not performed; explicit approval is still required.

## Decision

The local integration and release candidate are complete. Do not publish or claim runtime success until a real WorldBox 0.51.x test is available.
