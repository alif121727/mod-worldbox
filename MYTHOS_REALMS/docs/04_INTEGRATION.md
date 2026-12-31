# 04 — Integration Design and Implementation

Status: implemented as a local release candidate, not runtime-tested.

## Entry point

`MedievalFantasy.Main` remains the only `BasicMod<Main>`. Divine God is now a static module:

```
MedievalFantasy.Main.OnModLoad()
  ... Fantasy registration ...
  Step("gods", GodLibrary.Register)
  Step("divine god", DivineGodMod.Main.Load)
  Step("mythos runtime", MythosRealms.MythosRuntime.Initialize)
  ... Fantasy systems and UI ...
```

`DivineGodMod.Main` is a static class with `Load()`, `LogInfo`, `LogWarning`, and `LogError`. It keeps all existing Divine IDs and registration calls, and is guarded by `_loaded`.

## New integration files

- `Code/Integration/MythosDivineBridge.cs` — patron mapping, Divine Champion, artifacts, dungeons, domain-to-school.
- `Code/Integration/MythosRuntime.cs` — world-ready rebuild and world-reset cleanup.

## God-system bridge

| Fantasy patron | Divine deity | Role |
|---|---|---|
| Valorn | Thor | War and storm |
| Lumina | Amaterasu | Light and moral authority |
| Mortis | Anubis | Death and judgement |
| Sylvara | Artemis | Wilds and the hunt |
| Sanguis | Khorne | Blood and battle |

The five Fantasy patrons remain the city-level religion. The 75 Divine deities remain summonable greater gods. A city's patron is stored in `mythos_patron_deity`; dedication writes one Chronicle line.

## Divine Champion

`AdventurerSystem.EnsureTraits` calls `MythosDivineBridge.TryElevate` only when the existing Fantasy promotion condition is true (level 31). The bridge:

1. checks the hero is an adventurer with a city;
2. reads the city patron;
3. requires the mapped greater deity;
4. grants the existing `divine_champion` trait once;
5. adds the tier-1 trait of one existing magic school based on `DivineCombat.AuthorityOf`;
6. writes `mythos_divine_champion` and one Chronicle line.

No second XP system and no second class system were added.

## Divine artifacts

`Forge.Create` calls `MythosDivineBridge.MarkArtifact` after the existing rarity stamp. Only Legendary/Mythic items can be marked, with a 12% chance. The item keeps its existing rarity and gains:

- data key `mythos_divine_artifact`;
- the deity ID;
- a `Divine ... of <deity>` name;
- one Chronicle line.

No seventh rarity was added.

## Dungeons and magic

- `DungeonSystem.Collapse` calls `MythosDivineBridge.OnDungeonCleared`, which records the slayer's city patron and deity in the Chronicle.
- `MythosDivineBridge.SchoolForAuthority` maps Divine domains to existing Fantasy schools: Storm→Lightning, War→Fire, Death→Dark, Wisdom→Arcane, Life→Holy, Chaos→Arcane, Shadow→Dark, Dragon→Fire, Trickster→Arcane.
- No new spell, school, dungeon, or boss was created.

## Persistence and reset

- Divine kingdom creation writes `mythos_divine_kingdom` on the kingdom.
- `DivineKingdomManager.RebuildFromWorld()` rebuilds `ActiveKingdoms` from that key after load.
- `Scheduler.ResetWorld()` calls `MythosRuntime.Reset()`, which clears `DivineCombat`, `DivineKingdomManager`, `DragonkinManager`, and `TiamatManager` static state.
- `WorldHooks` calls `MythosRuntime.OnWorldReady()` to rebuild the kingdom index.

## Registration guards

- `DivineTraits` checks `AssetManager.traits.get(id)` before adding core, deity, Dragonkin, and simple traits.
- `DivinePowers` checks `AssetManager.powers.get(id)` before adding summon and Holy War powers.
- `DivineGodMod.Main.Load()` is guarded by `_loaded`.

## What remains unverified

- Compile against real WorldBox 0.51.x/NML 1.2.x assemblies.
- Startup and tab placement.
- Save/load and world reset in-game.
- UI layout at 1280×720.
- Performance with 75 Divine powers and 41 Fantasy systems.
- Completeness of the supplied Fantasy art set.
