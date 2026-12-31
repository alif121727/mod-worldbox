# Changelog

## 3.1.0 — Divine presentation and power pass

- Split the summon menu into three explicit tabs: Good, Evil, and Neutral, so death, war, trickster, and primordial deities no longer sit in the good tab by default.
- Reclassified 18 ambiguous deities as Neutral and corrected several good/evil assignments.
- Replaced the 19 mythos groups inside each tab with five rank groups: Supreme God, Elder God, Greater God, Lesser God, Demigod.
- Removed the old in-tab mythos text separators that made the power strip uneven.
- Added rank, alignment, summon effect, attack effect, and exact stat bonuses to every summon tooltip.
- Added a divine arrival shockwave for deities without a bespoke summon effect.
- Strengthened the divine aura: pressure applies every pulse, lightning follows most enemy contacts, allied healing is more frequent, and wrath triggers sooner.
- Changed Sun Wukong from the plain animal `monkey` species to a scaled human deity so he is playable as a humanoid monkey king.
- Changed Tiamat from a snake form on water to a dragon form; her water and land forms now remain dragon.
- Kept 75 deities, 32 kingdoms, 75 powers, and all Fantasy Realms systems.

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
