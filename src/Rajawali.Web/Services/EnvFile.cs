namespace Rajawali.Web.Services;

/// <summary>Pembaca .env sederhana (KUNCI=nilai) dan konversi URL postgres:// ke format Npgsql.</summary>
public static class EnvFile
{
    /// <summary>Akar repo: folder terdekat ke atas yang berisi db/schema.sql (dev maupun hasil publish di dalam repo).</summary>
    public static string? CariAkar(string mulai)
    {
        for (var d = new DirectoryInfo(mulai); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "db", "schema.sql"))) return d.FullName;
        return null;
    }

    public static void Muat(string path)
    {
        if (!File.Exists(path)) return;
        foreach (var baris in File.ReadAllLines(path))
        {
            var b = baris.Trim();
            if (b.Length == 0 || b.StartsWith('#')) continue;
            var i = b.IndexOf('=');
            if (i <= 0) continue;
            var kunci = b[..i].Trim();
            // Variabel lingkungan yang sudah ada (mis. dari systemd) tidak ditimpa.
            if (Environment.GetEnvironmentVariable(kunci) is null)
                Environment.SetEnvironmentVariable(kunci, b[(i + 1)..].Trim().Trim('"'));
        }
    }

    public static string KeNpgsql(string url)
    {
        if (!url.StartsWith("postgres://") && !url.StartsWith("postgresql://")) return url;
        var u = new Uri(url);
        var info = u.UserInfo.Split(':', 2);
        return $"Host={u.Host};Port={(u.Port > 0 ? u.Port : 5432)};Database={u.AbsolutePath.TrimStart('/')};" +
               $"Username={Uri.UnescapeDataString(info[0])};Password={Uri.UnescapeDataString(info.ElementAtOrDefault(1) ?? "")}";
    }
}
