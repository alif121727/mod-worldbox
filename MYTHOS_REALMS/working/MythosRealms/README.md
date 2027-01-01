# Mythos Realms — Divine Civilization (WorldBox, NeoModLoader)

Turns a WorldBox map into a living medieval-fantasy world: villages grow into towns and capitals, cities found
guilds with their own halls, blacksmiths forge weapons and armor from mined and smelted metal, adventurers take
quests and rise to Legendary Hero, dungeons appear in the wilds, and kingdoms raise forts, fortresses, castles and
royal citadels as they grow.


## v3.7.2 additions

- Dragon God target stats: 38,000 health, 450 damage, 16x damage multiplier.
- Six unlimited Dragon God skills with dedicated power buttons: Cataclysm Breath, Divine Roar, Dragon God Wrath,
  Creation Roar, Oblivion Domain, and Dragon God Judgment.
- Persistent brood manager, Tiamat dragon-form manager, and matriarch succession.
- `config.json` toggles evolution, Dragonkin names, visuals, persistence, performance budget, visual LOD, and
  verbose `debug_mode` logging.
- `show_mod_guide` opens a compact in-game summary and writes `[DivineGodMod] Guide displayed: ...` to `Player.log`.
- Worship points, triggered events, active prophecies, and dropped artifacts can be captured and restored.
- Artifact drops are looted by the nearest living unit.
- Procedural crowns, halos, robes, and weapons mark deities; no 3D geometry or new ActorAsset race is created.
- Save/load persistence stores mod counters under `Application.persistentDataPath`.
- See `docs/RISIKO-DAN-ASUMSI-3.7.2.md` for unverified APIs and accepted limitations.

## Attribute and animation system (v3.7.1)
- Every deity and every Dragonkin rank now stores STR, AGI, VIT, INT, WIS, CHA and fourteen elemental affinities.
- Skill damage follows `base x (1 + element/100) x rankFactor x (1 + INT/100) x critical x ultimate`.
- Critical chance comes from AGI, status duration from WIS, and physical skills use STR instead of INT.
- Deity forms keep their native WorldBox animation container. The old static one-frame sprite override was removed, so idle, walk, attack, cast, and death animations play normally.
- Deities are differentiated by native body tint, mythos colors, hats, capes, rank scale, and a visible element-colored aura pulse.

## Dragonkin bodies and mounts (v3.7.1)
- Dragonkin ranks use the hand-drawn Game Of Dragons red-dragon frames (idle, walk, fly, bite attack, death) bundled under
  `GameResources/actors_special/divine_fallback/`. If those frames cannot be loaded, the mod falls back to the native
  WorldBox `dragon` animation and finally to the generated sheet.
- Half-Dragons use the native `reptiloid` humanoid body, then `snake`, then human.
- Every affinity is applied as a phenotype-style tint over the native frames. Shadow is 70% opaque purple; Void/Black is
  solid near-black, so the two read differently.
- Dragon God and Dragon King keep their rank scale and get a brighter aura; the tint is applied per animation state.
- A lightweight mount bond marks a nearby humanoid as `dragonkin_rider`, gives the Dragonkin `dragonkin_mount`, and makes
  the Dragonkin retaliate when its rider is attacked. It does not replace WorldBox movement.
- Every Dragonkin joins one of three clans (Bloodscale, Ironscale, Stonescale); the clan adds a small stat bonus and a
  subtle scale tint on top of the affinity colour.
- Evolution keeps the affinity and rank scale, then pulses the rank aura and logs the Half-Dragon to Adult wing-growth beat.
- Corebox is detected as a soft dependency; its presence only changes the log message, never the load path.

## Divine roster (v3.7.1)

119 deities: 77 good and 42 evil across 20 mythos groups. Deities marked with an asterisk are new in 3.7.1.

### Good deities (77)

- **Aztec** (2): Quetzalcoatl, Mictlantecuhtli
- **Celtic** (5): Morrigan, Lugh, Dagda, **Cernunnos***, **Brigid***
- **Chinese** (3): Pangu, Nuwa, Jade Emperor
- **Chinese Fiction** (4): Sun Wukong, Guan Yu, Nezha, Erlang Shen
- **Egyptian** (9): Ra, Anubis, Isis, Osiris, Ammit, **Horus***, **Thoth***, **Hathor***, **Sekhmet***
- **Greek** (15): Zeus, Hades, Athena, Helios, Artemis, Ares, Hermes, **Poseidon***, **Hera***, **Demeter***, **Apollo***, **Aphrodite***, **Hephaestus***, **Dionysus***, **Hestia***
- **Hindu** (8): Brahma, Shiva, Vishnu, **Ganesha***, **Durga***, **Hanuman***, **Lakshmi***, **Saraswati***
- **Japanese** (9): Amaterasu, Susanoo, Izanagi, Hachiman, Inari, **Tsukuyomi***, **Raijin***, **Fujin***, **Ebisu***
- **Mesopotamian** (5): Marduk, Ishtar, **Enlil***, **Enki***, **Ninhursag***
- **Norse** (10): Odin, Thor, Freya, Tyr, Hel, **Frigg***, **Baldur***, **Njord***, **Heimdall***, **Skadi***
- **Persian** (1): Ahura Mazda
- **Roman** (1): Jupiter
- **Slavic** (3): Perun, Dazbog, Veles
- **Vodou** (1): Baron Samedi
- **Warhammer 40k** (1): Emperor of Mankind

### Evil deities (42)

- **African** (1): Nkai
- **Aztec** (1): Tezcatlipoca
- **Celtic** (1): Balor
- **Chinese** (1): Gonggong
- **Chinese Fiction** (2): Demon Bull King, Lü Bu
- **Cthulhu/Lovecraft** (3): Azathoth, Nyarlathotep, Cthulhu
- **Egyptian** (2): Set, Apophis
- **Greek** (4): Typhon, Kronos, Eris, **Echidna***
- **Hindu** (2): Ravana, Kali
- **Japanese** (3): Yamata no Orochi, Izanami, Shuten-douji
- **Mesopotamian** (3): Tiamat, Lilith, Pazuzu
- **Middle-earth** (3): Melkor, Sauron, Morgoth
- **Norse** (5): Loki, Surtr, Jörmungandr, **Fenrir***, **Nidhogg***
- **Persian** (2): Angra Mainyu, Ahriman
- **Slavic** (1): Chernobog
- **Star Wars** (2): Darth Sidious, Palpatine
- **Warhammer** (5): Khorne, Tzeentch, Nurgle, Slaanesh, The Great Horned Rat
- **Warhammer 40k** (1): Horus Lupercal

