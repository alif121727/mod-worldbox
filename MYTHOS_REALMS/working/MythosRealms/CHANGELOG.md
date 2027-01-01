# Changelog

## 3.7.2 — Dragon God, persistence, config, and state APIs

- Added `show_mod_guide` to Other Powers; it logs the roster summary and shows the same text through `WorldTip`.
- Added `debug_mode` to `config.json`; when true, spawns, Dragon God attacks, overlay attachments, and save/load calls
  write `[DivineGodMod][DEBUG]` lines to `Player.log`.
- Dragon God target stats are now 38,000 health, 450 damage, and 16x damage multiplier, with a balance trait that offsets the shared core/race/wing traits.
- Added six unlimited Dragon God skills with dedicated power buttons: Cataclysm Breath, Divine Roar, Dragon God Wrath, Creation Roar, Oblivion Domain, and Dragon God Judgment.
- Added `BroodManager` for superior brood and matriarch spawning plus live matriarch checks.
- Added `TiamatManager` dragon-form cycling, brood awakening on summon, and matriarch succession on death.
- Added `config.json` for evolution, Dragonkin names, visuals, persistence, performance budget, and visual LOD.
- Added state getters/setters for worship points, triggered events, active prophecies, dropped artifacts, evolution counters, clans, mount bonds, and pending Outer God respawns.
- Artifact drops now go to the nearest living unit as loot; the old dead-owner grant was removed.
- Added procedural crowns, halos, robes, and weapons for deities, with no 3D geometry or new ActorAsset race.
- Added particle pooling, camera-distance LOD, and subsystem timing under a configurable budget.
- Added save/load persistence under `Application.persistentDataPath`, keyed to the current world.
- Added `docs/RISIKO-DAN-ASUMSI-3.7.2.md` with accepted limitations and unverified APIs.
- Verified with `mcs` against `Assembly-CSharp-Publicized.dll` and `NeoModLoader.dll`: 0 errors, 17 existing warnings.

## 3.7.1 — 34 new deities, gap clarification, self-audit

- Added 34 deities: Poseidon, Hera, Demeter, Apollo, Aphrodite, Hephaestus, Dionysus, Hestia, Echidna, Frigg, Baldur, Njord, Heimdall, Skadi, Fenrir, Nidhogg, Horus, Thoth, Hathor, Sekhmet, Tsukuyomi, Raijin, Fujin, Ebisu, Ganesha, Durga, Hanuman, Lakshmi, Saraswati, Enlil, Enki, Ninhursag, Cernunnos, and Brigid.
- Roster is now 119 deities (77 good + 42 evil) with 119 summon powers, 119 deity traits, and 119 icons.
- Added rank mappings for all 34 deities, element overrides, affinity colors, race metadata, death animation ids, and at least three overlay ids each.
- Poseidon owns Poseidon's Trident, receives it on summon, and drops it with a 20% chance instead of the normal 15%.
- Female deities use the explicit female gender path; Skadi uses the elf body, Hanuman the monkey body, and Fenrir/Nidhogg the demon body with race_monster.
- Added all new deities to their existing kingdom rosters; no new kingdom was created.
- Updated README to the full 119-deity roster and the static checker to expect 119.
- Self-audit: mcs compile 0 errors; static check 0 errors; tree-sitter syntax check unavailable.

## 3.7.0 — Attribute scaling and native deity animation

