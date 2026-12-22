using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

/// <summary>FR-01: checklist inspeksi harian 5 item → Layak / Tidak Layak.</summary>
public class InspeksiController(RajawaliDbContext db, DataRajawali data, StatusWahanaService status) : DasarController(db)
{
    [HttpGet("/inspeksi")]
    [Authorize(Roles = Akses.LihatInspeksi)]
    public async Task<IActionResult> Index(string? tanggal, string? wahana)
    {
        var u = await SayaAsync();
        var tgl = DateOnly.TryParse(tanggal, out var t) ? t : Waktu.HariIni;
        var isi = await data.InspeksiLengkap().Where(i => i.Tanggal == tgl).OrderByDescending(i => i.JamSelesai).ToListAsync();
        var papan = await data.PapanAsync();
        var belum = tgl == Waktu.HariIni ? papan.Where(p => p.InspeksiHariIni is null).ToList() : [];
        var bolehIsi = Peran(Data.Peran.Operator) && tgl == Waktu.HariIni;
        var tepat = isi.Where(i => i.TepatWaktu).Select(i => i.WahanaId).Distinct().Count();

        return View(new InspeksiDaftarVm
        {
            Tanggal = tgl, Data = isi, BelumDiinspeksi = belum, BolehIsi = bolehIsi,
            Form = bolehIsi ? new InspeksiFormVm { Papan = papan, WahanaId = wahana ?? u.WahanaId } : null,
            Kepala = new("Inspeksi harian", $"{Waktu.HariPanjang(tgl)}. Lima item wajib OK agar wahana Layak beroperasi.",
            [
                new("Sudah diinspeksi", $"{isi.Select(i => i.WahanaId).Distinct().Count()}/12", tgl == Waktu.HariIni ? $"{belum.Count} wahana belum" : "wahana", "biru"),
                new("Tepat waktu", tepat.ToString(), $"selesai sebelum 08.30 {Waktu.Singkatan}", "hijau"),
                new("Tidak layak", isi.Count(i => i.Hasil == "Tidak Layak").ToString(), "perlu laporan kerusakan", "merah"),
            ]),
        });
    }

    [HttpPost("/inspeksi")]
    [Authorize(Roles = Akses.Operator)]
    public async Task<IActionResult> Simpan(string wahanaId, string? catatan)
    {
        var u = await SayaAsync();
        var item = new Dictionary<string, bool>();
        var nilai = new Dictionary<string, string>();
        string? galat = null;
        foreach (var c in Aturan.Checklist)
        {
            var v = Request.Form[c.Kunci].ToString();
            nilai[c.Kunci] = v;
            if (v is not ("ok" or "tidak")) galat ??= $"Pilih OK atau Tidak untuk \"{c.Label}\".";
            item[c.Kunci] = v == "ok";
        }
        catatan = (catatan ?? "").Trim();
        if (catatan.Length > 500) catatan = catatan[..500];
        var wahana = await Db.Wahana.FindAsync(wahanaId);
        if (wahana is null) galat = "Pilih wahana yang diinspeksi.";
        var hasil = Aturan.HitungHasil(item);
        if (galat is null && hasil == "Tidak Layak" && catatan.Length == 0)
            galat = $"Tuliskan temuan untuk item yang tidak lolos ({string.Join(", ", Aturan.ItemGagal(item))}).";

        if (galat is not null)
        {
            var papan = await data.PapanAsync();
            var isi = await data.InspeksiLengkap().Where(i => i.Tanggal == Waktu.HariIni).OrderByDescending(i => i.JamSelesai).ToListAsync();
            return View("Index", new InspeksiDaftarVm
            {
                Tanggal = Waktu.HariIni, Data = isi, BolehIsi = true, BelumDiinspeksi = papan.Where(p => p.InspeksiHariIni is null).ToList(),
                Form = new InspeksiFormVm { Papan = papan, WahanaId = wahanaId, Nilai = nilai, Catatan = catatan, Galat = galat },
                Kepala = new("Inspeksi harian", Waktu.HariPanjang(Waktu.HariIni), []),
            });
        }

        var kini = DateTime.UtcNow;
        var setempat = Waktu.Setempat(kini);
        var tanggal = DateOnly.FromDateTime(setempat);
        await using var trx = await Db.Database.BeginTransactionAsync();
        // Kunci wahana dulu supaya dua inspeksi bersamaan tidak mendapat nomor urut yang sama.
        await Db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM wahana WHERE id = {wahanaId} FOR UPDATE");
        var ke = await Db.Inspeksi.CountAsync(i => i.WahanaId == wahanaId && i.Tanggal == tanggal) + 1;
        var id = Aturan.IdInspeksi(tanggal, wahanaId, ke);
        Db.Inspeksi.Add(new Inspeksi
        {
            Id = id, WahanaId = wahanaId, OperatorId = u.Id, Tanggal = tanggal,
            SabukPengaman = item["sabuk_pengaman"], SistemRem = item["sistem_rem"], Kebersihan = item["kebersihan"],
            RambuPeringatan = item["rambu_peringatan"], UjiTanpaPenumpang = item["uji_tanpa_penumpang"],
            Hasil = hasil, Catatan = catatan, JamSelesai = kini, TepatWaktu = Aturan.TepatWaktu(TimeOnly.FromDateTime(setempat)),
        });
        await Db.SaveChangesAsync();
        await status.TerapkanAsync(wahanaId, kini);
        await trx.CommitAsync();

        if (hasil == "Tidak Layak")
            return Redirect($"/laporan/baru?inspeksi={id}");

        return Redirect($"/inspeksi/{id}?baru=1");
    }

    [HttpGet("/inspeksi/{id}")]
    [Authorize(Roles = Akses.LihatInspeksi)]
    public async Task<IActionResult> Detail(string id, bool baru = false)
    {
        var i = await data.InspeksiLengkap().FirstOrDefaultAsync(x => x.Id == id);
        if (i is null) return NotFound();
        ViewBag.Laporan = await Db.LaporanKerusakan.AsNoTracking().Where(l => l.InspeksiId == id).OrderBy(l => l.DibuatAt).FirstOrDefaultAsync();
        ViewBag.Baru = baru;
        ViewBag.BolehLapor = Peran(Data.Peran.Operator, Data.Peran.Manajer);
        return View(i);
    }
}
