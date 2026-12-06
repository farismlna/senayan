# Panduan UI untuk Generalist (Senayan)

Dokumen ini untuk yang mengerjakan tampilan UI/UX di `Main.unity`. Semua logika sudah ada di script.
Tugas UI: membuat atau merapikan panel, lalu **drag referensi ke field di Inspector**. Tidak perlu menulis kode.

Desain acuan ada di Figma (halaman Screens). Warna yang dipakai reskin sekarang:
cream `#F6EFE2`, cream gelap `#EADEC9`, navy `#243248`, oranye `#E8743B`, cokelat `#3B2B23`, kuning `#F6C96E`.
Font: **Silkscreen** (judul/angka) dan **Pixelify Sans** (teks biasa), di `Assets/_Project/Fonts/`.

---

## 1. Aturan wajib (supaya game tidak rusak)

1. **Pakai komponen `Text` biasa (Legacy), bukan TextMeshPro.** Semua script membaca `Text`. Kalau diganti TMP, field di Inspector jadi kosong dan muncul error.
2. **Panel yang disembunyikan lewat `CanvasGroup` harus tetap AKTIF di Hierarchy** (centang di kiri nama objek tetap menyala). Script-nya sendiri yang mengatur alpha 0/1. Contoh: DepthPanel, ReelPanel, RhythmPanel, IceBoxPanel, DockPanel, TravelOverlay, CatchPopup, TutorialPanel, SetoranPanel, EndPanel, TitlePanel, NotaPanel, PauseOverlay.
   Pengecualian (boleh nonaktif di awal): `SettingsPanel`, isi PauseOverlay (`PausePanel`, `ControlsPanel`, `ConfirmPanel`), tooltip Box Es, banner peringatan magrib.
3. **Kalau objek diganti/dihapus lalu dibuat ulang, drag lagi ke field yang lama.** Cek Inspector: tidak boleh ada field wajib yang `None`. Field bertanda **(Opsional)** boleh kosong.
4. **Ganti nama GameObject aman** (script tidak mencari nama). **Jangan** menghapus komponen script, dan jangan mengganti nama file script.
5. **Pivot khusus** (jangan diubah, bar-nya memanjang dari sisi pivot):
   - `DayHud > TimeBar > Fill`: Pivot X = 0
   - `ReelPanel` bar tangkap: Pivot Y = 0. Bar tegangan: Pivot X = 0
   - `IceBoxPanel > Grid`: Anchor dan Pivot kiri-atas (0, 1)
6. **Satu orang saja yang mengedit `Main.unity` dalam satu waktu.** Selama generalist mengerjakan UI, programmer tidak mengedit scene (dan sebaliknya), supaya tidak bentrok saat merge.
7. **Gambar dan teks cerita dibuat tim** (aturan jam: tidak boleh AI). Semua teks label di script yang ditandai *placeholder* boleh dan sebaiknya ditulis ulang tim, lewat Inspector.

## 2. Urutan gambar di Canvas (atas = digambar paling bawah)

Objek yang lebih bawah di Hierarchy tampil di atas. Urutan yang disarankan:

```
Canvas
├─ DepthPanel, ReelPanel, RhythmPanel, BarFullBanner
├─ Hud (uang), PauseButton (baru), BoxWedge, GoDockButton, ZoneButton
├─ TravelOverlay, DockPanel
├─ DayHud, BaitHud
├─ IceBoxPanel
├─ CatchPopup        (di dalamnya: label "Baru!" baru)
├─ TutorialHighlight, TutorialPanel
├─ SetoranPanel, EndPanel
├─ NotaPanel         (baru, harus DI ATAS Setoran dan End)
├─ TitlePanel
├─ PauseOverlay      (baru)
└─ SettingsPanel     (baru, paling atas: dipakai Menu Utama dan Pause)
```

## 3. Komponen logika baru (GameObject kosong, di luar Canvas)

