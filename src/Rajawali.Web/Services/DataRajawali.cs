using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;

namespace Rajawali.Web.Services;

/// <summary>Query baca bersama yang dipakai beberapa controller.</summary>
public class DataRajawali(RajawaliDbContext db)
{
    public async Task<List<WahanaPapan>> PapanAsync()
    {
        var hariIni = Waktu.HariIni;
        var batas30 = DateTime.UtcNow.AddDays(-30);
        var wahana = await db.Wahana.AsNoTracking().OrderBy(w => w.Id).ToListAsync();
        var insp = await db.Inspeksi.AsNoTracking().Where(i => i.Tanggal == hariIni)
            .GroupBy(i => i.WahanaId)
            .Select(g => g.OrderByDescending(i => i.JamSelesai).Select(i => new { i.WahanaId, i.Hasil, i.JamSelesai }).First())
            .ToListAsync();
        var terbuka = await db.LaporanKerusakan.Where(l => l.Status != StatusLaporan.Selesai)
            .GroupBy(l => l.WahanaId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        var bulan = await db.LaporanKerusakan.Where(l => l.DibuatAt > batas30)
            .GroupBy(l => l.WahanaId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        return wahana.Select(w =>
        {
            var i = insp.FirstOrDefault(x => x.WahanaId == w.Id);
            return new WahanaPapan
            {
                W = w,
                InspeksiHariIni = i?.Hasil,
                InspeksiJam = i?.JamSelesai,
                LaporanTerbuka = terbuka.FirstOrDefault(x => x.Key == w.Id)?.N ?? 0,
                Kerusakan30H = bulan.FirstOrDefault(x => x.Key == w.Id)?.N ?? 0,
            };
        }).ToList();
    }

    public IQueryable<LaporanKerusakan> LaporanLengkap() =>
        db.LaporanKerusakan.AsNoTracking().Include(l => l.Wahana).Include(l => l.Pelapor).Include(l => l.Teknisi);

    public static IOrderedQueryable<LaporanKerusakan> UrutPrioritas(IQueryable<LaporanKerusakan> q) =>
        q.OrderBy(l => l.Status == StatusLaporan.Dilaporkan ? 0 : l.Status == StatusLaporan.DalamPerbaikan ? 1 : 2)
         .ThenBy(l => l.Tingkat == "Berat" ? 0 : l.Tingkat == "Sedang" ? 1 : 2)
         .ThenByDescending(l => l.DibuatAt);

    public IQueryable<Inspeksi> InspeksiLengkap() =>
        db.Inspeksi.AsNoTracking().Include(i => i.Wahana).Include(i => i.Operator);

    public Task<int> BelumDibacaAsync(string penggunaId) =>
        db.Notifikasi.CountAsync(n => n.PenerimaId == penggunaId && !n.Dibaca);

    /// <summary>Notifikasi untuk seorang penerima, atau — bila null — satu baris per kejadian (tampilan manajer).</summary>
    public async Task<List<Notifikasi>> NotifikasiAsync(string? penerimaId, int batas = 60)
    {
        var q = db.Notifikasi.AsNoTracking().Include(n => n.Wahana).Include(n => n.Penerima).AsQueryable();
        if (penerimaId is not null) q = q.Where(n => n.PenerimaId == penerimaId);
        else
        {
            var wakil = db.Notifikasi.GroupBy(n => new { n.WahanaId, n.Jenis, n.WaktuNotifikasi }).Select(g => g.Min(n => n.Id));
            q = q.Where(n => wakil.Contains(n.Id));
        }
        return await q.OrderByDescending(n => n.WaktuNotifikasi).ThenByDescending(n => n.Id).Take(batas).ToListAsync();
    }

    public async Task<List<HariPengunjung>> PengunjungHarianAsync(int hari)
    {
        var dari = Waktu.HariIni.AddDays(-hari + 1);
        var data = await db.PengunjungHarian.AsNoTracking().Where(p => p.Tanggal >= dari).OrderBy(p => p.Tanggal).ToListAsync();
        var (awal, _) = Waktu.RentangHari(dari);
        var lap = await db.LaporanKerusakan.AsNoTracking().Where(l => l.DibuatAt >= awal).Select(l => new { l.WahanaId, l.DibuatAt }).ToListAsync();
        // Wahana_Sempat_Tutup: jumlah wahana berbeda yang punya laporan kerusakan pada tanggal itu.
        return data.Select(p => new HariPengunjung(p.Tanggal, p.JumlahPengunjung,
            lap.Where(l => DateOnly.FromDateTime(Waktu.Setempat(l.DibuatAt)) == p.Tanggal).Select(l => l.WahanaId).Distinct().Count())).ToList();
    }

    public async Task<List<KerusakanWahana>> KerusakanPerWahanaAsync()
    {
        var batas = DateTime.UtcNow.AddDays(-30);
        var w = await db.Wahana.AsNoTracking().ToListAsync();
        var l = await db.LaporanKerusakan.AsNoTracking().Where(x => x.DibuatAt > batas).ToListAsync();
        return w.Select(x => new KerusakanWahana(x.Id, x.Nama, x.Kategori,
                l.Count(y => y.WahanaId == x.Id), l.Count(y => y.WahanaId == x.Id && y.Tingkat == "Berat"),
                l.Where(y => y.WahanaId == x.Id).Sum(y => y.DurasiTutupJam ?? 0)))
            .OrderByDescending(x => x.Jumlah).ThenByDescending(x => x.TotalJam).ThenBy(x => x.Id).ToList();
    }

    /// <summary>Rekap empat minggu terakhir (Senin–Minggu) untuk BIA.</summary>
    public async Task<List<RekapMinggu>> RekapMingguanAsync()
    {
        var hariIni = Waktu.HariIni;
        var senin = hariIni.AddDays(-(((int)hariIni.DayOfWeek + 6) % 7));
        var awal = senin.AddDays(-21);
        var (awalUtc, _) = Waktu.RentangHari(awal);
        var lap = await db.LaporanKerusakan.AsNoTracking().Where(l => l.DibuatAt >= awalUtc).ToListAsync();
        var insp = await db.Inspeksi.AsNoTracking().Where(i => i.Tanggal >= awal).Select(i => new { i.Tanggal, i.TepatWaktu }).ToListAsync();
        var hasil = new List<RekapMinggu>();
        for (var m = senin; m >= awal; m = m.AddDays(-7))
        {
            var akhir = m.AddDays(6);
            var l = lap.Where(x => { var t = DateOnly.FromDateTime(Waktu.Setempat(x.DibuatAt)); return t >= m && t <= akhir; }).ToList();
            var i = insp.Where(x => x.Tanggal >= m && x.Tanggal <= akhir).ToList();
            var dur = l.Where(x => x.DurasiTutupJam is not null).Select(x => x.DurasiTutupJam!.Value).ToList();
            hasil.Add(new RekapMinggu(m, l.Count, l.Count(x => x.Status == StatusLaporan.Selesai),
                dur.Count > 0 ? Math.Round(dur.Average(), 1) : null, i.Count,
                i.Count > 0 ? (int)Math.Round(100.0 * i.Count(x => x.TepatWaktu) / i.Count) : null));
        }
        return hasil;
    }
}
