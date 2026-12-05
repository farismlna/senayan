# RULES — Gamitech Game Jam 2026

Sumber: Guidebook resmi (Canva) · Jam page: https://itch.io/jam/gamitech-game-jam-2026
Semua waktu dalam **WIB**.

## 1. Jadwal & Deadline

| Agenda | Waktu |
|---|---|
| Daftar + **Join Jam di itch.io** | sebelum Jum, 4 Des 2026 18.00 |
| Opening & **Theme Reveal** (Google Meet) | Jum, 4 Des 2026 19.00 (di bagian lain guidebook tertulis 20.00, jadi datang dari 19.00) |
| **Mulai development (0 jam)** | Jum, 4 Des 2026 **20.30** |
| **DEADLINE SUBMIT (itch.io)** | Min, 6 Des 2026 **20.30**, tanpa toleransi |
| Target upload versi awal | Min, 6 Des 2026 **18.30** (saran panitia: 1–2 jam sebelum deadline) |
| Penjurian | 7–10 Des 2026 |
| Pengumuman pemenang | Jum, 11 Des 2026 19.00–20.00 |

## 2. Syarat Teknis & Larangan

**Wajib:**
- Game **sesuai tema** yang diumumkan saat Theme Reveal.
- **Semua** pembuatan game dilakukan dalam 48 jam (4 Des 20.30 sampai 6 Des 20.30). Game lama atau game dari jam lain dilarang.
- Submit di halaman itch.io jam.
- Kredit semua aset pihak ketiga di halaman itch.io.

**Platform:** engine bebas (Unity OK). **Sangat dianjurkan** build **WebGL** (bisa dimainkan di browser) dan/atau **Windows .zip** yang langsung jalan tanpa instalasi rumit.
**Ukuran file:** guidebook *tidak* menyebut batas ukuran. Batas itch.io tetap berlaku, jadi usahakan build kecil.

**DILARANG (pelanggaran = diskualifikasi):**
- **Generative AI** untuk gambar/visual, model 3D, musik, SFX, dan naskah/dialog.
  AI **hanya boleh** untuk *coding & debugging*.
- Aset publik yang dibuat dengan AI. Yang boleh hanya CC0, public domain, atau royalty-free non-AI, dan **wajib dikredit**.
- Konten SARA, ujaran kebencian, pornografi/sensual eksplisit, dan kekerasan ekstrem tanpa alasan.
- Satu orang ikut di lebih dari satu tim, atau membantu tim lain. Ukuran tim maksimal 5 orang.

Panitia berhak memeriksa source code atau file proyek. Keputusan juri final.

## 3. Penilaian Juri (skala 1–10)

| Kriteria | Bobot | Fokus |
|---|---|---|
| **Gameplay & Fun** | **30%** | Seru, kontrol lancar, **tanpa bug fatal**, game feel |
| Kesesuaian Tema | 25% | Relevan dengan tema + interpretasi unik |
| Kreativitas & Inovasi | 25% | Ide/mekanik orisinal |
| Visual, Audio & Polish | 20% | Estetika, UI, musik/SFX selaras, rapi |

→ Prioritas: **core loop yang seru dan stabil dulu**, lalu ikatan ke tema, baru polish.

## 4. Aturan Kerja Kita (turunan dari rules di atas)

- Claude **hanya** menulis kode C# dan membantu debugging. Claude **tidak** membuat art, musik, SFX, atau teks cerita/dialog untuk game.
- Semua aset visual dibuat artist tim. Jika ada aset/font/SFX pihak luar, catat sumber + lisensinya di `Docs/CREDITS.md`.
- Mulai tes build WebGL **sejak awal** (hari pertama), jangan baru di jam terakhir.
- Scope kecil: lebih baik 1 mekanik yang matang daripada banyak fitur setengah jadi.
