using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Rajawali.Web.Data;
using Rajawali.Web.Domain;
using Rajawali.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Konfigurasi rahasia (connection string) dibaca dari variabel lingkungan (systemd EnvironmentFile)
// atau berkas .env di akar repo — tidak pernah di-commit. Lihat .env.example.
var akarRepo = EnvFile.CariAkar(builder.Environment.ContentRootPath);
if (akarRepo is not null) EnvFile.Muat(Path.Combine(akarRepo, ".env"));
builder.Configuration.AddEnvironmentVariables();

var cs = builder.Configuration["DATABASE_URL"] ?? builder.Configuration.GetConnectionString("Rajawali")
    ?? throw new InvalidOperationException("DATABASE_URL belum diatur (lihat .env.example).");
Waktu.Atur(builder.Configuration["APP_TZ"]);

builder.Services.AddDbContext<RajawaliDbContext>(o => o.UseNpgsql(EnvFile.KeNpgsql(cs)).UseSnakeCaseNamingConvention());
builder.Services.AddScoped<StatusWahanaService>();
builder.Services.AddScoped<DataRajawali>();
builder.Services.AddControllersWithViews(o =>
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "rajawali_auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.LoginPath = "/login";
        o.AccessDeniedPath = "/akses-ditolak";
        o.ReturnUrlParameter = "kembali";
        o.ExpireTimeSpan = TimeSpan.FromHours(12);
        o.SlidingExpiration = true;
        // Akun yang dinonaktifkan Admin TI langsung keluar pada permintaan berikutnya.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.Identity?.Name;
            var db = ctx.HttpContext.RequestServices.GetRequiredService<RajawaliDbContext>();
            var u = id is null ? null : await db.Pengguna.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (u is null || !u.Aktif || u.Peran != ctx.Principal!.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
// Di balik nginx + Cloudflare Tunnel: skema https dan IP klien datang dari header proxy lokal.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownProxies.Add(System.Net.IPAddress.Loopback);
});

var app = builder.Build();

// Perintah pemeliharaan: dotnet run -- migrate | seed
if (args.Contains("migrate") || args.Contains("seed"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<RajawaliDbContext>();
    if (args.Contains("migrate"))
    {
        var sql = await File.ReadAllTextAsync(Path.Combine(akarRepo ?? throw new InvalidOperationException("db/schema.sql tidak ditemukan."), "db", "schema.sql"));
        await db.Database.ExecuteSqlRawAsync(sql);
        Console.WriteLine("Skema diterapkan.");
    }
    if (args.Contains("seed"))
        Console.WriteLine(await new Seeder(db, builder.Configuration["DEMO_PASSWORD"] ?? "nusa2026").JalankanAsync());
    return;
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/galat");
}
app.UseStatusCodePagesWithReExecute("/galat/{0}");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllers();

// Dipakai pipeline CD dan pemantauan: 200 bila aplikasi hidup dan basis data terjangkau.
// VERSION ditulis skrip rilis (hash commit) di folder publish.
var versi = File.Exists(Path.Combine(AppContext.BaseDirectory, "VERSION"))
    ? File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "VERSION")).Trim() : "dev";
app.MapGet("/healthz", async (RajawaliDbContext db) =>
{
    var dbOk = await db.Database.CanConnectAsync();
    return Results.Json(new { status = dbOk ? "ok" : "db-down", versi, waktu = DateTime.UtcNow },
        statusCode: dbOk ? 200 : 503);
});
app.Run();
