using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>FR-05: rekomendasi wahana alternatif untuk wahana yang Tutup Sementara / Dalam Perbaikan.</summary>
[Authorize(Roles = Akses.Loket)]
public class RekomendasiController(RajawaliDbContext db, DataRajawali data) : DasarController(db)
{
    [HttpGet("/rekomendasi")]
    public async Task<IActionResult> Index(string? asal, int? tinggi)
    {
        var papan = await data.PapanAsync();
        var tutup = papan.Where(p => p.W.StatusOperasional != StatusWahana.Buka);
        var a = asal is null ? tutup.FirstOrDefault()?.W : tutup.FirstOrDefault(p => p.W.Id == asal)?.W;
        if(asal is not null && a is null) return Redirect("/rekomendasi");

        tinggi = tinggi is null ? null : Math.Clamp(tinggi.Value, 50, 250);
        return View(new RekomendasiVm
        {
            Papan = papan, Asal = a, Tinggi = tinggi,
            Hasil = a is null ? [] : Aturan.RekomendasiAlternatif(a, papan.Select(p => p.W), tinggi),
        });
    }

    /// <summary>Mencatat data "Rekomendasi Wahana Alternatif" (FRD §5): satu baris per alternatif yang diberikan.</summary>
    [HttpPost("/rekomendasi")]
    public async Task<IActionResult> Cari(string asal, int? tinggi)
    {
        var u = await SayaAsync();
        var papan = await data.PapanAsync();
        var a = papan.FirstOrDefault(p => p.W.Id == asal && p.W.StatusOperasional != StatusWahana.Buka)?.W;
        if (a is null) return Redirect("/rekomendasi");
        tinggi = tinggi is null ? null : Math.Clamp(tinggi.Value, 50, 250);
        var hasil = Aturan.RekomendasiAlternatif(a, papan.Select(p => p.W), tinggi).Take(5);
        var kini = DateTime.UtcNow;
        foreach (var h in hasil)
            Db.RekomendasiLog.Add(new RekomendasiLog { IdWahanaAsal = a.Id, IdWahanaAlternatif = h.Wahana.Id, TinggiPengunjungCm = tinggi, DimintaOleh = u.Id, At = kini });
        await Db.SaveChangesAsync();
        return Redirect($"/rekomendasi?asal={a.Id}{(tinggi is null ? "" : $"&tinggi={tinggi}")}#hasil");
    }
}
