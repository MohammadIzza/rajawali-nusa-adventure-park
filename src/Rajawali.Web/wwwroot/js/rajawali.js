// RAJAWALI — perilaku klien di atas Metronic 7 (jQuery, toastr, SweetAlert2, ApexCharts dari plugins.bundle).
"use strict";
(function () {
  const $ = window.jQuery;
  const warna = { primary: "#6993FF", success: "#1BC5BD", info: "#8950FC", warning: "#FFA800", danger: "#F64E60", gray: "#B5B5C3" };

  /* ── toastr (bawaan Metronic) untuk pesan setelah aksi ───────────────────────────────────── */
  if (window.toastr) {
    toastr.options = { closeButton: true, progressBar: true, positionClass: "toast-top-right", timeOut: 5000, newestOnTop: true };
  }
  function toast(pesan, jenis) {
    if (!window.toastr) return;
    (toastr[jenis === "info" ? "info" : jenis === "galat" ? "error" : "success"])(pesan);
  }
  window.rajawaliToast = toast;

  /* ── FR-04: pemantau notifikasi (setiap 10 detik) → toast + isi dropdown lonceng ─────────── */
  function pemantau() {
    if (document.body.dataset.pantau !== "true") return;
    let terakhir = null;
    const wadah = document.querySelector("[data-daftar-notif]");
    const baruEl = document.querySelector("[data-lencana-baru]");
    const cincin = document.querySelector("[data-cincin]");
    const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));
    async function periksa() {
      try {
        const r = await fetch(`/api/notifikasi${terakhir ? `?sejak=${encodeURIComponent(terakhir)}` : ""}`, { cache: "no-store", headers: { Accept: "application/json" } });
        if (!r.ok) return;
        const d = await r.json();
        if (terakhir && d.baru.length) {
          d.baru.slice(0, 3).forEach((n) => toast(n.pesan, n.jenis === "Dibuka Kembali" ? "berhasil" : "info"));
          if (document.querySelector("[data-segarkan]")) setTimeout(() => location.reload(), 2500);
        }
        document.querySelectorAll('[data-lencana="notifikasi"]').forEach((l) => { l.textContent = d.belum; l.hidden = !d.belum; });
        if (baruEl) baruEl.textContent = `${d.belum} baru`;
        if (cincin) cincin.hidden = !d.belum;
        if (wadah) {
          wadah.innerHTML = d.daftar.length ? d.daftar.map((n) => {
            const w = n.jenis === "Dibuka Kembali" ? "success" : n.jenis === "Dalam Perbaikan" ? "info" : "warning";
            const ikon = n.jenis === "Dibuka Kembali" ? "flaticon2-check-mark" : n.jenis === "Dalam Perbaikan" ? "flaticon2-gear" : "flaticon2-bell-4";
            return `<a href="/wahana/${esc(n.wahanaId)}" class="navi-item"><div class="navi-link">
              <div class="navi-icon mr-2"><i class="${ikon} text-${w}"></i></div>
              <div class="navi-text"><div class="font-weight-bold">${esc(n.jenis)} · ${esc(n.wahana)}</div>
              <div class="text-muted">${esc(n.relatif)}</div></div></div></a>`;
          }).join("") : '<div class="text-center text-muted py-5">Belum ada notifikasi.</div>';
        }
        if (d.terbaru) terakhir = d.terbaru;
      } catch { /* jaringan putus sesaat — coba lagi di putaran berikutnya */ }
    }
    periksa();
    setInterval(periksa, 10000);
  }

  /* ── FR-01: pratinjau hasil checklist saat diisi ─────────────────────────────────────────── */
  function checklist() {
    const form = document.querySelector("[data-checklist]");
    if (!form) return;
    const prat = form.querySelector("[data-pratinjau]");
    const catatan = form.querySelector("[data-catatan]");
    const total = form.querySelectorAll("[data-item]").length;
    function sinkron() {
      form.querySelectorAll(".btn-group-toggle label").forEach((l) => l.classList.toggle("active", l.querySelector("input").checked));
      const dipilih = [...form.querySelectorAll("[data-item] input:checked")];
      const gagal = dipilih.filter((i) => i.value === "tidak").map((i) => i.closest("[data-item]").dataset.item);
      let kelas = "alert-light-primary", ikon = "flaticon2-information", teks;
      if (gagal.length) { kelas = "alert-light-danger"; ikon = "flaticon2-cancel"; teks = `<b>Tidak Layak</b> — ${gagal.join(", ")} tidak lolos. Wahana akan ditutup sementara.`; }
      else if (dipilih.length === total) { kelas = "alert-light-success"; ikon = "flaticon2-check-mark"; teks = "<b>Layak</b> — kelima item OK. Wahana boleh beroperasi."; }
      else teks = `${dipilih.length} dari ${total} item terisi.`;
      prat.className = `alert alert-custom ${kelas} mb-0`;
      prat.innerHTML = `<div class="alert-icon"><i class="${ikon}"></i></div><div class="alert-text">${teks}</div>`;
      if (catatan) catatan.hidden = !gagal.length;
    }
    form.addEventListener("change", sinkron);
    document.querySelector("[data-semua-ok]")?.addEventListener("click", () => {
      form.querySelectorAll('[data-item] input[value="ok"]').forEach((i) => (i.checked = true));
      sinkron();
    });
    sinkron();
  }

  /* ── Konfirmasi SweetAlert2 untuk aksi yang mengubah status ──────────────────────────────── */
  function konfirmasi() {
    document.querySelectorAll("form[data-konfirmasi]").forEach((f) => {
      f.addEventListener("submit", (e) => {
        if (f.dataset.dikonfirmasi || !window.Swal) return;
        e.preventDefault();
        Swal.fire({
          title: f.dataset.konfirmasi, text: f.dataset.konfirmasiTeks || "", icon: "question", showCancelButton: true,
          confirmButtonText: "Ya, lanjutkan", cancelButtonText: "Batal", reverseButtons: true,
          customClass: { confirmButton: "btn btn-primary font-weight-bold", cancelButton: "btn btn-light font-weight-bold" }, buttonsStyling: false,
        }).then((r) => { if (r.isConfirmed) { f.dataset.dikonfirmasi = "1"; f.requestSubmit ? f.requestSubmit() : f.submit(); } });
      });
    });
  }

  /* ── Tombol kirim: cegah klik ganda, tampilkan spinner Metronic ──────────────────────────── */
  function kirimSekali() {
    document.addEventListener("submit", (e) => {
      const f = e.target;
      if (!(f instanceof HTMLFormElement) || f.method.toLowerCase() !== "post" || e.defaultPrevented) return;
      if (f.dataset.terkirim) { e.preventDefault(); return; }
      f.dataset.terkirim = "1";
      f.querySelectorAll('button[type="submit"]').forEach((b) => b.classList.add("spinner", "spinner-white", "spinner-right"));
    });
  }

  /* ── Halaman masuk: tombol akun demo mengisi ID ──────────────────────────────────────────── */
  function akunDemo() {
    document.querySelectorAll("[data-isi-id]").forEach((b) => b.addEventListener("click", () => {
      const id = document.getElementById("id"), sandi = document.getElementById("sandi");
      id.value = b.dataset.isiId;
      if (b.dataset.isiSandi) sandi.value = b.dataset.isiSandi;
      // Tandai akun yang dipilih, lalu arahkan fokus ke tombol Masuk supaya cukup tekan Enter.
      document.querySelectorAll("[data-isi-id]").forEach((x) => x.classList.toggle("text-dark-75", x === b));
      (sandi.value ? id.form.querySelector('button[type="submit"]') : sandi).focus();
    }));
  }

  /* ── Admin: pilihan wahana hanya untuk peran operator ────────────────────────────────────── */
  function peranOperator() {
    document.querySelectorAll("[data-peran]").forEach((sel) => {
      const kotak = sel.form?.querySelector("[data-hanya-operator]");
      if (!kotak) return;
      const set = () => (kotak.hidden = sel.value !== "operator");
      sel.addEventListener("change", set); set();
    });
  }

  /* ── Grafik ApexCharts dari <script type="application/json" data-grafik> ─────────────────── */
  function grafik() {
    if (!window.ApexCharts) return;
    document.querySelectorAll("[data-grafik]").forEach((el) => {
      const cfg = JSON.parse(el.textContent);
      const target = document.getElementById(cfg.target);
      if (!target) return;
      const dasar = {
        chart: { fontFamily: "Poppins", toolbar: { show: false }, animations: { enabled: true, easing: "easeinout", speed: 800 } },
        dataLabels: { enabled: false }, legend: { position: "top", horizontalAlign: "left" },
        grid: { borderColor: "#ECF0F3", strokeDashArray: 4 },
        tooltip: { style: { fontSize: "12px" } },
      };
      if (cfg.jenis === "harian") {
        new ApexCharts(target, Object.assign(dasar, {
          series: [{ name: "Pengunjung", type: "column", data: cfg.pengunjung }, { name: "Wahana sempat tutup", type: "line", data: cfg.tutup }],
          chart: Object.assign(dasar.chart, { height: 320, type: "line" }),
          colors: [warna.primary, warna.danger], stroke: { width: [0, 3], curve: "straight" }, markers: { size: [0, 4] },
          plotOptions: { bar: { columnWidth: "45%", borderRadius: 4 } }, labels: cfg.label,
          yaxis: [{ title: { text: "Pengunjung" }, labels: { formatter: (v) => Math.round(v).toLocaleString("id-ID") } }, { opposite: true, title: { text: "Wahana" }, min: 0, forceNiceScale: true, labels: { formatter: (v) => Math.round(v) } }],
        })).render();
      } else if (cfg.jenis === "kerusakan") {
        new ApexCharts(target, Object.assign(dasar, {
          series: [{ name: "Laporan kerusakan", data: cfg.jumlah }, { name: "Downtime (jam)", data: cfg.jam }],
          chart: Object.assign(dasar.chart, { height: 380, type: "bar" }),
          colors: [warna.warning, warna.info], plotOptions: { bar: { horizontal: true, barHeight: "70%", borderRadius: 4 } },
          xaxis: { categories: cfg.label },
        })).render();
      } else if (cfg.jenis === "donat") {
        new ApexCharts(target, Object.assign(dasar, {
          series: cfg.nilai, labels: cfg.label, colors: [warna.success, warna.warning, warna.info],
          chart: Object.assign(dasar.chart, { height: 260, type: "donut" }), legend: { position: "bottom" },
          plotOptions: { pie: { donut: { size: "68%", labels: { show: true, total: { show: true, label: "Wahana" } } } } },
        })).render();
      }
    });
  }

  function mulai() {
    const t = document.body.dataset.toast;
    if (t) toast(t, document.body.dataset.toastJenis || "berhasil");
    pemantau(); checklist(); konfirmasi(); kirimSekali(); akunDemo(); peranOperator(); grafik();
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", mulai); else mulai();
})();
