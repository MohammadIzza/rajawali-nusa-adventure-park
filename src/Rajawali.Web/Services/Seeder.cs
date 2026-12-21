using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;

namespace Rajawali.Web.Services;

/// <summary>
/// Data contoh Nusa Adventure Park: 12 wahana, 21 pengguna, riwayat 30 hari inspeksi &amp; kerusakan,
/// pengunjung harian, dan kondisi "hari ini" yang siap didemokan:
///  - W01 Bianglala Senja dan W07 Cangkir Berputar belum diinspeksi (masuk sebagai OP01 / OP07)
///  - W03 Pusaran Badai gagal inspeksi pagi ini → laporan Dalam Perbaikan (TK02)
///  - W11 Arung Jeram Lembah ditutup karena keluhan pengunjung → laporan Dilaporkan
/// Deterministik (PRNG berbenih) supaya setiap seed ulang menghasilkan cerita yang sama.
/// MENGHAPUS seluruh data yang ada.
/// </summary>
public class Seeder(RajawaliDbContext db, string sandiDemo)
{
    ulong benih = 20261215;
    double Acak() { benih = (benih * 1664525 + 1013904223) % 4294967296; return benih / 4294967296.0; }
    int Antara(int a, int b) => a + (int)Math.Floor(Acak() * (b - a + 1));
    T Pilih<T>(IReadOnlyList<T> xs) => xs[(int)Math.Floor(Acak() * xs.Count)];

    static readonly (string Id, string Nama, string Kat, int Kap, int Tinggi, string Desk)[] DataWahana =
    [
        ("W01", "Bianglala Senja", "Keluarga", 48, 0, "Kincir raksasa 42 meter dengan 12 kabin tertutup; puncaknya menghadap matahari terbenam."),
        ("W02", "Elang Coaster", "Ekstrem", 24, 140, "Roller coaster baja dengan tiga putaran vertikal dan kecepatan puncak 92 km/jam."),
        ("W03", "Pusaran Badai", "Ekstrem", 16, 135, "Lengan ayun berputar 360° yang mengangkat penumpang setinggi 18 meter."),
        ("W04", "Menara Jatuh Bebas", "Ekstrem", 12, 140, "Kursi naik ke puncak menara 55 meter lalu dijatuhkan bebas."),
        ("W05", "Kereta Nusantara", "Keluarga", 40, 0, "Kereta keliling taman melewati miniatur rumah adat Nusantara."),
        ("W06", "Komidi Putar Pelangi", "Anak", 30, 0, "Komidi putar dua tingkat dengan kuda dan kereta kencana."),
        ("W07", "Cangkir Berputar", "Keluarga", 24, 100, "Cangkir teh raksasa yang berputar di atas piring berputar."),
        ("W08", "Kapal Ayun Samudra", "Keluarga", 40, 120, "Kapal bajak laut yang berayun hingga sudut 70°."),
        ("W09", "Mini Coaster Kancil", "Anak", 16, 90, "Coaster pertama untuk anak dengan lintasan landai berkelok."),
        ("W10", "Balon Udara Mini", "Anak", 12, 85, "Keranjang balon udara yang naik-turun perlahan sambil berputar."),
        ("W11", "Arung Jeram Lembah", "Air", 32, 110, "Perahu karet bundar menyusuri sungai buatan berjeram sepanjang 400 meter."),
        ("W12", "Seluncur Ombak", "Air", 4, 120, "Seluncuran air setinggi 20 meter dengan kolam ombak di ujungnya."),
    ];

    static readonly string[] Operator = ["Andi Saputra", "Rina Wulandari", "Yosef Kogoya", "Dewi Lestari", "Bagus Pratama", "Siti Rahma",
        "Markus Wenda", "Putri Anggraini", "Fajar Nugroho", "Maria Yikwa", "Hendra Gunawan", "Lina Marlina"];
    static readonly string[] Teknisi = ["Agus Salim", "Benny Tabuni", "Rudi Hartono", "Yulius Magai"];
    static readonly string[] IdTeknisi = ["TK01", "TK02", "TK03", "TK04"];

