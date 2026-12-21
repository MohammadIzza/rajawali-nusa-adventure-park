using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>Manajer & BIA: kepatuhan inspeksi, downtime, wahana yang sering rusak, rekap mingguan.</summary>
[Authorize(Roles = Akses.Pemantau)]
public class PemantauanController(RajawaliDbContext db, DataRajawali data) : DasarController(db)
{
    [HttpGet("/pemantauan")]
    public async Task<IActionResult> Index()
    {
        var papan = await data.PapanAsync();
        var kerusakan = await data.KerusakanPerWahanaAsync();
        var harian = await data.PengunjungHarianAsync(14);
        var mingguan = await data.RekapMingguanAsync();
        var insp = await data.InspeksiLengkap().Where(i => i.Tanggal == Waktu.HariIni).ToListAsync();
        var dari = Waktu.HariIni.AddDays(-29);
        var insp30 = await Db.Inspeksi.Where(i => i.Tanggal >= dari).Select(i => i.TepatWaktu).ToListAsync();
        var tepat30 = insp30.Count == 0 ? 0 : (int)Math.Round(100.0 * insp30.Count(x => x) / insp30.Count);
        var totalJam = kerusakan.Sum(k => k.TotalJam);

        return View(new PemantauanVm
        {
            Papan = papan, Kerusakan = kerusakan, Harian = harian, Mingguan = mingguan, InspeksiHariIni = insp,
            Kepala = new("Pemantauan operasional", "Ringkasan 30 hari terakhir untuk keputusan operasional yang aman.",
            [
                new("Kepatuhan inspeksi", $"{tepat30}%", "selesai sebelum 08.30 (30 hari)", "biru"),
                new("Total downtime", Waktu.Durasi(totalJam), $"{kerusakan.Sum(k => k.Jumlah)} laporan kerusakan", "oranye"),
                new("Paling sering rusak", kerusakan.FirstOrDefault()?.Nama ?? "—", $"{kerusakan.FirstOrDefault()?.Jumlah ?? 0} kali dalam 30 hari", "ungu"),
            ]),
        });
    }
}
