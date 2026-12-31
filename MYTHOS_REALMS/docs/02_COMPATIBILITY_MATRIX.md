# 02 — Compatibility Matrix

> Post-approval update: the owner confirmed WorldBox 0.51.x, redistribution permission, and the single-entry-point design. The table below records the original audit; implementation status is in `04_INTEGRATION.md` and `PROJECT_STATUS.md`.

Status values: PASS, FAIL, PARTIAL, BLOCKED, NOT TESTED.

| Area | Divine God 2.9.1 | Fantasy Realms 2.5.0 | Combined result | Evidence / action |
|---|---|---|---|---|
| WorldBox version | 0.51.2 target (project history) | README requires 0.51.x | **BLOCKED** | User note says 0.21.0; no game DLLs here. Confirm 0.51.x before code changes. |
| NML version | 1.2.x target | NML 1.x APIs, `BasicMod`, `PowersTab`, `PowerButtonCreator` | **BLOCKED** | Same NML family likely, but no NML assembly available to compile Fantasy. |
| Entry point | `BasicMod<Main>` | `BasicMod<Main>` | **FAIL** | Two NML entry points cannot coexist as one mod. Keep one, convert the other to a static bootstrap. |
| Namespace | `DivineGodMod` | `MedievalFantasy`, `GrandKingdoms` | PASS | Distinct namespaces. Only simple names `Main` and `Duel` repeat; they are nested/namespaced. |
| Assembly | One mod assembly | Same source assembly after merge | PASS (planned) | NML compiles all `.cs` in one folder. |
| Harmony | None | 39 patch attributes | PASS (cross-mod) | No Divine patches; Fantasy patches remain single-owner. Internal patch ordering still needs review. |
| Trait IDs | `divine_*`, `dragonkin_*` | `mfe_*` | PASS | No exact shared trait IDs found. |
| Power IDs | `summon_*`, `divine_holy_war` | `mfe_sp_*` | PASS | No exact shared power IDs found. |
| Kingdom IDs | `kingdom_*` | No custom `kingdom_*` IDs found | PASS | Verify at runtime. |
| Race IDs | `dragonkin`, `dragonkin_hybrid`, forms | `mfe_dark_knight`, `mfe_wild_hunt` | PASS | Distinct prefixes. |
| Locale keys | 417 | 115 base + generated `mfe_*` | PASS | Zero shared JSON keys. Combined UI text still needs layout testing. |
| Asset paths | `icons/`, `effects/` | `MedievalFantasy/`, `GrandKingdoms/`, `actors/` | PASS | No top-level collision found. |
| UI tabs | `divine_good`, `divine_evil` (+ fallbacks) | `mfe_tab_buildings`, `mfe_tab_units`, `mfe_tab_orders` (+ optional main) | PARTIAL | No ID collision; up to 5–6 tabs, needs one identity/layout pass. |
| Scheduler | Trait action ticks + static state | One central `Scheduler` and `GrandKingdoms.Ticker` | PARTIAL | Avoid adding a third loop. Hook Divine cleanup into `Scheduler.ResetWorld`/`WorldHooks`. |
| Save data | None | 167 `mfe_*` keys | **FAIL/HIGH** | Divine state is memory-only; Fantasy save keys are stable. Add Divine persistence only with migration plan. |
| World reset | Static dictionaries not cleared | `Scheduler.ResetWorld()` clears systems and Chronicle | **FAIL/HIGH** | Add reset hooks for `DivineCombat`, `DivineKingdomManager`, `TiamatManager`, `DragonkinManager`. |
| Config | None | NML `default_config.json` | PARTIAL | Keep Fantasy config callbacks; add a `mythos_*` group only if needed. |
| Assets completeness | Complete ZIP | Source-only 229; full part3 valid; part2 invalid; part1 absent | **BLOCKED** | Final release cannot claim full assets until the original three-part set is verified. |
| Licensing | No license file | No license file | **BLOCKED** | Local integration only; no publish/redistribution without permission. |
| Compile | Divine compiles with local stubs | Cannot compile without game DLLs | **BLOCKED** | Need `Assembly-CSharp.dll`, NML DLLs, and Unity assemblies. |
| Runtime | Not tested | Not tested | BLOCKED | No WorldBox executable. |
| Save/load | Not tested | Not tested | BLOCKED | No runtime. |
| Performance | Divine uses chunk scans; Fantasy uses time-sliced scheduler | Combined load unknown | NOT TESTED | Benchmark only after runtime is available. |

## Version decision

The source evidence points to **WorldBox 0.51.x**, not 0.21.0. The merge must not target 0.21.0. The owner must confirm the installed game build before Phase 2. If the installed build is 0.21.0, the correct action is to upgrade the game/NML or use older source versions, not to patch the 0.51.x source blindly.

## Compatibility conclusion

- **Code-level ID compatibility:** good; prefixes are separated.
- **Runtime compatibility:** unproven and blocked by missing game assemblies.
- **Architectural compatibility:** requires one entry point and explicit reset/persistence bridges.
- **Release compatibility:** blocked by licensing and incomplete full-asset set.