| GameObject | Komponen | Isi field |
|---|---|---|
| `PauseMenu` | PauseMenu | Day Cycle, Ice Box |
| `DayReport` | DayReport | Day Cycle, Market (FishMarket), Bite (BiteSystem) |
| `CatchLog` | CatchLog | Bite (BiteSystem) |

Objek DayCycle, FishMarket, BiteSystem, IceBox sudah ada di scene. Cari lewat kolom search Hierarchy dengan `t:DayCycle` dst.

---

## 4. Per layar Figma

### S-02 Menu Utama → `TitlePanel` + **TitleUI**
- `Start Button` (wajib): tombol Mulai. Boleh selebar layar ("klik di mana saja") atau tombol biasa.
- `Title Text`, `Hint Text` (opsional): judul membal masuk, teks petunjuk berkedip.
- `Settings Button` + `Settings` (opsional): tombol Pengaturan dan panel SettingsUI.
- `Quit Button` (opsional): tombol Keluar. **Otomatis disembunyikan di WebGL.**
- Kalau Start Button selebar layar, taruh tombol Pengaturan/Keluar **di bawahnya di Hierarchy** (supaya bisa diklik).

### S-03 Pengaturan → `SettingsPanel` + **SettingsUI** (baru)
- Satu panel untuk Menu Utama dan Pause. Taruh langsung di bawah Canvas, paling bawah Hierarchy. Beri background gelap selebar layar di dalamnya supaya klik tidak tembus.
- 3 Slider (`Master`, `Musik`, `SFX`): **Min Value 0, Max Value 1**. Teks angka 0–100 di sampingnya opsional.
- `Back Button` wajib. Esc juga menutup.
- Panel boleh **nonaktif** di awal.
- Tab Tampilan / Kontrol / Bahasa di Figma: tidak ada logikanya, lewati. Daftar kontrol ada di menu Pause.

### S-04 Pause → `PauseOverlay` + **PauseMenuUI** (baru)
- `PauseOverlay`: Image gelap selebar layar + `CanvasGroup` + PauseMenuUI. Tetap aktif.
- Di dalamnya 3 panel: `PausePanel` (Lanjut, Lihat Kontrol, Pengaturan, Keluar ke Menu), `ControlsPanel` (daftar kontrol + Kembali), `ConfirmPanel` (Ya / Batal).
- `Settings`: drag `SettingsPanel` (yang di luar overlay).
- `Hud Pause Button`: tombol pause kecil di HUD (otomatis redup saat tidak bisa pause).
- Tombol **Ulang Tour** di Figma: belum ada logikanya, jangan dibuat.
- Esc / P = pause. Esc saat sub-menu terbuka = kembali.

Isi daftar kontrol (untuk ditulis di ControlsPanel):
Spasi tahan-lepas = lempar · Spasi = kait ikan · Spasi tahan = tarik ikan · 1/2/3 = pilih umpan · I = Box Es · klik kanan / Q = putar ikan · Esc / P = istirahat.

### S-06 HUD Mancing
- **DayHudUI** (`DayHud`): hari, bar waktu, utang. Baru:
  - `Clock Text` (opsional): jam "14.30" (06.00 sampai 18.00).
  - `Magrib Warning` (opsional): banner "17.00 Magrib" (nonaktif di awal). Muncul membal sebentar jam 17.00, lalu hilang sendiri. Lama tampil di `Warning Duration`.
  - Jam mulai/akhir/peringatan bisa diatur di komponen **DayCycle** (header *Jam*).
- **HudUI** (`Hud`): uang, isi box, tombol Ke Dermaga, tombol pindah zona.
- **BaitHudUI** (`BaitHud`): 3 tombol umpan (urutan Tanpa, Merah, Kuning) + teks set pancing.
- **DepthPanelUI** (`DepthPanel`): power bar / kedalaman saat ancang-ancang, menunggu, sambaran.
- **ReelMinigameUI** (`ReelPanel`): tarik ikan, bar tangkap, tegangan senar, tier ikan.
- **RhythmUI** (`RhythmPanel`): ultimatum ritme.
- **CatchPopupUI** (`CatchPopup`): hasil tangkapan / sampah / lepas / senar putus.
- **NewBadgeUI** (baru): label "Baru!" saat pertama kali dapat jenis ikan. Buat objek label di dalam CatchPopup, pasang NewBadgeUI, isi `Catch Log`. **Biarkan objeknya aktif**, script yang menyembunyikan.
- Layar Figma "Lempar Perfect" dan "Menunggu Lama": tidak ada logikanya, lewati.

