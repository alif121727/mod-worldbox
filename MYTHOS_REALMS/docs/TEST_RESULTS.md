# TEST RESULTS — MYTHOS REALMS

Environment: Linux agent workspace, no WorldBox installation, no game DLLs.

| Test | Layer | Status | Detail |
|---|---|---|---|
| Divine source inventory | STATIC | PASS | 14 C# files; 75 deity records. |
| Fantasy source inventory | STATIC | PASS | 103 C# files; 39 Harmony attributes; 229 source assets. |
| Archive integrity | STATIC | PARTIAL | Divine ZIP and Fantasy source ZIP open; Fantasy full part3 opens; part2 is not a ZIP; part1 absent. |
| Locale key collision | STATIC | PASS | 417 Divine keys + 115 Fantasy base keys; zero exact shared keys. |
| Trait/power ID collision | STATIC | PASS | Prefixes `divine_*`/`summon_*` vs `mfe_*`; no exact shared IDs found. |
| Namespace/class collision | STATIC | PASS | Namespaces distinct; only simple `Main`/`Duel` repeat. |
| Harmony ownership | STATIC | PASS | Divine has no Harmony; Fantasy has 39 patch attributes. Internal patch ordering remains MEDIUM risk. |
| Divine compile | BUILD | BLOCKED | `mcs` is not installed in this workspace; no compile was run here. The source remains statically consistent. |
| Fantasy compile | BUILD | BLOCKED | No WorldBox/NML/Unity assemblies. |
| Merged source syntax | STATIC | PASS | 119 C# files parse with tree-sitter; 0 syntax errors. |
| Merged release ZIP | PACKAGE | PASS | Extracts to 119 C# files, 6,008 assets, root `mod.json`, icon. |
| Merged compile | BUILD | BLOCKED | No real WorldBox/NML/Unity assemblies. |
| Game startup / mod load | RUNTIME | BLOCKED | No executable. |
| New world / existing world | RUNTIME | BLOCKED | No executable or saves. |
| Save / load / world reset | RUNTIME | BLOCKED | No executable. |
| UI / visual | VISUAL | BLOCKED | No executable; tab count/layout not tested. |
| Performance | RUNTIME | NOT TESTED | No executable. |

## Status rule

A static inspection is never promoted to PASS for runtime. Runtime, save/load, UI, and performance remain BLOCKED or NOT TESTED until a real WorldBox 0.51.x run is available.
