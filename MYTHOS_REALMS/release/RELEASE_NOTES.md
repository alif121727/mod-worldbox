# Mythos Realms 3.7.1

This release was prepared by an AI agent (OpenHands) on behalf of the repository owner.

## 3.7.1 fixes

- Mount bonds tick before the first visual effect creates the visual root.
- Stale bonds are cleared on world change; broken bonds remove their traits from the surviving unit.
- One rider cannot be claimed by two dragons.
- Kill credit is counted once per victim.
- Evolved Dragonkin receive `dragonkin_wings`, `dragonkin_shapeshift`, and the full Dragon God trait set when they reach that rank.
- Null frames are treated as empty and temporary readback textures are destroyed in `finally`.

## 3.7.1 deity expansion

- Roster grows from 85 to 119 deities (77 good + 42 evil) with 34 new summonable gods.
- New Greek: Poseidon, Hera, Demeter, Apollo, Aphrodite, Hephaestus, Dionysus, Hestia.
- New Norse: Frigg, Baldur, Njord, Heimdall, Skadi, Fenrir, Nidhogg.
- New Egyptian: Horus, Thoth, Hathor, Sekhmet. New Japanese: Tsukuyomi, Raijin, Fujin, Ebisu.
- New Hindu: Ganesha, Durga, Hanuman, Lakshmi, Saraswati. New Mesopotamian: Enlil, Enki, Ninhursag.
- New Celtic: Cernunnos, Brigid.
- Each new deity has a rank, kingdom, elemental profile, affinity colour, overlay list, icon, summon power, and death animation id.
- Poseidon owns Poseidon's Trident, receives it on summon, and drops it with a 20% chance.

## Highlights

- **Dragonkin no longer use the small procedural 32×32 sheets.** Adult through Dragon God ranks now animate with the
  hand-drawn red-dragon frames from the supplied Game Of Dragons archive: idle, walk, fly, bite attack, and death.
- **Half-Dragons use the native `reptiloid` humanoid body**, with `snake` and human as fallbacks.
- **Affinity tinting** is applied per animation state. Fire, Ice, Lightning, Earth, Wind, Water, Shadow, Light, Poison,
  Nature, and Void/Black are visually distinct. Shadow is 70% opaque purple; Void/Black is solid near-black.
- **Rank scale and aura** still separate Dragon God, Dragon King, Superior, Elder, Adult, and Half-Dragon. Dragon God and
  Dragon King get a brighter aura pulse.
- **Mount bonds**: a Dragonkin can bond with a nearby humanoid, mark it as `dragonkin_rider`, and retaliate when the rider
  is attacked. The Dragonkin itself keeps WorldBox movement and combat AI.
- **Three Dragonkin clans** (Bloodscale, Ironscale, Stonescale) add a small stat bonus and a subtle scale tint.
- **Visual evolution** keeps the rank scale and adds an aura pulse on promotion, with a dedicated Half-Dragon to Adult
  wing-growth log line.
- **Corebox is a soft dependency**: the mod logs whether it is present, but never requires it.
- **Fallback chain**: Game Of Dragons frames → native WorldBox dragon/reptiloid animation → generated sheet.

## Install

Extract `MythosRealms-3.7.1.zip` into `WorldBox/Mods` so both folders exist:

```text
WorldBox/Mods/MythosRealms/mod.json
WorldBox/Mods/CombatGods/mod.json
```

Delete `worldbox_Data/StreamingAssets/mods/NML/CompiledMods` after replacing the files.

## Verification

- Real-assembly compilation: 173 merged C# files, 0 errors against `Assembly-CSharp-Publicized.dll`, `NeoModLoader.dll`,
  and Unity 2022.3 references (15 harmless warnings).
- Static checks: 168 C# files, 85 deities, 6,129 assets, 0 errors, 1 tooling warning (tree-sitter not installed).
- The Game Of Dragons frames are bundled at `GameResources/actors_special/divine_fallback/`; the archive contained no
  license text, so attribution is recorded in `THIRD_PARTY_NOTICES.md`.
- Runtime behavior still needs a live WorldBox 0.51.2 launch. The sprite path and texture-readability paths are guarded by
  try/catch and fall back to native animation if the game rejects them.

## Known limits

- WorldBox applies `get_override_sprite` through the normal renderer; the animation uses simulation time and the actor's
  movement/attack state. It is not a full prefab state machine, so the fly state appears only when the actor is actually
  flying.
- Mount bonds are a lightweight association, not a native rider attachment; the rider is not drawn on the Dragonkin's back.