- Added `DivineAttributeData` and `DivineAttributes`: STR, AGI, VIT, INT, WIS, CHA plus fourteen elemental affinities for every deity and Dragonkin rank.
- Skill damage now scales from element affinity, INT or STR, rank factor, critical chance from AGI, and ultimate multiplier. Zeus lightning now resolves to the documented 1,170 damage before critical.
- Added AGI critical chance, WIS status duration, and physical/magical stat selection.
- Added `DivineAttributeUI` tooltips on summon powers.
- Removed the one-frame `get_override_sprite` deity forms; deity bodies now use their cloned native animation container and `DivineLooks` palette/hat/cape data.
- Added `DragonkinAnimations`, an eight-state frame selector for idle, walk, fly, attack, cast, roar, hurt, death, and evolve.
- Added `DragonkinSkills`, three attribute-scaled attacks per affinity plus an ultimate, with area, chain, heal, status, and terrain effects.
- Dragonkin evolution refreshes attributes and plays the evolve animation; shapeshifting refreshes the body scale and plays a transform burst.
- Deity auras now draw a visible element-colored ring and motes; attack effects log the scaled damage used.
- Verified with the offline `mcs` harness against the publicized WorldBox assembly: 0 compile errors.

## 3.7.1 — Dragonkin runtime fixes

- Mount bonds now tick even before the first visual effect creates the visual root, so riders can bond from world start.
- Bonds are cleared when the world changes, and a broken bond removes `dragonkin_rider` / `dragonkin_mount` from the surviving unit so it can bond again.
- A rider cannot be claimed by two dragons, and a dead dragon or rider releases the partner cleanly.
- Dragonkin kill credit is recorded once per victim, preventing a dead target from counting repeatedly on every attack callback.
- Evolving a Dragonkin now grants the missing `dragonkin_wings` and `dragonkin_shapeshift` traits, and evolution into Dragon God grants the full Dragon God trait set.
- Frame tinting now treats all-null frame arrays as empty, guards null sprite entries, and destroys the temporary readback texture in a `finally` block.
- Verified against `Assembly-CSharp-Publicized.dll` and `NeoModLoader.dll` with 0 compile errors.

## 3.7.0 — Native-animated Dragonkin bodies

- Replaced the small procedural 32×32 Dragonkin sheets with WorldBox's own animated `dragon` frames for Adult through Dragon God ranks.
- Half-Dragons now use the native `reptiloid` humanoid body, falling back to `snake` and then human only when those species are unavailable.
- Added per-element affinity tinting of the native frames, preserving the original silhouette while making Fire, Ice, Shadow, Void, and the other elements visually distinct.
- Rank attributes still drive visual scale, so Dragon God, King, Superior, Elder, Adult, and Half-Dragon read as different sizes.
- Added bundled GameOfDragons red-dragon idle, walk, fly, bite-attack, and death frames as the primary dragon body, with native dragon frames as the fallback.
- Dragonkin shapeshift forms keep their native human/elf/orc/dwarf/snake bodies instead of all sharing one dragon sprite.
- Added a lightweight mount bond: a nearby humanoid gets `dragonkin_rider`, the Dragonkin gets `dragonkin_mount`, and the Dragonkin retaliates when the rider is attacked.
- Added Corebox soft-dependency detection and phenotype-tint logging. Void/Black is solid near-black; Shadow is 70% opaque purple.
- Verified the merged source tree against the real WorldBox publicized assembly with 0 compile errors.

## 3.6.4 — Real-assembly compile fixes

- Removed `ActorTrait.name` assignments from artifact, blessing, temple, and realm traits; WorldBox 0.51.2 has no such member.
- Changed the Dragon God aid callback to accept `BaseSimObject`, matching `Actor.attack_target`.
- Added the missing three-colour `Particle.Color` overload and interpolate from → mid → transparent.
- Made the standalone root Dragonkin manager use the same reflection-safe `ActorAsset.race` helper as the merged mod.
- Verified the merged 164-file source tree and the standalone mod against `Assembly-CSharp-Publicized.dll`, `NeoModLoader.dll`, and Unity 2022.3 reference assemblies: 0 errors.

## 3.6.3 — Dragonkin spawn and runtime fixes

