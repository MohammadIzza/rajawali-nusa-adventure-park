namespace Rajawali.Web.Data;

// Entitas dipetakan ke tabel di db/schema.sql. Nama kolom snake_case diturunkan otomatis oleh
// EFCore.NamingConventions (UseSnakeCaseNamingConvention), jadi properti ditulis PascalCase biasa.

public class Wahana
{
    public string Id { get; set; } = "";                 // W01–W12
    public string Nama { get; set; } = "";
    public string Kategori { get; set; } = "";           // Ekstrem | Keluarga | Anak | Air
    public int KapasitasPerPutaran { get; set; }
    public int TinggiMinimalCm { get; set; }             // 0 = tanpa syarat
    public string StatusOperasional { get; set; } = StatusWahana.Buka;
    public DateTime StatusSejak { get; set; }
    public string Deskripsi { get; set; } = "";
}

public class Pengguna
{
    public string Id { get; set; } = "";                 // OP01, TK01, MGR01, LKT01, BIA01, ADM01
    public string Nama { get; set; } = "";
    public string Peran { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Aktif { get; set; } = true;
    public string? WahanaId { get; set; }
    public Wahana? Wahana { get; set; }
    public DateTime DibuatAt { get; set; }
}

public class Inspeksi
{
    public string Id { get; set; } = "";                 // INS-BBHH-Wxx
    public string WahanaId { get; set; } = "";
    public Wahana Wahana { get; set; } = null!;
    public string OperatorId { get; set; } = "";
    public Pengguna Operator { get; set; } = null!;
    public DateOnly Tanggal { get; set; }
    public bool SabukPengaman { get; set; }
    public bool SistemRem { get; set; }
    public bool Kebersihan { get; set; }
    public bool RambuPeringatan { get; set; }
    public bool UjiTanpaPenumpang { get; set; }
    public string Hasil { get; set; } = "";              // Layak | Tidak Layak
    public string Catatan { get; set; } = "";
    public DateTime JamSelesai { get; set; }
    public bool TepatWaktu { get; set; }
}

public class LaporanKerusakan
{
    public string Id { get; set; } = "";                 // LK-YYMMDD-nnn
    public string WahanaId { get; set; } = "";
    public Wahana Wahana { get; set; } = null!;
    public string? InspeksiId { get; set; }
    public string PelaporId { get; set; } = "";
    public Pengguna Pelapor { get; set; } = null!;
    public string Sumber { get; set; } = "";
    public string Tingkat { get; set; } = "";
    public string Temuan { get; set; } = "";
    public string Status { get; set; } = StatusLaporan.Dilaporkan;
    public string? TeknisiId { get; set; }
    public Pengguna? Teknisi { get; set; }
    public string CatatanPerbaikan { get; set; } = "";
    public DateTime DibuatAt { get; set; }
    public DateTime? MulaiPerbaikanAt { get; set; }
    public DateTime? SelesaiAt { get; set; }
    public decimal? DurasiTutupJam { get; set; }
    public List<LaporanRiwayat> Riwayat { get; set; } = [];
}

public class LaporanRiwayat
{
    public long Id { get; set; }
    public string LaporanId { get; set; } = "";
    public string Status { get; set; } = "";
    public string OlehId { get; set; } = "";
    public Pengguna Oleh { get; set; } = null!;
    public string Catatan { get; set; } = "";
    public DateTime At { get; set; }
}

public class Notifikasi
{
    public string Id { get; set; } = "";                 // NTF-000001
    public string WahanaId { get; set; } = "";
    public Wahana Wahana { get; set; } = null!;
    public string? PenerimaId { get; set; }
    public Pengguna? Penerima { get; set; }
    public string Jenis { get; set; } = "";              // Penutupan | Dalam Perbaikan | Dibuka Kembali
    public string Pesan { get; set; } = "";
    public DateTime WaktuNotifikasi { get; set; }
    public string StatusNotifikasi { get; set; } = "";   // Terkirim | Gagal
    public bool Dibaca { get; set; }
}

public class RekomendasiLog
{
    public long Id { get; set; }
    public string IdWahanaAsal { get; set; } = "";
    public string IdWahanaAlternatif { get; set; } = "";
    public int? TinggiPengunjungCm { get; set; }
    public string? DimintaOleh { get; set; }
    public DateTime At { get; set; }
}

public class PengunjungHarian
{
    public DateOnly Tanggal { get; set; }
    public int JumlahPengunjung { get; set; }
}

public static class StatusWahana
{
    public const string Buka = "Buka";
    public const string TutupSementara = "Tutup Sementara";
    public const string DalamPerbaikan = "Dalam Perbaikan";
}

public static class StatusLaporan
{
    public const string Dilaporkan = "Dilaporkan";
    public const string DalamPerbaikan = "Dalam Perbaikan";
    public const string Selesai = "Selesai";
}

public static class Peran
{
    public const string Operator = "operator", Teknisi = "teknisi", Manajer = "manajer", Loket = "loket", Bia = "bia", Admin = "admin";
    public static readonly string[] Semua = [Operator, Teknisi, Manajer, Loket, Bia, Admin];
    public static string Label(string p) => p switch
    {
        Operator => "Operator wahana",
        Teknisi => "Teknisi",
        Manajer => "Manajer operasional",
        Loket => "Petugas loket",
        Bia => "BIA",
        Admin => "Admin TI",
        _ => p,
    };
}
