using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Models;

namespace Rajawali.Web.Controllers;

/// <summary>Admin TI: mengelola akun dan hak akses pengguna.</summary>
[Authorize(Roles = Akses.Admin)]
public partial class AdminController(RajawaliDbContext db) : DasarController(db)
{
    [GeneratedRegex("^[A-Z0-9]{3,12}$")] private static partial Regex PolaId();

    [HttpGet("/admin/pengguna")]
    public async Task<IActionResult> Pengguna() => await Tampil(null, null);

    async Task<IActionResult> Tampil(string? galat, string? ok)
    {
        var list = await Db.Pengguna.AsNoTracking().Include(p => p.Wahana).ToListAsync();
        list = list.OrderBy(p => p.Peran == "admin" ? 0 : p.Peran == "manajer" ? 1 : p.Peran == "bia" ? 2 : p.Peran == "loket" ? 3 : p.Peran == "teknisi" ? 4 : 5)
                   .ThenBy(p => p.Id).ToList();
        return View("Pengguna", new PenggunaVm
        {
            Data = list, Galat = galat, Ok = ok,
            Wahana = await Db.Wahana.AsNoTracking().OrderBy(w => w.Id).ToListAsync(),
            Kepala = new("Akun & hak akses", "Kelola akun operator, teknisi, manajer, petugas loket, dan BIA beserta perannya.",
            [
                new("Terdaftar", list.Count.ToString(), "akun di sistem", "kuning"),
                new("Aktif", list.Count(p => p.Aktif).ToString(), "dapat masuk", "hijau"),
                new("Operator", list.Count(p => p.Peran == Data.Peran.Operator && p.Aktif).ToString(), "memegang wahana", "biru"),
            ]),
        });
    }

    [HttpPost("/admin/pengguna")]
    public async Task<IActionResult> Tambah(string? id, string? nama, string? peran, string? sandi, string? wahanaId)
    {
        id = (id ?? "").Trim().ToUpperInvariant();
        nama = (nama ?? "").Trim();
        if (!PolaId().IsMatch(id)) return await Tampil("ID 3–12 karakter huruf/angka, mis. OP13.", null);
        if (nama.Length < 3) return await Tampil("Nama minimal 3 karakter.", null);
        if (peran is null || !Data.Peran.Semua.Contains(peran)) return await Tampil("Pilih peran.", null);
        if ((sandi ?? "").Length < 8) return await Tampil("Kata sandi minimal 8 karakter.", null);
        if (await Db.Pengguna.AnyAsync(p => p.Id == id)) return await Tampil($"ID {id} sudah dipakai.", null);
        Db.Pengguna.Add(new Pengguna
        {
            Id = id, Nama = nama, Peran = peran, PasswordHash = BCrypt.Net.BCrypt.HashPassword(sandi, 10),
            WahanaId = peran == Data.Peran.Operator && !string.IsNullOrEmpty(wahanaId) ? wahanaId : null, DibuatAt = DateTime.UtcNow,
        });
        await Db.SaveChangesAsync();
        Toast($"Akun {id} dibuat.");
        return Redirect("/admin/pengguna");
    }

    [HttpPost("/admin/pengguna/{id}")]
    public async Task<IActionResult> Ubah(string id, string? peran, bool aktif, string? wahanaId, string? sandi)
    {
        var saya = await SayaAsync();
        var p = await Db.Pengguna.FindAsync(id);
        if (p is null) return NotFound();
        if (peran is null || !Data.Peran.Semua.Contains(peran)) return await Tampil("Peran tidak dikenal.", null);
        if (id == saya.Id && (!aktif || peran != Data.Peran.Admin)) return await Tampil("Anda tidak bisa menonaktifkan atau menurunkan akun sendiri.", null);
        if (!string.IsNullOrEmpty(sandi) && sandi.Length < 8) return await Tampil("Kata sandi baru minimal 8 karakter.", null);
        p.Peran = peran;
        p.Aktif = aktif;
        p.WahanaId = peran == Data.Peran.Operator && !string.IsNullOrEmpty(wahanaId) ? wahanaId : null;
        if (!string.IsNullOrEmpty(sandi)) p.PasswordHash = BCrypt.Net.BCrypt.HashPassword(sandi, 10);
        await Db.SaveChangesAsync();
        Toast($"Akun {id} diperbarui.");
        return Redirect("/admin/pengguna");
    }
}