    static readonly Dictionary<string, string[]> Temuan = new()
    {
        ["sabuk_pengaman"] = ["Pengunci sabuk kursi 4 tidak mengunci sempurna.", "Sabuk kursi baris 2 mulai sobek di jahitan."],
        ["sistem_rem"] = ["Sistem rem tidak berfungsi optimal, jarak henti lebih panjang dari standar.", "Tekanan hidrolik rem cadangan turun di bawah batas."],
        ["kebersihan"] = ["Ditemukan serpihan logam di area rel dekat stasiun.", "Genangan oli di lantai platform naik."],
        ["rambu_peringatan"] = ["Rambu tinggi minimum di pintu antre lepas.", "Papan larangan pudar dan tidak terbaca."],
        ["uji_tanpa_penumpang"] = ["Bunyi gesekan tidak normal saat putaran uji.", "Putaran uji berhenti mendadak di tengah lintasan."],
    };
    static readonly (string Sumber, string Temuan)[] TemuanOperasi =
    [
        ("Laporan Operator", "Getaran berlebih pada roda pemandu saat beroperasi siang hari."),
        ("Laporan Operator", "Panel kontrol menampilkan peringatan sensor pintu."),
        ("Keluhan Pengunjung", "Pengunjung melaporkan pintu kabin sulit ditutup."),
        ("Keluhan Pengunjung", "Pengunjung melaporkan percikan air masuk ke panel listrik antrean."),
        ("Laporan Operator", "Motor penggerak cepat panas, operasi dihentikan sementara."),
    ];
    static readonly Dictionary<string, double> PeluangGagal = new() { ["W02"] = 0.11, ["W11"] = 0.10, ["W03"] = 0.07, ["W08"] = 0.06 };

    int noNotif;
    readonly Dictionary<DateOnly, int> noLaporan = [];
    DateTime sekarang;
    DateOnly hariIni;

