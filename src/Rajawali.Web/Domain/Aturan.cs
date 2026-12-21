using Rajawali.Web.Data;

namespace Rajawali.Web.Domain;

/// <summary>
/// Aturan bisnis RAJAWALI sebagai fungsi murni, supaya bisa diuji tanpa basis data
/// (tests/Rajawali.Tests). Controller dan service memanggil fungsi ini, tidak menulis ulang logikanya.
/// </summary>
public static class Aturan
{
    public record ItemChecklist(string Kunci, string Label, string Bantu);

    public static readonly ItemChecklist[] Checklist =
    [
        new("sabuk_pengaman", "Sabuk pengaman", "Sabuk & pengunci terpasang, tidak sobek, klik terkunci."),
        new("sistem_rem", "Sistem rem", "Rem utama dan cadangan menahan sesuai standar."),
        new("kebersihan", "Kebersihan", "Area kursi, lantai, dan jalur antre bersih dari benda asing."),
        new("rambu_peringatan", "Rambu peringatan", "Rambu tinggi minimum & larangan terpasang dan terbaca."),
        new("uji_tanpa_penumpang", "Uji tanpa penumpang", "Satu putaran penuh tanpa penumpang berjalan normal."),
    ];

    /// <summary>FR-01: Layak hanya bila kelima item OK.</summary>
    public static string HitungHasil(IReadOnlyDictionary<string, bool> item) =>
        Checklist.All(i => item.TryGetValue(i.Kunci, out var ok) && ok) ? "Layak" : "Tidak Layak";

    public static IEnumerable<string> ItemGagal(IReadOnlyDictionary<string, bool> item) =>
        Checklist.Where(i => !(item.TryGetValue(i.Kunci, out var ok) && ok)).Select(i => i.Label);

    public static Dictionary<string, bool> ItemDari(Inspeksi i) => new()
    {
        ["sabuk_pengaman"] = i.SabukPengaman,
        ["sistem_rem"] = i.SistemRem,
        ["kebersihan"] = i.Kebersihan,
        ["rambu_peringatan"] = i.RambuPeringatan,
        ["uji_tanpa_penumpang"] = i.UjiTanpaPenumpang,
    };

    /// <summary>ID_Inspeksi: INS-BBHH-IDWahana; akhiran -2, -3 bila wahana diinspeksi ulang di hari yang sama.</summary>
    public static string IdInspeksi(DateOnly tanggal, string wahanaId, int urutan = 1) =>
        $"INS-{tanggal.Month:00}{tanggal.Day:00}-{wahanaId}{(urutan > 1 ? $"-{urutan}" : "")}";

    /// <summary>Target selesai inspeksi: sebelum pukul 08.30 waktu setempat.</summary>
    public static readonly TimeOnly BatasInspeksi = new(8, 30);
    public static bool TepatWaktu(TimeOnly jam) => jam < BatasInspeksi;

    /// <summary>FR-02: status laporan hanya boleh maju satu langkah.</summary>
    public static string? StatusBerikutnya(string s) => s switch
    {
        StatusLaporan.Dilaporkan => StatusLaporan.DalamPerbaikan,
        StatusLaporan.DalamPerbaikan => StatusLaporan.Selesai,
        _ => null,
    };
    public static bool BolehPindah(string dari, string ke) => StatusBerikutnya(dari) == ke;

    /// <summary>Durasi_Tutup_Jam: dari laporan dibuat sampai selesai, satu desimal.</summary>
    public static decimal DurasiTutupJam(DateTime dibuat, DateTime selesai) =>
        Math.Max(0, Math.Round((decimal)(selesai - dibuat).TotalHours, 1, MidpointRounding.AwayFromZero));

    /// <summary>
    /// FR-03: status operasional diturunkan dari laporan terbuka.
    /// Dalam Perbaikan &gt; Dilaporkan (Tutup Sementara) &gt; inspeksi Tidak Layak belum ditangani &gt; Buka.
    /// </summary>
    public static string TurunkanStatusWahana(IEnumerable<string> laporanTerbuka, bool inspeksiTidakLayakBelumDitangani)
    {
        var l = laporanTerbuka.ToList();
        if (l.Contains(StatusLaporan.DalamPerbaikan)) return StatusWahana.DalamPerbaikan;
        if (l.Contains(StatusLaporan.Dilaporkan)) return StatusWahana.TutupSementara;
        if (inspeksiTidakLayakBelumDitangani) return StatusWahana.TutupSementara;
        return StatusWahana.Buka;
    }

    /// <summary>FR-04: jenis notifikasi untuk loket saat status berubah; null bila tidak perlu.</summary>
    public static string? JenisNotifikasi(string dari, string ke)
    {
        if (dari == ke) return null;
        if (ke == StatusWahana.TutupSementara) return "Penutupan";
        if (ke == StatusWahana.DalamPerbaikan) return dari == StatusWahana.Buka ? "Penutupan" : "Dalam Perbaikan";
        return "Dibuka Kembali";
    }

    public static string PesanNotifikasi(string jenis, string namaWahana) => jenis switch
    {
        "Penutupan" => $"{namaWahana} ditutup sementara. Arahkan pengunjung ke wahana alternatif.",
        "Dalam Perbaikan" => $"{namaWahana} sedang dalam perbaikan oleh teknisi.",
        _ => $"{namaWahana} sudah dibuka kembali dan dapat dinaiki.",
    };

    public record Alternatif(Wahana Wahana, bool KategoriSama);

    /// <summary>
    /// FR-05: rekomendasi wahana alternatif. Hanya wahana Buka; bila tinggi pengunjung diisi, hanya
    /// yang syarat tingginya terpenuhi. Kategori sama didahulukan, lalu syarat tinggi yang paling
    /// dekat dengan wahana asal (pengalaman paling mirip), lalu nama.
    /// </summary>
    public static List<Alternatif> RekomendasiAlternatif(Wahana asal, IEnumerable<Wahana> semua, int? tinggiPengunjungCm) =>
        semua.Where(w => w.Id != asal.Id && w.StatusOperasional == StatusWahana.Buka)
             .Where(w => tinggiPengunjungCm is null || w.TinggiMinimalCm <= tinggiPengunjungCm)
             .Select(w => new Alternatif(w, w.Kategori == asal.Kategori))
             .OrderByDescending(a => a.KategoriSama)
             .ThenBy(a => Math.Abs(a.Wahana.TinggiMinimalCm - asal.TinggiMinimalCm))
             .ThenBy(a => a.Wahana.Nama, StringComparer.Create(new System.Globalization.CultureInfo("id-ID"), false))
             .ToList();
}