## Install
1. Install NeoModLoader (NML) for WorldBox.
2. Put this folder in `WorldBox/Mods/` (it must contain `mod.json`). NML compiles it when the game starts.
Requires WorldBox 0.51.x.

## What's inside
- **Guilds** (10): Adventurer, Warrior, Mage, Blacksmith, Hunter, Merchant, Alchemist, Thieves (secret), Magic Academy,
  Temple Order. Four levels each, with unique guild-hall art, and a guild compound of two annexes per guild (v2.4).
- **Buildings** (42): guild halls, knight academy, archery range, armory, military camp, smelter, workshop, tailor,
  enchanter tower, warehouse, inn, tavern, arena, festival ground, shrine, market square, guard/wall/palisade towers,
  gatehouse, and 13 farmsteads. All original pixel art in the vanilla palette with kingdom-coloured roofs and banners.
- **Castles** (21): Fort, Fortress, Castle and Royal Citadel in Human, Elven, Dwarven, Orc and Dark styles, plus the
  Royal Palace. The capital's castle grows with kingdom power; the style follows the race.
- **Professions** (31), **adventurer classes** (13, each promoted at level 31) and ranks (6), **magic schools** (7 × 3 tiers).
- **Equipment**: 104 weapons (incl. 10 fantasy weapons with fire/frost/lightning/holy/drain effects) and 27 armors,
  six rarities (Common to Mythic), each with custom held sprites and icons.
- **Economy**: 32 goods (ore, coal, steel, mithril, adamantite, arcanite, herbs, potions, dragon scales...),
  production chains, caravan trade, quests and dungeons.

## Fantasy Realms spawn tabs
Everything the mod adds is spawned from the **FR Buildings**, **FR Units & Monsters** and **FR Knight Orders** tabs in the power bar (the last
holds a Grand Master for each order and the Chapter Houses): pick an entry, then click the map. (v2.4.0: the old main "Fantasy Realms" tab with its Spawn Menu, Spawn Tool, Chronicle,
Heroes and Bounties and Realm Overview windows was removed; turn `MfeTab.ShowMainTab` back on to restore it.)
The Blood Knight race is no longer spawned on its own: it lives on as the **Order of the Blood Knights** (Grand Master
entry in the units tab). Blood Knights already in saved worlds keep working.

**The Wild Hunt race** (new): the Wild Hunt are now a people of their own, storm elves built on the elves (same AI,
culture and diplomacy as elves). Like the Blood Knights they are spawned through their order (the Wild Hunt Grand
Master entry): the Grand Master and the whole retinue are Wild Hunters.
- **Storm Rider** (racial trait, a strong race): +70 health, +9 damage, +7 armor, +10 speed, +15% accuracy, +12% crits,
  +0.3 attack speed. Every blow bites with frost for a quarter of their damage extra (60% against slowed or frozen
  foes), slows the foe (45%) or freezes it (12%); each kill heals 30% of their health; the cold cannot hold them.
  Every Wild Hunter is also born with the vanilla **Cold Aura** trait and **Freeze Proof** (immune to ice and freezing).
  Wild Hunt order knights also get +35 health, +6 damage, +3 armor, +6 speed and +10% accuracy on top.
- **Look**: head to foot in dark frost-steel, grey-teal and deep sea-blue (arms and legs too), pale ice horns on the
  shoulders, and an ice helm
  crowned with spikes over a dark visor with cold glowing eyes; the kingdom tabard still shows on the chest.
- **Cities**: the elven buildings in black wood and frost-white with ice-blue windows, icicle shards along every
  roofline and an ice spire on top; elven castles; the land around their cities turns to permafrost.
- **Icon**: the race and its Storm Rider trait use the game's own frost-knight icon (the Cold One's), loaded from the
  installed game.
- **Culture**: they worship, smith and learn magic like elves (and lean towards ice magic).
- Only Wild Hunters and elves can swear the Wild Hunt order now (an elf veteran with more than 50 kills may still found it).

## Settings
NML mod settings ("Fantasy Realms - Systems/Balance"): switch any system off, tune resource rates, rarity luck,
guild/building/castle frequency, monster difficulty and more.

## For developers
- `Code/` C# source (NML compiles it). Content is registered centrally in `Content/FantasyContentRegistry.cs`;
  call `FantasyContentRegistry.Register(new ContentEntry{...})` to make new content spawnable.
- The pixel-art generator that drew every sprite (and the development log) are kept by the author outside the
  published mod, so the Workshop download only contains what the game needs.

Art, code and text were made with AI assistance (Claude).

## Grand Kingdoms (merged in v2.1.0)
Grand Kingdoms used to be a separate mod; it is now part of Fantasy Realms (one mod, one GUID). It makes kingdoms
build more and denser, and gives every race its own kind of city:
- denser building rules, more homes per district, faster building and construction (settings: "Grand Kingdoms - Cities");
- townhouses and rowhouses, Noble Manors and the capital's Grand Spire, in every race's style;
- street decorations (market stalls, fountains, wells, banners, bunting...) and cobbled town squares;
- racial roads (path / street / square per race) (settings: "Grand Kingdoms - Fantasy Towns").
- Since v2.4.0 the game's own buildings of humans, elves, orcs and dwarves keep their vanilla art (the old "Racial city
  looks" redraw is retired); everything this mod adds stands beside them as new buildings.
Code: `Code/GrandKingdoms/` (namespace `GrandKingdoms`, loaded by `MedievalFantasy.Main` after the races and buildings).
Art: `GameResources/GrandKingdoms/`, built by `Tools/grand_kingdoms/build.py` (run with `py -3`).
Full feature list and engine notes: `Tools/grand_kingdoms/README_GrandKingdoms.md` and `MODLOG_GrandKingdoms.md`.
If you had the separate Grand Kingdoms mod installed, remove its folder from `WorldBox/Mods/`.

## World & Wonders (v2.2.0)
Settings group "Fantasy Realms - World & Wonders" switches each of these on or off:
- **Mounted cavalry**: cities with a Knight Academy or Military Camp raise riders of their race (knights on war horses,
  elven unicorn riders, orc wolf riders, dwarven goat riders and Blood Knight nightmares). They
  patrol at home and charge enemy cities in war.
- **Tournaments**: capitals with an Arena or Knight Academy hold a knock-out joust every few years; the champion wins gold
  and the arena champion title.
- **Royal marriages and succession**: neighbouring kings marry into each other's houses (alliance); when the king of a
  large kingdom dies a rival lord may break away and start a war of succession.
- **Epic hero quests**: level 30+ heroes swear to slay a dragon, dungeon lord or great beast and return with a legendary
  weapon and a title, or die trying.
