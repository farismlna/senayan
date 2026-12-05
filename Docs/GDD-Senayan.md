**GAME DESIGN DOCUMENT — SENAYAN (Setoran Nelayan)**

> Diperbarui Sab 5 Des 2026 siang, mengikuti build terbaru dan keputusan Figma: tampak samping, minigame "Ikuti Ikan" + tegangan senar + fase rhythm, box es grid, dan hari 4 menit.
> Tanda **⚠️ BELUM JELAS (Kn)** berarti bagian itu masih menunggu keputusan tim. Daftar lengkapnya ada di bagian paling bawah.
> Tanda *(sementara)* berarti angkanya masih bisa disetel ulang dari hasil playtest. Semua angka bisa diubah di Inspector Unity (komponen di scene `Main` atau aset FishData).

**Content**

- **Competition Title**
  Gamitech Game Jam 2026 (48 jam, 4–6 Des 2026). Tema: **LOSE TO WIN**. Target platform: WebGL (itch.io) dan Windows.

- **High Concept / Overview**
  Game mancing 2D single-player. Seorang nelayan harus melunasi utang Rp300.000 ke Juragan dalam 3 hari. Kadang cara terbaik mendapat ikan besar justru dengan **sengaja kalah** saat menarik ikan kecil.

- **Unique Selling Point (USP)**
  1. **Umpan Hidup** (inti tema): kalau ikan kecil lepas saat ditarik, ikan itu "terluka" dan tetap tersangkut di kail sebagai umpan. Ikan satu tier lebih besar lalu datang menyambarnya, lebih cepat dari biasanya. Kekalahan jadi jalan untuk menang.
  2. Pilihan tiap magrib: **setor ke Juragan atau simpan uang untuk upgrade**.
  3. **Box es berbentuk grid** (seperti inventory Resident Evil). Ikan besar memakan banyak kotak, jadi pemain harus menyusun, memutar, atau membuang isi box.

- **Synopsis**
  Premis: nelayan kecil berutang ke Juragan dan punya waktu 3 hari untuk melunasinya dari hasil melaut. Cerita, dialog, dan semua teks dalam game **ditulis oleh tim** (aturan jam melarang naskah buatan AI).

- **Core Loop**
  1. Pilih umpan (tanpa umpan / merah / kuning), lalu tahan dan lepas Spasi untuk melempar. Makin besar power, makin jauh dan dalam kail jatuh, dibatasi level Joran.
  2. Tunggu pelampung. Belum tentu ada ikan yang menyambar. Saat pelampung tenggelam, tekan Spasi tepat waktu untuk mengait.
  3. Tarik ikan lewat minigame **"Ikuti Ikan"**: tahan Spasi supaya kotak tangkap naik, lepas supaya turun, dan jaga ikan tetap di dalam kotak sampai bar penuh.
  4. Bar penuh → tulisan **"AMBIL!"** → fase **rhythm**: tekan Spasi tepat saat not masuk lingkaran. Berhasil = ikan masuk box es. Gagal = kembali ke fase Ikuti Ikan.
  5. Kalau bar habis, ikan lepas. Kalau ikan itu bukan tier tertinggi, ikan jadi **Umpan Hidup**. Kalau tegangan senar penuh, senar putus dan stok set pancing berkurang.
  6. Kembali ke dermaga untuk menjual ikan dan membeli upgrade, umpan, atau set pancing.
  7. Saat magrib, setor ke Juragan atau simpan uang untuk upgrade. Lanjut ke hari berikutnya.

- **Game Objective**
  Melunasi utang **Rp300.000** sebelum magrib hari ke-3. Kalau utang sudah lunas lebih cepat, pemain langsung menang.

- **Game Rules**
  1. Ada 3 hari, masing-masing **4 menit** *(sementara)*. Uang, upgrade, dan umpan terbawa ke hari berikutnya. Stok set pancing kembali penuh tiap pagi.
  2. Melempar **tanpa umpan** bisa menghasilkan sampah (peluang 20%). Melempar **dengan umpan** tidak akan menghasilkan sampah.
  3. Sampah saat ini **masuk box es** (1 kotak) dan dijual Rp500 ⚠️ BELUM JELAS (K2): tetap begini, atau dibuang otomatis?
  4. Senar putus kalau **tegangan senar penuh** (ikan terlalu lama di luar kotak tangkap). Senar dan kail digabung jadi satu stok **"Set pancing"** (3 per hari). Kalau stok habis, hari langsung berakhir.
  5. Ikan hanya bisa dijual dan toko hanya bisa dipakai di dermaga. Pergi ke dermaga bisa kapan saja (perjalanan 8 detik).
  6. Setoran tiap magrib: **cicilan minimum** Rp30.000 (hari 1) dan Rp50.000 (hari 2), hari 3 harus lunas. Sisa utang kena **bunga 20% per malam**.
  7. Kalau gagal membayar minimum atau belum lunas di hari ke-3: layar **Gagal** dengan tombol **"Ulangi hari ini"** (kondisi kembali seperti awal hari itu) atau **"Main lagi"**.
  8. Magrib saat pemain masih di laut: kail otomatis digulung, pemain pulang, dan isi box es otomatis terjual sebelum setoran.