### S-07 Box Es → `IceBoxPanel` + **IceBoxUI**
- Grid dan ikan digambar otomatis dari script. Yang bisa diatur: ukuran kotak (`Cell Size`), warna kotak, warna tier, warna valid/tabrakan.
- Baru (opsional):
  - `Tooltip` + `Tooltip Name Text` + `Tooltip Info Text`: panel kecil info ikan (nama, berat, harga) yang mengikuti kursor. Taruh paling bawah di dalam IceBoxPanel, **matikan Raycast Target** di semua Image/Text-nya. Pivot misal (-0.1, 1.1) supaya muncul di kanan-bawah kursor. Boleh nonaktif di awal.
  - `Fill Percent Text`: teks "75%". `Fill Bar`: Image dengan **Image Type = Filled**.

### S-08 Akhir Hari (Nota) → `NotaPanel` + **NotaUI** (baru)
- Muncul saat magrib (dan saat gagal), menutupi layar Setoran / Gagal sampai tombol **Lanjut** diklik.
- Panel: `CanvasGroup` + NotaUI. **Tetap aktif.** Harus di bawah SetoranPanel dan EndPanel di Hierarchy (artinya tampil di atasnya).
- `Items Text` (kolom kiri, rata kiri) dan `Prices Text` (kolom kanan, rata kanan): satu baris per jenis ikan. Samakan ukuran font dan Line Spacing keduanya supaya barisnya sejajar.
- `Total Text` wajib. `Title Text` ("Hari 1"), `Reason Text` ("Waktu habis" / "Set pancing habis" = layar Figma *Senar Habis*), `Stats Text` opsional.
- `Report`: drag GameObject `DayReport`.

### S-09 Jual Ikan + S-11 Toko → `DockPanel` + **DockUI**, **ShopRowUI**, **ShopItemRowUI**
- DockUI: tombol Jual, tombol Berlayar, info isi box, layar berlayar.
- Tiap baris toko pakai ShopRowUI (upgrade Joran/Kail/Senar/BoxEs) atau ShopItemRowUI (umpan, set pancing, Zona Laut). Pilih jenisnya di field `Type` / `Item`.
- **TabGroup** (baru): pasang di objek induk tab. Isi daftar `Tabs`: tiap tab = 1 tombol + 1 panel. Warna tombol terpilih/biasa bisa diatur.
- Tab **Jual Bekas** dan **Konfirmasi Mahal** di Figma: tidak ada logikanya, lewati.

### S-10 Setoran → `SetoranPanel` + **SetoranUI**
- Tombol -/+ (per `Step`), Minimum, Semua, Setor. Setor sebagian tidak ada (sekali setor per malam).

### S-12 Hasil Akhir → `EndPanel` + **EndUI**
- Judul LUNAS / GAGAL, tombol Ulangi Hari Ini (hanya saat gagal), Main Lagi.

### Tour → `TutorialPanel` + **TutorialUI**
- Teks tiap langkah diisi di daftar `Steps` (masih placeholder). `Highlight Target` = bagian layar yang disorot.

### S-01 Splash, S-05 Peta Lokasi
- Tidak ada logikanya. Pindah zona tetap lewat tombol "Ke Zona Laut" di HUD.

---

## 5. Teks placeholder yang perlu ditulis ulang tim

Semua field `string` di bawah header **"Label / Teks (placeholder, boleh diganti tim)"**:
BaitHudUI, CatchPopupUI, DepthPanelUI, EndUI, HudUI, IceBoxUI, NotaUI, RhythmUI, ShopRowUI, ShopItemRowUI, TutorialUI (Steps).
Format seperti `{0}` dan `{1}` wajib dipertahankan (diganti angka/nama oleh script). Penjelasan tiap `{…}` ada di Tooltip field-nya.