- Dragonkin race/rank traits now register before `DragonkinManager.Initialize`, so existing dragons can actually receive `dragonkin_core` and `dragonkin_tiamat_lineage`.
- Manual Dragonkin, Brood, and Half-Dragon spawns now receive `dragonkin_core`; their shapeshift/terrain tick was previously inert because only `dragonkin_race` was added.
- Tiamat trait checks in the root and merged trees now use `divine_tiamat_mesopotamian` instead of the deity id, and her true form routes to the native `dragon` asset.
- Deity summon fallback no longer leaves a failed actor in the world when the fallback species is human.
- Dragonkin kill counting only increments when the target is dead, and Dragonkin buttons use the flat-tab attachment path when grouped layout is unavailable.
- Static checks now cover Dragonkin init order, spawn core traits, kill-count guarding, and tab group routing.


## 3.6.2 — Tiamat and Dragonkin form fixes

- Fixed Tiamat's transformation checks, which compared the deity id `tiamat_mesopotamian` against traits and therefore never matched. Tiamat now uses `divine_tiamat_mesopotamian`.
- Tiamat's true dragon form now restores the native `dragon` asset instead of the humanoid Dragonkin base; shifted forms keep `race = dragon` and her deity death path.
- The Dragonkin base asset and Half-Dragon summons now use the generated 32×32 body sheets; Brood summons receive their rank/element trait so they render with the correct elemental body.
- Fixed Dragonkin rank checks in interaction effects and the Zeus trait lookup used by the Dragon God; both referenced ids that are never registered.
- Shifted Dragonkin now keep evolution, shapeshift, and breeding eligibility; Tiamat is excluded from those utility targets so her three-form cycle stays authoritative.
- Added static checks for Tiamat trait routing, native dragon restoration, mythos palettes, GodRank ids, and Dragonkin element coverage.

## 3.6.1 — Centered character pivots

- Custom deity and Dragonkin sprites now use the same centered pivot as CoreBox character sheets, so feet sit on the tile instead of offsetting the unit.
- No content or balance changes.

## 3.6.0 — Drawn character forms

- Added `Code/Divine/DivineForms.cs`: every deity (except Tiamat, who keeps her dragon body) is summoned as a generated 32x32 character with a distinct silhouette, palette, headgear, and weapon.
- Dragonkin now use generated 32x32 bodies for all 6 ranks × 11 elements; rank controls body size, wings, horns, and tail, while element controls scale colour, glow, and breath.
- Custom forms are exposed through `ActorAsset` sprite overrides, so normal WorldBox movement, combat, kingdom, and reproduction logic still runs.
- Existing `UnitLooks` palettes remain as a fallback when a form asset cannot be created.
- CoreBox is not merged: its entry point and UI would conflict. Its sprite-override technique was used instead, so CoreBox can stay installed as a separate mod.

## 3.5.1 — Individual divine and Dragonkin looks

- Every deity receives a stable generated body palette and headgear based on its id, mythos, rank, and alignment.
- Every Dragonkin rank receives its own body palette and rank headgear; the six ranks remain visually distinct at a glance.
- Dragonkin keep their elemental aura, breath colour, icon, and attack colour; the aura now pulses while they are alive.
- Deity avatars, Dragonkin summons, brood summons, and shapeshifted Dragonkin all receive their generated look.
- Generated looks recolour native body sheets and add headgear; no external model files are required.

## 3.5.0 — Divine God 3.2.0 integration

- Added Dragonkin evolution by kills and rituals, with rank-trait replacement and evolution spectacle.
- Added worship points, automatic blessing/curse, and temple-keeper fallback.
- Added ten mythic events, thirteen legendary artifact traits, cosmic balance, avatars, Outer God rank, nineteen divine realms, and ten prophecies.
- Outer Gods: Azathoth, Cthulhu, and Nyarlathotep moved above Primordial with 50,000 health, 500 damage, x20 multiplier, and a sixty-second return.
- All systems are ticked from the shared runtime and preserve the 176-button layout.


## 3.5.0 — Divine God 3.1.0 integration

