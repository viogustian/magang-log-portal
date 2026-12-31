# Design Direction: MagangLog Portal

Design Read: Reading this as: native Windows daily logbook desktop workbench for Indonesian interns, in a refined Editorial Workbench style, dial ENERGY 2 / RHYTHM 2 / MOTION 1.

Dial: ENERGY 2 / RHYTHM 2 / MOTION 1

---

## Identity and Personality

- **Style Name**: Editorial Workbench (Modern Ledger & Review Desk).
- **Character**: Tenang, terstruktur, berwibawa namun hangat, seperti buku catatan kerja resmi modern untuk peserta magang Indonesia (Monev MagangHub Kemnaker). Bukan template SaaS biru-ungu, bukan pula form korporat 2005 yang kaku.
- **Theme Mode**: Dual Mode (**Editorial Light** sebagai default + **Editorial Dark** melalui toggle persisten yang terverifikasi penuh di kedua mode, R-21 & R-34).
  - **Reason (R-21)**: Sebagian intern meninjau logbook sore hari bersama portal Monev Kemnaker yang terang, sementara sebagian lain bekerja malam hari atau lebih nyaman dengan mode gelap. Toggle tema memberi pilihan nyata tanpa mengorbankan kontras.
- **Identity Motif**: Kanvas kertas hangat (`#F6F4EE` pada Light, slate arang hangat `#11161D` pada Dark) dipadukan dengan lembar penulisan bersih, garis batas tipis terukur (`1px`), tipografi editorial `Newsreader` untuk judul tanggal/kalender, aksen penanda aktif `3px` di sisi kiri navigasi, dan nol emoji dekoratif.
- **Visual Assets (R-23)**: Mempertahankan logo aplikasi existing (`icon.png` / `favicon.ico`). Ikon navigasi dan aksi memakai ikon SVG garis minimalis kustom (`1.75px` stroke) yang seragam. Nol emoji dekoratif, nol ikon generik AI (sparkle, robot, petir), nol ilustrasi stok.

---

## Color Palette Tokens (R-25, R-29, R-34)

Dibatasi ketat pada **1 warna inti** (`Deep Navy` di Light / `Soft Navy` di Dark), **1 aksen puncak** (`Forest Teal`), netral hangat/slate, dan tint status semantik fungsional. Seluruh pasangan foreground/background memenuhi WCAG AA (>= 4.5:1 untuk teks normal, >= 3:1 untuk teks besar).

### Editorial Light (Default)

| Token | Hex | Role | Contrast Check |
| :--- | :--- | :--- | :--- |
| `--bg-canvas` | `#F6F4EE` | Kanvas utama ruang kerja (kertas hangat) | Permukaan dasar |
| `--bg-surface` | `#FFFFFF` | Lembar editor draf, kartu aktif, input, kalender | Permukaan elevasi |
| `--bg-subtle` | `#EFECE4` | Sidebar navigasi, header tabel, blok info pasif | Permukaan reses |
| `--border` | `#DFDAD0` | Garis pemisah struktural lembut | Batas halus |
| `--border-strong` | `#B7AFA1` | Batas input, tombol sekunder, hover border | Batas interaktif |
| `--ink-primary` | `#151B23` | Judul, teks editor, isi laporan | 15.8:1 pada canvas, 17.5:1 pada surface |
| `--ink-secondary` | `#46515E` | Subjudul, deskripsi, label metadata | 7.3:1 pada canvas, 6.7:1 pada subtle |
| `--ink-muted` | `#5B6673` | Catatan bantu, timestamp, langkah nonaktif | 5.2:1 pada canvas, 4.9:1 pada subtle |
| `--navy` | `#0F2547` | Warna inti (selaras logo `#0A193A`), tombol utama, bar aktif, ring fokus | 15.2:1 dengan `#FFFFFF` |
| `--navy-hover` | `#183663` | Hover tombol utama | 12.0:1 dengan `#FFFFFF` |
| `--navy-soft` | `#E8EEF7` | Latar item sidebar aktif, sorotan hari ini | 13.1:1 dengan `--navy` |
| `--teal` | `#0D736A` | Satu aksen puncak khusus komitmen final (*Setujui & Kirim ke Portal*, *Buka Browser Login*) | 5.7:1 dengan `#FFFFFF` |
| `--teal-hover` | `#095952` | Hover tombol aksen | 8.1:1 dengan `#FFFFFF` |
| `--status-success-bg / --ink` | `#E4F2EB` / `#13522D` | Status `Terkirim`, `Siap`, bukti `Kuat` | 7.9:1 |
| `--status-info-bg / --ink` | `#E8EEF7` / `#0F2547` | Status `Siap Ditinjau`, proses berjalan | 13.1:1 |
| `--status-warn-bg / --ink` | `#FAF0D7` / `#784604` | Status `Perlu Catatan`, bukti `Tambahan` | 6.8:1 |
| `--status-danger-bg / --ink` | `#FCE8E8` / `#991B1B` | Status `Perlu Tindakan`, `Terkunci`, `Offline`, galat | 7.1:1 |
| `--status-neutral-bg / --ink` | `#EAE6DD` / `#3E4752` | Status `Hari Libur`, `Non-Git`, nonaktif | 7.5:1 |