    public async Task<string> JalankanAsync()
    {
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE rekomendasi_log, notifikasi, laporan_riwayat, laporan_kerusakan, inspeksi, pengguna, wahana, pengunjung_harian RESTART IDENTITY CASCADE");

        sekarang = DateTime.UtcNow;
        hariIni = DateOnly.FromDateTime(Waktu.Setempat(sekarang));

        foreach (var w in DataWahana)
            db.Wahana.Add(new Wahana { Id = w.Id, Nama = w.Nama, Kategori = w.Kat, KapasitasPerPutaran = w.Kap, TinggiMinimalCm = w.Tinggi, Deskripsi = w.Desk, StatusSejak = sekarang.AddDays(-31) });

        var hash = BCrypt.Net.BCrypt.HashPassword(sandiDemo, 10);
        void User(string id, string nama, string peran, string? wahana = null) =>
            db.Pengguna.Add(new Pengguna { Id = id, Nama = nama, Peran = peran, PasswordHash = hash, WahanaId = wahana, DibuatAt = sekarang });
        for (var i = 0; i < 12; i++) User($"OP{i + 1:00}", Operator[i], Peran.Operator, DataWahana[i].Id);
        for (var i = 0; i < 4; i++) User(IdTeknisi[i], Teknisi[i], Peran.Teknisi);
        User("MGR01", "Nova Kurnia Putri", Peran.Manajer);
        User("LKT01", "Sarah Mansawan", Peran.Loket);
        User("LKT02", "Dimas Aditya", Peran.Loket);
        User("BIA01", "Teguh Santoso", Peran.Bia);
        User("ADM01", "Admin TI Nusa", Peran.Admin);
        await db.SaveChangesAsync();

        // ── Riwayat 30 hari ──
        for (var h = 30; h >= 1; h--)
        {
            var tgl = hariIni.AddDays(-h);
            var akhirPekan = tgl.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            db.PengunjungHarian.Add(new PengunjungHarian { Tanggal = tgl, JumlahPengunjung = akhirPekan ? Antara(5200, 7400) : Antara(2400, 4300) });

            for (var i = 0; i < 12; i++)
            {
                var (wid, nama, _, _, _, _) = DataWahana[i];
                var op = $"OP{i + 1:00}";
                var jam = Acak() < 0.1 ? 8 : 7;
                var menit = jam == 8 ? Antara(30, 52) : Antara(32, 59);
                var selesai = Waktu.KeUtc(tgl, jam, menit);
                var gagal = Acak() < PeluangGagal.GetValueOrDefault(wid, 0.03);
                var item = Aturan.Checklist.ToDictionary(c => c.Kunci, _ => true);
                Aturan.ItemChecklist? itemGagal = null;
                if (gagal) { itemGagal = Pilih(Aturan.Checklist); item[itemGagal.Kunci] = false; }
                var insId = Aturan.IdInspeksi(tgl, wid);
                db.Inspeksi.Add(BuatInspeksi(insId, wid, op, tgl, item, gagal ? $"{itemGagal!.Label} tidak lolos." : "", selesai, new TimeOnly(jam, menit)));

                if (gagal)
                {
                    var dibuat = selesai.AddMinutes(Antara(3, 12));
                    var tingkat = Pilih(["Ringan", "Sedang", "Sedang", "Berat"]);
                    var mulai = dibuat.AddMinutes(Antara(10, 45));
                    var lama = tingkat == "Ringan" ? Antara(40, 150) : tingkat == "Sedang" ? Antara(120, 420) : Antara(480, 1500);
                    Laporan(tgl, wid, nama, insId, op, "Inspeksi Harian", tingkat, Pilih(Temuan[itemGagal!.Kunci]), dibuat,
                        Pilih(IdTeknisi), mulai, mulai.AddMinutes(lama), "Komponen diperbaiki/diganti dan diuji ulang tiga putaran.");
                }
            }
            if (Acak() < 0.35)
            {
                var i = Acak() < 0.5 ? Pilih([1, 10, 7]) : Antara(0, 11);
                var (wid, nama, _, _, _, _) = DataWahana[i];
                var (sumber, temuan) = Pilih(TemuanOperasi);
                var dibuat = Waktu.KeUtc(tgl, Antara(10, 17), Antara(0, 59));
                var mulai = dibuat.AddMinutes(Antara(10, 40));
                var tingkat = Pilih(["Ringan", "Sedang", "Berat"]);
                Laporan(tgl, wid, nama, null, $"OP{i + 1:00}", sumber, tingkat, temuan, dibuat, Pilih(IdTeknisi), mulai,
                    mulai.AddMinutes(tingkat == "Berat" ? Antara(300, 1200) : Antara(45, 240)), "Penyebab ditemukan dan diperbaiki; uji tanpa penumpang lolos.");
            }
        }

        // ── Hari ini ──
        db.PengunjungHarian.Add(new PengunjungHarian { Tanggal = hariIni, JumlahPengunjung = Antara(2800, 3600) });
        DateTime Batas(DateTime d) => d < sekarang.AddMinutes(-5) ? d : sekarang.AddMinutes(-5);
        for (var i = 0; i < 12; i++)
        {
            var (wid, nama, _, _, _, _) = DataWahana[i];
            if (wid is "W01" or "W07") continue; // dibiarkan untuk demo operator
            var op = $"OP{i + 1:00}";
            var (jam, menit) = wid == "W12" ? (8, 41) : (7, Antara(35, 59)); // W12 terlambat
            var selesai = Batas(Waktu.KeUtc(hariIni, jam, menit));
            var gagal = wid == "W03";
            var item = Aturan.Checklist.ToDictionary(c => c.Kunci, _ => true);
            if (gagal) item["sistem_rem"] = false;
            var insId = Aturan.IdInspeksi(hariIni, wid);
            db.Inspeksi.Add(BuatInspeksi(insId, wid, op, hariIni, item, gagal ? "Sistem rem tidak lolos." : "", selesai, new TimeOnly(jam, menit)));
            if (gagal)
            {
                var dibuat = Batas(selesai.AddMinutes(6));
                Laporan(hariIni, wid, nama, insId, op, "Inspeksi Harian", "Berat",
                    "Sistem rem tidak berfungsi optimal, jarak henti lebih panjang dari standar.", dibuat, "TK02", Batas(dibuat.AddMinutes(20)), null, null);
                var w = db.Wahana.Local.Single(x => x.Id == wid);
                w.StatusOperasional = StatusWahana.DalamPerbaikan; w.StatusSejak = dibuat;
            }
        }
        {
            var dibuat = sekarang.AddMinutes(-50);
            Laporan(hariIni, "W11", "Arung Jeram Lembah", null, "OP11", "Keluhan Pengunjung", "Sedang",
                "Pengunjung melaporkan salah satu perahu bocor dan air masuk ke dalam perahu.", dibuat, null, null, null, null);
            var w = db.Wahana.Local.Single(x => x.Id == "W11");
            w.StatusOperasional = StatusWahana.TutupSementara; w.StatusSejak = dibuat;
        }
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlAsync($"SELECT setval('notifikasi_seq', {(long)Math.Max(noNotif, 1)})");

        var ni = await db.Inspeksi.CountAsync();
        var nl = await db.LaporanKerusakan.CountAsync();
        var nn = await db.Notifikasi.CountAsync();
        return $"Seed selesai untuk {hariIni:yyyy-MM-dd} ({Waktu.Zona.Id}): {ni} inspeksi, {nl} laporan, {nn} notifikasi · kata sandi demo: {sandiDemo}";
    }