- **Heists and guild rivalries**: assassins of a Thieves' Den travel to rob the treasury of a rich rival city; rival
  guilds of neighbouring kingdoms settle feuds in champions' duels.
- **Trade caravans**: covered wagons travel between friendly cities and bring gold to both ends; bandits ambush them and
  heroes escort them.
- **Sea monsters and pirates**: krakens and sea serpents hunt boats; pirate crews land near coastal cities to raid them.
- **Mythic creatures**: griffins, pegasi, ents, wyverns and the phoenix appear in the wilds that suit them.
- Also switchable: racial crops (bloodvine) and the legendary (fiction) dungeons.
- **Siege weapons removed**: castles no longer build siege rams, ballistae, catapults, mangonels or trebuchets, they are
  gone from the spawn tabs, and any left in saved worlds are dismantled when the world loads (the "siege engines"
  setting no longer does anything; set `SiegeSystem.Removed` to false to bring them back). Trade caravans are not affected.
Every race now has its own Royal Palace, and the siege ram has proper wheels.

## Guilds, improved (v2.2.1)
- **Guild treasury**: every guild keeps its own coffer (shown in the Realm window as "(120g)"). Members pay dues, the
  Merchant Guild earns extra, and the guild's heroes tithe a tenth of their purse. The coffer pays the guild's upkeep and
  the hiring of new heroes before the city's own gold is touched.
- **The hall matters**: a guild cannot grow past a small guild without its hall standing; a grown guild whose hall is
  destroyed slowly declines until it is rebuilt.
- **Guild masters**: a living guild master makes the guild grow faster; when one dies, a successor is chosen and named
  in the Chronicle.
- **Guild services** (stronger with each level): the Temple Order heals the city's wounded; the Alchemist Guild's potions
  save badly wounded heroes; the Blacksmith Guild mends heroes' gear; the Warrior Guild drills soldiers, guards and
  knights; the Hunter Guild's rangers ride out against beasts near the city; the Mage Guild empowers the city's casters
  when it is attacked; the Magic Academy teaches caster heroes; the Adventurer Guild puts bounties on monsters
  threatening the city, paid from its coffer.

## Balance pass (v2.3.0)
Every gold source, sink and growth curve was audited and lined up with the others; the aim is a richer, faster game
without runaway inflation. Numbers are documented in `MODLOG.md` (v2.3.0 entry).
- **Guilds grow faster and cost less**: upkeep is charged once (from the coffer first, then the city), dues are a third
  of the membership, a new guild starts with 40 gold, experience needed for each level is lower (100/280/700) and
  villages can support two guilds. Level 2 and 3 halls now cost more than level 1 (they used to cost the same).
- **Heroes progress faster**: the adventurer level curve is flatter, heroes are recruited and hired more readily and
  more cheaply, gear costs 30-120 gold instead of 40-165, quests pay ~25% more and two can be open per guild level.
  The guild's tithe is still a tenth, but only every half minute instead of every few seconds.
- **Monster difficulty does what it says**: the setting now scales the health, damage and armour of dungeon creatures
  (not just their number), and harder lairs pay better loot. Dungeon loot gold and experience were raised.
- **Sane production chains**: smelting and weaving no longer destroy value (iron, steel, cloth and copper are worth
  more), inns and taverns earn even in a city without merchants, and hunters, fishers and herbalists produce more.
- **Rarity**: a master smith's best roll is ~7% Mythic instead of 16% (Mythic used to be as common as Rare at the top
  end); the Rarity Luck setting still shifts the odds.
- **Fixes found on the way**: tournament purses were minted when the capital was broke (now only what it can pay);
  the champion's payment is funded by the capital, tournaments run about every four years as advertised; siege engines
  already on the map are picked up again after loading a save; skill damage from levels was a typo (ten times too
  small); HolyBane no longer double-dips with the weapon's holy effect.

## Guilds that actually build their halls (v2.3.1)
- **Every founded guild gets a hall.** The guild pays the hall's gold cost out of its own coffer and the city raises it
  normally; if the town has no free plot the guild buys out the houses standing on one and raises the hall itself.
  A destroyed hall is rebuilt the same way. Until it stands, a guild cannot grow past level 1 or hire, and the Realm
  Overview now says "(no hall)" next to it.
- **Coffers are spent.** Halls and their upgrades, quest rewards, hiring and bounties all draw on the guild coffer first,
  so the gold shown next to a guild in the Realm window is gold that does something.
- **Hiring no longer stops in very large cities** (it used to switch off at 400 people); there is a world budget of
  hall-hired units instead.
- **City spacing fixed.** Buildings never touch: dense (default) keeps one free tile between neighbours and two between
  rows - the same as vanilla - packed keeps one tile all round, cozy two. The old dense setting put buildings side by
  side with no gap and "packed" skipped the spacing test entirely, gluing blocks into one wall and leaving no room for
  big halls.
- **Crash fixed**: one broken construction site could abort the whole production tick, which quietly stopped every
  city's gold income (and with it guild upkeep and hiring).

## Clock towers and lamp posts removed (v2.3.2)
- The town **Bell Tower** (the stone clock tower) is retired: no city builds it any more, and any standing ones are
  taken down the first time a world loads.
- The **Lamp Post** street decoration is retired the same way.
- Everything else stays: banners, market stalls, carts, wells, fountains, town trees, flower beds, bunting, statues
  and notice boards are still placed, and the capital's Grand Spire and Noble Manors are untouched.

## Fewer flags (v2.3.3)
Banner poles are much rarer: a city keeps one flag pole, plus one more per 30 buildings (so a big city still shows a
few of its kingdom colours). Towns that already grew rows of them are thinned out the next time the world loads.
Festival bunting and the other street decorations are unchanged.

## More fantasy building art (v2.3.4)
The building art gained a medieval-fantasy detail layer: dressed stone corner stones, pointed-arch windows and
doorways, dormer windows on the roofs, crockets and little pinnacles with gold tips on every civic roof, ivy on a few
stone walls, and heraldic shields and pennants on the guild halls. It is a detail pass, not a redesign - proportions and
footprints are unchanged, so save games and building placement are unaffected.

## Guild compounds (v2.4.0)
Guild halls are no longer alone: a growing guild builds a **compound** around its hall. The ten guild halls and all their
levels are unchanged (old worlds load as before); every guild gains **two annexes**, new buildings with their own art in
all five architectures (human, elven, dwarven, orc, Blood Order):

