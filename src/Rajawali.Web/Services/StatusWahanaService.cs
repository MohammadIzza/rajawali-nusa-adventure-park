using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;

namespace Rajawali.Web.Services;

/// <summary>
/// Menghitung ulang status operasional satu wahana dari laporan terbuka dan inspeksi terakhir hari
/// ini, lalu — bila berubah — mengirim notifikasi ke setiap petugas loket aktif (FR-04).
/// Dipanggil di dalam transaksi yang sama dengan perubahan inspeksi/laporan, sehingga papan status
/// (FR-03) tidak pernah bisa berbeda dari data yang mendasarinya.
/// </summary>
public class StatusWahanaService(RajawaliDbContext db)
{
    public record Hasil(string Dari, string Ke, bool Berubah);

    public async Task<Hasil> TerapkanAsync(string wahanaId, DateTime sekarangUtc)
    {
        // Kunci baris wahana: dua perubahan bersamaan pada wahana yang sama diproses berurutan.
        var w = await db.Wahana.FromSqlInterpolated($"SELECT * FROM wahana WHERE id = {wahanaId} FOR UPDATE").SingleAsync();

        var terbuka = await db.LaporanKerusakan.Where(l => l.WahanaId == wahanaId && l.Status != StatusLaporan.Selesai)
            .Select(l => l.Status).ToListAsync();

        // Inspeksi Tidak Layak menutup wahana sampai ada laporan kerusakan yang menanganinya. Setelah
        // laporan dibuat, laporanlah yang menentukan status — sehingga setelah perbaikan Selesai
        // wahana bisa dibuka kembali tanpa tertahan inspeksi pagi yang sudah ditangani.
        var hariIni = DateOnly.FromDateTime(Waktu.Setempat(sekarangUtc));
        var insp = await db.Inspeksi.Where(i => i.WahanaId == wahanaId && i.Tanggal == hariIni)
            .OrderByDescending(i => i.JamSelesai).FirstOrDefaultAsync();
        var belumDitangani = insp is { Hasil: "Tidak Layak" } &&
            !await db.LaporanKerusakan.AnyAsync(l => l.WahanaId == wahanaId && l.DibuatAt >= insp.JamSelesai);

        var baru = Aturan.TurunkanStatusWahana(terbuka, belumDitangani);
        var lama = w.StatusOperasional;
        if (baru == lama) return new(lama, baru, false);

        w.StatusOperasional = baru;
        w.StatusSejak = sekarangUtc;
        var jenis = Aturan.JenisNotifikasi(lama, baru);
        if (jenis is not null) await KirimNotifikasiLoketAsync(w, jenis, sekarangUtc);
        await db.SaveChangesAsync();
        return new(lama, baru, true);
    }

    public async Task KirimNotifikasiLoketAsync(Wahana w, string jenis, DateTime waktuUtc)
    {
        var penerima = await db.Pengguna.Where(p => p.Peran == Peran.Loket && p.Aktif).OrderBy(p => p.Id)
            .Select(p => p.Id).ToListAsync();
        var pesan = Aturan.PesanNotifikasi(jenis, w.Nama);

        // Tidak ada petugas loket aktif: tetap dicatat sebagai Gagal supaya manajer tahu ada
        // penutupan yang tidak tersampaikan.
        var tujuan = penerima.Count > 0 ? penerima.Cast<string?>().ToList() : [null];
        foreach (var id in tujuan)
        {
            var no = await db.Database.SqlQuery<long>($"SELECT nextval('notifikasi_seq') AS \"Value\"").SingleAsync();
            db.Notifikasi.Add(new Notifikasi
            {
                Id = $"NTF-{no:000000}",
                WahanaId = w.Id,
                PenerimaId = id,
                Jenis = jenis,
                Pesan = pesan,
                WaktuNotifikasi = waktuUtc,
                StatusNotifikasi = id is null ? "Gagal" : "Terkirim",
            });
        }
    }
}