### Editorial Dark (Toggle)

| Token | Hex | Role | Contrast Check |
| :--- | :--- | :--- | :--- |
| `--bg-canvas` | `#11161D` | Kanvas utama (slate arang hangat, bukan hitam-ungu AI) | Permukaan dasar |
| `--bg-surface` | `#18202B` | Lembar editor draf, kartu aktif, input, kalender | Permukaan elevasi |
| `--bg-subtle` | `#0D1218` | Sidebar navigasi, blok info pasif | Permukaan reses |
| `--border` | `#273242` | Garis pemisah struktural lembut | Batas halus |
| `--border-strong` | `#3E4D63` | Batas input, tombol sekunder, hover border | Batas interaktif |
| `--ink-primary` | `#EDF1F5` | Judul, teks editor, isi laporan | 15.8:1 pada canvas, 14.0:1 pada surface |
| `--ink-secondary` | `#B0BAC7` | Subjudul, deskripsi, label metadata | 9.5:1 pada canvas, 8.4:1 pada surface |
| `--ink-muted` | `#8A96A6` | Catatan bantu, timestamp, langkah nonaktif | 5.9:1 pada canvas, 5.2:1 pada surface |
| `--navy` | `#8BB4F0` | Warna inti pada mode gelap, bar aktif, ring fokus | 8.7:1 pada surface; 9.1:1 dengan teks `#091529` |
| `--navy-hover` | `#A4C6F5` | Hover tombol utama mode gelap | 10.7:1 dengan teks `#091529` |
| `--navy-soft` | `#1E2C42` | Latar item sidebar aktif, sorotan hari ini | 6.8:1 dengan `--navy` |
| `--teal` | `#2DD4BF` | Aksen puncak mode gelap (*Setujui & Kirim ke Portal*, *Buka Browser Login*) | 9.8:1 dengan teks `#062422` |
| `--teal-hover` | `#5EEAD4` | Hover tombol aksen mode gelap | 12.1:1 dengan teks `#062422` |
| `--status-success-bg / --ink` | `#132E24` / `#7BE0A8` | Status `Terkirim`, `Siap`, bukti `Kuat` | 8.6:1 |
| `--status-info-bg / --ink` | `#192942` / `#9CC0F5` | Status `Siap Ditinjau` | 8.1:1 |
| `--status-warn-bg / --ink` | `#332710` / `#F5C76B` | Status `Perlu Catatan`, bukti `Tambahan` | 8.9:1 |
| `--status-danger-bg / --ink` | `#3A191D` / `#FCA5A5` | Status `Perlu Tindakan`, `Terkunci`, `Offline` | 7.8:1 |
| `--status-neutral-bg / --ink` | `#222B36` / `#BCC5D0` | Status `Hari Libur`, `Non-Git` | 8.2:1 |

---

## Typography (R-06)

Seluruh font dibundel lokal di dalam aplikasi (`@fontsource`) agar 100% identik tanpa koneksi internet:

- **Display & Editorial (`Newsreader`)**: Dipakai untuk judul tanggal hari ini, judul halaman utama, dan angka tanggal kalender; menghadirkan karakter buku catatan resmi modern yang tenang.
- **UI & Penulisan (`Plus Jakarta Sans`)**: Dipakai untuk seluruh kontrol antarmuka, tombol, label, dan penulisan paragraf logbook Bahasa Indonesia panjang; tajam, humanis, dan dirancang oleh perancang huruf Indonesia.
- **Metadata & Tabular (`IBM Plex Mono`, `tabular-nums`)**: Dibatasi ketat untuk stempel waktu (`09:15`), penghitung karakter (`160 / 5000`), path direktori proyek, dan perintah instalasi; tidak pernah dipakai untuk judul bergaya terminal.

---

## Radius, Elevation, Composition & Dials (R-03, R-05, R-11, R-12, R-14, R-19)

