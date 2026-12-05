**GAME DESIGN DOCUMENT — SENAYAN (Setoran Nelayan)**

> Tanda **⚠️ BELUM JELAS (Kn)** berarti bagian itu masih menunggu keputusan tim. Rekomendasi sementara ditulis di sebelahnya, dan daftar lengkapnya ada di bagian paling bawah.
> Tanda *(sementara)* berarti angkanya masih perkiraan dan akan disimulasikan ulang setelah semua K dijawab. Semua angka nanti disimpan di ScriptableObject supaya gampang disetel ulang.

**Content**

- **Competition Title**
  Gamitech Game Jam 2026 (48 jam, 4–6 Des 2026). Tema: **LOSE TO WIN**. Target platform: WebGL (itch.io) dan Windows.

- **High Concept / Overview**
  Game mancing 2D single-player. Seorang nelayan harus melunasi utang Rp300.000 ke Juragan dalam 3 hari. Kadang cara terbaik mendapat ikan besar justru dengan **sengaja kalah** saat menarik ikan kecil.

- **Unique Selling Point (USP)**
  1. **Umpan Hidup / buff bintang** ⚠️ BELUM JELAS (K1): kalau pemain kalah saat menarik ikan kecil, ikan itu "terluka" ⭐ dan tetap tersangkut di kail sebagai umpan. Ikan yang lebih besar lalu datang menyambarnya. Kekalahan jadi jalan untuk menang.
  2. Pilihan tiap magrib: **setor ke Juragan atau simpan uang untuk upgrade**.
  3. **Box es berbentuk grid** (seperti inventory Resident Evil). Ikan besar memakan banyak tempat, jadi pemain harus menyusun isi box dengan cermat.

- **Synopsis**
  Premis: nelayan kecil berutang ke Juragan dan punya waktu 3 hari untuk melunasinya dari hasil melaut. Cerita, dialog, dan semua teks dalam game **ditulis oleh tim** (aturan jam melarang naskah buatan AI).

- **Core Loop**
  1. Pilih umpan (atau tanpa umpan), lalu lempar kail. Power bar menentukan kedalaman, dibatasi level Joran.
  2. Tunggu pelampung bergerak. Belum tentu ada ikan yang menyambar.
  3. Tarik ikan lewat minigame tekan tombol + bar.
  4. Kalau menang, ikan masuk box es. Kalau kalah, ikan lepas, atau memicu Umpan Hidup ⚠️ (K1).
  5. Kembali ke dermaga untuk menjual ikan dan membeli upgrade, umpan, atau set pancing.
  6. Saat magrib, setor ke Juragan atau simpan uang untuk upgrade. Lanjut ke hari berikutnya.

- **Game Objective**
  Melunasi utang **Rp300.000** sebelum magrib hari ke-3. Kalau utang sudah lunas lebih cepat, pemain langsung menang.

- **Game Rules**
  1. Ada 3 hari, masing-masing sekitar 2,5 menit *(sementara)*. Uang, upgrade, dan stok terbawa ke hari berikutnya.
  2. Melempar **tanpa umpan** bisa menghasilkan sampah. Melempar **dengan umpan** tidak akan menghasilkan sampah.
  3. Sampah langsung dibuang ⚠️ BELUM JELAS (K2). Rekomendasi: dibuang otomatis, tidak masuk box es, pemain dapat uang kecil (misalnya Rp500).
  4. Senar bisa putus dan memakai stok. Kalau stok habis, hari langsung berakhir dan stok kembali penuh di hari berikutnya ⚠️ BELUM JELAS (K4): apa yang membuat senar putus, dan apakah stok senar dan kail digabung.
  5. Ikan hanya bisa dijual dan toko hanya bisa dipakai di dermaga.
  6. Setoran: pemain bebas memilih setor atau upgrade, asalkan target tercapai dalam 3 hari ⚠️ BELUM JELAS (K7). Rekomendasi: tambah cicilan minimum (30rb di hari ke-1, 50rb di hari ke-2) dan bunga 20% per malam supaya pilihannya benar-benar perlu ditimbang.
  7. Kalau gagal membayar minimum atau belum lunas di hari ke-3: tombol **"Ulangi hari ini"**, dan kondisi kembali seperti awal hari itu *(rekomendasi)*.
  8. Magrib saat pemain masih di laut: otomatis pulang dan isi box es tetap terjual. Ikan yang sedang ditarik dianggap lepas *(rekomendasi)*.

- **Game Structure**
  Layar judul ("Klik untuk mulai", diperlukan supaya audio WebGL jalan) → Hari 1 dengan tutorial tur → [Mancing di Zona Pantai / Zona Laut ↔ Dermaga & Toko] → Magrib: layar setoran → Hari 2 → Hari 3 → Ending **Lunas** atau **Gagal**.

