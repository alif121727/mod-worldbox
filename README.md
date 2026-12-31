# mod-worldbox — Divine God Mod

**Download:** [DivineGodMod-2.5.0.zip](https://github.com/alif121727/mod-worldbox/releases/download/v2.5.0/DivineGodMod-2.5.0.zip) · [halaman rilis](https://github.com/alif121727/mod-worldbox/releases/tag/v2.5.0)

Mod **NeoModLoader (NML)** untuk WorldBox yang menambahkan **75 dewa** dari
mitologi dunia dan fiksi: **55 dewa baik/netral** dan **20 dewa jahat** yang
dipasangkan per tingkat kekuatan.

Setiap dewa adalah unit WorldBox biasa. Ia bergerak, bertarung, bereproduksi,
dan bisa masuk kingdom seperti unit lain. Kekuatannya berasal dari trait ilahi,
stat yang jauh di atas unit normal, efek serangan visual, dan efek summon.

- Target: **WorldBox 0.51.2**, **NML 1.2.x**, Unity 2022.3
- Bahasa: C#
- Entry point: `NeoModLoader.api.BasicMod<Main>`
- Nama folder mod: `DivineGodMod`
- Versi: `2.5.0`
- GUID: `divine_god_mod_v25_openhand_20261231`

## Fitur

- **75 dewa, 19 kelompok mitologi**: Greek, Norse, Egyptian, Japanese, Chinese,
  Hindu, Cthulhu/Lovecraft, Middle-earth, Warhammer Fantasy, Roman, Slavic,
  Aztec, Mesopotamian, Chinese Fiction, Vodou, Star Wars, Warhammer 40k,
  Celtic, Persian.
- **1 `divine_core` + 75 trait dewa** dengan stat unik.
- **75 GodPower summon** dengan id seragam `summon_<deity_id>`, ditambah **1 GodPower `divine_holy_war`** sebagai fallback perang manual.
- **Tab terpisah per alignment dan mythos**: tab datar "Baik: <Mythos>" dan
  "Jahat: <Mythos>" (sekitar 35 tab). Jika pembuatan tab gagal, semua tombol
  jatuh ke satu tab **Divine Gods**, lalu ke **Other Powers** tanpa ada yang
  hilang.
- **Ikon unik per dewa** di `GameResources/icons/`; jika gagal dimuat, dibuat
  ikon prosedural dari hash nama dewa.
- **Bentuk tubuh sesuai mythos**: spesies vanilla (`human`, `elf`, `dwarf`,
  `orc`, `demon`, `dragon`, `snake`) atau human dengan `Scale` besar, ditambah
  trait penanda bentuk untuk dewa raksasa/naga.
- **Gender sesuai mythos**: dewa perempuan muncul sebagai `female` melalui
  `ActorData.sex`; dewa laki-laki sebagai `male`.
- **Efek serangan nyata** lewat `action_attack_target`: kilat, proyektil,
  area blast, status, napas naga, korupsi gelap, racun, teror, madness, duri
  tulang, soul drain, wabah, dan api hitam.
- **Efek summon sekali jalan**: badai kilat, ledakan, spawn minion, heal area,
  spawn terrain, raungan naga, dan poison mist.
- **Animasi pertarungan** lewat `DivineAnimations`: mencoba API efek native
  via reflection, lalu fallback ke efek vanilla yang dipilih dari hash nama
  animasi sehingga tiap dewa tetap berbeda.
- **Perang Suci manual**: GodPower `divine_holy_war` memaksa semua kerajaan
  good dan evil yang aktif berperang jika diplomasi otomatis gagal.
- **32 kerajaan mitologis**: setiap dewa otomatis bergabung dengan kerajaan
  mythos-nya, misalnya Zeus dan Athena ke **Olympus**, Odin dan Thor ke
  **Asgard**, Typhon ke **Tartarus**, Surtr ke **Jotunheim**. Kerajaan good
  dan evil otomatis dinyatakan berperang.
- **Tiamat khusus**: berubah bentuk otomatis antara dragon, human, elf, orc,
  dan snake berdasarkan terrain; dapat mendirikan kingdom **Tiamat's Domain**
  dan memanggil pengikut.
- Semua subsistem dibungkus `try/catch`; kegagalan satu dewa tidak
  menghentikan registrasi dewa lain.

## Keseimbangan baik vs jahat

Dewa jahat baru memiliki tingkat yang sama dengan pasangan baiknya:

| Tingkat | Dewa baik | Dewa jahat |
|---------|-----------|------------|
| Utama | Zeus, Odin, Ra, Vishnu, Emperor of Mankind, Quetzalcoatl, Ahura Mazda, Marduk | Typhon, Kronos, Surtr, Apophis, Ravana, Horus Lupercal, Tezcatlipoca, Angra Mainyu, Tiamat |
| Kuat | Thor, Susanoo, Lugh, Sun Wukong, Guan Yu, Dazbog, Perun, Osiris | Jörmungandr, Yamata no Orochi, Balor, Demon Bull King, Lü Bu, Chernobog, Veles, Set |
| Menengah | Freya, Izanagi, Athena, Nuwa, Hachiman, Anubis | Hel, Izanami, Eris, Gonggong, Shuten-douji, Ammit |

20 dewa jahat baru: Typhon, Kronos, Surtr, Apophis, Ravana, Horus Lupercal,
Tezcatlipoca, Balor, Jörmungandr, Yamata no Orochi, Demon Bull King, Lü Bu,
Chernobog, Mictlantecuhtli, Hel, Izanami, Eris, Gonggong, Shuten-douji, Ammit.
Dewa jahat perempuan: **Hel**, **Izanami**, **Eris**, **Ammit**.

## Daftar dewa

Daftar lengkap 75 dewa, tier, spesies, gender, efek serangan, efek summon,
dan animasi ada di `DivineGodMod/DivineData.cs`. Ringkasan 55 dewa pertama
(baik/netral) ada di riwayat v2.3; 20 dewa jahat baru ada di tabel
keseimbangan di atas.

Nilai stat memakai `BaseStats` vanilla: `health`, `damage`,
`multiplier_damage`, `armor`, `speed`, `scale`, dan `multiplier_lifespan`.
Tier menentukan besaran bonus; dewa jahat memakai rentang yang sama dengan
pasangan baiknya.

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
   ├── DivineEffects.cs
   ├── DivineAnimations.cs
   ├── DivineTabs.cs
   ├── TiamatManager.cs
   ├── Locales/en.json
   ├── icon.png
   └── GameResources/
       ├── icons/                 # 75 ikon dewa
       └── effects/               # 75 folder animasi + README placeholder
   ```

3. Jalankan WorldBox. NML akan mengompilasi file `.cs` saat startup.
4. Aktifkan **Divine God Mod** di daftar mod NML, lalu muat dunia.

Di Android, letakkan folder yang sama di folder `Mods` milik aplikasi
WorldBox (lokasi persisnya mengikuti versi NML/WorldBox yang dipakai).

## Cara pakai

1. Buka tab **Divine Gods** di bar bawah.
2. Pilih tombol dewa, misalnya **Summon Zeus** atau **Summon Typhon**.
3. Klik tanah di peta. Dewa muncul sebagai unit dengan nama, trait, gender,
   bentuk tubuh, dan stat ilahi.
4. Dewa bertindak seperti unit biasa. Karena spawn sebagai unit liar, ia bisa
   menyerang apa saja di sekitarnya.
5. Untuk pertarungan baik vs jahat, summon pasangan di area yang sama,
   misalnya Zeus vs Typhon atau Thor vs Jörmungandr.

Log yang diharapkan setelah startup:

```text
[Divine God Mod]: Registered trait: divine_core
[Divine God Mod]: Registered trait: divine_zeus_olympian
...
[Divine God Mod]: Registered power: summon_zeus_olympian
...
[Divine God Mod]: Button attached: summon_zeus_olympian
...
[Divine God Mod]: Summoned zeus_olympian as species=human, scale=1, gender=male ...
```

Jumlah yang benar: **1** `divine_core`, **75** trait dewa, **75** power, dan
**75** button. Jumlah trait tambahan mencakup trait bentuk visual dan trait
Tiamat.

## Animasi

Setiap dewa memiliki `AttackAnimationId` dan `SummonAnimationId`. Folder
`GameResources/effects/<effectId>/README.txt` disediakan sebagai placeholder.
Untuk animasi kustom, tambahkan `frame_1.png`, `frame_2.png`, dst. ke folder
tersebut. Tanpa PNG, `DivineAnimations` memakai fallback vanilla yang dipilih
dari hash nama animasi (kilat, api, slash, spark, atau explosion wave).

## Struktur repositori

```text
.
├── DivineGodMod/                 # folder yang disalin ke Mods/
│   ├── mod.json
│   ├── Main.cs                   # entry point + tab/button
│   ├── DivineData.cs             # 75 record DeityDef
│   ├── DivineTraits.cs           # divine_core + 75 trait + trait bentuk
│   ├── DivinePowers.cs           # 75 GodPower summon + Holy War
│   ├── DivineSummoner.cs         # spawn, gender, fallback bentuk
│   ├── DivineEffects.cs          # serangan, summon, efek gelap
│   ├── DivineAnimations.cs       # animasi native/fallback
│   ├── DivineTabs.cs             # tab Baik/Jahat per mythos
│   ├── DivineKingdomData.cs      # 32 kerajaan mitologis
│   ├── DivineKingdomManager.cs   # pendirian, keanggotaan, perang
│   ├── TiamatManager.cs          # transformasi + kingdom Tiamat
│   ├── Locales/en.json           # nama tombol, tooltip, trait
│   ├── icon.png
│   └── GameResources/
│       ├── icons/                # 75 ikon
│       └── effects/              # 75 folder animasi
└── tools/                        # harness offline, bukan bagian mod
    ├── compile-check/
    │   ├── stubs.cs
    │   ├── compile-check.sh
    │   └── README.md
    └── validate.py               # cek dewa, gender, ikon, locale
```

## Verifikasi

Compile-check offline:

```bash
sudo apt-get install -y mono-mcs
bash tools/compile-check/compile-check.sh
python3 tools/validate.py
```

Hasil terakhir: **0 error** pada compile-check dan **OK** pada validasi data
(75 dewa, 19 kelompok mitologi, 41 good + 34 evil, 32 kerajaan, 401 key locale, 75 ikon). Harness memakai stub API, jadi
ia memeriksa sintaks dan konsistensi tipe, bukan validitas akhir terhadap
assembly game.

Yang belum diuji:

- Kompilasi oleh NML di dalam WorldBox 0.51.2.
- Pemunculan tab dan tombol di UI game.
- Efek visual/audio summon dan animasi di runtime.
- Keseimbangan stat terhadap unit vanilla pada save yang sudah lama.
- Perubahan bentuk Tiamat dan pendirian kingdom di runtime.

## Risiko dan asumsi yang diketahui

1. **Nama entry point.** Kode memakai `protected override void OnModLoad()`.
   Itu nama yang ada di `BasicMod<T>` pada source NML saat ini. Jika build NML
   yang dipakai masih memakai `OnModLoaded()`, sesuaikan nama override-nya.
2. **API UI NML.** `TabManager.CreateTab`, `PowerButtonCreator.CreateGodPowerButton`,
   `PowerButtonCreator.AddButtonToTab`, `PowersTabExtension.AddPowerButton`,
   dan `UpdateLayout` berasal dari NML. Signature-nya bisa berubah antar versi
   NML. Kalau tab kustom gagal, kode otomatis jatuh ke tab **Other Powers**.
3. **API game yang dipanggil langsung.** `MapBox.spawnLightningBig`,
   `MapBox.spawnLightningSmall`, `MapBox.applyForceOnTile`,
   `EffectsLibrary.spawnAtTile`, `ProjectileManager.spawn`,
   `ActionLibrary.healingAuraEffect`, `ActionLibrary.tryToGrowTree`,
   `Finder.getUnitsFromChunk`, `WorldTile.setTileType`,
   `ActorManager.spawnNewUnit`, `Actor.setAsset`, dan
   `KingdomManager.makeNewCivKingdom` sudah dicocokkan dengan source decompile
   0.51.x, tetapi belum dijalankan di game.
4. **Kerajaan mitologis.** Kode memakai `makeNewCivKingdom`, `CityManager.newCity`, `Actor.joinCity`, `Kingdom.setKing`, dan reflection ke `DiplomacyManager.startWar`. Signature-nya sudah dicocokkan dengan source decompile 0.51.x, tetapi belum dijalankan di game. Jika kerajaan gagal dibuat, dewa tetap spawn sebagai unit liar.
5. **Tab terpisah.** Kode memakai `TabManager.CreateTab` untuk tab datar per
   `(alignment, mythos)`. Jika NML tidak menerima pembuatan tab itu, rantai
   fallback membuat satu tab **Divine Gods**, lalu memakai tab **Other Powers**.
   Semua 75 tombol tetap dipasang selama salah satu tab tersedia.
6. **Gender.** Setter memakai reflection ke `Actor.data` lalu properti
   `ActorData.sex` (`ActorSex.Female`/`Male`). Jika field/properti itu berubah,
   kode mencoba field `Actor.sex` dan method `setGender`; jika semuanya gagal,
   gender tidak diubah dan warning dicatat.
7. **Animasi.** Method `spawnEffect`/`PlayEffect` pada `World.world` **belum
   terverifikasi**. Kode memeriksa via reflection; jika tidak ada, fallback ke
   `EffectsLibrary.spawnAtTile` dengan efek vanilla. Format sprite sheet NML
   diasumsikan `frame_1.png`, `frame_2.png`, dst.
8. **Spesies `demon`.** Spawn `demon` bisa menolak trait ilahi pada sebagian
   build. Kode mendeteksi kegagalan trait, menghapus spawn gagal, lalu
   fallback ke `human` dengan `Scale` dan trait bentuk.
9. **Efek gelap.** `DarkCorruption`, `PoisonMist`, `FearWave`, `MadnessPulse`,
   `BoneSpikes`, `SoulDrain`, `PlagueCloud`, dan `BlackFlame` memakai efek
   vanilla yang tersedia; belum ada partikel khusus gelap. Damage memakai
   kilat/area blast vanilla.
10. **`multiplier_damage` bersifat aditif.** Nilai `3.0` berarti **+300%**
   (total sekitar 4x), bukan "3x".
11. **Unit liar.** `spawnNewUnit` tanpa kingdom membuat dewa menjadi unit liar.
   Mereka tidak otomatis masuk kota pemain. Ini disengaja agar dewa terasa
   seperti kekuatan alam, tetapi bisa membuat peta cepat kacau.
12. **Trait `immortal`.** Sebagian dewa mendapat trait vanilla `immortal`.
    Trait ini mencegah kematian karena usia, bukan kebal dari damage.
13. **Tiamat.** Transformasi memakai `Actor.setAsset` dan membutuhkan aset
    spesies vanilla. `makeNewCivKingdom` dan akses `Kingdom.data.name` sudah
    dicocokkan dengan source decompile, tetapi belum diuji runtime.
14. **Ikon.** Ikon PNG disediakan per dewa; jika NML tidak memuatnya, ikon
    prosedural dibuat saat runtime.
15. **Lokalisasi.** Hanya `Locales/en.json` yang disediakan. Nama dewa dan
    tooltip berbahasa Inggris; catatan otoritas di tooltip masih berbahasa
    Indonesia.

## Menambah dewa

1. Tambahkan satu `new DeityDef(...)` di `DivineData.cs`.
2. Tambahkan entri locale `trait_divine_<id>`, `trait_divine_<id>_info`,
   `summon_<id>`, dan `summon_<id>_description` di `Locales/en.json`.
3. Tambahkan ikon `GameResources/icons/<id>.png`.
4. Tambahkan folder `GameResources/effects/<attack_animation_id>/` dan
   `GameResources/effects/<id>_summon/` bila ingin animasi kustom.
5. Tidak perlu menyentuh `DivineTraits.cs`, `DivinePowers.cs`,
   `DivineSummoner.cs`, atau `DivineAnimations.cs`; semuanya membaca daftar
   `DivineData.All`.
6. Jalankan `bash tools/compile-check/compile-check.sh` dan
   `python3 tools/validate.py`.
