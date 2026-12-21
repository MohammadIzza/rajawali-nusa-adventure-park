using Rajawali.Web.Data;

namespace Rajawali.Web.Models;

/// <summary>Kartu ringkasan di kepala halaman (komponen SummaryCard tema).</summary>
public record KartuRingkas(string Label, string Nilai, string? Catatan = null, string Nada = "kuning");

/// <summary>Kepala halaman: kartu gelap berisi judul + deretan kartu ringkasan (PageIntro tema).</summary>
public record KepalaHalaman(string Judul, string? Pengantar, IReadOnlyList<KartuRingkas> Kartu);

/// <summary>Baris papan status wahana (FR-03).</summary>
public class WahanaPapan
{
    public required Wahana W { get; init; }
    public string? InspeksiHariIni { get; init; }
    public DateTime? InspeksiJam { get; init; }
    public int LaporanTerbuka { get; init; }
    public int Kerusakan30H { get; init; }
}

public record AkunDemo(string Peran, string Id);

public class LoginVm
{
    public string? Id { get; set; }
    public string? Galat { get; set; }
    public string SandiDemo { get; set; } = "";
    public string? Kembali { get; set; }
}

public class BerandaVm
{
    public required Pengguna U { get; init; }
    public required KepalaHalaman Kepala { get; init; }
    public List<WahanaPapan> Papan { get; init; } = [];
    public List<LaporanKerusakan> Laporan { get; init; } = [];
    public List<Notifikasi> Notif { get; init; } = [];
    public List<Inspeksi> InspeksiHariIni { get; init; } = [];
    public WahanaPapan? WahanaSaya { get; init; }
}

public class InspeksiFormVm
{
    public required List<WahanaPapan> Papan { get; init; }
    public string? WahanaId { get; set; }
    public Dictionary<string, string> Nilai { get; set; } = [];
    public string? Catatan { get; set; }
    public string? Galat { get; set; }
}

public class InspeksiDaftarVm
{
    public required KepalaHalaman Kepala { get; init; }
    public DateOnly Tanggal { get; init; }
    public List<Inspeksi> Data { get; init; } = [];
    public List<WahanaPapan> BelumDiinspeksi { get; init; } = [];
    public bool BolehIsi { get; init; }
    public InspeksiFormVm? Form { get; init; }
}

public class LaporanDaftarVm
{
    public required KepalaHalaman Kepala { get; init; }
    public string Filter { get; init; } = "terbuka";
    public List<LaporanKerusakan> Data { get; init; } = [];
    public bool BolehBuat { get; init; }
    public bool Teknisi { get; init; }
}

public class LaporanFormVm
{
    public required List<Wahana> Wahana { get; init; }
    public string? WahanaId { get; set; }
    public string? InspeksiId { get; set; }
    public string Sumber { get; set; } = "Laporan Operator";
    public string? Tingkat { get; set; }
    public string? Temuan { get; set; }
    public string? Galat { get; set; }
    public Inspeksi? Inspeksi { get; init; }
}

public class LaporanDetailVm
{
    public required LaporanKerusakan L { get; init; }
    public required Pengguna U { get; init; }
    public string? Galat { get; init; }
    public List<Pengguna> Teknisi { get; init; } = [];
    public bool Baru { get; init; }
}

public class WahanaDetailVm
{
    public required WahanaPapan P { get; init; }
    public List<Inspeksi> Inspeksi { get; init; } = [];
    public List<LaporanKerusakan> Laporan { get; init; } = [];
    public List<Rajawali.Web.Domain.Aturan.Alternatif> Alternatif { get; init; } = [];
    public bool BolehLapor { get; init; }
}


public class RekomendasiVm
{
    public required List<WahanaPapan> Papan { get; init; }
    public Wahana? Asal { get; init; }
    public int? Tinggi { get; init; }
    public List<Rajawali.Web.Domain.Aturan.Alternatif> Hasil { get; init; } = [];
}

public class NotifikasiVm
{
    public required KepalaHalaman Kepala { get; init; }
    public List<Notifikasi> Data { get; init; } = [];
    public bool Penerima { get; init; }
}

public record HariPengunjung(DateOnly Tanggal, int JumlahPengunjung, int WahanaSempatTutup);
public record KerusakanWahana(string Id, string Nama, string Kategori, int Jumlah, int Berat, decimal TotalJam);
public record RekapMinggu(DateOnly Minggu, int Laporan, int Selesai, decimal? RataJam, int Inspeksi, int? TepatPersen);

public class PemantauanVm
{
    public required KepalaHalaman Kepala { get; init; }
    public List<WahanaPapan> Papan { get; init; } = [];
    public List<KerusakanWahana> Kerusakan { get; init; } = [];
    public List<HariPengunjung> Harian { get; init; } = [];
    public List<RekapMinggu> Mingguan { get; init; } = [];
    public List<Inspeksi> InspeksiHariIni { get; init; } = [];
}

public class PenggunaVm
{
    public required KepalaHalaman Kepala { get; init; }
    public List<Pengguna> Data { get; init; } = [];
    public List<Wahana> Wahana { get; init; } = [];
    public string? Galat { get; init; }
    public string? Ok { get; init; }
}
