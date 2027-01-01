# Mythos Realms 3.7.2 — Risiko dan Asumsi

Dokumen ini menyertai perubahan v3.7.2 pada mod Mythos Realms. Isinya menjelaskan
apa yang sudah dikerjakan, API yang belum diverifikasi di dalam game, dan batasan
yang sengaja diterima.

## Ringkasan perubahan

1. Dragon God sekarang memakai stat target 38.000 health, 450 damage, dan
   multiplier damage 16, dengan enam skill tanpa cooldown: Cataclysm Breath,
   Divine Roar, Dragon God Wrath, Creation Roar, Oblivion Domain, dan Dragon God
   Judgment.
2. Brood memiliki `BroodManager` untuk spawn superior brood, matriarch, dan
   pengecekan matriarch yang hidup.
3. Tiamat memiliki manager bentuk dragon: transformasi ke dragon/human,
   pemanggilan brood saat summon, dan pewarisan matriarch saat Tiamat mati.
4. `config.json` di root mod dapat menyalakan/mematikan evolution, nama
   Dragonkin, visual, dan persistence; juga mengatur budget performa serta jarak
   LOD visual.
5. Worship points, event yang sudah terpicu, prophecy aktif, dan artifact yang
   sudah drop dapat dibaca dan dipulihkan lewat API state.
6. Artifact yang drop diberikan kepada unit hidup terdekat sebagai loot;
   jika tidak ada unit di sekitar, drop dilewati dan dicatat di log.
7. Visual ilahi memakai overlay prosedural (mahkota, halo, jubah, senjata) yang
   mengikuti actor, bukan model 3D baru.
8. Budget performa membatasi particle berdasarkan jarak kamera dan mencatat
   subsystem yang melewati budget.
9. State mod disimpan ke `Application.persistentDataPath` setiap 60 detik dan
   dipulihkan saat world siap.

## Batasan API yang diterima

Batasan berikut tidak diperbaiki pada v3.7.2 karena API game tidak menyediakannya
secara aman:

1. **12 ras ActorAsset kustom.** WorldBox 0.51.2 tidak menyediakan jalur runtime
   yang stabil untuk mendaftarkan ActorAsset baru. Ras memakai spesies native
   (human, elf, dwarf, orc, dragon) dengan trait dan look kustom.
2. **Sprite rider di punggung dragon.** Tidak ada slot rider yang stabil pada
   renderer actor. Mount system mencatat ikatan rider dan memberi efek, tetapi
   tidak menempelkan sprite rider ke punggung.
3. **Geometri 3D.** Game memakai sprite 2D. Overlay dan efek memakai
   `SpriteRenderer`, bukan mesh 3D.
4. **True immunity Outer God.** Belum ada API revive yang stabil di semua build
   0.51.x, jadi Outer God yang mati dijadwalkan kembali di tile yang sama setelah
   60 detik. Ini adalah fallback respawn, bukan kebal kematian sejati.

## API yang belum diverifikasi di dalam game

Semua pemanggilan di bawah sudah lolos kompilasi terhadap
`Assembly-CSharp-Publicized.dll`, `NeoModLoader.dll`, dan modul Unity 2022.3,
tetapi belum diuji dengan WorldBox yang berjalan:

- `World.world.units.spawnNewUnit(...)`, `Actor.addTrait`, `Actor.hasTrait`,
  `Actor.setName`, `Actor.setActorScale`.
- `World.world.map_stats.name` untuk kunci file persistence.
- `JsonUtility` dengan list entry manual (bukan `Dictionary`) untuk save/load.
- `Camera.main`, `SortingLayer.NameToID`, `Sprite.Create`, dan `Texture2D` untuk
  overlay prosedural.
- `Finder.getUnitsFromChunk(tile, 1, radius)` untuk pencarian loot dan skill.
- `Actor.current_tile`, `WorldTile.pos`, `WorldTile.Type.liquid`, dan
  `WorldTile.zone.city` pada transformasi Tiamat.
- `AssetManager.powers.add`, `PowerButtonCreator.CreateGodPowerButton`, dan
  `PowersTab.AddPowerButton` untuk tombol skill Dragon God.
- `WorldTip.showNow(text, false, "center", 10f, color)` untuk panduan
  `show_mod_guide`; jika gagal, panduan tetap masuk ke `Player.log`.
- `World.world.getCurWorldTime()` dan `Randy.randomFloat` pada manager Tiamat.

Jika salah satu API berubah pada build game lain, subsistem terkait akan
menulis warning dan tidak menghentikan subsistem lain.

## Cara verifikasi

Kompilasi offline yang dipakai:

```bash
mcs -target:library -langversion:Latest \
  -r:/tmp/wb/refs/Assembly-CSharp-Publicized.dll \
  -r:/tmp/wb/refs/NeoModLoader.dll \
  -r:/tmp/wb/refs/0Harmony.dll \
  -r:/tmp/wb/refs/UnityEngine.CoreModule.dll \
  -r:/tmp/wb/refs/uipkg/lib/UnityEngine.UI.dll \
  -r:/usr/lib/mono/4.5/Facades/netstandard.dll \
  $(find Code -name '*.cs')
```

Hasil v3.7.2: kompilasi berhasil, 17 warning yang sudah ada sebelumnya (tidak
ada error baru).

Checklist uji di game:

1. Start WorldBox dengan NML dan mod aktif; cari log
   `[DivineGodMod] Divine God Mod 3.7.2`.
2. Buka tab Powers; pastikan tombol summon dewa, Dragonkin, Brood, dua utility,
   dan enam skill Dragon God muncul.
3. Summon Zeus; pastikan overlay mahkota/halo muncul dan kilat periodik tidak
   membuat frame drop.
4. Summon Dragon God; cek log `Dragon God actual stats` dan pastikan health
   mendekati 38.000 serta damage mendekati 450.
5. Summon Tiamat; pastikan brood superior/matriarch muncul dan Tiamat dapat
   berubah bentuk.
6. Matikan satu dewa; pastikan artifact kadang diberikan ke unit terdekat dan
   tercatat di log.
7. Simpan world, keluar, lalu muat kembali; pastikan worship points, event,
   prophecy, clan, dan mount bond kembali.
8. Klik `Panduan Mod`; pastikan log
   `[DivineGodMod] Guide displayed: 119 gods, 66 Dragonkin, 22 Brood, 39 kingdoms, 100 features.`
   muncul. Jika `WorldTip` tidak tersedia, warning muncul dan log tetap ada.
9. Set `debug_mode` ke `true`, lalu cek log `[DivineGodMod][DEBUG]` pada spawn,
   attack Dragon God, overlay attach, dan save/load.

## Catatan tombol

Kode v3.7.2 mendaftarkan tombol untuk seluruh dewa yang ada (119), satu tombol
Zeus judgment, satu tombol holy war, satu tombol panduan, 66 Dragonkin, 22 Brood,
dua utility, dan enam skill Dragon God. Jumlah ini lebih besar dari baseline 176
karena 34 dewa baru, panduan, dan enam skill baru memang menambah tombol. Jika
tampilan tab perlu dikembalikan persis ke 176, kurangi jumlah tombol lewat filter
tampilan, bukan dengan menghapus power atau trait.