- **Game Structure**
  Layar judul ("Klik untuk mulai", diperlukan supaya audio WebGL jalan) → Hari 1 dengan tutorial tur → [Mancing di Zona Pantai / Zona Laut ↔ Dermaga & Toko] → Magrib: layar setoran → Hari 2 → Hari 3 → Ending **Lunas** atau **Gagal**.

- **Gameplay**

  - **Game Control**
    | Aksi | Input |
    |---|---|
    | Pilih umpan | **1** tanpa umpan, **2** merah, **3** kuning, atau klik tombol umpan di HUD |
    | Melempar | Tahan **Spasi** (power naik-turun), lepas untuk melempar |
    | Mengait ikan | Tekan **Spasi** saat pelampung tenggelam. Menekan sebelum ada sambaran = kail digulung kembali |
    | Menarik ikan (Ikuti Ikan) | **Tahan Spasi** = kotak tangkap naik, lepas = turun |
    | Fase rhythm | Tekan **Spasi** saat not masuk lingkaran. Boleh meleset 1 not |
    | Box es | **I** atau tombol "Box Es" untuk membuka, **Esc** untuk menutup. Klik kiri = ambil/taruh ikan, **Q** atau klik kanan = putar. Tombol Atur Otomatis, Buang, Tutup |
    | Menu, toko, pindah zona, setoran | Klik mouse |
    Input hanya memakai Input System (bukan `Input.GetKey` lama).

  - **Game Camera**
    2D, kamera diam. **Tampak samping**: nelayan di kiri menghadap ke kanan, laut di kanan. Makin jauh ke kanan kail jatuh, makin dalam. Pindah zona cukup dengan mengganti background. Acuan layar 1920×1080, ukuran embed itch 960×540.

  - **HUD**
    Uang, isi box es + tombol Box Es, sisa utang, hari dan waktu menuju magrib, stok set pancing, umpan yang dipilih, tombol ke dermaga dan pindah zona.
    - **Panel kedalaman** (kanan) saat melempar dan menunggu: pengukur 0–25 m, area jangkauan Joran, dan penanda kedalaman kail. Statusnya LEMPAR / MENUNGGU / DISAMBAR! / UMPAN HIDUP.
    - **Popup hasil** (atas tengah): dapat ikan (nama, berat, harga), sampah, ikan lepas, jadi Umpan Hidup, senar putus, terlambat mengait.
    - Saat ada Umpan Hidup, **pelampung berubah kuning**.
    - Layout akhir mengikuti Figma tim (Mid-Fi). Sebagian masih menunggu akses editor Figma.

  - **Tutorial**
    Tur yang dipandu di hari ke-1: layar digelapkan dan satu bagian disorot, pemain langsung mencoba tiap langkah. Tanpa layar teks panjang. Teksnya ditulis tim (sudah ada di Figma). **Belum dikerjakan.**