## 6. Tips mengetes cepat

- **DayCycle**: matikan `Show Title` untuk langsung main tanpa layar judul. Kecilkan `Day Duration` (misal 30) untuk cepat sampai magrib dan nota.
- **Tutorial**: matikan `Enable Tutorial` kalau tidak sedang mengetes tutorial.
- Kembalikan dua setting itu sebelum commit.
- Setelah selesai satu layar: Play, cek Console tidak ada error merah (biasanya karena ada field wajib yang kosong).

---

## 7. Di luar Canvas: nelayan dan audio (dipasang saat giliran scene)

Bagian ini bukan UI, tapi sama-sama perlu drag di `Main.unity`. Kerjakan oleh siapa pun yang sedang memegang scene.

### Pose nelayan → komponen **FishermanPose** (di objek `Fisherman`) — SUDAH TERPASANG
Art artist ada di `Art/Characters/Fisher/<Pose>/` (sudah di-crop dari kanvas 1920x1080, PPU 108). Di scene:
`Fisherman` (posisi = kaki, berdiri di karang kiri tengah; Scale 0.44 sesuai acuan artist) → `Visual` → `Pose_Default`, `Pose_AncangAncang`, `Pose_RollAtas`, `Pose_RollBawah`, `Pose_Marah`, `Pose_Sedih`, `Pose_Senang`, `Pose_TaruhIkan`. Tiap set berisi lapisan Rod (order 10), Body (11), ArmReel (12), HandGrip (13), Simbol/Awan (14), Icebox (15).

| Momen | Slot | Set |
|---|---|---|
| Diam / menunggu, dan sesaat setelah lempar | Idle (Cast Release dikosongkan) | Pose_Default |
| Tahan Spasi | Wind Up | Pose_AncangAncang |
| Menarik ikan (bergantian) | Reeling + Reeling Alt | Pose_RollAtas + Pose_RollBawah |
| Kail disentak terlalu cepat, dapat sampah | Annoyed | Pose_Marah |
| Ikan lepas, senar putus | Sad | Pose_Sedih |
| Ikan menyambar umpan (0,8 detik) | Tense | Pose_Senang (keputusan artist: Tegang = gambar Senang) |
| Dapat ikan → lalu taruh ke peti | Happy → Put In Box | Pose_Senang → Pose_TaruhIkan |

- `Rod Position` tiap pose = ujung joran di gambar. Senar kode (FishingLine) ditarik dari `RodMount/RodPivot/RodTip`, yang dipindah ke titik ini tiap ganti pose. Rotasi joran lewat kode (Rod Back/Flick Angle di CastController) diset 0 karena joran sudah digambar per pose.
- Placeholder lama `Fisherman/Body`, `Fisherman/Boat`, dan sprite kotak `Rod` dimatikan (objeknya tetap ada).
- Napas dan membal diatur di header *Gerak* (0 = mati). Lama tiap pose sementara di header *Lama Pose Sementara*.

### Ekspresi → komponen **FishermanExpression** (di objek `Fisherman`)
- Ekspresi Senang/Sedih/Marah sudah jadi set pose penuh (lihat tabel di atas), jadi slot `Tense`, `Sad`, `Happy` dibiarkan kosong.
- Slot `Perfect` = `UI_Ikon_Bintang`: bintang muncul di atas kepala saat Lempar Pas (anak objek `ExpressionOverlay`).
- Ekspresi Tegang memakai pose `Tense` di **FishermanPose** (set Pose_Senang), bukan slot `Tense` di sini.

