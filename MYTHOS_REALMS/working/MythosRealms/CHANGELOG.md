# Changelog

## 3.0.1 — WorldBox 0.51.2 compile fix

- Removed the compile-time dependency on `ActorAsset.race`, which no longer exists in WorldBox 0.51.2.
- Dragon detection now uses the species id, with a reflection fallback for older game versions.
- Dragonkin form setup uses `name_taxonomic_species` when `race` is unavailable.

## 3.0.0 — Mythos Realms

- Merged Divine God 2.9.1 into Fantasy Realms 2.5.0 under one NML entry point.
- Added a local patron-to-greater-deity mapping for the five Temple Order patrons.
- Added Divine Champion elevation at the existing Fantasy level-31 promotion.
- Added domain-to-existing-magic-school selection for Divine Champions.
- Added divine artifact marking on Legendary/Mythic forged items.
- Added dungeon-clear Chronicle integration with the city patron.
- Persisted Divine kingdom IDs and rebuilt the runtime index after load.
- Cleared Divine runtime dictionaries on world reset.
- Made Divine trait and power registration idempotent.
- Merged 417 Divine locale keys into the 115 Fantasy keys without overwriting either set.
- Added the integration source under `Code/Integration/`.

### Known release blocker

The supplied full Fantasy archive parts are incomplete/corrupt in this workspace: part1 is absent and part2 is not a standalone ZIP. Readable assets were imported, but the final visual asset set is not proven complete. Runtime compile, save/load, and UI tests remain blocked without WorldBox 0.51.x assemblies.