- **Gameplay**

  - **Game Control**
    | Aksi | Input |
    |---|---|
    | Melempar (power bar) | Tahan lalu lepas **Spasi** *(sementara)* |
    | Menarik ikan | Tekan tombol yang muncul di layar: **R, W, T, D, Spasi**. Tombol benar → bar naik, salah atau terlambat → bar turun |
    | Mengarahkan ikan ke nelayan | Panah kiri/kanan atau Spasi ⚠️ BELUM JELAS (K3). Rekomendasi: masuk Wishlist, prototipe cukup minigame tombol saja |
    | Box es | Mouse: drag untuk memindah, **R** untuk memutar, tombol "Rapikan otomatis" |
    | Menu, toko, pindah zona, setoran | Klik mouse |
    Input hanya memakai Input System (bukan `Input.GetKey` lama).

  - **Game Camera**
    2D, kamera diam. Nelayan dilihat **dari belakang**. Pindah zona cukup dengan mengganti background. Acuan layar 1920×1080, ukuran embed itch 960×540.

  - **HUD**
    Uang, sisa utang, hari dan jam (menuju magrib), stok set pancing, umpan yang sedang dipakai, indikator kedalaman, tombol box es, dan tombol ke dermaga atau pindah zona.

  - **Tutorial**
    Tur yang dipandu di hari ke-1: layar digelapkan dan satu bagian disorot, pemain langsung mencoba tiap langkah. Tanpa layar teks panjang. Teksnya ditulis tim.

- **Player**

  - **Player Character**
    Nelayan, dilihat dari belakang. Ekspresi ditunjukkan dengan overlay garis-garis ala komik: merah untuk tegang atau marah, biru untuk sedih, dan seterusnya.

  - **Player Metrics** *(sementara)*
    | Metrik | Nilai |
    |---|---|
    | Lama 1 hari | 150 detik |
    | Waktu tunggu ikan menyambar | sekitar 5 detik (lebih cepat kalau lemparan bagus) |
    | Perjalanan dermaga ↔ laut | 8 detik |
    | Menjual ikan | 2 detik |

  - **Player States**
    Diam → Melempar (power bar) → Menunggu (pelampung) → Menarik (minigame) → Dapat ikan / Ikan lepas / Senar putus → Diam. State lainnya: Di dermaga (toko), Berlayar, Magrib (layar setoran).

  - **Player Equipment (Alat Pancing)**
    | Alat | Fungsi | Upgrade |
    |---|---|---|
    | **Joran** | Seberapa dalam kail bisa dilempar. Makin dalam, makin tinggi tier ikannya ⚠️ (K6) | Ya |
    | **Kail** | Mempermudah menangkap ikan, misalnya bar naik lebih banyak per tombol benar atau waktu tekan lebih longgar | Ya |
    | **Senar** | Ketahanan. Punya stok, berkurang kalau putus ⚠️ (K4) | Ya |
    | **Box es** | Inventory grid, ukurannya bisa di-upgrade | Ya |
    | **Umpan** | Habis dipakai sekali lempar, dibedakan dengan warna ⚠️ BELUM JELAS (K5). Rekomendasi: tanpa umpan (gratis, bisa sampah) / merah (tier 1–2) / kuning (tier 2–4) | Dibeli di toko |
    Harga upgrade dan umpan *(sementara, disimulasikan ulang)*.

- **Daftar Ikan & Sampah**
  Ada 4 ikan per zona, jadi total 8 ikan, plus 2 sampah. Tanpa rarity: **ukuran ditentukan dari berat**. Tiap ikan punya rentang berat. Harga ikut berat, dari ×0,5 sampai ×2 harga dasar (contoh: harga dasar 4.000 → 2.000–8.000). Ikan sedang lebih susah ditarik dari ikan kecil, dan ikan besar lebih susah dari ikan sedang. Nama ikan dan rentang berat masih usulan *(sementara)*.

  | Zona | Tier | Ikan (usulan) | Harga dasar | Rentang harga |
  |---|---|---|---|---|
  | Pantai | 1 | Belanak | 4.000 | 2.000–8.000 |
  | Pantai | 2 | Baronang | 10.000 | 5.000–20.000 |
  | Pantai | 3 | Kakap Merah | 30.000 | 15.000–60.000 |
  | Pantai | 4 | Kerapu | 80.000 | 40.000–160.000 |
  | Laut | 1 | Tongkol | 12.000 | 6.000–24.000 |
  | Laut | 2 | Cakalang | 35.000 | 17.500–70.000 |
  | Laut | 3 | Tenggiri | 80.000 | 40.000–160.000 |
  | Laut | 4 | Tuna Sirip Kuning | 200.000 | 100.000–400.000 |
  | Sampah | – | Kresek / botol plastik | ⚠️ (K2) | – |
  | Sampah | – | Sandal | ⚠️ (K2) | – |

  Ukuran di box es: ikan kecil di awal game tidak membuat box penuh. Ikan bagus di pertengahan game bisa memakan sekitar 50–70% isi box *(tafsiran dari notulen)*.