### Background, matahari, awan, cipratan — SUDAH TERPASANG
- `Env_Pantai/BG` = `Env_Pantai_BG` (Sorting Order -10), arah asli dari artist. Nelayan berdiri di karang kiri tengah dan memancing ke kanan.
- `Env_Laut/BG` = `Env_Laut_BG` dari artist (sudah ada perahu). Nelayan berdiri di perahu.
- **Peti es diam** = objek `IceBoxProp` (gambar peti dari pose Taruh Ikan, Scale 0.44, Order 9) di karang sebelah kanan nelayan, atau di perahu saat zona laut. Disembunyikan selama pose Taruh Ikan (lihat `Hide` di pose Put In Box), karena pose itu punya peti sendiri. `CatchTarget` (tujuan lompatan ikan) ada di atas peti ini.
- **Posisi per zona:** `ZoneBackground` (di objek `Economy`) memindah `Fisherman`, `NearWaterPoint`, `FarWaterPoint` ke titik penanda `Env_Pantai/Spots/...` atau `Env_Laut/Spots/...` saat ganti zona. Mau geser posisi nelayan atau titik air di satu zona? Geser objek Spot-nya di Scene view, bukan objek aslinya.
- **Langit per zona:** `SkyGradient` ada di dalam `Env_Pantai` dan `Env_Laut` (ukuran beda karena cakrawala laut lebih rendah). SkyTint otomatis melewati objek SkyGradient.
- `Env_Langit` = matahari (-16) dan 3 awan (-15/-14), ikut diwarnai SkyTint.
- Titik air pelampung: `NearWaterPoint` (-2.96, -1.0) di kanan karang, `FarWaterPoint` (7.4, -0.45) dekat cakrawala.
- `SplashFx` = `FX_Cipratan` di posisi pelampung saat pelampung jatuh, ikan menyambar, dan ikan ditarik keluar.
### Juragan di dermaga → komponen **DealerUI** (objek `Canvas/Juragan`) — SUDAH TERPASANG
- Art di `Art/Characters/Juragan/Default` dan `/Senang` (Body, ArmReel, HandGrip, Timbangan).
- `Juragan` ditaruh **tepat sebelum `DockPanel`** di Hierarchy, jadi tergambar di belakang panel: hanya kepala dan bahunya yang mengintip di atas header "Warung Dermaga" (kanan). Jangan pindahkan urutannya ke bawah DockPanel.
- Muncul naik dari balik panel saat tiba di dermaga, bernapas pelan, dan berganti ke **Senang** selama `Happy Time` (1,5 detik) saat Jual Semua, beli upgrade, atau beli barang.
- Posisi diatur di `Juragan` (Pos X 420, Pos Y 260). Kalau layout panel berubah, geser objek ini saja.
- Image juragan tidak menghalangi klik (Raycast Target mati).

- Layer Rod sudah versi **tanpa senar** dari artist. Senar yang terlihat hanya senar kode (FishingLine, putih).
- Ikon ikan di panel IKUTI IKAN = `UI_Ikon_IkanMisteri` dari artist (field `Fish Image` di ReelMinigameUI dikosongkan supaya gambarnya tidak diganti kode).
- Panel kedalaman (DepthPanelUI) hanya tampil saat mengatur power (`Only While Charging`), supaya pelampung tidak tertutup saat menunggu.
- Box Es: latar `UI_BoxEs_Latar` (objek `LatarEs`, anak pertama Grid) mengikuti ukuran grid. `Cell Size` 75, `Cell Color` putih transparan, dan `Center In` = `GridBackdrop` supaya grid selalu di tengah bingkai saat di-upgrade.

### SFX → komponen **GameAudio** dan **UiClickSound**
File ada di `Assets/_Project/Audio/SFX/`. Usulan (boleh diganti setelah didengar):

