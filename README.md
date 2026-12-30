# mod-worldbox — Divine God Mod

**Download:** [DivineGodMod-1.0.0.zip](https://github.com/alif121727/mod-worldbox/releases/download/v1.0.0/DivineGodMod-1.0.0.zip) · [halaman rilis](https://github.com/alif121727/mod-worldbox/releases/tag/v1.0.0)

Mod **NeoModLoader (NML)** untuk WorldBox yang menambahkan **33 dewa** dari
mitologi dunia dan fiksi. Setiap dewa adalah unit WorldBox biasa: ia bergerak,
bertarung, bereproduksi, dan bisa masuk kingdom seperti unit lain. Kekuatannya
berasal dari trait ilahi dan stat yang jauh di atas unit normal.

- Target: **WorldBox 0.51.2**, **NML 1.2.x**, Unity 2022.3
- Bahasa kode: C#
- Entry point: `NeoModLoader.api.BasicMod<Main>`
- Nama folder mod: `DivineGodMod`
- GUID: `divine_god_mod_openhand_20261231`

## Fitur

- **34 trait**: 1 `divine_core` untuk semua dewa + 33 trait eksklusif.
- **33 GodPower** dengan id seragam `summon_<deity_id>`.
- **Tab kustom "Divine Gods"** di bar bawah, berisi 33 tombol summon.
- **Efek summon sekali jalan** yang memakai API vanilla: kilat, vegetasi,
  skeleton, manusia, terrain, teleport, dan ledakan madness.
- **Aura periodik** berbasis `action_special_effect` vanilla: heal, sunlight,
  regeneration, gelombang kehancuran, pertumbuhan tanaman, teleport, kilat,
  dan madness.
- Semua subsistem dibungkus `try/catch`; kegagalan satu dewa tidak
  menghentikan registrasi dewa lain.

## Daftar dewa

Tier menentukan besaran `health`, `damage`, `multiplier_damage`, `armor`,
`speed`, `scale`, dan `lifespan`. Nilai lengkap ada di
`DivineGodMod/DivineData.cs`.

| # | Dewa | Sistem | Tier | Otoritas |
|---|------|--------|------|----------|
| 1 | Zeus | Greek | Utama | Petir dan raja; kilat saat summon |
| 2 | Hades | Greek | Kuat | Bawah dunia; abadi, regenerasi |
| 3 | Athena | Greek | Kuat | Strategi; aura pemulihan sekutu |
| 4 | Odin | Norse | Utama | Pengetahuan dan perang |
| 5 | Thor | Norse | Kuat | Petir; kilat saat summon |
| 6 | Loki | Norse | Menengah | Tipu daya; teleport acak |
| 7 | Ra | Egyptian | Utama | Matahari; pemulihan saat siang |
| 8 | Anubis | Egyptian | Menengah | Kematian; memanggil skeleton |
| 9 | Isis | Egyptian | Menengah | Sihir; aura penyembuh |
| 10 | Amaterasu | Japanese | Menengah | Cahaya; aura penyembuh |
| 11 | Susanoo | Japanese | Kuat | Badai; kilat saat summon |
| 12 | Izanagi | Japanese | Khusus | Penciptaan; mengubah tile menjadi tanah |
| 13 | Pangu | Chinese | Utama | Pencipta langit-bumi; ukuran raksasa |
| 14 | Nuwa | Chinese | Menengah | Pencipta manusia; spawn manusia |
| 15 | Jade Emperor | Chinese | Khusus | Penguasa istana langit |
| 16 | Brahma | Hindu | Menengah | Penciptaan; aura vegetasi |
| 17 | Shiva | Hindu | Utama | Kehancuran; gelombang damage area |
| 18 | Vishnu | Hindu | Kuat | Pemeliharaan; regenerasi |
| 19 | Azathoth | Cthulhu | Utama | Kekacauan; aura madness |
| 20 | Nyarlathotep | Cthulhu | Menengah | Berubah bentuk; teleport |
| 21 | Melkor | Middle-earth | Utama | Korosi; gelombang kehancuran |
| 22 | Khorne | Warhammer | Kuat | Darah; regenerasi |
| 23 | Tzeentch | Warhammer | Khusus | Sihir acak; teleport dan madness |
| 24 | Jupiter | Roman | Kuat | Langit dan hukum; kilat |
| 25 | Perun | Slavic | Kuat | Petir dan perang; kilat |
| 26 | Quetzalcoatl | Aztec | Menengah | Angin; vegetasi |
| 27 | Tiamat | Mesopotamian | Utama | Naga purba; tubuh raksasa, kilat |
| 28 | Sun Wukong | Chinese Fiction | Kuat | Kera sakti; speed ekstrem, teleport |
| 29 | Sauron | Middle-earth | Utama | Dominasi; aura madness |
| 30 | Cthulhu | Lovecraft | Utama | Kewarasan; aura madness |
| 31 | Baron Samedi | Vodou | Kuat | Kematian; memanggil skeleton |
| 32 | Darth Sidious | Star Wars | Menengah | Manipulasi mental; aura madness |
| 33 | Emperor of Mankind | Warhammer 40k | Utama | Perlindungan; aura penyembuh |

## Instalasi (PC)

1. Pasang **NeoModLoader** untuk WorldBox 0.51.2.
2. Salin folder `DivineGodMod` ke:

   ```text
   worldbox_Data/StreamingAssets/Mods/DivineGodMod/
   ```

   Struktur akhirnya:

   ```text
   worldbox_Data/StreamingAssets/Mods/DivineGodMod/
   ├── mod.json
   ├── Main.cs
   ├── DivineData.cs
   ├── DivineTraits.cs
   ├── DivinePowers.cs
   ├── DivineSummoner.cs
   ├── Locales/en.json
   └── icon.png
   ```

3. Jalankan WorldBox. NML akan mengompilasi file `.cs` saat startup.
4. Aktifkan **Divine God Mod** di daftar mod NML, lalu muat dunia.

Di Android, letakkan folder yang sama di folder `Mods` milik aplikasi
WorldBox (lokasi persisnya mengikuti versi NML/WorldBox yang dipakai).

## Cara pakai

1. Buka tab **Divine Gods** di bar bawah.
2. Pilih tombol dewa, misalnya **Summon Zeus**.
3. Klik tanah di peta. Dewa muncul sebagai unit dengan nama, trait, dan stat
   ilahi.
4. Dewa bertindak seperti unit biasa. Karena spawn sebagai unit liar, ia bisa
   menyerang apa saja di sekitarnya.

Log yang diharapkan setelah startup:

```text
[Divine God Mod]: Registered trait: divine_core
[Divine God Mod]: Registered trait: divine_zeus_olympian
...
[Divine God Mod]: Registered power: summon_zeus_olympian
...
[Divine God Mod]: Button attached: summon_zeus_olympian
...
[Divine God Mod]: Summoned zeus_olympian at (x, y) actor id=...
```

Jumlah yang benar: **1** `divine_core`, **33** trait dewa, **33** power, dan
**33** button.

## Struktur repositori

```text
.
├── DivineGodMod/                 # folder yang disalin ke Mods/
│   ├── mod.json
│   ├── Main.cs                   # entry point + tab/button
│   ├── DivineData.cs             # 33 record DeityDef
│   ├── DivineTraits.cs           # divine_core + 33 trait
│   ├── DivinePowers.cs           # 33 GodPower
│   ├── DivineSummoner.cs         # spawn + efek summon
│   ├── Locales/en.json           # nama tombol, tooltip, trait
│   └── icon.png
└── tools/                        # harness offline, bukan bagian mod
    ├── compile-check/
    │   ├── stubs.cs
    │   ├── compile-check.sh
    │   └── README.md
    └── validate.py               # cek jumlah dewa, id, dan key locale
```

## Verifikasi

Compile-check offline:

```bash
sudo apt-get install -y mono-mcs
bash tools/compile-check/compile-check.sh
python3 tools/validate.py
```

Hasil terakhir: **0 error** pada compile-check dan **OK** pada validasi data
(33 dewa, 18 label sistem, 169 key locale). Harness ini memakai stub API, jadi
ia memeriksa sintaks dan konsistensi tipe, bukan validitas akhir terhadap
assembly game.

Yang belum diuji:

- Kompilasi oleh NML di dalam WorldBox 0.51.2.
- Pemunculan tab dan tombol di UI game.
- Efek visual/audio summon di runtime.
- Keseimbangan stat terhadap unit vanilla pada save yang sudah lama.

## Risiko dan asumsi yang diketahui

1. **Nama entry point.** Kode memakai `protected override void OnModLoad()`.
   Itu nama yang ada di `BasicMod<T>` pada source NML saat ini. Jika build NML
   yang dipakai masih memakai `OnModLoaded()`, sesuaikan nama override-nya.
2. **API UI NML.** `TabManager.CreateTab`, `PowerButtonCreator.CreateGodPowerButton`,
   `PowerButtonCreator.AddButtonToTab`, `PowersTabExtension.AddPowerButton`,
   dan `UpdateLayout` berasal dari NML. Signature-nya bisa berubah antar versi
   NML. Kalau tab kustom gagal, kode otomatis jatuh ke tab **Other Powers**.
3. **API game yang dipanggil langsung.** `MapBox.spawnLightningSmall`,
   `ActionLibrary.healingAuraEffect`, `sunblessedEffect`, `regenerationEffect`,
   `megaHeartbeat`, `tryToGrowTree`, `teleportRandom`, `castLightning`,
   `castSpawnSkeleton`, `castSpawnFertilizer`, `Finder.getUnitsFromChunk`,
   `WorldTile.setTileType`, dan `ActorManager.spawnNewUnit` sudah dicocokkan
   dengan source decompile 0.51.x, tetapi belum dijalankan di game.
4. **`multiplier_damage` bersifat aditif.** Nilai `3.0` berarti **+300%**
   (total sekitar 4x), bukan "3x". Nilai di data sudah disusun dengan arti ini.
5. **Unit liar.** `spawnNewUnit` tanpa kingdom membuat dewa menjadi unit liar.
   Mereka tidak otomatis masuk kota pemain. Ini disengaja agar dewa terasa
   seperti kekuatan alam, tetapi bisa membuat peta cepat kacau.
6. **Trait `immortal`.** Sebagian dewa mendapat trait vanilla `immortal`.
   Trait ini mencegah kematian karena usia, bukan kebal dari damage.
7. **Aura madness.** Aura ini menambahkan trait `madness` ke unit sekitar
   secara acak. Pada dunia dengan ribuan unit, biaya iterasi bisa terasa.
   Intervalnya 10 detik dan radius 7 tile.
8. **Ikon.** Semua trait memakai ikon vanilla `iconDivineScar`; semua power
   memakai `iconDivineLight`. Belum ada art khusus per dewa.
9. **Lokalisasi.** Hanya `Locales/en.json` yang disediakan. Nama dewa dan
   tooltip berbahasa Inggris; catatan otoritas di tooltip masih berbahasa
   Indonesia.

## Menambah dewa

1. Tambahkan satu `new DeityDef(...)` di `DivineData.cs`.
2. Tambahkan entri locale `trait_divine_<id>`, `trait_divine_<id>_info`,
   `summon_<id>`, dan `summon_<id>_description` di `Locales/en.json`.
3. Tidak perlu menyentuh `DivineTraits.cs`, `DivinePowers.cs`, atau
   `DivineSummoner.cs`; ketiganya membaca daftar `DivineData.All`.
4. Jalankan `bash tools/compile-check/compile-check.sh`.
