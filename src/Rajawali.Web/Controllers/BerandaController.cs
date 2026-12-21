using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Models;
using Rajawali.Web.Services;

namespace Rajawali.Web.Controllers;

public class BerandaController(RajawaliDbContext db, DataRajawali data) : DasarController(db)
{
    [HttpGet("/dashboard")]
    public async Task<IActionResult> Index()
    {
        var u = await SayaAsync();
        var papan = await data.PapanAsync();
        var buka = papan.Count(p => p.W.StatusOperasional == StatusWahana.Buka);
        var tutup = papan.Count(p => p.W.StatusOperasional == StatusWahana.TutupSementara);
        var perbaikan = papan.Count(p => p.W.StatusOperasional == StatusWahana.DalamPerbaikan);
        var sudahInspeksi = papan.Count(p => p.InspeksiHariIni is not null);
        var nama = u.Nama.Split(' ')[0];
        var hari = Waktu.HariPanjang(Waktu.HariIni);

        switch (u.Peran)
        {
            case Data.Peran.Operator:
            {
                var saya = papan.FirstOrDefault(p => p.W.Id == u.WahanaId);
                var laporan = await DataRajawali.UrutPrioritas(data.LaporanLengkap().Where(l => l.PelaporId == u.Id)).Take(5).ToListAsync();
                return View("Operator", new BerandaVm
                {
                    U = u, Papan = papan, WahanaSaya = saya, Laporan = laporan,
                    Kepala = new($"Selamat pagi, {nama}", $"{hari}. Target inspeksi harian selesai sebelum pukul 08.30 {Waktu.Singkatan}.",
                    [
                        new("Wahana tanggungan", saya?.W.Nama ?? "—", saya is null ? "belum ditetapkan" : $"{saya.W.Id} · {saya.W.Kategori}", "biru"),
                        new("Inspeksi hari ini", saya?.InspeksiHariIni ?? "Belum", saya?.InspeksiJam is null ? "isi checklist 5 item" : $"selesai {Waktu.Jam(saya.InspeksiJam)}",
                            saya?.InspeksiHariIni switch { "Layak" => "hijau", "Tidak Layak" => "merah", _ => "kuning" }),
                        new("Status wahana", saya?.W.StatusOperasional ?? "—", "diperbarui otomatis", saya?.W.StatusOperasional == StatusWahana.Buka ? "hijau" : "oranye"),
                    ]),
                });
            }
            case Data.Peran.Teknisi:
            {
                var antrean = await DataRajawali.UrutPrioritas(data.LaporanLengkap()
                    .Where(l => l.Status == StatusLaporan.Dilaporkan || (l.Status == StatusLaporan.DalamPerbaikan && l.TeknisiId == u.Id))).ToListAsync();
                var awal = Waktu.RentangHari(Waktu.HariIni).Awal;
                var selesaiHariIni = await Db.LaporanKerusakan.CountAsync(l => l.TeknisiId == u.Id && l.SelesaiAt >= awal);
                return View("Teknisi", new BerandaVm
                {
                    U = u, Laporan = antrean, Papan = papan,
                    Kepala = new($"Halo, {nama}", "Ambil laporan yang masuk, perbarui statusnya sampai Selesai. Wahana dibuka kembali otomatis.",
                    [
                        new("Menunggu teknisi", antrean.Count(l => l.Status == StatusLaporan.Dilaporkan).ToString(), "laporan Dilaporkan", "kuning"),
                        new("Sedang saya tangani", antrean.Count(l => l.Status == StatusLaporan.DalamPerbaikan).ToString(), "Dalam Perbaikan", "oranye"),
                        new("Selesai hari ini", selesaiHariIni.ToString(), "oleh Anda", "hijau"),
                    ]),
                });
            }
            case Data.Peran.Loket:
            {
                var notif = await data.NotifikasiAsync(u.Id, 6);
                return View("Loket", new BerandaVm
                {
                    U = u, Papan = papan, Notif = notif,
                    Kepala = new($"Halo, {nama}", "Status terbaru seluruh wahana untuk disampaikan ke pengunjung. Notifikasi penutupan muncul otomatis.",
                    [
                        new("Buka", buka.ToString(), "siap dinaiki", "hijau"),
                        new("Tutup sementara", tutup.ToString(), "tawarkan alternatif", "kuning"),
                        new("Dalam perbaikan", perbaikan.ToString(), "sedang ditangani teknisi", "oranye"),
                    ]),
                });
            }
            default: // manajer, bia, admin
            {
                var terbuka = await DataRajawali.UrutPrioritas(data.LaporanLengkap().Where(l => l.Status != StatusLaporan.Selesai)).ToListAsync();
                var tepat = await Db.Inspeksi.Where(i => i.Tanggal == Waktu.HariIni && i.TepatWaktu).Select(i => i.WahanaId).Distinct().CountAsync();
                return View("Manajer", new BerandaVm
                {
                    U = u, Papan = papan, Laporan = terbuka,
                    Kepala = new($"Selamat datang, {nama}", $"{hari} · {Data.Peran.Label(u.Peran)}. Pantauan operasional 12 wahana Nusa Adventure Park.",
                    [
                        new("Wahana buka", $"{buka}/12", $"{tutup} tutup · {perbaikan} perbaikan", "hijau"),
                        new("Inspeksi hari ini", $"{sudahInspeksi}/12", $"{tepat} tepat waktu (< 08.30)", "biru"),
                        new("Laporan terbuka", terbuka.Count.ToString(), $"{terbuka.Count(l => l.Tingkat == "Berat")} tingkat Berat", "kuning"),
                    ]),
                });
            }
        }
    }
}
