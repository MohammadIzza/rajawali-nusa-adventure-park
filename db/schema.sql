-- RAJAWALI · Nusa Adventure Park — skema basis data.
-- Nama kolom mengikuti bagian 5 FRD (Istilah dan data), ditulis snake_case.

CREATE TABLE IF NOT EXISTS wahana (
  id                     TEXT PRIMARY KEY,                       -- W01–W12
  nama                   TEXT NOT NULL,
  kategori               TEXT NOT NULL CHECK (kategori IN ('Ekstrem','Keluarga','Anak','Air')),
  kapasitas_per_putaran  INT  NOT NULL CHECK (kapasitas_per_putaran > 0),
  tinggi_minimal_cm      INT  NOT NULL DEFAULT 0 CHECK (tinggi_minimal_cm >= 0),  -- 0 = tanpa syarat
  status_operasional     TEXT NOT NULL DEFAULT 'Buka'
                         CHECK (status_operasional IN ('Buka','Tutup Sementara','Dalam Perbaikan')),
  status_sejak           TIMESTAMPTZ NOT NULL DEFAULT now(),
  deskripsi              TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS pengguna (
  id             TEXT PRIMARY KEY,                               -- OP01, TK01, MGR01, LKT01, BIA01, ADM01
  nama           TEXT NOT NULL,
  peran          TEXT NOT NULL CHECK (peran IN ('operator','teknisi','manajer','loket','bia','admin')),
  password_hash  TEXT NOT NULL,
  aktif          BOOLEAN NOT NULL DEFAULT true,
  wahana_id      TEXT REFERENCES wahana(id),                     -- wahana tanggungan operator
  dibuat_at      TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS inspeksi (
  id                   TEXT PRIMARY KEY,                         -- INS-BBHH-Wxx (+ -2, -3 bila diulang)
  wahana_id            TEXT NOT NULL REFERENCES wahana(id),
  operator_id          TEXT NOT NULL REFERENCES pengguna(id),
  tanggal              DATE NOT NULL,
  sabuk_pengaman       BOOLEAN NOT NULL,
  sistem_rem           BOOLEAN NOT NULL,
  kebersihan           BOOLEAN NOT NULL,
  rambu_peringatan     BOOLEAN NOT NULL,
  uji_tanpa_penumpang  BOOLEAN NOT NULL,
  hasil                TEXT NOT NULL CHECK (hasil IN ('Layak','Tidak Layak')),
  catatan              TEXT NOT NULL DEFAULT '',
  jam_selesai          TIMESTAMPTZ NOT NULL,
  tepat_waktu          BOOLEAN NOT NULL                          -- selesai sebelum 08.30
);
CREATE INDEX IF NOT EXISTS inspeksi_tanggal_idx ON inspeksi (tanggal, wahana_id);

CREATE TABLE IF NOT EXISTS laporan_kerusakan (
  id                  TEXT PRIMARY KEY,                          -- LK-YYMMDD-nnn
  wahana_id           TEXT NOT NULL REFERENCES wahana(id),
  inspeksi_id         TEXT REFERENCES inspeksi(id),
  pelapor_id          TEXT NOT NULL REFERENCES pengguna(id),
  sumber              TEXT NOT NULL CHECK (sumber IN ('Inspeksi Harian','Laporan Operator','Keluhan Pengunjung')),
  tingkat             TEXT NOT NULL CHECK (tingkat IN ('Ringan','Sedang','Berat')),
  temuan              TEXT NOT NULL,
  status              TEXT NOT NULL DEFAULT 'Dilaporkan'
                      CHECK (status IN ('Dilaporkan','Dalam Perbaikan','Selesai')),
  teknisi_id          TEXT REFERENCES pengguna(id),
  catatan_perbaikan   TEXT NOT NULL DEFAULT '',
  dibuat_at           TIMESTAMPTZ NOT NULL DEFAULT now(),
  mulai_perbaikan_at  TIMESTAMPTZ,
  selesai_at          TIMESTAMPTZ,
  durasi_tutup_jam    NUMERIC(6,1)                               -- kosong bila belum selesai
);
CREATE INDEX IF NOT EXISTS laporan_status_idx ON laporan_kerusakan (status, wahana_id);
CREATE INDEX IF NOT EXISTS laporan_dibuat_idx ON laporan_kerusakan (dibuat_at);

CREATE TABLE IF NOT EXISTS laporan_riwayat (
  id          BIGSERIAL PRIMARY KEY,
  laporan_id  TEXT NOT NULL REFERENCES laporan_kerusakan(id) ON DELETE CASCADE,
  status      TEXT NOT NULL,
  oleh_id     TEXT NOT NULL REFERENCES pengguna(id),
  catatan     TEXT NOT NULL DEFAULT '',
  at          TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS notifikasi (
  id                   TEXT PRIMARY KEY,                         -- NTF-000001
  wahana_id            TEXT NOT NULL REFERENCES wahana(id),
  penerima_id          TEXT REFERENCES pengguna(id),             -- petugas loket
  jenis                TEXT NOT NULL CHECK (jenis IN ('Penutupan','Dalam Perbaikan','Dibuka Kembali')),
  pesan                TEXT NOT NULL,
  waktu_notifikasi     TIMESTAMPTZ NOT NULL DEFAULT now(),
  status_notifikasi    TEXT NOT NULL CHECK (status_notifikasi IN ('Terkirim','Gagal')),
  dibaca               BOOLEAN NOT NULL DEFAULT false
);
CREATE INDEX IF NOT EXISTS notifikasi_penerima_idx ON notifikasi (penerima_id, dibaca, waktu_notifikasi DESC);
CREATE SEQUENCE IF NOT EXISTS notifikasi_seq;

CREATE TABLE IF NOT EXISTS rekomendasi_log (
  id                     BIGSERIAL PRIMARY KEY,
  id_wahana_asal         TEXT NOT NULL REFERENCES wahana(id),
  id_wahana_alternatif   TEXT NOT NULL REFERENCES wahana(id),
  tinggi_pengunjung_cm   INT,
  diminta_oleh           TEXT REFERENCES pengguna(id),
  at                     TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS pengunjung_harian (
  tanggal             DATE PRIMARY KEY,
  jumlah_pengunjung   INT NOT NULL CHECK (jumlah_pengunjung >= 0)
);

-- Wahana_Sempat_Tutup tidak disimpan: dihitung saat dibaca (Services/DataRajawali.cs, PengunjungHarianAsync)
-- sebagai jumlah wahana berbeda yang punya laporan kerusakan pada tanggal itu, menurut zona APP_TZ.