| Slot | File |
|---|---|
| Ambience Waves | Water/07_gentle_wave_lap |
| Sfx Cast | Fishing/09_cast_rod |
| Sfx Splash Small | Water/01_small_water_splash |
| Sfx Bite | Fishing/13_bobber_bite (atau Misc/StrikeAlert) |
| Sfx Reel In | Fishing/11_reel_short |
| Sfx Bar Full | Fishing/14_hook_set |
| Sfx Note Hit / Miss | Misc/Waterdrop / UI/27_ui_cancel |
| Sfx Fish Caught | Catch/17_common_fish_catch |
| Sfx Catch By Tier (4 elemen) | Catch/17_common, 18_uncommon, 19_rare, 20_legendary |
| Sfx Junk | Catch/23_trash_caught |
| Sfx Fish Escaped | Catch/24_fish_escaped |
| Sfx Live Bait | Water/06_fish_surface_plop |
| Sfx Line Snapped | Fishing/16_line_snap |
| Sfx Line Tension | Fishing/15_line_tension |
| Sfx Cashier | UI/32_sell_fish |
| Sfx Box Open (+ isi field `Ice Box`) | UI/28_inventory_open |
| UiClickSound → Click Sound | UI/25_ui_click |

Sudah terpasang juga (dari folder Drive `05_Music_and_Effect`, file di `Audio/Music` dan `Audio/SFX/Day`): Music Title = Music_Judul_TownTheme, Music Fishing = Music_Mancing_PathToLakeLand, Sfx Boat = SFX_Perahu_Motor, Sfx Magrib = SFX_Magrib_GongBell, Sfx Magrib Warning = SFX_PeringatanMagrib_Bell, Sfx Win = SFX_Menang_WinJingle, Sfx Lose = SFX_Gagal_GameOver. File Alt dan SFX_Perahu_OmbakLaju (12 MB) tidak dipakai.

## 8. Langit gradasi (SkyGradient)

Langit dibuat lewat kode dari warna artist (pagi, siang, sore, magrib) dan berganti halus mengikuti jam DayCycle. Artist cukup mengirim 1 gambar pemandangan dengan **bagian langit transparan**.

**Sudah terpasang di Main.unity:** objek `SkyGradient` (posisi 0, 2.35; Size 18 x 5.3, sampai sedikit di bawah cakrawala BG di y -0.15; Sorting Order -20). Kotak langit placeholder `Env_Pantai/Sky` dan `Env_Laut/Sky` dimatikan. Saat gambar pemandangan artist masuk, cukup pastikan langitnya transparan; langkah di bawah untuk referensi kalau perlu diatur ulang.

1. Buat GameObject `Sky` (di luar Canvas), tambah **SpriteRenderer** (Sprite dibiarkan kosong) dan **SkyGradient**.
2. Isi `Day Cycle`. Atur `Size` dan posisi sampai kotak kuning di Scene view menutup area langit, dari atas layar sampai sedikit di bawah garis cakrawala.
3. Sorting: Sorting Order `Sky` **lebih kecil** dari gambar pemandangan, supaya langit tampil di belakang.
4. **Jangan** masukkan `Sky` ke `Roots` di SkyTint. Pemandangannya tetap di SkyTint supaya laut dan gunung ikut menghangat saat sore.
5. Warna dan jam tiap waktu bisa diubah di `Keys`: Pagi 06.00, Siang 10.00, Sore 14.00, Magrib 17.00. Bawah Siang dipasang putih (di contoh artist "0% opacity" tampil putih).

Tes: Play, lalu kecilkan `Day Duration` di DayCycle (misal 30 detik). Warna langit harus berpindah dari biru-kuning ke biru tua-jingga sebelum magrib.

## 9. Fitur baru: alasan Gagal, Lempar Pas, Ulang Tour, Zona Laut lewat Joran

Logikanya sudah terpasang di Main.unity (objek `PerfectCast`, referensi di GameAudio, DepthPanelUI, PauseMenuUI). Yang perlu dibuat tim hanya tampilannya. Semua field di bawah **opsional**; kalau kosong, game tetap jalan.