- **Player**

  - **Player Character**
    Nelayan dilihat **dari samping**, menghadap kanan. Gambar dipecah jadi 4 PNG supaya bisa digerakkan lewat kode: badan (tanpa dua tangan depan), joran, tangan penggenggam joran, dan tangan penggulung (diputar naik-turun saat menarik ikan). Overlay ekspresi ala komik masuk Wishlist.

  - **Player Metrics** *(sementara)*
    | Metrik | Nilai |
    |---|---|
    | Lama 1 hari | 240 detik (4 menit) |
    | Waktu tunggu ikan menyambar | 2–6 detik, peluang sambar 80% tiap putaran |
    | Waktu tunggu dengan Umpan Hidup | 1–2,5 detik, pasti disambar |
    | Batas waktu mengait | 0,8 detik |
    | Perjalanan dermaga ↔ laut | 8 detik |
    | Pindah zona | 5 detik |
    | Jeda "AMBIL!" sebelum rhythm | 0,8 detik |
    | Not rhythm | 3 + tier ikan (4–7 not), boleh meleset 1 |

  - **Player States**
    Diam → Melempar → Menunggu (pelampung) → Menarik (Ikuti Ikan → AMBIL! → rhythm) → Dapat ikan / Ikan lepas / Umpan Hidup / Senar putus → Diam. State lainnya: Box es terbuka, Di dermaga (toko), Berlayar, Magrib (layar setoran).

  - **Player Equipment (Alat Pancing)**
    | Alat | Fungsi | Level 1 / 2 / 3 | Harga upgrade |
    |---|---|---|---|
    | **Joran** | Seberapa dalam kail bisa dilempar | 10 m / 20 m / 25 m | 25.000 / 80.000 |
    | **Kail** | Ukuran kotak tangkap di minigame | kecil / sedang / besar | 20.000 / 60.000 |
    | **Senar** | Seberapa cepat tegangan naik saat ikan di luar kotak | cepat / sedang / lambat | 15.000 / 45.000 |
    | **Box es** | Ukuran grid | 4×3 / 5×4 / 6×4 kotak | 20.000 / 60.000 |
    Barang habis pakai:
    | Barang | Fungsi | Harga |
    |---|---|---|
    | Umpan merah | Menarik ikan tier 1–2. Mulai dengan 3 | 2.000 |
    | Umpan kuning | Menarik ikan tier 2–4 | 6.000 |
    | Set pancing | +1 stok (maks 3) | 5.000 |
    | Zona Laut | Membuka Zona Laut (sekali beli) ⚠️ (K9) | 50.000 |
    Semua harga *(sementara)*.

- **Daftar Ikan & Sampah**
  Ada 4 ikan per zona, jadi total 8 ikan, plus 2 sampah. Tanpa rarity: **ukuran ditentukan dari berat**. Harga ikut berat, dari ×0,5 sampai ×2 harga dasar. Ikan tier lebih tinggi bergerak lebih lincah di minigame, bar terisi lebih lambat, dan butuh lebih banyak not rhythm. Tier ikan ditentukan kedalaman (tier 1 dangkal, tier 4 paling dalam).

  | Zona | Tier | Ikan | Berat (kg) | Harga dasar | Rentang harga | Ukuran di box es |
  |---|---|---|---|---|---|---|
  | Pantai | 1 | Belanak | 0,2–1 | 4.000 | 2.000–8.000 | 2×1 |
  | Pantai | 2 | Baronang | 0,5–2 | 10.000 | 5.000–20.000 | 3×1 |
  | Pantai | 3 | Kakap Merah | 1–6 | 30.000 | 15.000–60.000 | 2×2 |
  | Pantai | 4 | Kerapu | 3–15 | 80.000 | 40.000–160.000 | 3×2 |
  | Laut | 1 | Tongkol | 1–4 | 12.000 | 6.000–24.000 | 2×1 |
  | Laut | 2 | Cakalang | 2–8 | 35.000 | 17.500–70.000 | 3×1 |
  | Laut | 3 | Tenggiri | 4–15 | 80.000 | 40.000–160.000 | 2×2 |
  | Laut | 4 | Tuna Sirip Kuning | 10–60 | 200.000 | 100.000–400.000 | 3×2 |
  | Sampah | – | Kresek | – | 500 | 500 | 1×1 |
  | Sampah | – | Sandal | – | 500 | 500 | 1×1 |

  Ikan bisa diputar 90° di box es. Kalau ikan baru tidak muat, ikan itu menunggu di area "Ikan baru" dan box es terbuka sendiri. Pemain bisa menata ulang, Atur Otomatis, atau Buang ikan lain. Menutup box = ikan baru dilepas.

- **NPC**
  - **Juragan**: tempat setor tiap magrib. Muncul di layar setoran dan ending.

- **Level Design**
  Ada 2 zona: **(a) Pantai** (terbuka dari awal) dan **(b) Laut** (harus dibuka dulu, ikannya lebih mahal). Tiap zona adalah satu layar tampak samping. Kedalaman 0–25 m: makin dalam, makin tinggi tier ikan, dan Joran menentukan seberapa dalam pemain bisa melempar.