| Guild | Established (level 2) | Advanced (level 3) |
|---|---|---|
| Adventurer | Quest Board Pavilion: one more open quest, monster bounties twice a year | Heroes' Barracks: 2 more heroes, heroes heal faster at home |
| Warrior | Drill Yard: drills twice as many soldiers, twice as hard | Sparring Ring: hired heroes start 2 levels higher |
| Mage | Arcane Library: lessons for the city's caster heroes | Ley Obelisk: fireball tower |
| Blacksmith | Anvil Yard: mends twice as much gear at half price | Charcoal Kiln: turns timber into coal |
| Hunter | Hound Kennels: patrols reach further with one more hunter | Tannery: leather every season |
| Merchant | Counting House: gold income for the city and the guild | Caravan Yard: twice the caravans (counts as a market) |
| Alchemist | Herb Garden: herbs (and mana herbs at level 3) | Distillery: herbs into Healing Potions |
| Thieves | Fence's Pawnshop: +50% loot | Smugglers' Safehouse: exposed half as often |
| Magic Academy | Star Observatory: double lessons | Crystal Spire: frost-orb tower |
| Temple Order | Infirmary: tends twice as many wounded | Reliquary Cloister: cures coughs and fevers, blesses holy heroes |

- The guild raises each annex itself, on the free plot **closest to its hall**, paid from its own coffer first (it buys out
  neighbouring houses if it must). Vanilla city growth never places annexes, and vanilla buildings are untouched.
- Every working annex also makes its guild grow **15% faster** and lets a hiring hall keep **one more hero**.
- An annex works only while its guild's hall stands and the guild still has the annex's level; otherwise it is dormant.
- Spawn tab: new **guild annex** group; racial annexes sit with the racial guild halls. Search `annex` or `compound`
  in the Spawn Menu.

## Guild halls remade (v2.4.0)
All ten guild halls were redrawn: every guild now has its own silhouette that grows with the guild, instead of a
small house at level 1 and the same two towers around every level-3 hall.

| Guild | Level 1 | Level 2 | Level 3 |
|---|---|---|---|
| Adventurer | timber house with a quest porch | two-storey lodge with a timber lookout | great lodge, stone lookout tower, tavern wing, hero statue |
| Warrior | crenellated blockhouse | square keep and drill hall | fortress: tall keep, curtain walls, corner bastions |
| Mage | short tower with a crystal | tall spire with balcony and stair turret | spire cluster joined by bridges, orbiting crystals |
| Blacksmith | stone smithy, anvil and sparks | smithy with a furnace mouth and two stacks | foundry: furnace gate, great stack, crane, molten channel |
| Hunter | log cabin with antlers | thatched longhouse with trophies | lodge with a treehouse oak and a stilt lookout |
| Merchant | shop with awning and stall | tall counting house with a hoist | guildhall with arcade, spired roof and flanking townhouses |
| Alchemist | cottage with cauldron | domed lab with a glasshouse | copper-domed tower, lab, glasshouse and pipes |
| Thieves | shack with a trapdoor | shabby house with a rooftop lookout | warehouse and crooked house with a plank bridge over the roofs |
| Magic Academy | small college with a spire | domed hall, library tower and spire | campus: great dome, library tower, crystal spire, bridges |
| Temple Order | chapel with a golden cupola | basilica with a rose window | cathedral with twin gold spires and a great dome |

Every hall exists in all five styles (human, elven, dwarven, orc, Blood Order). Widths are unchanged, so halls already
standing in saved worlds keep their footprint.

## Town buildings remade (v2.4.0)
The 16 town and military buildings and the 4 city defences were redrawn so each one shows its job: a jousting list
at the Knight Academy, ringed targets at the Archery Range, a wall of shields on the Armory, a tent camp behind a
palisade, a clay bloomery furnace at the Smelter, a carpenter's yard, a jettied tailor's house with cloth on the line,
a violet-spired Enchanter Tower with glowing runes, a warehouse hoist, a tiered amphitheatre for the Arena, a maypole
with turning ribbons, a domed wayside shrine, striped market stalls, a gothic blood vat, a hoarded guard tower, a round
wall tower, a palisade lookout and a gatehouse with a rising portcullis. The Inn, Festival Ground and Market Square
keep four looks each (new ones). Every width is unchanged in every race style, so saved worlds keep their footprints.

## Townhouses and rowhouses look like vanilla homes (v2.4.0)
The Grand Kingdoms Townhouse and Rowhouse used to be tall three-storey timber houses that stood out in a vanilla town.
They are now drawn like the game's own houses: a big kingdom-coloured roof over a short wall on a stone footing, about
as tall as they are wide. Townhouse looks: cross-gabled stone house, timber cottage with a lean-to, stone house with a
little round tower. Rowhouse looks: a large house joined to a smaller one, or three small houses in a row. Every race
style uses the same houses in its own colours. Footprints and the number of looks per style are unchanged.

