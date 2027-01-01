# mod-worldbox — Divine God Mod

> The active 3.7.2 source tree is in `MYTHOS_REALMS/working/MythosRealms/`.
> The top-level `DivineGodMod/` folder is the legacy 2.9.1 standalone build and is kept for reference.
> Version 3.7.2 adds Dragon God stats and six unlimited skills, persistent brood and Tiamat dragon form,
> config.json, worship/event state APIs, artifact loot, procedural divine overlays, performance budgets,
> save/load persistence, a `show_mod_guide` summary power, and verbose `debug_mode` logging on top of the
> 119-deity 3.7.1 roster.

**Legacy download:** [DivineGodMod-2.9.1.zip](https://github.com/alif121727/mod-worldbox/releases/download/v2.9.1/DivineGodMod-2.9.1.zip) · [halaman rilis](https://github.com/alif121727/mod-worldbox/releases/tag/v2.9.1)

Mod **NeoModLoader (NML)** untuk WorldBox yang menambahkan **75 dewa** dari
mitologi dunia dan fiksi: **46 dewa baik** dan **29 dewa jahat** yang
dipasangkan per tingkat kekuatan.

Setiap dewa adalah unit WorldBox biasa. Ia bergerak, bertarung, bereproduksi,
dan bisa masuk kingdom seperti unit lain. Kekuatannya berasal dari trait ilahi,
stat yang jauh di atas unit normal, efek serangan visual, dan efek summon.

- Target: **WorldBox 0.51.2**, **NML 1.2.x**, Unity 2022.3
- Bahasa: C#
- Entry point: `NeoModLoader.api.BasicMod<Main>`
- Nama folder mod: `DivineGodMod`
- Versi: `2.9.1`
- GUID: `divine_god_mod_v291_openhand_20261231`

## Fitur

- **75 dewa, 19 kelompok mitologi**: Greek, Norse, Egyptian, Japanese, Chinese,
  Hindu, Cthulhu/Lovecraft, Middle-earth, Warhammer Fantasy, Roman, Slavic,
  Aztec, Mesopotamian, Chinese Fiction, Vodou, Star Wars, Warhammer 40k,
  Celtic, Persian.
- **1 `divine_core` + 75 trait dewa** dengan stat unik, ditambah **2 trait tempur** (`divine_duelist`, `divine_champion`).
- **75 GodPower summon** dengan id seragam `summon_<deity_id>`, ditambah **1 GodPower `divine_holy_war`** sebagai fallback perang manual.
- **Opsi C: 2 tab utama** `Dewa Baik` dan `Dewa Jahat`. Di dalam setiap tab,
  dewa diurutkan per mythos dan dipisahkan label visual `— Greek —`,
  `— Norse —`, dan seterusnya. Jika layout grup tidak tersedia, fallback ke
  tab datar per (alignment, mythos), lalu satu tab **Divine Gods**, lalu
  **Other Powers** tanpa ada tombol yang hilang.
- **Ikon unik per dewa** di `GameResources/icons/`; jika gagal dimuat, dibuat
  ikon prosedural dari hash nama dewa.
- **Bentuk tubuh sesuai mythos**: Thor = `dwarf`, Loki/Freya/Artemis/Eris =
  `elf`, Sun Wukong = `monkey`, Khorne/Angra Mainyu/Surtr/Ravana/Demon Bull
  King/Chernobog/Shuten-douji = `demon`, Tiamat = `dragonkin` skala 2.5, dan
  dewa raksasa memakai `human` dengan `Scale` 1.2–3.0. Fallback ke `human`
  dengan skala yang sama bila spesies tidak tersedia.
- **Gender sesuai mythos**: 14 dewi perempuan muncul sebagai `female` melalui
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
- **Divine Combat Layer mandiri**: Divine God sekarang punya sistem tempur
  sendiri yang tidak membutuhkan Combat Gods. Setiap dewa mendapat
  **Divine Rank** (Demigod, Lesser God, Greater God, Elder God, Supreme God),
  **Divine Authority** (Storm, War, Death, Wisdom, Life, Chaos, Shadow,
  Dragon, Trickster), **Divine Favor**, **Divine Wrath**, dan **Divine Duel**.
- **Aura ilahi**: setiap 4 detik dewa memancarkan aura sesuai rank dan
  authority. Dewa baik menyembuhkan sekutu dan menekan musuh; dewa jahat
  menyebarkan plague, fear, atau madness dan menekan musuh.
- **Divine Wrath**: saat health di bawah 40% atau Divine Favor penuh, dewa
  melepaskan efek summon/serangan signature miliknya. Efek ini memakai data
  `AttackEffect` dan `SummonEffect` yang sudah dimiliki setiap dewa, jadi
  Zeus, Hades, Isis, Shiva, Cthulhu, dan 70 dewa lain punya hasil berbeda.
- **Divine Duel**: dewa baik dan jahat yang berdekatan dapat memulai duel
  ilahi. Keduanya mendapat trait sementara `divine_duelist`; pemenang
  mendapat `divine_champion`. Efek visual dan pulse duel ditangani sendiri.
- **Combat Gods 1.0.7 opsional**: folder `CombatGods/` tetap ada di repo
  sebagai bonus, tetapi tidak disertakan di ZIP utama v2.9.1. Jika dipasang,
  `CombatGodsBridge` menambahkan tier dan school Combat Gods di atas sistem
  Divine God. Jika tidak dipasang, seluruh fitur Divine God tetap berjalan.
- **32 kerajaan mitologis**: setiap dewa otomatis bergabung dengan kerajaan
  mythos-nya, misalnya Zeus, Athena, Ares, dan Hades ke **Olympus**; Odin,
  Thor, Freya, Tyr, dan Hel ke **Asgard**; Typhon, Kronos, dan Eris ke
  **Tartarus**; Surtr, Jörmungandr, dan Loki ke **Jotunheim**. Kerajaan good
  dan evil otomatis dinyatakan berperang.
- **Ras Dragonkin**: semua unit ber-race Dragon otomatis menjadi Dragonkin.
  Dragonkin hidup sangat panjang, sangat cerdas (`warfare`, `diplomacy`,
  `stewardship`, `intelligence` tinggi), sangat kuat, dan dapat berubah
  bentuk menjadi spesies WorldBox lain sesuai terrain dan kebutuhan.
  Perubahan bentuk tetap mempertahankan `race = dragon` dan trait
  `dragonkin_core`, jadi mereka tidak berhenti menjadi Dragonkin.
- **Bentuk hybrid manusia-naga**: Dragonkin dapat mengambil bentuk
  `dragonkin_hybrid`, tubuh humanoid dengan kekuatan, armor, dan umur naga.
- **Sub-ras Tiamat**: semua Dragonkin memiliki trait
  `dragonkin_tiamat_lineage` (Tiamat Lineage). Tiamat adalah ibu dari segala
  naga; Dragonkin mewarisi darahnya, sehingga mereka abadi, cerdas, dan
  dapat berubah bentuk.
- **Tiamat sebagai Dragonkin**: Tiamat sekarang spawn sebagai ras Dragonkin.
  Ia tetap berubah otomatis antara dragon, human, elf, orc, dan snake
  berdasarkan terrain, tetapi semua bentuknya adalah bentuk Dragonkin.
  Ia juga dapat mendirikan kingdom **Tiamat's Domain** dan memanggil pengikut.
- Semua subsistem dibungkus `try/catch`; kegagalan satu dewa tidak
  menghentikan registrasi dewa lain.

## Keseimbangan baik vs jahat

Klasifikasi v2.6 memakai definisi eksplisit: dewa baik tidak berniat jahat
ke dunia; dewa jahat berniat atau secara efektif mengancam dunia. Dewa
kematian yang menjalankan fungsi (Hades, Anubis, Hel, Mictlantecuhtli, Ammit,
Baron Samedi), dewa perang yang tidak mengancam dunia (Ares, Tyr, Hachiman,
Guan Yu), dan Shiva (kehancuran untuk pembaruan) masuk **good**. Loki, Eris,
Izanami, Surtr, Jörmungandr, Typhon, Kronos, dan monster yang menyerang dewa
masuk **evil**.

| Tingkat | Dewa baik | Dewa jahat |
|---------|-----------|------------|
| Utama | Zeus, Odin, Ra, Pangu, Shiva, Vishnu, Emperor of Mankind, Quetzalcoatl, Ahura Mazda, Marduk | Typhon, Kronos, Surtr, Apophis, Ravana, Horus Lupercal, Tezcatlipoca, Tiamat, Azathoth, Cthulhu, Melkor, Sauron, Angra Mainyu |
| Kuat | Thor, Hades, Athena, Susanoo, Jupiter, Perun, Sun Wukong, Baron Samedi, Osiris, Tyr, Helios, Ares, Hachiman, Guan Yu, Nezha, Erlang Shen, Lugh, Dazbog, Mictlantecuhtli | Khorne, Balor, Jörmungandr, Yamata no Orochi, Demon Bull King, Lü Bu, Chernobog |
| Menengah | Anubis, Isis, Amaterasu, Brahma, Freya, Artemis, Hermes, Inari, Morrigan, Dagda, Ishtar, Veles, Hel, Ammit | Loki, Nyarlathotep, Darth Sidious, Set, Izanami, Eris, Gonggong, Shuten-douji |
| Khusus | Izanagi, Jade Emperor | Tzeentch |

Perubahan v2.6: **Ares, Veles, Hel, Mictlantecuhtli, dan Ammit** pindah dari
evil ke good. Jumlah final: **46 good + 29 evil**. Seluruh 75 dewa tetap
memiliki pasangan tingkat yang relatif seimbang.

## Daftar dewa

Daftar lengkap 75 dewa, tier, spesies, gender, efek serangan, efek summon,
dan animasi ada di `DivineGodMod/DivineData.cs`. Tabel lengkap ada di
Bagian 6 spesifikasi v2.6; ringkasan tingkat ada di tabel keseimbangan di atas.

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

   `CombatGods` **tidak wajib**. Salin juga folder `CombatGods` ke
   `worldbox_Data/StreamingAssets/Mods/CombatGods/` hanya jika ingin
   tambahan tier, school, teknik, dan God ability dari Combat Gods.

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
   ├── DragonkinManager.cs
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
[Divine God Mod]: Divine combat assigned: Zeus rank=Supreme God authority=Storm
```

Jumlah yang benar: **1** `divine_core`, **75** trait dewa, **75** power, dan
**75** button. Jumlah trait tambahan mencakup trait bentuk visual, trait
Tiamat, dan dua trait tempur (`divine_duelist`, `divine_champion`).

## Animasi

Setiap dewa memiliki `AttackAnimationId` dan `SummonAnimationId`. Folder
`GameResources/effects/<effectId>/README.txt` disediakan sebagai placeholder.
Untuk animasi kustom, tambahkan `frame_1.png`, `frame_2.png`, dst. ke folder
tersebut. Tanpa PNG, `DivineAnimations` memakai fallback vanilla yang dipilih
dari hash nama animasi (kilat, api, slash, spark, atau explosion wave).

## Struktur repositori

```text
.
├── DivineGodMod/                 # mod utama
│   ├── mod.json
│   ├── Main.cs                   # entry point + tab/button
│   ├── DivineData.cs             # 75 record DeityDef
│   ├── DivineTraits.cs           # divine_core + 75 trait + trait bentuk
│   ├── DivinePowers.cs           # 75 GodPower summon + Holy War
│   ├── DivineSummoner.cs         # spawn, gender, fallback bentuk
│   ├── DivineEffects.cs          # serangan, summon, efek gelap
│   ├── DivineAnimations.cs       # animasi native/fallback
│   ├── DivineTabs.cs             # Opsi C: 2 tab + grup mythos
│   ├── DivineKingdomData.cs      # 32 kerajaan mitologis
│   ├── DivineKingdomManager.cs   # pendirian, keanggotaan, perang
│   ├── TiamatManager.cs          # transformasi + kingdom Tiamat
│   ├── DragonkinManager.cs       # ras Dragonkin + shapeshift + hybrid
│   ├── DivineCombat.cs           # rank, authority, aura, favor, wrath, duel
│   ├── CombatGodsBridge.cs       # integrasi opsional Combat Gods
│   ├── Locales/en.json           # nama tombol, tooltip, trait
│   ├── icon.png
│   └── GameResources/
│       ├── icons/                # 75 ikon
│       └── effects/              # 75 folder animasi
├── CombatGods/                  # opsional, bukan syarat Divine God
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

Hasil validasi data terakhir: **OK** (75 dewa: 46 good + 29 evil; 19
kelompok mitologi; 32 kerajaan; 417 key locale; 75 ikon). Compile-check
DivineGodMod v2.9.1, termasuk `DivineCombat.cs`, lulus **0 error**.
Companion Combat Gods tidak dikompilasi oleh harness ini. Harness memakai
stub API, jadi hasil compile-check bukan validasi akhir terhadap assembly
game.

Yang belum diuji:

- Kompilasi oleh NML di dalam WorldBox 0.51.2.
- Pemunculan tab dan tombol di UI game.
- Efek visual/audio summon dan animasi di runtime.
- Keseimbangan stat terhadap unit vanilla pada save yang sudah lama.
- Perubahan bentuk Dragonkin/Tiamat dan pendirian kingdom di runtime.
- Kompilasi dan pemuatan `CombatGods` serta bridge tier/school di runtime.
- Aura, Divine Wrath, dan Divine Duel di dalam game; keseimbangannya perlu
  diuji pada save baru dan save lama.

## Risiko dan asumsi yang diketahui

1. **Nama entry point.** Kode memakai `protected override void OnModLoad()`.
   Itu nama yang ada di `BasicMod<T>` pada source NML saat ini. Jika build NML
   yang dipakai masih memakai `OnModLoaded()`, sesuaikan nama override-nya.
2. **API UI NML.** `TabManager.CreateTab`, `PowerButtonCreator.CreateGodPowerButton`,
   `PowerButtonCreator.AddButtonToTab`, `PowersTabExtension.SetLayout`,
   `PowersTabExtension.PutElement`, `PowersTabExtension.AddPowerButton`, dan
   `UpdateLayout` berasal dari NML. Signature-nya bisa berubah antar versi
   NML. Kalau layout grup atau dua tab utama gagal, kode jatuh ke tab datar,
   lalu satu tab **Divine Gods**, lalu tab **Other Powers**.
3. **API game yang dipanggil langsung.** `MapBox.spawnLightningBig`,
   `MapBox.spawnLightningSmall`, `MapBox.applyForceOnTile`,
   `EffectsLibrary.spawnAtTile`, `ProjectileManager.spawn`,
   `ActionLibrary.healingAuraEffect`, `ActionLibrary.tryToGrowTree`,
   `Finder.getUnitsFromChunk`, `WorldTile.setTileType`,
   `ActorManager.spawnNewUnit`, `Actor.setAsset`, `Actor.setActorScale`, dan
   `KingdomManager.makeNewCivKingdom` sudah dicocokkan dengan source decompile
   0.51.x, tetapi belum dijalankan di game.
4. **Kerajaan mitologis.** Kode memakai `makeNewCivKingdom`, `CityManager.newCity`, `Actor.joinCity`, `Kingdom.setKing`, dan reflection ke `DiplomacyManager.startWar`. Signature-nya sudah dicocokkan dengan source decompile 0.51.x, tetapi belum dijalankan di game. Jika kerajaan gagal dibuat, dewa tetap spawn sebagai unit liar.
5. **Tab Opsi C.** Prioritas pertama membuat dua tab `divine_good` dan
   `divine_evil`, lalu `SetLayout` dengan satu grup per mythos dan separator
   teks `PutElement`. Jika API grup tidak tersedia, rantai fallback memakai
   tab datar per `(alignment, mythos)`, satu tab **Divine Gods**, lalu tab
   **Other Powers**. Semua 75 tombol tetap dipasang selama salah satu tab
   tersedia.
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
11. **Unit liar dan skala.** `spawnNewUnit` tidak menerima parameter skala;
   kode memanggil `setActorScale` dan reflection ke `target_scale`. Jika
   `setActorScale` berubah, dewa tetap spawn pada skala dasar. Unit liar hanya
   terjadi bila pembuatan/join kerajaan gagal.
12. **Trait `immortal`.** Sebagian dewa mendapat trait vanilla `immortal`.
    Trait ini mencegah kematian karena usia, bukan kebal dari damage.
13. **Dragonkin dan Tiamat.** Ras Dragonkin dibuat dengan
    `AssetManager.actor_library.clone` dari `dragon`/`human` dan memakai
    `Actor.setAsset` untuk berpindah bentuk. Clone tetap diberi
    `race = "dragon"` dan trait `dragonkin_core`. API clone, `race`,
    `name_locale`, `traits`, dan `setAsset` sudah dicocokkan dengan source
    decompile 0.51.x, tetapi belum diuji runtime. Jika clone gagal, dragon
    vanilla tetap mendapat trait Dragonkin dan Tiamat jatuh ke fallback spawn
    biasa.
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
