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
