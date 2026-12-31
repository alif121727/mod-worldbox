# KNOWN ISSUES — MYTHOS REALMS

| ID | Severity | Issue | Status |
|---|---|---|---|
| C1 | CRITICAL | Source targets WorldBox 0.51.x, but the environment note says 0.21.0; owner confirmed 0.51.x. | CONFIRMED / RUNTIME BLOCKED |
| C2 | CRITICAL | Two NML `BasicMod<Main>` entry points. | FIXED (single entry point) |
| C3 | CRITICAL | No license or redistribution permission in either archive. | CONFIRMED BY OWNER |
| C4 | CRITICAL | Full Fantasy asset set incomplete/unverified (part2 invalid, part1 absent). | PARTIAL (6,008 readable assets) |
| H1 | HIGH | Divine static state is not cleared on world reset/load. | FIXED (reset/rebuild hooks) |
| H2 | HIGH | Two god systems (75 Divine deities vs 5 Fantasy patrons). | BRIDGED (patron aspects) |
| H3 | HIGH | Divine kingdom manager state is memory-only. | FIXED (persisted key + rebuild) |
| H4 | HIGH | UI tab fragmentation and possible clutter. | OPEN |
| H5 | HIGH | Divine trait/power registration lacks duplicate guards. | FIXED (guards) |
| M1 | MEDIUM | Multiple Fantasy Harmony patches target the same methods; order matters. | OPEN |
| M2 | MEDIUM | Two ticking philosophies (trait actions vs scheduler). | OPEN |
| M3 | MEDIUM | Reflection-dependent APIs can fail silently after a game update. | ACCEPTED WITH GUARD |
| M4 | MEDIUM | Asset fallbacks depend on the installed game textures. | NOT TESTED |
| L1 | LOW | Simple class names `Main` and `Duel` repeat across namespaces. | ACCEPTED |
| L2 | LOW | Shared generic strings are not content IDs. | ACCEPTED |
| L3 | LOW | 532 base locale keys plus generated keys need layout review. | NOT TESTED |
| L4 | LOW | Fantasy config callbacks depend on `MedievalFantasy.MfeConfig`. | OPEN |
