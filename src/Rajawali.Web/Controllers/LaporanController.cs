using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>FR-02: laporan kerusakan, Dilaporkan → Dalam Perbaikan → Selesai.</summary>
public class LaporanController(RajawaliDbContext db, DataRajawali data, StatusWahanaService status) : DasarController(db)
{
    static readonly string[] Sumber = ["Inspeksi Harian", "Laporan Operator", "Keluhan Pengunjung"];
    static readonly string[] Tingkat = ["Ringan", "Sedang", "Berat"];

    [HttpGet("/laporan")]
    [Authorize(Roles = Akses.LihatLaporan)]
    public async Task<IActionResult> Index(string status = "terbuka")
    {
        var u = await SayaAsync();
        var q = data.LaporanLengkap();
        q = status switch
        {
            "terbuka" => q.Where(l => l.Status != StatusLaporan.Selesai),
            "saya" => u.Peran == Data.Peran.Teknisi ? q.Where(l => l.TeknisiId == u.Id) : q.Where(l => l.PelaporId == u.Id),
            StatusLaporan.Dilaporkan or StatusLaporan.DalamPerbaikan or StatusLaporan.Selesai => q.Where(l => l.Status == status),
            _ => q,
        };
        var list = await DataRajawali.UrutPrioritas(q).Take(200).ToListAsync();
        var semua = await Db.LaporanKerusakan.AsNoTracking().GroupBy(l => l.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        int N(string s) => semua.FirstOrDefault(x => x.Key == s)?.N ?? 0;
        var batas30 = DateTime.UtcNow.AddDays(-30);
        var rata = await Db.LaporanKerusakan.Where(l => l.SelesaiAt > batas30).AverageAsync(l => (decimal?)l.DurasiTutupJam);

        return View(new LaporanDaftarVm
        {
            Filter = status, Data = list, BolehBuat = Peran(Data.Peran.Operator, Data.Peran.Manajer, Data.Peran.Loket),
            Teknisi = u.Peran == Data.Peran.Teknisi,
            Kepala = new(u.Peran == Data.Peran.Teknisi ? "Antrean perbaikan" : "Laporan kerusakan",
                "Setiap laporan menutup wahana sementara. Teknisi memperbarui status sampai Selesai, lalu wahana dibuka kembali.",
            [
                new("Dilaporkan", N(StatusLaporan.Dilaporkan).ToString(), "menunggu teknisi", "kuning"),
                new("Dalam perbaikan", N(StatusLaporan.DalamPerbaikan).ToString(), "sedang ditangani", "oranye"),
                new("Rata-rata tutup", Waktu.Durasi(rata is null ? null : Math.Round(rata.Value, 1)), "30 hari terakhir", "biru"),
            ]),
        });
    }

    [HttpGet("/laporan/baru")]
    [Authorize(Roles = Akses.Pelapor)]
    public async Task<IActionResult> Baru(string? wahana, string? inspeksi)
    {
        var u = await SayaAsync();
        var insp = inspeksi is null ? null : await data.InspeksiLengkap().FirstOrDefaultAsync(i => i.Id == inspeksi);
        var vm = new LaporanFormVm
        {
            Wahana = await Db.Wahana.AsNoTracking().OrderBy(w => w.Id).ToListAsync(),
            WahanaId = insp?.WahanaId ?? wahana ?? u.WahanaId,
            InspeksiId = insp?.Id,
            Inspeksi = insp,
            Sumber = insp is not null ? "Inspeksi Harian" : u.Peran == Data.Peran.Loket ? "Keluhan Pengunjung" : "Laporan Operator",
        };
        if (insp is not null)
        {
            var gagal = Aturan.ItemGagal(Aturan.ItemDari(insp)).ToList();
            vm.Temuan = $"{string.Join(", ", gagal)} tidak lolos inspeksi.{(insp.Catatan.Length > 0 ? " " + insp.Catatan : "")}";
        }
        return View(vm);
    }

    [HttpPost("/laporan")]
    [Authorize(Roles = Akses.Pelapor)]
    public async Task<IActionResult> Buat(LaporanFormInput f)
    {
        var u = await SayaAsync();
        string? galat = null;
        var temuan = (f.Temuan ?? "").Trim();
        var wahana = f.WahanaId is null ? null : await Db.Wahana.FindAsync(f.WahanaId);
        if (wahana is null) galat = "Pilih wahana.";
        else if (!Sumber.Contains(f.Sumber)) galat = "Pilih sumber laporan.";
        else if (!Tingkat.Contains(f.Tingkat)) galat = "Pilih tingkat kerusakan.";
        else if (temuan.Length < 8) galat = "Jelaskan temuan minimal 8 karakter.";
        else if (temuan.Length > 1000) temuan = temuan[..1000];

        if (galat is not null)
            return View("Baru", new LaporanFormVm
            {
                Wahana = await Db.Wahana.AsNoTracking().OrderBy(w => w.Id).ToListAsync(),
                WahanaId = f.WahanaId, InspeksiId = f.InspeksiId, Sumber = f.Sumber ?? "", Tingkat = f.Tingkat, Temuan = temuan, Galat = galat,
                Inspeksi = f.InspeksiId is null ? null : await data.InspeksiLengkap().FirstOrDefaultAsync(i => i.Id == f.InspeksiId),
            });

        var kini = DateTime.UtcNow;
        var tanggal = DateOnly.FromDateTime(Waktu.Setempat(kini));
        await using var trx = await Db.Database.BeginTransactionAsync();
        // Satu penomor per hari: kunci tabel singkat supaya dua laporan bersamaan tidak bernomor sama.
        await Db.Database.ExecuteSqlRawAsync("LOCK TABLE laporan_kerusakan IN SHARE ROW EXCLUSIVE MODE");
        var awalan = $"LK-{tanggal:yyMMdd}-";
        var n = await Db.LaporanKerusakan.CountAsync(l => l.Id.StartsWith(awalan)) + 1;
        var id = $"{awalan}{n:000}";
        var inspeksiId = f.InspeksiId is null ? null
            : await Db.Inspeksi.Where(i => i.Id == f.InspeksiId && i.WahanaId == f.WahanaId).Select(i => i.Id).FirstOrDefaultAsync();
        var l = new LaporanKerusakan
        {
            Id = id, WahanaId = f.WahanaId!, InspeksiId = inspeksiId, PelaporId = u.Id, Sumber = f.Sumber!, Tingkat = f.Tingkat!,
            Temuan = temuan, Status = StatusLaporan.Dilaporkan, DibuatAt = kini,
        };
        l.Riwayat.Add(new LaporanRiwayat { Status = StatusLaporan.Dilaporkan, OlehId = u.Id, Catatan = temuan, At = kini });
        Db.LaporanKerusakan.Add(l);
        await Db.SaveChangesAsync();
        var s = await status.TerapkanAsync(f.WahanaId!, kini);
        await trx.CommitAsync();
        Toast(s.Berubah ? $"Laporan {id} terkirim. {wahana!.Nama} kini {s.Ke}; petugas loket sudah diberi tahu." : $"Laporan {id} terkirim ke teknisi.");
        return Redirect($"/laporan/{id}");
    }

    [HttpGet("/laporan/{id}")]
    [Authorize(Roles = Akses.LihatLaporan)]
    public async Task<IActionResult> Detail(string id) => await TampilDetail(id, null);

    async Task<IActionResult> TampilDetail(string id, string? galat)
    {
        var l = await data.LaporanLengkap().Include(x => x.Riwayat.OrderBy(r => r.At)).ThenInclude(r => r.Oleh).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        return View("Detail", new LaporanDetailVm
        {
            L = l, U = await SayaAsync(), Galat = galat,
            Teknisi = await Db.Pengguna.AsNoTracking().Where(p => p.Peran == Data.Peran.Teknisi && p.Aktif).OrderBy(p => p.Id).ToListAsync(),
        });
    }

    [HttpPost("/laporan/{id}/status")]
    [Authorize(Roles = Akses.Teknisi)]
    public async Task<IActionResult> PerbaruiStatus(string id, string ke, string? catatan, string? teknisiId)
    {
        var u = await SayaAsync();
        catatan = (catatan ?? "").Trim();
        if (catatan.Length > 1000) catatan = catatan[..1000];
        var kini = DateTime.UtcNow;

        await using var trx = await Db.Database.BeginTransactionAsync();
        var l = await Db.LaporanKerusakan.FromSqlInterpolated($"SELECT * FROM laporan_kerusakan WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync();
        if (l is null) return NotFound();
        if (!Aturan.BolehPindah(l.Status, ke)) return await TampilDetail(id, $"Status {l.Status} tidak bisa langsung menjadi {ke}.");

        if (ke == StatusLaporan.DalamPerbaikan)
        {
            // Teknisi mengambil laporan untuk dirinya; admin boleh menugaskan teknisi tertentu.
            var teknisi = u.Peran == Data.Peran.Teknisi ? u.Id : teknisiId;
            if (teknisi is null || !await Db.Pengguna.AnyAsync(p => p.Id == teknisi && p.Peran == Data.Peran.Teknisi && p.Aktif))
                return await TampilDetail(id, "Pilih teknisi yang menangani.");
            l.TeknisiId = teknisi;
            l.MulaiPerbaikanAt = kini;
        }
        else
        {
            if (u.Peran == Data.Peran.Teknisi && l.TeknisiId is not null && l.TeknisiId != u.Id)
                return await TampilDetail(id, "Laporan ini ditangani teknisi lain.");
            if (catatan.Length == 0) return await TampilDetail(id, "Tuliskan tindakan perbaikan sebelum menandai Selesai.");
            l.SelesaiAt = kini;

            var waktuMulaiTutup = l.DibuatAt;
            if (l.InspeksiId is not null)
            {
                var jamInspeksi = await Db.Inspeksi
                    .Where(i => i.Id == l.InspeksiId && i.WahanaId == l.WahanaId && i.Hasil == "Tidak Layak")
                    .Select(i => (DateTime?)i.JamSelesai)
                    .FirstOrDefaultAsync();

                waktuMulaiTutup = jamInspeksi ?? l.DibuatAt;
            }

            l.DurasiTutupJam = Aturan.DurasiTutupJam(waktuMulaiTutup, kini);
            l.CatatanPerbaikan = catatan;
        }
        l.Status = ke;
        Db.LaporanRiwayat.Add(new LaporanRiwayat
        {
            LaporanId = id, Status = ke, OlehId = u.Id, At = kini,
            Catatan = catatan.Length > 0 ? catatan : ke == StatusLaporan.DalamPerbaikan ? "Teknisi mulai menangani." : "",
        });
        await Db.SaveChangesAsync();
        var s = await status.TerapkanAsync(l.WahanaId, kini);
        await trx.CommitAsync();
        Toast(s.Berubah ? $"Status diperbarui. Wahana kini {s.Ke} — loket sudah diberi tahu." : "Status laporan diperbarui.");
        return Redirect($"/laporan/{id}");
    }
}

public class LaporanFormInput
{
    public string? WahanaId { get; set; }
    public string? InspeksiId { get; set; }
    public string? Sumber { get; set; }
    public string? Tingkat { get; set; }
    public string? Temuan { get; set; }
}