| Komponen | Field baru | Isi dengan |
|---|---|---|
| **EndUI** (layar Gagal) | `Reason Text` | Text kecil di bawah judul. Isinya otomatis "Uang Rp…, minimum setor Rp…". Formatnya bisa diubah di `Lost Reason Format` |
| **DepthPanelUI** | `Sweet Spot Marker` | Pita oranye di pengukur kedalaman (titik ramai, lihat Figma "02b Lempar Perfect"). Anchor atas-melebar, Pivot Y 0.5, taruh di bawah penanda kail. Posisi dan tingginya diatur otomatis |
| **PerfectPopUI** (script baru, pasang di objek yang selalu aktif, misal Hud) | `Perfect Cast`, `Popup`, `Label` | Popup "PAS! 18 m" (anak objek). Muncul membal 1 detik saat lemparan pas |
| **PauseMenuUI** | `Replay Tour Button` | Tombol "Ulang Tour" di panel Istirahat. Redup otomatis kalau sedang di dermaga atau kail di air |
| **FishermanExpression** (saat dipasang) | `Perfect` + `Perfect Cast` | Gambar bintang di atas kepala dari artist (opsional) |
| **HudUI** (Economy Blade) | `Minimum Text` | Text "Setoran Min. Hari Ini: Rpâ€¦" (Figma FINAL 04). `Day Cycle` sudah terisi |
| **TutorialUI** | `Step Counter Text` | Text "Langkah 1/9" di TourHead (Figma FINAL 04) |

**Lempar Pas:** di pengukur kedalaman ada titik ramai. Kalau pelampung dilempar tepat di situ, ikan datang 0,5–1,5 detik dan pasti menyambar sekali. Titik ramai pindah setiap dapat tangkapan dan saat pindah zona. Bunyi: UI/26_ui_confirm (slot `Sfx Perfect` di GameAudio). Lebar titik diatur di `Tolerance` pada objek PerfectCast.

**Zona Laut lewat Joran:** Laut terbuka otomatis saat Joran naik ke level 2 (`Laut Joran Level` di Shop). Baris "Zona Laut" di toko disembunyikan otomatis. Sebaiknya teks deskripsi Joran di toko dan teks `Laut Locked Text` di HudUI menyebut "Upgrade Joran untuk membuka Zona Laut" (teks ditulis tim). Untuk kembali ke cara lama: matikan `Laut From Joran` di Shop.

**Catatan bug "magrib langsung Gagal":** ini aturan game, bukan error. Saat magrib, isi box es dijual dulu; kalau uang masih kurang dari minimum setor (hari 1: Rp30.000, hari 2: Rp50.000, hari 3: sisa utang), game langsung ke layar Gagal tanpa layar setoran. `Reason Text` di atas membuat alasannya terlihat pemain.

## 10. Sistem level: Pantai lalu Laut

Daftar level ada di komponen **DayCycle → Levels** (Zone, Total Debt, Minimum Per Day per level). Sekarang:
- **Level 1:** Pantai, utang Rp300.000, minimum 30k / 50k, hari 3 wajib lunas.
- **Level 2:** Laut, utang Rp750.000, minimum 75k / 125k, hari 3 wajib lunas.

Lunas di level 1 → layar `EndPanel` menampilkan "LUNAS!" dan tombol baru **NextLevelButton** (label "Lanjut", tombol "Main lagi" disembunyikan). Klik Lanjut: uang jadi Rp0, utang level 2 dipasang, mulai hari 1 di Zona Laut. Upgrade, umpan, dan stok tetap tersimpan. Lunas di level terakhir = menang seperti biasa.

Selama memakai level, zona dikunci: tombol pindah zona di HUD disembunyikan. "Laut From Joran" di Shop tidak berpengaruh lagi (tidak apa-apa dibiarkan). Kosongkan daftar Levels untuk kembali ke cara lama (satu level, pindah zona bebas).

**Perlu dikerjakan tim (UI/teks):**
- `EndUI → Reason Text` masih kosong. Pasang Text di `EndPanel` supaya keterangan `Level Clear Reason` (placeholder "Lanjut ke Zona Laut") dan alasan Gagal tampil.
- Label tombol "Lanjut", teks judul layar judul ("3 hari melunasi utang juragan"), dan HUD belum menyebut level. Tulis ulang sesuai gaya tim.