    static Inspeksi BuatInspeksi(string id, string wid, string op, DateOnly tgl, Dictionary<string, bool> item, string catatan, DateTime selesai, TimeOnly jamSetempat) => new()
    {
        Id = id, WahanaId = wid, OperatorId = op, Tanggal = tgl,
        SabukPengaman = item["sabuk_pengaman"], SistemRem = item["sistem_rem"], Kebersihan = item["kebersihan"],
        RambuPeringatan = item["rambu_peringatan"], UjiTanpaPenumpang = item["uji_tanpa_penumpang"],
        Hasil = Aturan.HitungHasil(item), Catatan = catatan, JamSelesai = selesai, TepatWaktu = Aturan.TepatWaktu(jamSetempat),
    };

    void Notif(string wahana, string jenis, string nama, DateTime waktu, bool dibaca)
    {
        foreach (var lkt in new[] { "LKT01", "LKT02" })
        {
            noNotif++;
            db.Notifikasi.Add(new Notifikasi
            {
                Id = $"NTF-{noNotif:000000}", WahanaId = wahana, PenerimaId = lkt, Jenis = jenis,
                Pesan = Aturan.PesanNotifikasi(jenis, nama), WaktuNotifikasi = waktu, StatusNotifikasi = "Terkirim", Dibaca = dibaca,
            });
        }
    }

    void Laporan(DateOnly tgl, string wahana, string nama, string? inspeksi, string pelapor, string sumber, string tingkat, string temuan,
        DateTime dibuat, string? teknisi, DateTime? mulai, DateTime? selesai, string? catatan)
    {
        noLaporan[tgl] = noLaporan.GetValueOrDefault(tgl) + 1;
        var id = $"LK-{tgl:yyMMdd}-{noLaporan[tgl]:000}";
        var status = selesai is not null ? StatusLaporan.Selesai : mulai is not null ? StatusLaporan.DalamPerbaikan : StatusLaporan.Dilaporkan;
        var l = new LaporanKerusakan
        {
            Id = id, WahanaId = wahana, InspeksiId = inspeksi, PelaporId = pelapor, Sumber = sumber, Tingkat = tingkat, Temuan = temuan,
            Status = status, TeknisiId = mulai is not null ? teknisi : null, CatatanPerbaikan = catatan ?? "", DibuatAt = dibuat,
            MulaiPerbaikanAt = mulai, SelesaiAt = selesai, DurasiTutupJam = selesai is null ? null : Aturan.DurasiTutupJam(dibuat, selesai.Value),
        };
        l.Riwayat.Add(new LaporanRiwayat { Status = StatusLaporan.Dilaporkan, OlehId = pelapor, Catatan = temuan, At = dibuat });
        Notif(wahana, "Penutupan", nama, dibuat.AddSeconds(1), tgl != hariIni);
        if (mulai is not null) l.Riwayat.Add(new LaporanRiwayat { Status = StatusLaporan.DalamPerbaikan, OlehId = teknisi!, Catatan = "Teknisi menuju lokasi.", At = mulai.Value });
        if (selesai is not null)
        {
            l.Riwayat.Add(new LaporanRiwayat { Status = StatusLaporan.Selesai, OlehId = teknisi!, Catatan = catatan ?? "", At = selesai.Value });
            Notif(wahana, "Dibuka Kembali", nama, selesai.Value, true);
        }
        db.LaporanKerusakan.Add(l);
    }
}
