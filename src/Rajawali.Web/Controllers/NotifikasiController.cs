using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>FR-04: notifikasi otomatis ke petugas loket saat wahana ditutup / dibuka kembali.</summary>
[Authorize(Roles = Akses.Loket)]
public class NotifikasiController(RajawaliDbContext db, DataRajawali data) : DasarController(db)
{
    [HttpGet("/notifikasi")]
    public async Task<IActionResult> Index()
    {
        var u = await SayaAsync();
        var penerima = u.Peran == Data.Peran.Loket;
        var list = await data.NotifikasiAsync(penerima ? u.Id : null, 80);
        var awal = Waktu.RentangHari(Waktu.HariIni).Awal;
        var hariIni = list.Where(n => n.WaktuNotifikasi >= awal).ToList();
        var gagal = await Db.Notifikasi.CountAsync(n => n.StatusNotifikasi == "Gagal");
        return View(new NotifikasiVm
        {
            Data = list, Penerima = penerima,
            Kepala = new("Notifikasi", penerima
                    ? "Dikirim otomatis setiap kali wahana ditutup sementara, masuk perbaikan, atau dibuka kembali."
                    : "Riwayat notifikasi yang dikirim sistem ke petugas loket (satu baris per kejadian).",
            [
                penerima
                    ? new("Belum dibaca", (await data.BelumDibacaAsync(u.Id)).ToString(), "notifikasi baru", "kuning")
                    : new("Penerima aktif", (await Db.Pengguna.CountAsync(p => p.Peran == Data.Peran.Loket && p.Aktif)).ToString(), "petugas loket", "kuning"),
                new("Hari ini", hariIni.Count.ToString(), $"{hariIni.Count(n => n.Jenis == "Penutupan")} penutupan", "biru"),
                new("Gagal terkirim", gagal.ToString(), gagal == 0 ? "semua tersampaikan" : "tidak ada loket aktif", gagal == 0 ? "hijau" : "merah"),
            ]),
        });
    }

    [HttpPost("/notifikasi/baca")]
    public async Task<IActionResult> TandaiDibaca(string id)
    {
        var u = await SayaAsync();
        var q = Db.Notifikasi.Where(n => n.PenerimaId == u.Id && !n.Dibaca);
        if (id != "semua") q = q.Where(n => n.Id == id);
        var n = await q.ExecuteUpdateAsync(s => s.SetProperty(x => x.Dibaca, true));
        if (id == "semua") Toast($"{n} notifikasi ditandai dibaca.");
        return Redirect("/notifikasi");
    }

    /// <summary>
    /// Dipanggil pemantau di peramban setiap 10 detik. Mengembalikan waktu notifikasi terbaru dan
    /// pesan-pesan sejak waktu yang dikirim — yang baru tampil sebagai toast tanpa memuat ulang halaman.
    /// </summary>
    [HttpGet("/api/notifikasi")]
    public async Task<IActionResult> Api(DateTime? sejak)
    {
        var u = await SayaAsync();
        var q = Db.Notifikasi.AsNoTracking().AsQueryable();
        if (u.Peran == Data.Peran.Loket) q = q.Where(n => n.PenerimaId == u.Id);
        else
        {
            var wakil = Db.Notifikasi.GroupBy(n => new { n.WahanaId, n.Jenis, n.WaktuNotifikasi }).Select(g => g.Min(n => n.Id));
            q = q.Where(n => wakil.Contains(n.Id));
        }
        var terbaru = await q.MaxAsync(n => (DateTime?)n.WaktuNotifikasi);
        var baru = sejak is null ? [] : await q.Where(n => n.WaktuNotifikasi > sejak.Value.ToUniversalTime())
            .OrderByDescending(n => n.WaktuNotifikasi).Take(5).Select(n => new { n.Pesan, n.Jenis }).ToListAsync<object>();
        var belum = u.Peran == Data.Peran.Loket ? await data.BelumDibacaAsync(u.Id) : 0;
        var daftar = (await q.Include(n => n.Wahana).OrderByDescending(n => n.WaktuNotifikasi).ThenByDescending(n => n.Id).Take(6).ToListAsync())
            .Select(n => new { wahanaId = n.WahanaId, wahana = n.Wahana.Nama, n.Jenis, n.Pesan, relatif = Waktu.Relatif(n.WaktuNotifikasi), dibaca = n.Dibaca });
        return Json(new { terbaru = terbaru is null ? null : DateTime.SpecifyKind(terbaru.Value, DateTimeKind.Utc).ToString("O"), baru, belum, daftar });
    }
}