- **Art**
  Gaya biasa dulu dan dibuat sederhana. PNG transparan, PPU 100, acuan layar 1920×1080. Ikan cukup 1 gambar per jenis (diisi ke field `sprite` di FishData, otomatis tampil di box es dan ikut berputar). Animasi lewat kode (DOTween), tanpa frame-by-frame.
  Bagian yang dipecah harus diekspor dari satu file kerja dengan skala yang sama, dipotong rapat (±10 px), dan diberi lebihan di sambungan supaya tidak terlihat celah saat diputar.
  Perkiraan aset: 8 ikan, 2 sampah, background pantai, background laut, nelayan 4 bagian, pelampung (+ tanda bintang untuk Umpan Hidup, opsional), perahu/batu pijakan, panel UI (box es, toko, setoran), Juragan, layar judul.
  Font: Silkscreen dan Pixelify Sans (OFL, sudah dikredit). File font belum masuk ke proyek.

- **Audio**
  Musik dan SFX dari sumber CC0 atau royalty-free buatan manusia (bukan AI), wajib dicatat di `Docs/CREDITS.md`. SFX minimal: lempar, cipratan air, sambaran, ikan didapat, "AMBIL!", not rhythm kena/meleset, senar putus, kasir, magrib, klik tombol. **Belum ada aset dan kode audio.**

- **Pembagian Role Team**
  1. **Programmer**: semua kode, scene `Main`, build WebGL.
  2. **Artist**: semua aset visual.
  3. **Generalist**: audio dan kredit, teks game (tutorial, Juragan, toko), prefab UI, balancing angka, playtest dan QA, halaman itch dan upload.

- **(MVP) Minimum Viable Product**
  | No | Fitur | Status |
  |---|---|---|
  | 1 | Lempar → pelampung → Ikuti Ikan → AMBIL! → rhythm → dapat ikan | ✅ Selesai |
  | 2 | Umpan Hidup (inti tema) + popup dan pelampung kuning | ✅ Selesai |
  | 3 | 8 ikan dengan berat dan harga, 2 zona | ✅ Selesai |
  | 4 | Jual di dermaga, toko (Joran, Kail, Senar, box es, umpan), stok set pancing | ✅ Selesai |
  | 5 | 3 hari + layar setoran + ending menang/gagal | ✅ Selesai |
  | 6 | Box es grid dengan pindah, putar, buang, atur otomatis | ✅ Selesai |
  | 7 | Tutorial tur (versi cadangan: 3 popup singkat) | ⏳ Belum |
  | 8 | Audio (musik + SFX) | ⏳ Belum |
  | 9 | UI sesuai Figma (HUD, pause, setoran, toko, Lunas/Gagal, menu, settings) | ⏳ Sebagian, menunggu akses Figma |
  | 10 | Art final dari artist | ⏳ Masih kotak polos |

- **Wishlist** (dikerjakan hanya kalau sempat sebelum feature freeze Min 12.00)
  1. Overlay ekspresi nelayan
  2. Gradasi kedalaman yang lebih detail dan dekorasi zona

---

**DAFTAR KEPUTUSAN**

| Kode | Pertanyaan | Status |
|---|---|---|
| K1 | Di mana unsur "Lose to Win"? | ✅ Umpan Hidup: ikan yang lepas (bar habis) jadi umpan untuk ikan satu tier di atasnya. Tidak berlaku kalau senar putus atau ikan sudah tier 4 |
| K2 | Sampah dijual murah atau langsung dibuang? | ⚠️ Saat ini masuk box es (1×1) dan dijual Rp500. Usul: tetap begini, karena sampah yang memakan tempat memberi pilihan "buang" di box grid |
| K3 | Satu minigame atau ditambah mengarahkan ikan? | ✅ Diganti minigame "Ikuti Ikan" (kotak tangkap naik-turun dengan Spasi) + fase rhythm |
| K4 | Apa yang membuat senar putus? Stoknya digabung? | ✅ Tegangan senar penuh. Senar + kail digabung jadi stok "Set pancing" |
| K5 | Apa fungsi tiap warna umpan? | ✅ Tanpa umpan (bisa sampah) / merah (tier 1–2) / kuning (tier 2–4) |
| K6 | Apakah kedalaman menentukan tier ikan? | ✅ Ya, 0–25 m, Joran membuka kedalaman |
| K7 | Setoran bebas: tambah cicilan minimum dan bunga? | ✅ Minimum 30rb/50rb, hari 3 lunas, bunga 20% per malam |
| K8 | Box es grid: kapan dan versi cadangannya? | ✅ Selesai dengan drag + putar |
| K9 | Zona Laut dibuka dengan apa? | ⚠️ Saat ini beli sekali Rp50.000 di toko. Figma: terbuka lewat upgrade Joran. Disetujui untuk diubah, belum dikerjakan |
| K10 | Lama hari | ✅ 4 menit, perlu dicek lewat playtest apakah utang bisa lunas dalam 3 hari |
