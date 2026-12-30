# Offline compile-check

The files in this directory are **not part of the mod** and are not loaded by
NeoModLoader. They exist only to type-check `DivineGodMod/*.cs` on a machine
without WorldBox installed.

- `stubs.cs` mirrors the WorldBox and NeoModLoader members the mod calls. The
  signatures were copied from the decompiled 0.51.x assemblies and the NML
  source.
- `compile-check.sh` compiles the stubs plus the mod sources with Mono `mcs`.

Run it from the repository root:

```bash
sudo apt-get install -y mono-mcs   # once
bash tools/compile-check/compile-check.sh
```

A successful run prints `compile-check OK`. This proves the mod sources are
syntactically valid and agree with the stub signatures. It does **not** prove
that the real game and NML builds accept them; that check happens when
NeoModLoader compiles the mod at game startup.
