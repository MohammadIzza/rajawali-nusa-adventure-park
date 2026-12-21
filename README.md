# RAJAWALI · Nusa Adventure Park

Sistem operasional wahana untuk **Bootcamp 6.0 · PTFI MIS Internship Program** (kelompok Rajawali).
Menggantikan pencatatan manual inspeksi harian, laporan kerusakan, dan status 12 wahana Nusa Adventure Park
dengan satu aplikasi web yang saling terhubung.

## Kebutuhan fungsional (FRD)

| ID | Kebutuhan | Di aplikasi |
|---|---|---|
| FR-01 | Checklist inspeksi 5 item → Layak / Tidak Layak | `/inspeksi` — pratinjau hasil langsung, batas 08.30, ID `INS-BBHH-Wxx` |
| FR-02 | Laporan kerusakan, Dilaporkan → Dalam Perbaikan → Selesai | `/laporan` — antrean teknisi, linimasa, durasi tutup otomatis |
| FR-03 | Status seluruh wahana (Buka, Tutup Sementara, Dalam Perbaikan) | `/wahana` — diturunkan otomatis dari inspeksi & laporan |
| FR-04 | Notifikasi otomatis ke petugas loket saat wahana ditutup | `/notifikasi` — toast realtime (polling 10 detik), status Terkirim/Gagal |
| FR-05 | Rekomendasi wahana alternatif + syarat tinggi | `/rekomendasi` — kategori sama didahulukan, saring tinggi pengunjung |

Peran: **Operator**, **Teknisi**, **Manajer operasional**, **Petugas loket**, **BIA**, **Admin TI** — masing-masing
dengan beranda dan hak akses sendiri. Manajer & BIA mendapat halaman `/pemantauan` (kepatuhan inspeksi,
downtime, wahana yang sering rusak, pengunjung harian vs wahana sempat tutup, rekap mingguan).

## Teknologi

- **ASP.NET Core MVC** (.NET 10) — Controller, Razor View, cookie authentication per peran
- **Entity Framework Core** + **Npgsql** ke **PostgreSQL 16** (skema: `db/schema.sql`)
- **xUnit** untuk aturan bisnis (`tests/Rajawali.Tests`)
- Tampilan: tema **Metronic 7** yang sama dengan aplikasi PPM SIPP (Bootstrap 4, Poppins, ApexCharts, toastr, SweetAlert2) — aset statis di `wwwroot/metronic`, tanpa build Node

```
src/Rajawali.Web/
  Controllers/      satu controller per fitur (Inspeksi, Laporan, Wahana, Notifikasi, Rekomendasi, …)
  Domain/Aturan.cs  aturan bisnis murni FR-01…FR-05 (diuji unit)
  Services/         status wahana + notifikasi, query, seeder data contoh
  Views/            Razor view per peran
  wwwroot/          aset Metronic, rajawali.css, rajawali.js
db/schema.sql       skema PostgreSQL
deploy/             systemd, nginx, skrip rilis
```

## Menjalankan lokal

```bash
cp .env.example .env            # isi DATABASE_URL
dotnet run --project src/Rajawali.Web -- migrate seed   # buat tabel + data contoh
dotnet run --project src/Rajawali.Web                   # http://localhost:5xxx
dotnet test                                             # unit test aturan bisnis
```

Akun demo (kata sandi `nusa2026`): `OP01` operator · `TK01` teknisi · `MGR01` manajer · `LKT01` loket · `BIA01` BIA · `ADM01` admin.

Data contoh berisi 30 hari riwayat dan skenario hari ini: Bianglala Senja (W01) dan Cangkir Berputar (W07)
belum diinspeksi, Pusaran Badai (W03) sedang diperbaiki, Arung Jeram Lembah (W11) ditutup karena keluhan pengunjung.

## Deploy

```bash
bash deploy/terbitkan.sh        # test → publish → migrate → restart rajawali-web
```

Layanan: `rajawali-postgres` (port 55434) dan `rajawali-web` (Kestrel 127.0.0.1:3960) di balik nginx :8100 dan Cloudflare Tunnel.
