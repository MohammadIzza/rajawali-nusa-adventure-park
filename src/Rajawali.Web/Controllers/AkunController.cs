using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Models;

namespace Rajawali.Web.Controllers;

public class AkunController(RajawaliDbContext db, IConfiguration config) : Controller
{
    string SandiDemo => config["DEMO_PASSWORD"] ?? "nusa2026";

    [HttpGet("/")]
    public IActionResult Akar() => Redirect(User.Identity?.IsAuthenticated == true ? "/dashboard" : "/login");

    [HttpGet("/login")]
    public IActionResult Masuk(string? kembali)
    {
        if (User.Identity?.IsAuthenticated == true) return Redirect("/dashboard");
        return View(new LoginVm { SandiDemo = SandiDemo, Kembali = kembali });
    }

    [HttpPost("/login")]
    public async Task<IActionResult> Masuk(string? id, string? sandi, string? kembali)
    {
        var vm = new LoginVm { Id = id, SandiDemo = SandiDemo, Kembali = kembali };
        id = (id ?? "").Trim().ToUpperInvariant();
        if (id.Length == 0 || string.IsNullOrEmpty(sandi)) { vm.Galat = "ID dan kata sandi wajib diisi."; return View(vm); }

        var u = await db.Pengguna.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        // Pesan yang sama untuk ID salah dan sandi salah, supaya ID terdaftar tidak bisa ditebak.
        if (u is null || !BCrypt.Net.BCrypt.Verify(sandi, u.PasswordHash)) { vm.Galat = "ID atau kata sandi tidak cocok."; return View(vm); }
        if (!u.Aktif) { vm.Galat = "Akun ini dinonaktifkan. Hubungi Admin TI."; return View(vm); }

        var identitas = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, u.Id), new Claim(ClaimTypes.GivenName, u.Nama), new Claim(ClaimTypes.Role, u.Peran)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identitas));
        return LocalRedirect(Url.IsLocalUrl(kembali) ? kembali! : "/dashboard");
    }

    [HttpPost("/keluar")]
    public async Task<IActionResult> Keluar()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/login");
    }

    [HttpGet("/akses-ditolak")]
    public IActionResult AksesDitolak()
    {
        TempData["toast"] = "Peran Anda tidak memiliki akses ke halaman tersebut.";
        TempData["toast_jenis"] = "info";
        return Redirect("/dashboard");
    }

    // Semua metode: pengecualian / kode status dari POST dieksekusi ulang ke sini dengan metode aslinya.
    [Route("/galat/{kode:int?}")]
    [IgnoreAntiforgeryToken]
    public IActionResult Galat(int? kode) => View("Galat", kode ?? 500);
}
