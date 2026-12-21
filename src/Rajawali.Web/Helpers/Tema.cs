using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace Rajawali.Web.Helpers;

/// <summary>
/// Potongan markah tema yang dipakai berulang di view: tombol .btn-plain, pil status, lambang
/// RAJAWALI, dan ikon garis tiap wahana. Ditulis sebagai HTML jadi supaya bentuknya persis sama
/// dengan komponen React di tema survei FSM.
/// </summary>
public static class Tema
{
    static string E(string s) => HtmlEncoder.Default.Encode(s);

    /// <summary>Tombol utama tema (.btn-plain): pil dengan panah yang meluncur masuk saat disorot.</summary>
    public static IHtmlContent Tombol(string teks, string? proses = null, string varian = "primary", string ukuran = "md",
        string kelas = "", string type = "submit", string? name = null, string? value = null) =>
        new HtmlString(
            $"<button type=\"{type}\" class=\"btn-plain btn-plain--{varian}{(ukuran == "md" ? "" : $" btn-plain--{ukuran}")} {kelas}\"" +
            $"{(proses is null ? "" : $" data-proses=\"{E(proses)}\"")}{(name is null ? "" : $" name=\"{E(name)}\" value=\"{E(value ?? "")}\"")}>" +
            "<span class=\"btn-plain__inner\"><svg viewBox=\"0 0 10 10\" fill=\"none\" xmlns=\"http://www.w3.org/2000/svg\" class=\"btn-plain__background\" preserveAspectRatio=\"none\" aria-hidden=\"true\">" +
            "<path d=\"M 0 0 L 10 0 L 10 10 L 0 10\" class=\"btn-plain__path\"/><path d=\"M 0 0 L 10 0 L 10 10 L 0 10\" class=\"btn-plain__path\"/></svg>" +
            $"<span class=\"btn-plain__text\">{E(teks)}</span><span class=\"btn-plain__arrow\"></span></span></button>");

    /// <summary>Pil status — warnanya dari rajawali.css berdasarkan data-status.</summary>
    public static IHtmlContent Pil(string status, bool kecil = false, string? teks = null)
    {
        var hidup = status is "Buka" or "Tutup Sementara" or "Dalam Perbaikan";
        return new HtmlString($"<span class=\"status-pill{(kecil ? " status-pill--kecil" : "")}\" data-status=\"{E(status)}\">" +
            $"{(hidup ? "<span class=\"titik-hidup\" aria-hidden=\"true\"></span>" : "")}{E(teks ?? status)}</span>");
    }

    /// <summary>Lambang sayap rajawali: dua sapuan biru, ekor oranye, titik ungu.</summary>
    public static IHtmlContent Lambang(int size = 40) => new HtmlString(
        $"<svg width=\"{size}\" height=\"{size}\" viewBox=\"0 0 48 48\" aria-hidden=\"true\">" +
        "<path d=\"M4 30 C10 14 22 8 44 6 C34 12 28 18 25 27 Z\" fill=\"#0040a0\"/>" +
        "<path d=\"M10 34 C16 24 24 20 38 19 C31 24 27 29 25 35 Z\" fill=\"#8fc0f2\"/>" +
        "<path d=\"M17 38 L25 35 L23 44 Z\" fill=\"#f1792e\"/><circle cx=\"33\" cy=\"12.5\" r=\"2.2\" fill=\"#9b1fbf\"/></svg>");

    /// <summary>Kunci merek: lambang + "rajawali" + nama taman (+ label sistem).</summary>
    public static IHtmlContent Merek(int size = 40, bool label = true) => new HtmlString(
        $"<span class=\"raja-brand\">{Lambang(size)}" +
        "<span style=\"display:flex;flex-direction:column;line-height:1\">" +
        $"<span style=\"font-weight:700;font-size:{size * 0.5}px;letter-spacing:-.02em;color:var(--color-black)\">rajawali</span>" +
        $"<span style=\"font-size:{size * 0.22}px;letter-spacing:.14em;text-transform:uppercase;color:var(--color-brand-7);margin-top:3px;font-weight:600\">Nusa Adventure Park</span></span>" +
        (label ? "<span class=\"raja-brand__label\"><b>Sistem Operasional Wahana</b>Inspeksi · Kerusakan · Status</span>" : "") +
        "</span>");

    const string N = "#0b2036";
    const string G = "fill=\"none\" stroke=\"#0b2036\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"";

    static readonly Dictionary<string, string> Ikon = new()
    {
        ["bianglala"] = $"<circle cx=\"16\" cy=\"13\" r=\"9\" {G}/><circle cx=\"16\" cy=\"13\" r=\"2\" fill=\"#f1792e\"/><path d=\"M16 4v18M7 13h18M9.6 6.6l12.8 12.8M22.4 6.6 9.6 19.4\" {G} stroke-width=\"1.2\"/><path d=\"M11 29l5-16 5 16M8 29h16\" {G}/>",
        ["coaster"] = $"<path d=\"M3 26c5 0 5-16 11-16s4 12 8 12 4-9 7-9\" {G}/><rect x=\"10\" y=\"7\" width=\"7\" height=\"4.5\" rx=\"1.5\" fill=\"#0040a0\" transform=\"rotate(-8 13 9)\"/><path d=\"M6 26v4M14 12v18M22 22v8M29 14v16\" {G} stroke-width=\"1.2\"/>",
        ["ayun"] = $"<path d=\"M16 4l-9 22M16 4l9 22M5 29h22\" {G}/><path d=\"M16 4l7 11\" {G}/><circle cx=\"23.5\" cy=\"16.5\" r=\"3.5\" fill=\"#9b1fbf\"/>",
        ["menara"] = $"<path d=\"M13 29V5h6v24M9 29h14M16 2v3\" {G}/><rect x=\"10\" y=\"15\" width=\"12\" height=\"4\" rx=\"1.5\" fill=\"#f1792e\"/><path d=\"M8 20l-2 3M24 20l2 3\" {G} stroke-width=\"1.2\"/>",
        ["kereta"] = $"<rect x=\"4\" y=\"11\" width=\"11\" height=\"11\" rx=\"2\" {G}/><rect x=\"17\" y=\"13\" width=\"11\" height=\"9\" rx=\"2\" fill=\"#8fc0f2\" stroke=\"{N}\" stroke-width=\"2\"/><path d=\"M7 15h5M15 19h2\" {G}/><circle cx=\"8\" cy=\"25\" r=\"2\" {G}/><circle cx=\"21\" cy=\"25\" r=\"2\" {G}/><path d=\"M2 28h28\" {G}/>",
        ["komidi"] = $"<path d=\"M4 11l12-7 12 7z\" fill=\"#ffd23f\" stroke=\"{N}\" stroke-width=\"2\" stroke-linejoin=\"round\"/><path d=\"M6 11v15M26 11v15M16 11v15M3 27h26\" {G}/><path d=\"M9 18c1-2 4-2 4 0v3\" {G} stroke-width=\"1.5\"/><path d=\"M19 16c1-2 4-2 4 0v3\" {G} stroke-width=\"1.5\"/>",
        ["cangkir"] = $"<path d=\"M6 12h15v6a7 7 0 0 1-7 7h-1a7 7 0 0 1-7-7z\" fill=\"#8fc0f2\" stroke=\"{N}\" stroke-width=\"2\" stroke-linejoin=\"round\"/><path d=\"M21 14h2a3 3 0 0 1 0 6h-2.5\" {G}/><ellipse cx=\"15\" cy=\"28\" rx=\"12\" ry=\"2\" {G}/><path d=\"M11 4c-1 2 1 3 0 5M16 4c-1 2 1 3 0 5\" {G} stroke-width=\"1.4\"/>",
        ["kapal"] = $"<path d=\"M4 19h24l-4 7H8z\" fill=\"#0040a0\" stroke=\"{N}\" stroke-width=\"2\" stroke-linejoin=\"round\"/><path d=\"M16 19V4M16 5l8 9h-8\" {G}/><path d=\"M2 29c3 0 3-2 6-2s3 2 6 2 3-2 6-2 3 2 6 2\" {G} stroke-width=\"1.5\"/>",
        ["minicoaster"] = $"<path d=\"M3 24c4 0 6-8 10-8s5 6 9 6 5-4 7-4\" {G}/><rect x=\"9\" y=\"12\" width=\"7\" height=\"4.5\" rx=\"2\" fill=\"#ffd23f\" stroke=\"{N}\" stroke-width=\"1.5\"/><circle cx=\"11\" cy=\"17.5\" r=\"1.2\" fill=\"{N}\"/><circle cx=\"14.5\" cy=\"17.5\" r=\"1.2\" fill=\"{N}\"/><path d=\"M4 29h24\" {G}/>",
        ["balon"] = $"<path d=\"M16 3a9 9 0 0 0-9 9c0 5 5 8 7 10h4c2-2 7-5 7-10a9 9 0 0 0-9-9z\" fill=\"#c58be0\" stroke=\"{N}\" stroke-width=\"2\"/><path d=\"M16 3c-3 3-3 16 0 19M16 3c3 3 3 16 0 19\" {G} stroke-width=\"1.2\"/><path d=\"M14 22l-1 4M18 22l1 4\" {G} stroke-width=\"1.4\"/><rect x=\"12\" y=\"26\" width=\"8\" height=\"4\" rx=\"1\" {G}/>",
        ["arung"] = $"<ellipse cx=\"16\" cy=\"18\" rx=\"10\" ry=\"4.5\" fill=\"#f1792e\" stroke=\"{N}\" stroke-width=\"2\"/><ellipse cx=\"16\" cy=\"17\" rx=\"5.5\" ry=\"2\" {G} stroke-width=\"1.4\"/><path d=\"M2 26c3 0 3-2 6-2s3 2 6 2 3-2 6-2 3 2 6 2 3-2 4-2\" {G} stroke-width=\"1.5\"/><path d=\"M22 9l4-4\" {G}/>",
        ["seluncur"] = $"<path d=\"M6 28V6h5M6 12h5M6 18h5\" {G}/><path d=\"M11 6c6 0 4 10 9 14s8 3 9 8\" fill=\"none\" stroke=\"#0040a0\" stroke-width=\"3\" stroke-linecap=\"round\"/><path d=\"M18 29c2 0 2-1.5 4-1.5s2 1.5 4 1.5\" {G} stroke-width=\"1.5\"/>",
    };
    static readonly Dictionary<string, string> PerWahana = new()
    {
        ["W01"] = "bianglala", ["W02"] = "coaster", ["W03"] = "ayun", ["W04"] = "menara", ["W05"] = "kereta", ["W06"] = "komidi",
        ["W07"] = "cangkir", ["W08"] = "kapal", ["W09"] = "minicoaster", ["W10"] = "balon", ["W11"] = "arung", ["W12"] = "seluncur",
    };
    static readonly Dictionary<string, string> PerKategori = new() { ["Ekstrem"] = "coaster", ["Keluarga"] = "bianglala", ["Anak"] = "komidi", ["Air"] = "arung" };

    /// <summary>Ikon garis wahana; wahana di luar W01–W12 jatuh ke ikon kategorinya.</summary>
    public static IHtmlContent IkonWahana(string id, string? kategori = null, int size = 32)
    {
        var k = PerWahana.GetValueOrDefault(id) ?? PerKategori.GetValueOrDefault(kategori ?? "") ?? "bianglala";
        return new HtmlString($"<svg width=\"{size}\" height=\"{size}\" viewBox=\"0 0 32 32\" aria-hidden=\"true\">{Ikon[k]}</svg>");
    }
}
