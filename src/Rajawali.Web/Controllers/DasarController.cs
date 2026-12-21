using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;

namespace Rajawali.Web.Controllers;

/// <summary>Dasar semua controller ruang kerja: wajib masuk, dan menyediakan pengguna saat ini.</summary>
[Authorize]
public abstract class DasarController(RajawaliDbContext db) : Controller
{
    protected RajawaliDbContext Db => db;
    Pengguna? saya;

    protected async Task<Pengguna> SayaAsync() =>
        saya ??= await db.Pengguna.AsNoTracking().SingleAsync(p => p.Id == User.Identity!.Name);

    /// <summary>Toast tema (komponen Notifikasi) yang muncul setelah pengalihan.</summary>
    protected void Toast(string pesan, string jenis = "berhasil")
    {
        TempData["toast"] = pesan;
        TempData["toast_jenis"] = jenis;
    }

    protected bool Peran(params string[] peran) => User.IsInRole(Data.Peran.Admin) || peran.Any(User.IsInRole);
}

/// <summary>Daftar peran untuk atribut [Authorize(Roles = ...)] — admin selalu disertakan.</summary>
public static class Akses
{
    public const string Operator = "operator,admin";
    public const string Teknisi = "teknisi,admin";
    public const string Pelapor = "operator,manajer,loket,admin";
    public const string Loket = "loket,manajer,admin";
    public const string Pemantau = "manajer,bia,admin";
    public const string LihatInspeksi = "operator,manajer,bia,admin";
    public const string LihatLaporan = "operator,teknisi,manajer,loket,bia,admin";
    public const string Admin = "admin";
}