- **NPC**
  - **Juragan**: tempat setor tiap magrib. Muncul di layar setoran dan ending.

- **Level Design**
  Ada 2 zona: **(a) Pinggir pantai / terumbu karang** dan **(b) Tengah laut** (naik perahu). ⚠️ BELUM JELAS (K6): notulen menyebut "1 zona, gradient dari…" (kalimatnya terpotong). Tafsiran sementara: tiap zona adalah satu layar dengan gradasi kedalaman dari permukaan ke dasar, dan Joran menentukan seberapa dalam pemain bisa melempar.

- **Art**
  Gaya biasa dulu dan dibuat sederhana. PNG transparan, PPU 100, acuan layar 1920×1080. Ikan cukup 1 gambar per jenis, ukuran diatur lewat skala. Animasi lewat kode (DOTween), tanpa frame-by-frame.
  Perkiraan aset (sekitar 20): 8 ikan, 2 sampah, background pantai, background laut, nelayan dari belakang, 3–4 overlay ekspresi, pelampung, umpan (1 sprite diwarnai lewat kode), box es, panel toko/setoran, Juragan, layar judul.

- **Audio**
  Musik dan SFX dari sumber CC0 atau royalty-free buatan manusia (bukan AI), wajib dicatat di `Docs/CREDITS.md`. SFX minimal: lempar, cipratan air, pelampung, tombol benar/salah, ikan didapat, senar putus, kasir, magrib.

- **Pembagian Role Team**
  1. **Programmer**: semua kode, scene `Main`, build WebGL.
  2. **Artist**: semua aset visual.
  3. **Generalist**: audio dan kredit, teks game (tutorial, Juragan, toko), prefab UI, balancing angka, playtest dan QA, halaman itch dan upload.

- **(MVP) Minimum Viable Product**
  1. Lempar → pelampung → minigame tombol + bar → dapat ikan
  2. Umpan Hidup / buff bintang (inti tema) ⚠️ (K1)
  3. 8 ikan dengan berat dan harga, 2 zona
  4. Jual di dermaga, toko (Joran, Kail, Senar, box es, umpan), stok set pancing
  5. 3 hari + layar setoran + ending menang/gagal
  6. Box es grid ⚠️ (K8). Versi cadangan: rapikan otomatis saja, tanpa drag dan putar
  7. Tutorial tur (versi cadangan: 3 popup singkat)

- **Wishlist** (dikerjakan hanya kalau sempat sebelum feature freeze Min 12.00)
  1. Mengarahkan ikan dengan panah kiri/kanan saat menarik (K3)
  2. Overlay ekspresi nelayan
  3. Gradasi kedalaman yang lebih detail dan dekorasi zona

---

**DAFTAR YANG BELUM JELAS**

| Kode | Pertanyaan | Rekomendasi sementara |
|---|---|---|
| K1 | Di mana unsur "Lose to Win"? Apakah buff bintang = Umpan Hidup dari kekalahan? | Ya: kalah melawan ikan kecil → ikan terluka ⭐ jadi umpan → ikan lebih besar menyambar |
| K2 | Sampah dijual murah (poin 4) atau langsung dibuang (poin 18)? | Dibuang otomatis dan dapat uang kecil |
| K3 | Satu minigame (tombol) atau ditambah mengarahkan ikan dengan panah? | Satu minigame dulu, panah masuk Wishlist |
| K4 | Apa yang membuat senar putus? Kapan kail hilang? Stoknya digabung? | Salah tekan 3 kali → senar putus dan kail hilang. Digabung jadi satu stok "Set pancing" |
| K5 | Apa fungsi tiap warna umpan? | Tanpa umpan / merah (tier 1–2) / kuning (tier 2–4) |
| K6 | Zona dan gradasi kedalaman: apakah kedalaman menentukan tier ikan? | Ya, 2 zona masing-masing punya gradasi kedalaman, Joran membuka kedalaman |
| K7 | Setoran bebas: tambah cicilan minimum dan bunga? | Ya, minimum 30/50rb dan bunga 20% per malam |
| K8 | Box es grid (scope besar): kapan dikerjakan, dan apa versi cadangannya? | Setelah siklus mancing jalan. Cadangan: rapikan otomatis |