- Dragon God gained `dragon_god_divine`, `dragon_god_immortal`, `dragon_god_skills`, `dragon_god_servant_of_zeus`, and `dragon_god_immunity` for 38,000 health, 450 damage, x16 multiplier, unlimited ten-second revival, and six techniques.
- Zeus gained a 64x64 crown icon, gold-blue summon/attack/death presentation, ten-lightning arrival, and a distinct one-halo silhouette.
- Dragonkin expanded to 6 ranks x 11 affinities = 66, while 22 Brood powers fill the new Brood group.
- Added 50 cinematic, visual, audio, UI, ambient, and interaction features in the new `Code/Divine/Effects` folder. Features degrade to logs/particles when an API is unavailable.
- Total planned buttons remain 176: 85 deities + 1 Zeus judgment + 66 Dragonkin + 22 Brood + 2 utility.


## 3.4.0 — 2026-12-31

- Added seven-rank divine hierarchy (`father_of_gods`, `primordial`, `sovereign`, `major`, `strong`, `lesser`, `demigod`) with rank traits and rank-grouped Good/Evil tabs.
- Zeus is the sole Father of Gods, with rank baseline, immunity, judgment power, chain lightning, and a five-minute revival guard.
- Reclassified all former neutral deities into Good or Evil: 46 Good + 39 Evil = 85 deities.
- Added ten evil deities: Kali, Ahriman, Lilith, Pazuzu, Nkai, Morgoth, Nurgle, Slaanesh, the Great Horned Rat, and Palpatine.
- Removed the Neutral tab. Replaced it with a Dragonkin tab containing 6 ranks x 10 elements = 60 summon powers plus Shapeshift and Breeding.
- Added `DragonkinVisual` procedural icons, elemental aura/breath colours, summon/attack/death effects, and Dragonkin death Harmony handling.
- Dragonkin kingdoms are vassals of Olympus and register pending alliances until Zeus is summoned.
- All deities enter Combat Gods as Primordials with all Divine Arts and Primordial powers; World's End is suppressed for `divine_core` actors.

## 3.3.0 — Divine effects and full Combat Gods power

- Added `DivineVisuals`: generated pixel sprites for summon sigils, rings, vertical light pillars, stars, slashes, and orbiting motes.
- Good deities summon with gold/white radiance; evil deities with crimson/violet pressure; neutral deities with teal/silver geometry. Each deity also gets a stable hue shift from its id.
- Added a visible divine death burst, light pillar, and colored remains when a deity dies.
- Added new wrath and duel bursts, plus per-attack sparks from the same palette.
- Every deity now enters Combat Gods at Combat God tier.
- Every deity explicitly receives all eight Divine Arts: Genesis Fist, Judgment Rain, Heaven's Hand, Avatar Ascendant, Primordial Roar, Eclipse, World Tree Pillar, and Heaven's Gate.
- Every deity explicitly receives Starfall, Zero Moment, and Last Light, so the God abilities are available in addition to their school.
- Combat Gods visual choreography remains the source of the large skill animations; the new layer adds a readable divine arrival and death around it.

## 3.2.0 — Combat Gods integration

- Bundled Combat Gods 1.0.7 as a separate `CombatGods` mod folder; install both folders under `WorldBox/Mods`.
- Every summoned deity now receives a Combat Gods tier and school through `CombatGodsBridge`.
- Supreme and Elder deities receive `sakuga_tier_god`; Greater and Lesser receive `sakuga_tier_grandmaster`; Demigods receive at least `sakuga_tier_master`.
- Deity attack domains map to Combat Gods schools: lightning to Tempest Leg, projectiles to Hunter's Way, area/blunt to Earth Breaker, multi-strikes to Thousand Blades, status/illusion to Phantom Step, and support/dragon/plague to Spirit Pact.
- Combat Gods now supplies the tactical move selection, anime techniques, duels, pressure auras, and God abilities; the fallback Divine Combat aura remains for installations without Combat Gods.
- Updated the release archive to contain both `MythosRealms/` and `CombatGods/` roots.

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
