using System.Globalization;

namespace Rajawali.Web.Domain;

/// <summary>
/// Waktu setempat taman. Server berjalan dalam UTC dan basis data menyimpan timestamptz (UTC);
/// semua "hari ini", batas 08.30, dan tampilan jam dihitung di zona App:TimeZone.
/// </summary>
public static class Waktu
{
    public static TimeZoneInfo Zona { get; private set; } = TimeZoneInfo.FindSystemTimeZoneById("Asia/Jakarta");
    public static string Singkatan { get; private set; } = "WIB";
    static readonly CultureInfo Id = new("id-ID");

    public static void Atur(string? tz)
    {
        if (string.IsNullOrWhiteSpace(tz)) return;
        Zona = TimeZoneInfo.FindSystemTimeZoneById(tz);
        Singkatan = tz switch
        {
            "Asia/Jakarta" or "Asia/Pontianak" => "WIB",
            "Asia/Makassar" => "WITA",
            "Asia/Jayapura" => "WIT",
            _ => tz,
        };
    }

    public static DateTime Setempat(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);

    public static DateTime SekarangSetempat => Setempat(DateTime.UtcNow);
    public static DateOnly HariIni => DateOnly.FromDateTime(SekarangSetempat);

    /// <summary>UTC dari jam setempat pada tanggal setempat.</summary>
    public static DateTime KeUtc(DateOnly tanggal, int jam, int menit) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(tanggal.ToDateTime(new TimeOnly(jam, menit)), DateTimeKind.Unspecified), Zona);

    /// <summary>Batas [awal, akhir) UTC untuk satu tanggal setempat.</summary>
    public static (DateTime Awal, DateTime Akhir) RentangHari(DateOnly tanggal) =>
        (KeUtc(tanggal, 0, 0), KeUtc(tanggal.AddDays(1), 0, 0));

    public static string Jam(DateTime? utc) => utc is null ? "—" : Setempat(utc.Value).ToString("HH.mm", Id);
    public static string Tanggal(DateTime? utc) => utc is null ? "—" : Setempat(utc.Value).ToString("d MMM yyyy", Id);
    public static string Tanggal(DateOnly d, string format = "d MMM yyyy") => d.ToString(format, Id);
    public static string TanggalJam(DateTime? utc) => utc is null ? "—" : $"{Tanggal(utc)} · {Jam(utc)}";
    public static string HariPanjang(DateOnly d) => d.ToString("dddd, d MMMM yyyy", Id);

    public static string Relatif(DateTime utc)
    {
        var detik = (DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc)).TotalSeconds;
        if (detik < 60) return "baru saja";
        var menit = (int)Math.Round(detik / 60);
        if (menit < 60) return $"{menit} menit lalu";
        var jam = (int)Math.Round(menit / 60.0);
        if (jam < 24) return $"{jam} jam lalu";
        return $"{(int)Math.Round(jam / 24.0)} hari lalu";
    }

    public static string Durasi(decimal? jam)
    {
        if (jam is null) return "—";
        if (jam < 1) return $"{Math.Round(jam.Value * 60)} mnt";
        return $"{jam.Value.ToString("0.#", Id)} jam";
    }

    public static string Angka(int n) => n.ToString("N0", Id);
}
