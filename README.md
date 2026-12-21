# RAJAWALI · Nusa Adventure Park

[![CI/CD](https://github.com/MohammadIzza/rajawali-nusa-adventure-park/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/MohammadIzza/rajawali-nusa-adventure-park/actions/workflows/ci-cd.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)

**Sistem Operasional Wahana** untuk *Bootcamp 6.0 · PTFI MIS Internship Program* — kelompok **Rajawali**.
Satu aplikasi web yang menghubungkan inspeksi harian, laporan kerusakan, status operasional, notifikasi
ke petugas loket, dan rekomendasi wahana alternatif untuk 12 wahana Nusa Adventure Park.

> 🌐 **Demo:** https://rajawali.heyizza.my.id — data fiktif, kata sandi semua akun demo `nusa2026`.

---

## Daftar isi

1. [Latar masalah](#latar-masalah)
2. [Demo & akun](#demo--akun)
3. [Tangkapan layar](#tangkapan-layar)
4. [Fitur (FR-01 – FR-05)](#fitur-fr-01--fr-05)
5. [Aturan bisnis](#aturan-bisnis)
6. [Peran & hak akses](#peran--hak-akses)
7. [Alur kerja](#alur-kerja)
8. [Arsitektur](#arsitektur)
9. [Model data](#model-data)
10. [Struktur proyek](#struktur-proyek)
11. [Menjalankan secara lokal](#menjalankan-secara-lokal)
12. [Pengujian](#pengujian)
13. [CI/CD](#cicd)
14. [Deploy & operasional](#deploy--operasional)
15. [Rute aplikasi](#rute-aplikasi)
16. [Catatan](#catatan)

---

## Latar masalah

Operasional 12 wahana bergantung pada inspeksi harian, pelaporan kerusakan, dan pembaruan status. Selama ini
informasinya tidak terintegrasi, sehingga respons perbaikan, pemantauan, dan penyampaian status ke pengunjung
tidak konsisten. RAJAWALI dibuat untuk:

- meningkatkan **kepatuhan inspeksi** (selesai sebelum taman dibuka, pukul 08.30),
- **mempercepat penanganan kerusakan** dan mengurangi *downtime*,
- memastikan **petugas loket tahu lebih dulu** wahana yang ditutup, dan
- mendukung **keputusan operasional yang aman** dengan data riwayat.

## Demo & akun

URL: **https://rajawali.heyizza.my.id** · kata sandi semua akun: **`nusa2026`**.
Di halaman masuk, klik ID akun demo untuk mengisi ID dan kata sandi otomatis.

| ID | Peran | Coba ini |
|---|---|---|
| `OP01` | Operator wahana (Bianglala Senja) | Isi checklist W01 yang belum diinspeksi, buat laporan bila Tidak Layak |
| `TK01` | Teknisi | Ambil laporan dari antrean, tandai Selesai → wahana dibuka kembali |
| `MGR01` | Manajer operasional | Dashboard, papan status, pemantauan & grafik |
| `LKT01` | Petugas loket | Notifikasi realtime, cari wahana alternatif sesuai tinggi pengunjung |
| `BIA01` | BIA | Pemantauan & rekap mingguan |
| `ADM01` | Admin TI | Kelola akun & hak akses (semua menu terbuka) |

Data contoh berisi riwayat 30 hari dan skenario "hari ini":
**Bianglala Senja (W01)** dan **Cangkir Berputar (W07)** belum diinspeksi, **Pusaran Badai (W03)** gagal inspeksi
dan sedang diperbaiki, **Arung Jeram Lembah (W11)** ditutup sementara karena keluhan pengunjung.

## Tangkapan layar

| Masuk | Dashboard manajer |
|---|---|
| ![Halaman masuk](docs/screenshots/01-login.png) | ![Dashboard manajer](docs/screenshots/02-dashboard-manajer.png) |
| **Checklist inspeksi (FR-01)** | **Detail laporan kerusakan (FR-02)** |
| ![Checklist inspeksi](docs/screenshots/03-inspeksi-checklist.png) | ![Detail laporan](docs/screenshots/04-laporan-detail.png) |
| **Papan status wahana (FR-03)** | **Wahana alternatif (FR-05)** |
| ![Papan status](docs/screenshots/05-papan-status.png) | ![Rekomendasi](docs/screenshots/06-rekomendasi.png) |
| **Pemantauan** | **Tampilan ponsel** |
| ![Pemantauan](docs/screenshots/07-pemantauan.png) | <img src="docs/screenshots/08-mobile-login.png" width="49%" alt="Masuk di ponsel"> <img src="docs/screenshots/09-mobile-dashboard.png" width="49%" alt="Dashboard di ponsel"> |

## Fitur (FR-01 – FR-05)

| ID | Kebutuhan (FRD) | Jenis | Implementasi |
|---|---|---|---|
| **FR-01** | Operator mengisi checklist inspeksi 5 item, sistem menentukan Layak/Tidak Layak | Inti | `/inspeksi` — pilih wahana, nilai 5 item OK/Tidak, pratinjau hasil langsung, wajib isi temuan bila ada item gagal, tanda *terlambat* bila selesai ≥ 08.30, halaman hasil bergaya Layak/Tidak Layak |
| **FR-02** | Operator membuat laporan kerusakan, teknisi memperbarui Dilaporkan → Dalam Perbaikan → Selesai | Inti | `/laporan` — laporan dari inspeksi (temuan terisi otomatis) atau dari operasi/keluhan pengunjung, antrean teknisi berurut prioritas, konfirmasi sebelum ubah status, linimasa penanganan, durasi tutup dihitung otomatis |
| **FR-03** | Status seluruh wahana (Buka, Tutup Sementara, Dalam Perbaikan) | Inti | `/wahana` — papan 12 wahana dengan filter kategori; status **tidak pernah diubah manual**, selalu diturunkan dari inspeksi & laporan |
| **FR-04** | Notifikasi otomatis ke petugas loket saat wahana ditutup | Pembeda | `/notifikasi` + lonceng di header — dikirim saat penutupan, mulai perbaikan, dan dibuka kembali; muncul sebagai *toast* tanpa memuat ulang (dicek tiap 10 detik); status Terkirim/Gagal |
| **FR-05** | Rekomendasi wahana alternatif + syarat tinggi minimum | Pembeda | `/rekomendasi` — hanya wahana Buka, kategori sama didahulukan, disaring tinggi badan pengunjung, setiap rekomendasi dicatat |

Tambahan di luar FRD:

- **Pemantauan** (`/pemantauan`) untuk manajer & BIA: kepatuhan inspeksi 30 hari, total *downtime*, wahana
  paling sering rusak, grafik pengunjung harian vs wahana sempat tutup, rekap mingguan (ApexCharts).
- **Akun & hak akses** (`/admin/pengguna`) untuk Admin TI: tambah akun, ubah peran, tetapkan wahana operator,
  reset kata sandi, nonaktifkan akun (sesi akun nonaktif langsung berakhir).
- **`/healthz`** — status aplikasi + basis data + versi commit yang berjalan.

## Aturan bisnis

Seluruh aturan ditulis sebagai fungsi murni di [`Domain/Aturan.cs`](src/Rajawali.Web/Domain/Aturan.cs) dan diuji unit.

| Aturan | Rincian |
|---|---|
| **Hasil inspeksi** | **Layak** hanya bila kelima item OK (sabuk pengaman, sistem rem, kebersihan, rambu peringatan, uji tanpa penumpang). Satu item Tidak → **Tidak Layak**. |
| **ID inspeksi** | `INS-BBHH-IDWahana`, mis. `INS-1222-W01`. Inspeksi ulang di hari yang sama diberi akhiran `-2`, `-3`, … |
| **Tepat waktu** | Inspeksi tepat waktu bila selesai **sebelum 08.30** waktu setempat (`APP_TZ`, bawaan WIB). |
| **ID laporan** | `LK-YYMMDD-nnn` (nomor urut per hari), mis. `LK-261222-003`. |
| **Alur laporan** | Hanya maju satu langkah: Dilaporkan → Dalam Perbaikan → Selesai. Teknisi mengambil laporan untuk dirinya; laporan yang sudah diambil hanya bisa diselesaikan teknisi yang sama (atau admin). Menandai Selesai wajib mengisi tindakan perbaikan. |
| **Durasi tutup** | Jam dari laporan dibuat sampai Selesai, satu desimal. |
| **Status wahana** | Ada laporan *Dalam Perbaikan* → **Dalam Perbaikan**; ada laporan *Dilaporkan* → **Tutup Sementara**; inspeksi hari ini Tidak Layak yang belum dilaporkan → **Tutup Sementara**; selain itu → **Buka**. Dihitung ulang dalam transaksi yang sama setiap kali inspeksi/laporan berubah. |
| **Notifikasi loket** | Dikirim ke setiap petugas loket aktif hanya bila status wahana berubah: *Penutupan*, *Dalam Perbaikan*, atau *Dibuka Kembali*. Bila tidak ada loket aktif, dicatat sebagai **Gagal**. ID `NTF-000001`. |
| **Rekomendasi** | Kandidat = wahana **Buka** selain wahana asal, dengan tinggi minimum ≤ tinggi pengunjung (bila diisi). Urutan: kategori sama → syarat tinggi paling dekat dengan wahana asal → nama. |

## Peran & hak akses

| Halaman / aksi | Operator | Teknisi | Manajer | Loket | BIA | Admin TI |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Dashboard (sesuai peran) | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Lihat inspeksi | ✅ | | ✅ | | ✅ | ✅ |
| Isi checklist inspeksi | ✅ | | | | | ✅ |
| Lihat laporan kerusakan | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Buat laporan kerusakan | ✅ | | ✅ | ✅ | | ✅ |
| Ubah status laporan | | ✅ | | | | ✅ |
| Papan & detail status wahana | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Notifikasi (kotak masuk / log) | | | ✅ log | ✅ kotak masuk | | ✅ log |
| Wahana alternatif | | | ✅ | ✅ | | ✅ |
| Pemantauan | | | ✅ | | ✅ | ✅ |
| Akun & hak akses | | | | | | ✅ |

Halaman yang tidak diizinkan mengalihkan ke dashboard dengan pesan "tidak memiliki akses".

## Alur kerja

Sesuai diagram alur pada FRD:

```mermaid
flowchart LR
    A([Operator buka sistem<br/>& pilih wahana]) --> B[Isi checklist 5 item]
    B --> C{Semua OK?}
    C -- Layak --> D[Wahana berstatus<br/><b>Buka</b>]
    D --> E[Manajer memantau<br/>lewat dashboard]
    C -- Tidak Layak --> F[Wahana <b>Tutup Sementara</b><br/>+ notifikasi ke loket]
    F --> G[Operator membuat<br/>laporan kerusakan]
    G --> H[Teknisi mengambil laporan<br/>→ <b>Dalam Perbaikan</b>]
    H --> I[Teknisi menandai <b>Selesai</b><br/>+ tindakan perbaikan]
    I --> J[Wahana <b>Dibuka Kembali</b><br/>+ notifikasi ke loket]
    F -. pengunjung bertanya .-> K[Loket mencari<br/>wahana alternatif]
```

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Buka
    Buka --> TutupSementara: inspeksi Tidak Layak /<br/>laporan dibuat
    TutupSementara --> DalamPerbaikan: teknisi mengambil laporan
    DalamPerbaikan --> Buka: laporan Selesai<br/>(tak ada laporan lain)
    TutupSementara --> Buka: inspeksi ulang Layak<br/>(belum ada laporan)
    TutupSementara: Tutup Sementara
    DalamPerbaikan: Dalam Perbaikan
```

## Arsitektur

```mermaid
flowchart LR
    U[Pengguna<br/>desktop / ponsel] -->|HTTPS| CF[Cloudflare Tunnel]
    CF --> NG[nginx :8100]
    NG --> K[Kestrel 127.0.0.1:3960<br/>ASP.NET Core MVC]
    K -->|EF Core + Npgsql| PG[(PostgreSQL 16<br/>127.0.0.1:55434)]
    GH[GitHub Actions] -. deploy .-> R[Runner self-hosted<br/>di server]
    R -. publish + restart .-> K
```

| Lapisan | Teknologi |
|---|---|
| Web | ASP.NET Core MVC (.NET 10), Razor View, cookie authentication berbasis peran, antiforgery di semua form |
| Data | Entity Framework Core 10 + Npgsql, konvensi nama `snake_case`, skema SQL di `db/schema.sql` |
| Basis data | PostgreSQL 16, instance terpisah khusus aplikasi |
| Tampilan | Metronic 7 (Bootstrap 4, font Poppins), ApexCharts, toastr, SweetAlert2, animate.css — aset statis di `wwwroot/metronic`, tanpa build Node |
| Pengujian | xUnit (aturan bisnis) + smoke test end-to-end di CI |
| Infrastruktur | systemd, nginx, Cloudflare Tunnel, GitHub Actions |

## Model data

Nama kolom mengikuti bagian *Istilah dan data* pada FRD.

```mermaid
erDiagram
    WAHANA ||--o{ INSPEKSI : diperiksa
    WAHANA ||--o{ LAPORAN_KERUSAKAN : memiliki
    WAHANA ||--o{ NOTIFIKASI : tentang
    WAHANA |o--o{ PENGGUNA : "tanggungan operator"
    PENGGUNA ||--o{ INSPEKSI : mengisi
    PENGGUNA ||--o{ LAPORAN_KERUSAKAN : melapor
    PENGGUNA |o--o{ LAPORAN_KERUSAKAN : menangani
    PENGGUNA |o--o{ NOTIFIKASI : menerima
    INSPEKSI |o--o{ LAPORAN_KERUSAKAN : "sumber temuan"
    LAPORAN_KERUSAKAN ||--o{ LAPORAN_RIWAYAT : linimasa

    WAHANA {
        text id PK "W01–W12"
        text nama
        text kategori "Ekstrem | Keluarga | Anak | Air"
        int kapasitas_per_putaran
        int tinggi_minimal_cm "0 = tanpa syarat"
        text status_operasional "Buka | Tutup Sementara | Dalam Perbaikan"
    }
    INSPEKSI {
        text id PK "INS-BBHH-Wxx"
        date tanggal
        bool sabuk_pengaman
        bool sistem_rem
        bool kebersihan
        bool rambu_peringatan
        bool uji_tanpa_penumpang
        text hasil "Layak | Tidak Layak"
        timestamptz jam_selesai
        bool tepat_waktu
    }
    LAPORAN_KERUSAKAN {
        text id PK "LK-YYMMDD-nnn"
        text sumber "Inspeksi Harian | Laporan Operator | Keluhan Pengunjung"
        text tingkat "Ringan | Sedang | Berat"
        text status "Dilaporkan | Dalam Perbaikan | Selesai"
        numeric durasi_tutup_jam
    }
    NOTIFIKASI {
        text id PK "NTF-000001"
        text jenis "Penutupan | Dalam Perbaikan | Dibuka Kembali"
        text status_notifikasi "Terkirim | Gagal"
        bool dibaca
    }
    PENGGUNA {
        text id PK "OP01, TK01, MGR01, ..."
        text peran
        bool aktif
    }
```

Tabel pendukung: `laporan_riwayat` (linimasa status), `rekomendasi_log` (data *Rekomendasi Wahana Alternatif*),
dan `pengunjung_harian` (*Pengunjung_Harian*; *Wahana_Sempat_Tutup* dihitung saat dibaca).

<details>
<summary><b>12 wahana pada data contoh</b></summary>

| ID | Nama | Kategori | Kapasitas | Tinggi min. |
|---|---|---|---:|---:|
| W01 | Bianglala Senja | Keluarga | 48 | — |
| W02 | Elang Coaster | Ekstrem | 24 | 140 cm |
| W03 | Pusaran Badai | Ekstrem | 16 | 135 cm |
| W04 | Menara Jatuh Bebas | Ekstrem | 12 | 140 cm |
| W05 | Kereta Nusantara | Keluarga | 40 | — |
| W06 | Komidi Putar Pelangi | Anak | 30 | — |
| W07 | Cangkir Berputar | Keluarga | 24 | 100 cm |
| W08 | Kapal Ayun Samudra | Keluarga | 40 | 120 cm |
| W09 | Mini Coaster Kancil | Anak | 16 | 90 cm |
| W10 | Balon Udara Mini | Anak | 12 | 85 cm |
| W11 | Arung Jeram Lembah | Air | 32 | 110 cm |
| W12 | Seluncur Ombak | Air | 4 | 120 cm |

</details>

## Struktur proyek

```
.
├── .github/workflows/ci-cd.yml     pipeline CI/CD
├── db/schema.sql                   skema PostgreSQL (idempoten)
├── deploy/
│   ├── terbitkan.sh                skrip rilis + rollback otomatis
│   ├── rajawali-web.service        unit systemd aplikasi
│   ├── rajawali-postgres.service   unit systemd basis data
│   └── nginx-rajawali.conf         reverse proxy
├── docs/screenshots/               tangkapan layar README
├── src/Rajawali.Web/
│   ├── Controllers/                satu controller per fitur (Akun, Beranda, Inspeksi, Laporan, Wahana,
│   │                               Notifikasi, Rekomendasi, Pemantauan, Admin)
│   ├── Data/                       entitas + RajawaliDbContext
│   ├── Domain/Aturan.cs            aturan bisnis FR-01 – FR-05 (fungsi murni)
│   ├── Domain/Waktu.cs             zona waktu taman, format tanggal/jam
│   ├── Services/                   StatusWahanaService (status + notifikasi), DataRajawali (query),
│   │                               Seeder (data contoh deterministik), EnvFile
│   ├── ViewComponents/             menu samping per peran
│   ├── Views/                      Razor view per halaman & peran
│   ├── Helpers/Tema.cs             label status, ikon SVG, logo
│   └── wwwroot/                    aset Metronic, rajawali.css, rajawali.js
└── tests/Rajawali.Tests/           unit test aturan bisnis
```

## Menjalankan secara lokal

**Prasyarat:** .NET SDK 10 dan PostgreSQL 16.

```bash
# 1. Basis data
createuser -P rajawali              # isi kata sandi
createdb -O rajawali rajawali

# 2. Konfigurasi
cp .env.example .env                # sesuaikan DATABASE_URL

# 3. Skema + data contoh, lalu jalankan
dotnet run --project src/Rajawali.Web -- migrate seed
dotnet run --project src/Rajawali.Web            # alamat tampil di terminal
```

| Variabel `.env` | Contoh | Keterangan |
|---|---|---|
| `DATABASE_URL` | `postgres://rajawali:sandi@127.0.0.1:5432/rajawali` | Koneksi PostgreSQL (wajib) |
| `APP_TZ` | `Asia/Jakarta` | Zona waktu taman untuk "hari ini" dan batas 08.30 (`Asia/Makassar` = WITA, `Asia/Jayapura` = WIT) |
| `DEMO_PASSWORD` | `nusa2026` | Kata sandi semua akun saat seed |

Perintah pemeliharaan (dari akar repo):

| Perintah | Fungsi |
|---|---|
| `dotnet run --project src/Rajawali.Web -- migrate` | Terapkan `db/schema.sql` (aman dijalankan berulang) |
| `dotnet run --project src/Rajawali.Web -- seed` | **Hapus semua data** lalu isi data contoh 30 hari |

## Pengujian

```bash
dotnet test
```

- **Unit test** (`tests/Rajawali.Tests`, 18 kasus): hasil Layak/Tidak Layak untuk tiap item, format ID inspeksi,
  batas 08.30, alur status laporan, durasi tutup, turunan status wahana, jenis notifikasi, urutan & saringan
  rekomendasi.
- **Smoke test** di CI dengan PostgreSQL sungguhan: migrate, seed, aplikasi menyala, `/healthz`, lalu login
  sebagai manajer sampai dashboard tampil.

## CI/CD

Pipeline GitHub Actions di [`.github/workflows/ci-cd.yml`](.github/workflows/ci-cd.yml):

```mermaid
flowchart LR
    P[push / pull request<br/>ke main] --> CI
    subgraph CI [Build & test · ubuntu-latest]
        direction TB
        a[restore] --> b[build Release] --> c[unit test] --> d[publish] --> e[smoke test<br/>PostgreSQL 16]
    end
    CI -->|lulus & push ke main| CD
    subgraph CD [Deploy · runner self-hosted]
        direction TB
        f[publish] --> g[migrate] --> h[ganti versi] --> i[restart] --> j{"/healthz sehat<br/>≤ 30 detik?"}
        j -- sehat --> k[selesai]
        j -- gagal --> l[rollback ke<br/>versi sebelumnya]
    end
```

| Job | Kapan | Di mana | Isi |
|---|---|---|---|
| **Build & test** | setiap push & pull request ke `main` | runner GitHub (`ubuntu-latest`) | restore → build Release → unit test → publish → smoke test dengan PostgreSQL 16 |
| **Deploy** | push ke `main` setelah CI lulus, atau manual (*Run workflow*) | runner self-hosted di server (label `rajawali`) | `deploy/terbitkan.sh`: publish → migrate → ganti versi → restart `rajawali-web` → cek `/healthz`; **rollback otomatis** bila tidak sehat dalam 30 detik |

- Server tidak membuka SSH ke internet, jadi deploy dijalankan runner yang terpasang di server itu sendiri.
- Runner hanya boleh me-restart aplikasi lewat sudo tanpa kata sandi (`/etc/sudoers.d/rajawali-deploy`).
- Rahasia tetap di `.env` di server, **tidak** disimpan di GitHub.
- Deploy berjalan satu per satu (*concurrency group*), tidak pernah tumpang tindih.

**Alur kerja yang disarankan:** kerjakan di branch → buka pull request (CI berjalan) → merge ke `main`
(CI + deploy otomatis). Push langsung ke `main` = rilis ke produksi.

## Deploy & operasional

| Komponen | Lokasi |
|---|---|
| Aplikasi | service `rajawali-web` — Kestrel `127.0.0.1:3960`, folder `publish/` |
| Basis data | service `rajawali-postgres` — `127.0.0.1:55434`, data di `~/.local/share/rajawali` |
| Reverse proxy | nginx `:8100` (`deploy/nginx-rajawali.conf`) |
| Akses publik | Cloudflare Tunnel → `rajawali.heyizza.my.id` |
| Runner CI/CD | service `actions.runner.MohammadIzza-rajawali-nusa-adventure-park.kiki-rajawali` |

```bash
bash deploy/terbitkan.sh                         # rilis manual (dengan rollback otomatis)
curl https://rajawali.heyizza.my.id/healthz      # {"status":"ok","versi":"<commit>", ...}
journalctl -u rajawali-web -f                    # log aplikasi
dotnet publish/Rajawali.Web.dll seed             # kembalikan data demo ke kondisi awal (dari akar repo)
```

Versi sebelumnya selalu disimpan di `publish.prev/` dan dipulihkan otomatis bila rilis baru tidak sehat.

## Rute aplikasi

| Rute | Metode | Keterangan |
|---|---|---|
| `/login` | GET, POST | Halaman masuk |
| `/keluar` | POST | Keluar |
| `/dashboard` | GET | Beranda sesuai peran |
| `/inspeksi` | GET, POST | Daftar & form checklist (`?tanggal=`, `?wahana=`) |
| `/inspeksi/{id}` | GET | Hasil inspeksi |
| `/laporan` | GET | Daftar laporan (`?status=terbuka\|Dilaporkan\|Dalam Perbaikan\|Selesai\|saya\|semua`) |
| `/laporan/baru` | GET | Form laporan (`?wahana=`, `?inspeksi=`) |
| `/laporan` | POST | Kirim laporan |
| `/laporan/{id}` | GET | Detail + linimasa |
| `/laporan/{id}/status` | POST | Majukan status laporan |
| `/wahana`, `/wahana/{id}` | GET | Papan status (`?kategori=`) & detail wahana |
| `/notifikasi` | GET | Kotak masuk / log notifikasi |
| `/notifikasi/baca` | POST | Tandai dibaca (`id` atau `semua`) |
| `/api/notifikasi` | GET | JSON untuk pemantau realtime (`?sejak=`) |
| `/rekomendasi` | GET, POST | Wahana alternatif (`?asal=`, `?tinggi=`) |
| `/pemantauan` | GET | Pemantauan operasional |
| `/admin/pengguna` | GET, POST | Daftar & tambah akun |
| `/admin/pengguna/{id}` | POST | Ubah peran, wahana, status, kata sandi |
| `/healthz` | GET | Kesehatan aplikasi + basis data + versi (tanpa login) |

## Catatan

- **Data fiktif.** Seluruh wahana, petugas, dan kejadian adalah data contoh untuk keperluan bootcamp.
- **Zona waktu.** Server berjalan dalam UTC; "hari ini", batas 08.30, dan semua tampilan jam memakai `APP_TZ`.
- **Tema tampilan.** Metronic 7 adalah tema komersial KeenThemes — pastikan lisensinya mencakup proyek ini
  sebelum repositori dibuat publik.
- **Keamanan.** Kata sandi disimpan sebagai hash BCrypt, semua form dilindungi antiforgery token, cookie sesi
  `HttpOnly`, dan akun yang dinonaktifkan langsung kehilangan sesinya.

---

**Kelompok Rajawali** · Bootcamp 6.0 PTFI MIS Internship Program · FRD v1 disusun oleh BSA Nova Kurnia Putri.
