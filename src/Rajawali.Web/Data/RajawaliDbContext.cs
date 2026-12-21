using Microsoft.EntityFrameworkCore;

namespace Rajawali.Web.Data;

public class RajawaliDbContext(DbContextOptions<RajawaliDbContext> options) : DbContext(options)
{
    public DbSet<Wahana> Wahana => Set<Wahana>();
    public DbSet<Pengguna> Pengguna => Set<Pengguna>();
    public DbSet<Inspeksi> Inspeksi => Set<Inspeksi>();
    public DbSet<LaporanKerusakan> LaporanKerusakan => Set<LaporanKerusakan>();
    public DbSet<LaporanRiwayat> LaporanRiwayat => Set<LaporanRiwayat>();
    public DbSet<Notifikasi> Notifikasi => Set<Notifikasi>();
    public DbSet<RekomendasiLog> RekomendasiLog => Set<RekomendasiLog>();
    public DbSet<PengunjungHarian> PengunjungHarian => Set<PengunjungHarian>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Nama tabel sama dengan db/schema.sql (tunggal, snake_case).
        b.Entity<Wahana>().ToTable("wahana");
        b.Entity<Pengguna>().ToTable("pengguna");
        b.Entity<Inspeksi>().ToTable("inspeksi");
        b.Entity<LaporanKerusakan>().ToTable("laporan_kerusakan");
        b.Entity<LaporanRiwayat>().ToTable("laporan_riwayat");
        b.Entity<Notifikasi>().ToTable("notifikasi");
        b.Entity<RekomendasiLog>().ToTable("rekomendasi_log");
        b.Entity<PengunjungHarian>().ToTable("pengunjung_harian").HasKey(p => p.Tanggal);

        b.Entity<LaporanKerusakan>().Property(l => l.DurasiTutupJam).HasPrecision(6, 1);
        b.Entity<LaporanKerusakan>().HasOne(l => l.Pelapor).WithMany().HasForeignKey(l => l.PelaporId);
        b.Entity<LaporanKerusakan>().HasOne(l => l.Teknisi).WithMany().HasForeignKey(l => l.TeknisiId);
        b.Entity<LaporanKerusakan>().HasMany(l => l.Riwayat).WithOne().HasForeignKey(r => r.LaporanId);
        b.Entity<Inspeksi>().HasOne(i => i.Operator).WithMany().HasForeignKey(i => i.OperatorId);
        b.Entity<LaporanRiwayat>().HasOne(r => r.Oleh).WithMany().HasForeignKey(r => r.OlehId);
        b.Entity<Notifikasi>().HasOne(n => n.Penerima).WithMany().HasForeignKey(n => n.PenerimaId);
    }
}