- **ENERGY 2 (Balanced & Crisp)**: Ruang bernapas lega, kontras tipografi editorial vs UI yang tegas, fokus visual yang jernih tanpa dekorasi berlebih.
- **RHYTHM 2 (Consistent with deliberate breaks)**:
  - **Shell Aplikasi**: Sidebar kiri (`232px` di desktop, menyusut bersih di `800px`) berisi logo `MagangLog`, 3 ruang kerja utama (*Hari Ini*, *Kalender Monev*, *Pengaturan*), toggle tema *Terang / Gelap*, dan tautan ringkas *Tentang*.
  - **Layar *Hari Ini***: Header editorial tanggal + pil status kepatuhan + 2 aksi utama -> tata letak 2 kolom lega:
    - **Kiri (~62%, focal point)**: Satu lembar penulisan bersih (tanpa kotak-di-dalam-kotak) berisi pemilih kehadiran dan 3 kolom penulisan (*Aktivitas Utama*, *Pembelajaran*, *Kendala & Solusi*) dengan penghitung karakter tabular yang halus dan bar aksi di bawah. Beralih mulus ke formulir **Catatan Refleksi Cepat** saat status `PERLU_INPUT`.
    - **Kanan (~38%)**: **Linimasa Bukti Hari Ini** berbentuk daftar vertikal terbaca utuh (dapat diklik untuk detail) dengan filter sumber dan state `Loading`, `Empty`, `Error` eksplisit.
  - **Layar *Kalender Monev***: Grid bulanan 7 kolom lega di kiri + ringkasan nyata dari data bulan berjalan -> panel **Detail Hari Terpilih** tampil langsung di sisi kanan saat tanggal diklik.
  - **Layar *Pengaturan***: 5 bagian terstruktur (*Profil Kerja & Aplikasi*, *Folder Proyek & Sumber Data*, *Mode Kirim & Jadwal*, *Antigravity CLI & Portal Monev*, *Cek Sistem*) yang berbagi komponen dengan `SetupWizard`.
  - **`SetupWizard` (First-run Only)**: Tampilan fokus penuh di jendela yang sama dengan stepper 6 langkah, progres tersimpan, dan komponen bersama.
- **MOTION 1 (Hover, Focus & Functional Transitions)**: Transisi warna/fokus halus (`120ms-160ms`), menghormati `@media (prefers-reduced-motion: reduce)`. Nol animasi dekoratif.
- **Variasi Radius Terukur (R-11)**: Kartu/lembar (`12px`), input & tombol (`8px`), chip (`6px`), pil status fungsional (`999px` hanya untuk pil status ringkas, bukan tombol/kartu).
- **Elevasi Terukur (R-12)**: Memakai batas `1px var(--border)` + bayangan amat halus hanya pada lembar utama/kartu elevasi (`0 1px 2px rgba(15, 37, 71, 0.05)` di Light).

---

## Copywriting, Accessibility & Resilience (R-02, R-03, R-15, R-27, R-32, R-39)

- **Nol Em Dash (R-02)**: Gunakan koma, titik, titik dua, atau tanda kurung.
- **Bahasa Indonesia Natural & Konsisten `Anda` (R-15, R-16)**: Nol bocoran istilah teknis/YAML (`Local Dashboard`, `WorkProfile`, `sources.git.enabled`, `scheduler.enabled`, `notify.channels`), nol campur `Kamu`/`Anda`, nol buzzword AI.
- **Aksesibilitas Keyboard & Semantik (R-32, R-39)**: `<html lang="id">`, landmark `aside`/`header`/`main`, satu `h1` per tampilan, kontrol natif `<button>`/`<a href>`/`<label for>`, `cursor: pointer` di base CSS, `outline: 2px solid var(--navy)` terlihat jelas pada `:focus-visible`, dan modal/drawer ditutup dengan `Escape`.
- **Responsif (R-03)**: Teruji penuh pada `1200x780` dan `800x600` (serta breakpoint sempit) tanpa overflow horizontal maupun pemotongan teks/tombol.
- **State Lengkap (R-27)**: Setiap sumber data (*Hari Ini*, *Bukti*, *Kalender*, *Detail Hari*, *Cek Sistem*, *Pengaturan*) menangani state `Loading`, `Empty`, dan `Error` dengan tombol coba ulang.

---

## Design Decisions Rationale (R-31)

- **Warna (Editorial Light `#F6F4EE` + Dark `#11161D`, Navy inti + Forest Teal aksen)**: Selaras dengan logo navy `#0A193A`, nyaman dibaca untuk teks panjang di siang maupun malam hari, mengisolasi satu aksen untuk aksi pengiriman resmi ke portal, dan menjamin kontras >= 4.5:1 di kedua tema.
- **Tipografi (`Newsreader` + `Plus Jakarta Sans` + `IBM Plex Mono`, offline)**: Memisahkan suara editorial buku catatan dari UI fungsional dan angka tabular tanpa memakai font default AI, serta tetap tajam 100% tanpa internet.
- **Tata Letak (Sidebar kiri + 3 layar fokus)**: Mengakhiri penumpukan 3 modul besar dalam 1 layar sempit sehingga penulisan draf hari ini, tinjauan bukti, dan kalender bulanan masing-masing mendapat ruang lega.
- **Spasi (skala 4/8/12/16/24/32px)**: Menggunakan ruang kosong sebagai struktur pemisah antar bagian alih-alih membungkus setiap input dalam kotak ganda.
- **Kartu & Variasi Radius**: Lembar penulisan utama memakai permukaan elevasi `12px` bersih, sidebar dan ringkasan pasif memakai permukaan reses tanpa bayangan, dan pil status dibatasi khusus kepatuhan fungsional.
- **Ikon (SVG garis kustom + logo existing)**: Menghilangkan emoji dekoratif dan ikon generik AI agar hierarki status dan aksi langsung terbaca.
