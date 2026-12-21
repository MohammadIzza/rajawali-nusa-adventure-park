using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>FR-03: papan status seluruh wahana, dan detail satu wahana.</summary>
public class WahanaController(RajawaliDbContext db, DataRajawali data) : DasarController(db)
{
    [HttpGet("/wahana")]
    public async Task<IActionResult> Index(string? kategori)
    {
        var papan = await data.PapanAsync();
        ViewBag.Kategori = kategori;
        ViewBag.Kepala = new KepalaHalaman("Status wahana",
            "Diperbarui otomatis dari inspeksi harian dan laporan kerusakan — tidak ada yang mengubahnya dengan tangan.",
        [
            new("Buka", papan.Count(p => p.W.StatusOperasional == StatusWahana.Buka).ToString(), "siap dinaiki", "hijau"),
            new("Tutup sementara", papan.Count(p => p.W.StatusOperasional == StatusWahana.TutupSementara).ToString(), "menunggu teknisi", "kuning"),
            new("Dalam perbaikan", papan.Count(p => p.W.StatusOperasional == StatusWahana.DalamPerbaikan).ToString(), "sedang ditangani", "oranye"),
        ]);
        return View(kategori is null ? papan : papan.Where(p => p.W.Kategori == kategori).ToList());
    }

    [HttpGet("/wahana/{id}")]
    public async Task<IActionResult> Detail(string id)
    {
        var papan = await data.PapanAsync();
        var p = papan.FirstOrDefault(x => x.W.Id == id);
        if (p is null) return NotFound();
        return View(new WahanaDetailVm
        {
            P = p,
            Inspeksi = await data.InspeksiLengkap().Where(i => i.WahanaId == id).OrderByDescending(i => i.JamSelesai).Take(10).ToListAsync(),
            Laporan = await data.LaporanLengkap().Where(l => l.WahanaId == id).OrderByDescending(l => l.DibuatAt).Take(10).ToListAsync(),
            Alternatif = p.W.StatusOperasional == StatusWahana.Buka ? [] : Aturan.RekomendasiAlternatif(p.W, papan.Select(x => x.W), null).Take(4).ToList(),
            BolehLapor = Peran(Data.Peran.Operator, Data.Peran.Manajer, Data.Peran.Loket),
        });
    }
}
