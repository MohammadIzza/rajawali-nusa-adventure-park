using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;

namespace Rajawali.Web.ViewComponents;

public record TautanMenu(string Href, string Label, bool Aktif, int? Lencana = null);
public record SidebarVm(List<TautanMenu> Utama, List<TautanMenu> Admin, Pengguna U, int BelumDibaca);

/// <summary>Menu samping per peran — kerangka SidebarNav tema survei FSM, isinya peran RAJAWALI.</summary>
public class SidebarViewComponent(RajawaliDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var id = UserClaimsPrincipal.Identity!.Name!;
        var u = await db.Pengguna.AsNoTracking().SingleAsync(p => p.Id == id);
        var belum = u.Peran == Peran.Loket ? await db.Notifikasi.CountAsync(n => n.PenerimaId == u.Id && !n.Dibaca) : 0;
        var path = HttpContext.Request.Path.Value ?? "/";
        bool Aktif(string href) => path == href || path.StartsWith(href + "/");

        string[] semua = [Peran.Operator, Peran.Teknisi, Peran.Manajer, Peran.Loket, Peran.Bia, Peran.Admin];
        var daftar = new (string Href, string Label, string[] Untuk)[]
        {
            ("/dashboard", "Beranda", semua),
            ("/inspeksi", "Inspeksi harian", [Peran.Operator, Peran.Manajer, Peran.Bia, Peran.Admin]),
            ("/laporan", u.Peran == Peran.Teknisi ? "Antrean perbaikan" : "Laporan kerusakan", [Peran.Operator, Peran.Teknisi, Peran.Manajer, Peran.Bia, Peran.Admin]),
            ("/wahana", "Status wahana", semua),
            ("/notifikasi", "Notifikasi", [Peran.Loket, Peran.Manajer, Peran.Admin]),
            ("/rekomendasi", "Wahana alternatif", [Peran.Loket, Peran.Manajer, Peran.Admin]),
            ("/pemantauan", "Pemantauan", [Peran.Manajer, Peran.Bia, Peran.Admin]),
        };
        var utama = daftar.Where(d => d.Untuk.Contains(u.Peran))
            .Select(d => new TautanMenu(d.Href, d.Label, Aktif(d.Href), d.Href == "/notifikasi" && u.Peran == Peran.Loket ? belum : null)).ToList();
        var admin = u.Peran == Peran.Admin ? new List<TautanMenu> { new("/admin/pengguna", "Akun & hak akses", Aktif("/admin/pengguna")) } : [];
        return View(new SidebarVm(utama, admin, u, belum));
    }
}