## Hero classes remade (v2.4.0)
- **13 classes**: the eleven old ones plus the **Bard** (support: songs that enrage allies, a chord that stuns foes;
  hired at Adventurer Guild halls from level 2) and the **Druid** (nature caster who heals allies and roots enemies;
  hired at Hunter's Lodges from level 2, likelier in forest cities and among elves).
- **Every class has a kit of three**: a **passive** (always on), its **active skill** (three tiers by rank) and, after
  promotion, an **ultimate** on a long cooldown that fires when the hero is hurt, faces a strong foe, or now and then.
- **Promotion at level 31** (Expert): the hero becomes its advanced class, with extra stats, a new name, a new look
  with a cape and the ultimate. Heroes in saved worlds who are already level 31+ are promoted when the world loads.

| Class | Passive | Promoted to | Ultimate |
|---|---|---|---|
| Warrior | Battle Hardened: a shield when badly hurt | Champion | Champion's Challenge: staggering sweep around the champion |
| Knight | Protector: shields allies fighting nearby | Knight Commander | Rally the Line: shields and patches up every ally nearby |
| Archer | Hawk Eye: longer range, rarely misses | Marksman | Hail of Steel: a storm of arrows |
| Ranger | Snare: slows enemies that come close | Warden | Hunter's Ambush: three piercing, slowing shots |
| Mage | Mana Surge: stronger spells in battle | Battlemage | Elemental Nova: burning burst around the caster |
| Wizard | Counterspell: silences enemy casters nearby | Archmage | Meteor Storm: a rain of burning stars |
| Healer | Soothing Presence: allies nearby slowly heal | Lifebinder | Sanctuary: big heal and shield for every ally nearby |
| Priest | Hallowed Ground: the unholy burn near the priest | High Priest | Divine Judgment: column of holy fire |
| Paladin | Aura of Devotion: allies nearby heal, curses lift | Crusader | Avenging Wings: holy burst that also heals |
| Assassin | Vanish: slips away in smoke when badly hurt | Nightblade | Death Mark: blink strike, triple damage to a wounded foe |
| Berserker | Bloodlust: rage below half health | Ravager | Rampage: rage and a whirl of axes |
| Bard | Inspiring Song: allies fight with fury (casters with power) | Skald | Anthem of Heroes: heals and enrages every ally nearby |
| Druid | Wild Growth: heals allies, roots enemies | Archdruid | Wrath of the Wild: thorns crush and tangle every foe nearby |

- **Looks**: every class has its own outfit on the map (new headgear: horned helm, feathered hat, circlet, antlers);
  promoted heroes wear a cape in their class colours. Soldiers, knights and other professions keep their old outfits.
- **Icons**: 26 new class medallions (one per class, one gold-rimmed with a crown per advanced class).


## Profession portraits and a new Smelter (v2.4.0)
- The 31 profession icons (farmer, miner, smith, guard, wizard...) are now portraits: a face with hair or a beard, the
  headgear of the trade, clothes in the colours the unit wears and the tool of the trade held beside the shoulder.
- The Smelter is now a stone blast furnace with iron bands and a glowing mouth beside a small smelting house, instead
  of a brown clay beehive. Same width, so footprints are unchanged.

## The rest of the art remade (v2.4.0)
- **Castles**: every race builds its own castle now. Humans: stone walls, cone towers, a square keep. Elves: low white
  walls with ivy, needle spires, trees. Dwarves: massive sandstone walls, square towers, a rune gate. Orcs: a log
  palisade with timber watchtowers and tusks. Blood Order: black gothic stone, spikes and red windows. Same for the
  Royal Palaces. Sizes unchanged.
- **Farms**: each farm is built around its crop (windmill, corn crib, root cellar, carrot cart, rice paddy with a stilt
  granary, red barn, orchard, vineyard, herb garden, mushroom hut, cotton bales, flax pond, crystal greenhouse).
- **Noble Manor and Grand Spire** (Grand Kingdoms) drawn like vanilla buildings with big kingdom roofs, in every race's
  colours; their racial names were updated to match.
- **Dungeon lairs**: all 14 redrawn as proper landmarks (goblin cave with a hut on top, webbed spider crag, broken
  colonnade, tusk-gated orc fort, ruined keep, necromancer spire, fire portal, dragon cave spilling gold, dwarven cliff
  gate, troll bridge, swamp witch hut, sunken temple, frost barrow, horned labyrinth gate).
- **Icons**: guilds are now heraldic shield crests and adventurer ranks are medals (copper to fire, with a crown for
  Legendary).
- Kept as they were (already detailed): the 48 animated monsters, crops, street decorations, weapon and armor icons.
- **Monsters**: all 42 monsters are drawn from scratch now (they used to be recoloured vanilla units, so many shared a
  body): goblins with ears and rags, horned orc warlords with capes, bull-headed minotaurs, bearded frost giants,
  hooded cultists, witches, skull-faced undead kings, bat-winged fiends, flame-wreathed shadows, eight-legged spiders,
  winged wyrms and finned sea serpents, a tentacled kraken, a walking treant, a firebird, griffins, pegasi and riders
  on horses, stags, wolves and goats. Each walks in 4 frames and wades in water; weapons sit where they did before.

## Hand-drawn monsters (v2.4.0)
All 35 creatures are drawn by hand again (rework), bigger and with real shading: minions are about 1.5x a unit, bosses
2-3x (so bosses only get a light extra scale now). Each is built from shaded parts lit from the front, with arms, legs,
wings, tails and tentacles that really move as it walks: big-eared goblins in rags, a goblin warchief with a bone crown,
skull pauldron and red cape, a deep goblin with a miner's lamp and glowing eyes, a kobold with a snout, frill and long
tail, an imp on bat wings, tusked orcs with war paint and spiked pauldrons, an orc warlord in iron with a horned helm and
skull banner, hunched long-armed trolls with moss on their backs, a troll king with a stone crown and mossy beard, a frost
giant with an ice crown and white beard, a bull-headed minotaur with a nose ring, a winged pit fiend with shoulder flames,
a shadowflame crowned in flickering violet fire, a harpy with feathered wings, a rusty-helmed skeleton knight, a crowned
bone baron and forgotten king, a hooded lich with orbiting soul flames, a gaping ghoul with claws, a drowned one with
seaweed hair and barnacles, a hooded wraith with a chain, a red cultist, a swamp hag in a crooked hat, long-legged
spiders and a crowned spider queen with glowing markings, an ember wyrm with a glowing belly, a wyvern with a stinger,
sea serpents with fin crests, a griffin, a pegasus, an ent with a leafy crown, a burning phoenix and a big-eyed kraken.
The cavalry riders, pirates and siege engines keep their vanilla-based art.

## People join the guilds (back to the old system)
Guild halls are no longer spawners of big garrisons. People of the city simply **join** a finished hall as heroes of its
own classes, free, up to a roster of **5 / 6 / 7 heroes** by guild level (+1 per working compound annex; the
Heroes' Barracks gives +2). A hall takes in new members as its heroes fall. Craft halls staff their city the same way.
At most 900 guild units live in the whole world at once. The "Guild spawner budget" setting is gone.

## Heroes with more power (v2.4.0)
- **More skills**: every class learns a second active skill at level 11 and a third at level 21 (Shield Wall and Leaping
  Strike, Taunt and Lance Charge, Fire Arrows, Snare Trap, Mana Shield, Time Stop, Lifebloom, Holy Nova, Lay on Hands,
  Divine Shield, Poisoned Blade, Smoke Bomb, Ground Slam, Decapitate, Song of Courage, Lullaby, Barkskin, Thorn Burst...),
  each with its own cooldown, then the ultimate at level 31.
- **Magic for everyone**: at level 11 every fighting class awakens a spell school of its own: warriors and berserkers
  fire, knights and paladins holy, archers lightning, rangers nature, assassins dark, bards arcane.
- **Companions**: from level 11 rangers keep a wolf and druids a bear that follows and fights beside them.
- **Gear**: adventurers who join the guild are kitted out with weapons and armor for their class.

## Jobs that really work (v2.4.0)
Professions are no longer just labels:
- **A citizen's profession follows its real job.** WorldBox's own farmers are Farmers, woodcutters Woodcutters, miners
  Miners, hunters Hunters, herb / berry / honey gatherers Herbalists, builders Builders, Masons or Carpenters.
- **Eight new working jobs** join the game's job list, handed out by cities like the vanilla ones when the city has the
  workplace. The worker walks there, works with a tool like a vanilla worker and every finished shift produces:

| Job | Works at | Each shift |
|---|---|---|
| Blacksmith | Forge, Anvil Yard, Smelter, Armory | smelts ore into copper, iron and steel |
| Armorer | Armory, Forge | smelting, steel first |
| Tailor | Tailor's Shop, Warehouse | cloth from cotton or flax |
| Alchemist | Alchemist Lab, Herb Garden, Distillery | healing and mana potions |
| Merchant | Market, Market Square, Merchant Guildhall, Counting House | gold |
| Fisherman | the shore | fish |
| Healer / Priest | Temple, Wayside Shrine, Grand Temple, Infirmary | heals the wounded / blesses citizens |
| Mage | Mage Tower, Magic Academy, Enchanter Tower, library | studies, now and then a mana herb |

These goods now come from the work done instead of a head count, so a city needs the workplace and the workers to make
them. Staff spawned by craft halls start their job straight away.

## A bigger arena with real duels (v2.4.0)
The Arena is now a great amphitheatre (48 px wide in every race style, was 34): three tiers of seats packed with a
cheering crowd, a wide sand floor, arched gates with torches, a royal box under a kingdom canopy and banners on the rim.
Every so often two of the city's fighters walk into the arena, meet on the sand in the middle and fight with real blows.
Duels are never to the death: no hit takes a duellist below a fifth of their health, and the loser yields at 30%.
The winner takes the gold purse (half paid by the city), experience and the crowd's cheers; five wins make an Arena
Champion. Arenas already standing in saved worlds are drawn bigger too, so they may overlap their neighbours a little.

## Knight orders (v2.4.0)
The seven knight orders (four open to any people, one of the dwarves, one of the orcs and one of the Blood Knights) are not kingdoms like the others. Each is a base of its own that grows like a normal city, at most one per
order in the world, and you place it yourself: in the spawn menu (search "order" or "grand master") pick an order's
**Grand Master** and click empty land. The Grand Master raises the order's base right there with five knights and three serving brothers,
becomes its ruler, and the base lays the foundations of its Chapter House castle at once, free of cost (no wood,
stone or gold needed). Orders never appear at random. A great warrior can found one, though: any unit of a civilised kingdom with **more than 50 kills** (not a king, not already sworn to an order) leaves home, walks to open land 15 to 45 tiles away and there founds one of the orders that has no nation yet, becoming its Grand Master with the same knights, brothers and free Chapter House (elves and Wild Hunters found the Wild Hunt, dwarves the Deep Anvil and orcs the Bloodtusk Warband, and only they found those three; otherwise the order is chosen at random; one veteran per order at a time, and after about six years on the road without finding land the quest is given up). The order's nation is named after the order and
wears its banner's colours (Dragon Knights dragon red and gold, Silver Wolves charcoal and silver, Wild Hunt black iron and ice, Iron
Gauntlet crimson and iron, Deep Anvil gold and deep blue, Bloodtusk rust red and bone, Blood Knights black and crimson). The Wild Hunt's base and retinue are Wild Hunters (storm elves), the Deep Anvil's dwarves, the Bloodtusk's orcs and the Blood Knights' are Blood Knights (vampire knights). The Dragon Knights took the place of the Ashen Pyre: Ashen Pyre nations in saved worlds become Dragon Knights. Each order's kingdom also flies its own kingdom banner (in the kingdom list, diplomacy and on the map) instead of a random one: the Dragon Knights a dragon's head on a winged banner, the Blood Knights bat wings over a drop of blood on a blood-dripping banner, the Silver Wolves a wolf's head on a round targe, the Wild Hunt an ice helm on an icicle banner, the Iron Gauntlet a gauntlet on a quartered shield, the Deep Anvil an anvil and hammer on a crenellated stone tablet, and the Bloodtusk a tusked skull on a stretched hide. Orders never break away from whole kingdoms. Click the order's city with the same menu entry's
remove tool to disband it.

Every order also raises its **own buildings** instead of the human ones, all of them: its hall (3 levels), barracks,
watch tower, stockpile, well, bonfire, training dummy, first tent, the mod's knight academy, archery range, armory,
military camp, guard / palisade / wall towers and gatehouse, and, in place of the windmill, its own workshop. Buildings
already standing in a base are rebuilt in the order's style a few at a time. The Wild Hunt are their own race of storm elves: a host
in black frost-rimed plate and spiked helms of ice with cold glowing eyes (an original dark-fantasy design, not a copy
of any game's). The Dragon Knights build in warm red stone with crimson cones, gold trim and golden dragon heads, and keep a Dragon Roost with a glowing dragon egg. The Blood Knights build in black stone with black spires, blood-red windows and crimson braziers under bat wings, and keep a Blood Font. The Silver Wolves builds in dark slate with charcoal cones, a silver wolf's head on every tower and
silver crescents, and brews bane in a Bane Still. The Wild Hunt builds fortresses of black stone under spires of ice,
with frost-rimed walls and cold blue light, and opens a Frost Rift. The Iron Gauntlet builds in pale polished stone with crimson
cones and gold trim, and works an Order Smithy. The Deep Anvil builds squat crenellated granite towers with gold trim, deep blue roofs, rune-lit windows and a golden anvil on every wall, and works a Rune Forge. The Bloodtusk builds timber war-forts of dark logs under raw hide, with bone tusks on every tower and tusked skulls over the gates, and raises a Bone Totem. Each order nation also wears its banner's exact colours (the Silver Wolves
is silver).

The base grows like any normal city: it spreads over new land, builds houses and every other building a town of its
people would, while its hall, barracks, towers and the rest keep the order's own design. It founds no further cities.
Its knights also live in **War Tents** (tall striped pavilions in the order's colours, pitched whenever the base runs out of
room, up to 12) and up to four barracks, raised free of cost once the first tent stands. Everyone in an order's nation is in the order: every grown unit (newcomers and children who come of age too)
swears the oath (order trait, crest icon) and wears the order's colours; about two in three serve as knights, the rest
as serving brothers who build and gather. Every so often the order
rides out on its crusade, and each crusade kill pays the knight from the order's treasury and adds to its renown.

| Order | In battle | Crusade |
|---|---|---|
| Order of the Dragon Knights | every blow burns with dragonfire (+30%, may set the foe alight); +80% to great beasts; shrugs off fire | the greatest beast near the kingdom, else the nearest enemy city |
| Order of the Blood Knights (vampire knights) | each blow drinks the foe's blood (heals a quarter of the damage) and may slow it | raids on the nearest enemy city |
| The Silver Wolves (monster hunters for hire) | +60% damage to every monster; bane-oiled blades may poison it | the most dangerous monster in reach |
| The Wild Hunt (storm riders of the old legend) | chills and slows its foes, may freeze them; fast and sharp-eyed | any prey near its cities |
| Order of the Iron Gauntlet | drains life with each blow, curses foes | raids on the nearest enemy city |
| Oath of the Deep Anvil (dwarves) | hammer blows may stun; +50% damage to great beasts and giants; very heavily armoured | the greatest beast near the holds, else the nearest enemy city |
| The Bloodtusk Warband (orcs) | blows may throw the warrior into a blood frenzy; +40% damage to wounded foes | raids on the nearest enemy city |

Every sworn knight wears the order's own armour and fights with the order's skill; the Grand Master wears a crown
(snow-white hair for the Silver Wolves, great antlers for the Wild Hunt's Huntsman) with a gold-lined cape and also has the order's ultimate. Each plays its own big animation.

| Order | Look | Knight's skill | Grand Master's ultimate |
|---|---|---|---|
| Dragon Knights | crimson dragon-scale plate, horned dragon helm (gold for the Dragon Lord), fire-red cape | **Dragon's Breath**: dragonfire bursts out and burns every foe near | **Wings of the Wyrm**: a great firestorm all around |
| Blood Knights | the Blood Knight people's own black plate and crimson cape | **Crimson Bite**: drinks the foe's blood, leaving it slowed | **Blood Moon**: a storm of blood batters every foe around and heals the master |
| Silver Wolves | black-brown studded leather, long pale hair tied back, no helmet, two swords (steel and silver) across the back | **Silvered Bane**: a quick cut that poisons the quarry | **The Hunter's Mark**: closes in a blur for the killing blow |
| Wild Hunt | elves in black frost-rimed plate, spiked ice helm, cold glowing eyes | **Hound's Lunge**: lunges like a spectral hound, chilling the foe | **Ride of the Storm**: a storm of spectral riders freezes every foe around |
| Iron Gauntlet | polished steel, crimson plume and cape | **Iron Fist**: a gauntleted blow that stuns | **The Crown's Wrath**: every ally near is healed and fights in a fury |
| Deep Anvil | dwarves in blue runic steel, steel helm with a glowing rune (gold for the Anvil-Lord), deep blue cape | **Rune Hammer**: a rockfall blow that stuns | **The Mountain's Wrath**: a ring of heaving stone stuns every foe near |
| Bloodtusk | orcs in rust-red spiked iron, bone-horned skull helm, hide cloak | **Tusk Gore**: a filthy cut that poisons | **Howl of the Red Tusk**: every ally near is patched up and goes into a frenzy |

Every order also has its own **armor set** (armor, helm and boots), never crafted or sold: the order hands it to every
knight and the Grand Master free of cost (Rare, the Grand Master's Legendary), and whatever they wore goes to the city's storage.

| Order | Armor | Helm | Boots |
|---|---|---|---|
| Dragon Knights | Dragonscale Plate (fire resistant) | Dragon Helm | Dragonscale Sabatons |
| Silver Wolves | Wolf-Hunter's Leathers (fast, critical hits) | Grey Wolf-Pelt Hood | Hunter's Boots |
| Wild Hunt | Rimeplate | Ice-Crowned Helm | Frostwalker Sabatons |
| Iron Gauntlet | Iron Gauntlet Plate | Gauntlet Great Helm | Ironshod Sabatons |
| Deep Anvil | Runeforged Plate (heaviest) | Rune Helm | Anvil Boots |
| Bloodtusk | Bloodtusk War Iron (extra damage) | Tusked Skull Helm | Spiked War Boots |
| Blood Knights | Blood-Oath Plate | Bat-Winged Helm | Crimson Sabatons |

Orders hold up to 60 knights (more with Chapter Houses and renown). Every order builds its own Chapter House castle
and War Tents, each with the great keep flying the order's war banner:

| Order | Chapter House castle | War Tent | Knights wear |
|---|---|---|---|
| Dragon Knights | warm red stone, crimson cones with gold trim, a dragon hall, golden dragon heads on the keep and over the gate, fire braziers | crimson scaled tent with a golden dragon's head on the pole | crimson dragon-scale plate, horned helm |
| Blood Knights | black stone, square towers crowned with crimson braziers, a gothic chapel lit red, bat wings over the gate | black tent with crimson trim, bat wings on the pole and a blood brazier | black plate, crimson cape |
| Silver Wolves | dark slate, horned towers, a great silver wolf's head over the gate | dark leather tent, silver seams, a silver wolf's head on the pole, a monster skull | studded leather, pale hair, two swords on the back |
| Wild Hunt | black stone and ice: ice-spired towers, a glowing frost rift in the hall, ice shards over the gate | black frost-rimed pavilion with ice shards on the pole | black frost-rimed plate, spiked ice helm |
| Iron Gauntlet | pale polished stone, gold-trimmed battlements, crimson cones, an iron fist over the gate | steel-and-crimson striped pavilion with a gold finial | polished steel, crimson plume and cape |
| Deep Anvil | granite with gold trim, squat rune-lit towers, a rune forge hall, a golden anvil over the gate | stout deep blue tent with gold trim and an anvil on the pole | blue runic steel, rune helm |
| Bloodtusk | a timber war-fort with tusked towers, a war-chief's long hall and a great tusked skull over the gate | hide tent with red war paint, a tusked skull on the pole | rust-red spiked iron, skull helm |

Chapter Houses are as wide as a tier-3 castle (ones already standing in saved worlds may overlap their neighbours);
the knights rest and heal there.

## Anime-style skills (v2.4.0)
Every class now has a signature move with a big anime-style animation (10 frames: charge, flash, full burst, afterglow),
played by its first skill and, drawn bigger, by its ultimate:

| Class | Animation | Class | Animation |
|---|---|---|---|
| Warrior | Blade Storm: crescent blades spinning round the warrior | Knight | Aegis: a golden hexagon shield of light |
| Archer | Starfall: arrows of light raining down | Ranger | Hunter's Mark: a rune crosshair locks on, then a burst |
| Mage | Eruption: a fire pillar bursts from a magic circle | Wizard | Meteor: a sky circle opens and a meteor crashes down |
| Healer | Bloom: a pillar of light with whirling petals | Priest | Judgment: a pillar of holy light from the sky |
| Paladin | Wings: golden wings unfold behind a cross of light | Assassin | Shadow X: two shadow slashes cross into an X |
| Berserker | Berserk: a roaring aura of red flame | Bard | Resonance: rings of sound and dancing notes |
| Druid | Thornburst: thorned vines erupt in a ring | | |

Every skill and spell also opens a spinning magic circle under the caster, in its element (fire, frost, storm, holy,
arcane, nature, dark, blood or steel). Mages and druids play their signature move on their school spells.

## v2.4.1
- Knight orders: a warrior needs **more than 50 kills** to found one (was 50 or more); the orders have their own
  **FR Knight Orders** tab (a Grand Master per order and the Chapter Houses), and an order's base now grows like a
  normal city (no more 12-house / 28-zone / military-only limits).
- The Wild Hunt race shows its name again (the "missing text: mfe_wild_hunt" error is gone).
- New mod icon and Workshop logo.

## v2.4.2
- Fixed villages that belonged to no living kingdom (no king, missing from the kingdom list, could not go to war
  until the world was saved and loaded). A unit whose kingdom has fallen now becomes a nomad instead of founding a
  village for the dead kingdom, the mod's cavalry, wagons, siege engines and beasts no longer found villages, and
  any village already stuck this way becomes a kingdom of its own within a few seconds.
- Guilds are cheaper and busier: guild halls and their compound annexes cost half as much to build, a hall upgrade
  costs x1.2 / x1.5 of the small hall (was x1.3 / x1.8), and guild upkeep is halved. Halls take in **5 / 6 / 7**
  members by guild level (was 3 / 4 / 5) and fill up twice as fast. The world-wide cap on guild units is now 900.
- Fixed human veterans always founding the Blood Knights. Humans now found one of the human orders (Dragon Knights,
  Silver Wolves or Iron Gauntlet) at random; the Blood Knights are founded only by Blood Knights or with their
  Grand Master button.
- Fixed dungeon minions attacking their own boss (Dragon Cave and others). A lair's minions now serve the boss's own
  side; lairs in older saves are mended within a few seconds of loading.

## v2.5.0
Non-combat improvements brought over from Fantasy Realms Enhanced. Enhanced's combat systems (magic and sword
paths, the Seven Great Powers, war hosts, titans, the new dungeons and monsters) are not part of this mod, and there
is no Worldfall support.
- **Kingdom mines**: a new building that grows in place from a Mine Shaft (village) to a Mine (town) and a Deep Mine
  (city). It digs stone, coal and ore every year, plus silver, gold and gems, and from a Deep Mine mythril and
  adamantite. Cities in hills and mountains dig half again as much. One mine per city, two from Large City up.
- **Guild Docks and ferries**: a coastal city with an Adventurer Guild builds a Guild Dock on its shore. Its
  adventurers can answer bounties on other islands: they board one of the game's small trading boats (with gold
  sails), sail to the coast nearest the target and come home when the bounty is over. Each dock has at most four
  boats at sea at once. A boat that cannot find a sea route lands its passengers after a while.
- **Guild bounties**: every city with an Adventurer Guild posts bounties of its own, paid from the city's gold, on
  the most pressing dungeon or monster anywhere on the map. Only a dungeon's lair gets a flag.
- **Adventurer Guilds everywhere, and sooner**: any settlement of 10 people may found one (was a town of 20), it never
  waits for a free guild slot, its hall goes up first and sooner, and it grows and is enlarged faster.
- **Cheaper buildings**: every building this mod adds costs half as much to build (at least 1 of anything it needs).
- **Kingdoms build more and faster**: building pace counts 1.75 times, construction speed twice and housing room 1.3
  times on top of the settings; towns look for their next building twice as often, and the planner looks for the
  mod's buildings every 3 seconds with a higher chance. New defaults: building frequency 150, build pace and
  construction speed 300. A town whose homes are full still raises a building half the time.
- **The town square stays clear**: guild halls, annexes, mines and hero statues are no longer squeezed in round the
  campfire, and keep the same room round them as any other building.
- **Crafting costs by material**: in the game's crafting every weapon and armour piece of this mod costs what it is
  made of (wood, metal, silver, gold, mythril, adamantite, leather), and staves also need a gem. Before, everything
  cost 2 common metals.
- **Dungeons rise far from the kingdoms**: at least 90 tiles from every town, with no kingdom's land within 24 tiles
  (70 and 20, then 55 and 16, on a crowded map). A dungeon a hero discovers is looked for in a wider area.
- **A dungeon stands until its master is defeated**: the boss keeps to its lair and no longer leads its war bands,
  and a lair destroyed while its boss lives is raised again.
- **Fixed: dungeon lairs left on the map after their master died.** Lairs now come down at once, and every half
  minute any lair with no living master is taken down, also in saved worlds.
- **Fixed: red bounty flags left all over the map.** Flags now come down at once, and any stray flag (also in saved
  worlds) is cleared within half a minute.
- **Fixed: villages that were not real kingdoms** (dropped from the kingdom list, or belonging to a wild or mob
  kingdom). They become kingdoms of their own within a few seconds, and units of wild or mob kingdoms no longer found
  villages.
- Adventurer parties set out for dungeons twice as often and from up to 160 tiles away (was 100).
- Redrawn art: a bigger level 2 Adventurer Guild (a two-storey lodge with a side wing, lookout and fenced yard) in every
  race's style, and the Goblin Cave, Spider Cave, Fallen Dwarf Hold, Dragon Cave and Frost Barrow as real crags.


---

## Mythos Realms integration

This build unites Divine God 2.9.1 and Fantasy Realms 2.5.0 in one NML mod.

- One NML entry point: `MedievalFantasy.Main`.
- Divine content loads as a module from `DivineGodMod.Main.Load()`.
- 119 deities, 39 divine kingdoms, 119 summon powers, 66 Dragonkin, 22 Brood, Tiamat forms, and the Divine combat layer remain available.
- Every deity (except Tiamat, who keeps her dragon body) is summoned as a generated 32x32 character with a distinct silhouette, palette, headgear, and weapon.
- All 6 Dragonkin ranks × 11 elements get generated 32x32 bodies: rank controls size, wings, horns, and tail; element controls scale colour, glow, and breath. Elemental aura, icon, and attack colours remain.
- CoreBox is not bundled; it can stay installed separately. Mythos Realms uses the same `ActorAsset` sprite-override approach.
- The five Fantasy patrons are local aspects of greater Divine deities: Valorn/Thor, Lumina/Amaterasu, Mortis/Anubis, Sylvara/Artemis, Sanguis/Khorne.
- Temple Order dedications write a stable city key and a Chronicle entry.
- Fantasy heroes that reach level 31 can become Divine Champions; their deity domain selects one existing magic school.
- Legendary and Mythic Fantasy items can be marked as divine artifacts without adding a new rarity.
- Dungeon clears record the city patron and deity in the Chronicle.
- Divine kingdom IDs are stored on the kingdom and rebuilt after save/load; world reset clears Divine runtime dictionaries.

WorldBox 0.51.x and NeoModLoader 1.2.x are required. Local integration only until redistribution permission is recorded.
