using Rajawali.Web.Data;
using Rajawali.Web.Domain;

namespace Rajawali.Tests;

public class AturanTests
{
    static Dictionary<string, bool> SemuaOk() => Aturan.Checklist.ToDictionary(c => c.Kunci, _ => true);

    // ── FR-01 ──
    [Fact]
    public void Layak_bila_kelima_item_ok() => Assert.Equal("Layak", Aturan.HitungHasil(SemuaOk()));

    [Theory]
    [InlineData("sabuk_pengaman")]
    [InlineData("sistem_rem")]
    [InlineData("kebersihan")]
    [InlineData("rambu_peringatan")]
    [InlineData("uji_tanpa_penumpang")]
    public void Satu_item_tidak_berarti_tidak_layak(string item)
    {
        var i = SemuaOk();
        i[item] = false;
        Assert.Equal("Tidak Layak", Aturan.HitungHasil(i));
        Assert.Single(Aturan.ItemGagal(i));
    }

    [Fact]
    public void Item_yang_tidak_diisi_dianggap_gagal()
    {
        var i = SemuaOk();
        i.Remove("kebersihan");
        Assert.Equal("Tidak Layak", Aturan.HitungHasil(i));
    }

    [Fact]
    public void Format_id_inspeksi_mengikuti_frd()
    {
        Assert.Equal("INS-1215-W01", Aturan.IdInspeksi(new DateOnly(2026, 12, 15), "W01"));
        Assert.Equal("INS-0305-W12-2", Aturan.IdInspeksi(new DateOnly(2026, 3, 5), "W12", 2));
    }

    [Theory]
    [InlineData(8, 29, true)]
    [InlineData(8, 30, false)]
    [InlineData(7, 0, true)]
    [InlineData(9, 0, false)]
    public void Batas_tepat_waktu_pukul_0830(int jam, int menit, bool tepat) =>
        Assert.Equal(tepat, Aturan.TepatWaktu(new TimeOnly(jam, menit)));

    // ── FR-02 ──
    [Fact]
    public void Status_laporan_hanya_maju_satu_langkah()
    {
        Assert.True(Aturan.BolehPindah(StatusLaporan.Dilaporkan, StatusLaporan.DalamPerbaikan));
        Assert.True(Aturan.BolehPindah(StatusLaporan.DalamPerbaikan, StatusLaporan.Selesai));
        Assert.False(Aturan.BolehPindah(StatusLaporan.Dilaporkan, StatusLaporan.Selesai));
        Assert.False(Aturan.BolehPindah(StatusLaporan.Selesai, StatusLaporan.Dilaporkan));
        Assert.Null(Aturan.StatusBerikutnya(StatusLaporan.Selesai));
    }

    [Fact]
    public void Durasi_tutup_dalam_jam_satu_desimal()
    {
        var a = new DateTime(2026, 12, 15, 1, 0, 0, DateTimeKind.Utc);
        Assert.Equal(2.5m, Aturan.DurasiTutupJam(a, a.AddMinutes(150)));
        Assert.Equal(0.1m, Aturan.DurasiTutupJam(a, a.AddMinutes(5)));
        Assert.Equal(0m, Aturan.DurasiTutupJam(a, a.AddMinutes(-5)));
    }

    // ── FR-03 ──
    [Fact]
    public void Status_wahana_diturunkan_dari_laporan_terbuka()
    {
        Assert.Equal(StatusWahana.Buka, Aturan.TurunkanStatusWahana([], false));
        Assert.Equal(StatusWahana.TutupSementara, Aturan.TurunkanStatusWahana([], true));
        Assert.Equal(StatusWahana.TutupSementara, Aturan.TurunkanStatusWahana([StatusLaporan.Dilaporkan], false));
        Assert.Equal(StatusWahana.DalamPerbaikan, Aturan.TurunkanStatusWahana([StatusLaporan.Dilaporkan, StatusLaporan.DalamPerbaikan], false));
    }

    // ── FR-04 ──
    [Fact]
    public void Notifikasi_loket_hanya_saat_status_berubah()
    {
        Assert.Null(Aturan.JenisNotifikasi(StatusWahana.Buka, StatusWahana.Buka));
        Assert.Equal("Penutupan", Aturan.JenisNotifikasi(StatusWahana.Buka, StatusWahana.TutupSementara));
        Assert.Equal("Penutupan", Aturan.JenisNotifikasi(StatusWahana.Buka, StatusWahana.DalamPerbaikan));
        Assert.Equal("Dalam Perbaikan", Aturan.JenisNotifikasi(StatusWahana.TutupSementara, StatusWahana.DalamPerbaikan));
        Assert.Equal("Dibuka Kembali", Aturan.JenisNotifikasi(StatusWahana.DalamPerbaikan, StatusWahana.Buka));
    }

    // ── FR-05 ──
    static Wahana W(string id, string kat, int tinggi, string status = StatusWahana.Buka) =>
        new() { Id = id, Nama = id, Kategori = kat, TinggiMinimalCm = tinggi, StatusOperasional = status, KapasitasPerPutaran = 10 };

    [Fact]
    public void Rekomendasi_hanya_wahana_buka_dan_mendahulukan_kategori_sama()
    {
        var asal = W("A", "Ekstrem", 140, StatusWahana.TutupSementara);
        var semua = new[] { asal, W("B", "Keluarga", 0), W("C", "Ekstrem", 135), W("D", "Ekstrem", 140, StatusWahana.DalamPerbaikan), W("E", "Anak", 90) };
        var r = Aturan.RekomendasiAlternatif(asal, semua, null);
        Assert.Equal(["C", "E", "B"], r.Select(x => x.Wahana.Id));
        Assert.True(r[0].KategoriSama);
    }

    [Fact]
    public void Rekomendasi_menyaring_syarat_tinggi_pengunjung()
    {
        var asal = W("A", "Air", 110, StatusWahana.TutupSementara);
        var semua = new[] { asal, W("B", "Air", 120), W("C", "Keluarga", 100), W("D", "Anak", 0) };
        var r = Aturan.RekomendasiAlternatif(asal, semua, 105);
        Assert.Equal(["C", "D"], r.Select(x => x.Wahana.Id));
    }
}
