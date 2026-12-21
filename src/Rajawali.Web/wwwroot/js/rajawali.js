// RAJAWALI — perilaku klien. Port tanpa framework dari komponen React tema survei FSM:
// RevealOnScroll, ThemeReveal, SidebarNav (drawer + penanda memuat), Notifikasi (toast), ditambah
// pemantau notifikasi loket (FR-04), pratinjau hasil checklist (FR-01), dan hero halaman masuk.
(() => {
  "use strict";
  const kurangGerak = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  // power3.out — kurva animasi masuk tema.
  const KURVA = "cubic-bezier(0.215, 0.61, 0.355, 1)";

  /* ── RevealOnScroll: pasang .is-in pada [data-lg-reveal] saat masuk layar ───────────────── */
  function reveal() {
    const el = [...document.querySelectorAll("[data-lg-reveal]:not(.is-in)")];
    if (!el.length) return;
    if (kurangGerak || !("IntersectionObserver" in window)) return el.forEach((e) => e.classList.add("is-in"));
    const io = new IntersectionObserver((entri) => {
      for (const e of entri) if (e.isIntersecting) { e.target.classList.add("is-in"); io.unobserve(e.target); }
    }, { threshold: 0.05, rootMargin: "0px 0px -40px 0px" });
    el.forEach((e) => io.observe(e));
  }

  /* ── ThemeReveal: isi utama naik sambil memudar, judul menyusul ──────────────────────────── */
  function gerakMasuk() {
    if (kurangGerak || !Element.prototype.animate) return;
    document.querySelectorAll("main:not(.survey-login) > div, main:not(.survey-login) > section, main:not(.survey-login) > header").forEach((el, i) => {
      el.animate([{ transform: "translate3d(0, 24px, 0)", opacity: 0 }, { transform: "none", opacity: 1 }],
        { duration: 700, easing: KURVA, delay: Math.min(i, 6) * 60, fill: "backwards" });
    });
    document.querySelectorAll(".page-intro__title, .page-title").forEach((el) =>
      el.animate([{ transform: "translate3d(0, 18px, 0)" }, { transform: "none" }], { duration: 850, easing: KURVA }));
  }

  /* ── Sidebar: drawer ponsel + penanda "sedang memuat" pada tautan menu ───────────────────── */
  function sidebar() {
    const buka = document.querySelector("[data-drawer-buka]");
    const laci = document.getElementById("mobile-sidebar");
    if (buka && laci) {
      const set = (v) => {
        laci.hidden = !v;
        buka.setAttribute("aria-expanded", String(v));
        document.body.style.overflow = v ? "hidden" : "";
        if (v) laci.querySelector("a, button")?.focus();
      };
      buka.addEventListener("click", () => set(true));
      laci.querySelectorAll("[data-drawer-tutup]").forEach((b) => b.addEventListener("click", () => set(false)));
      document.addEventListener("keydown", (e) => { if (e.key === "Escape" && !laci.hidden) set(false); });
    }
    document.querySelectorAll(".survey-side .menu-link").forEach((a) =>
      a.addEventListener("click", (e) => {
        if (e.metaKey || e.ctrlKey || e.shiftKey || a.getAttribute("aria-current") === "page") return;
        a.querySelector(".menu-link__muat")?.classList.add("is-pending");
      }));
  }

  /* ── Toast (komponen Notifikasi tema) ────────────────────────────────────────────────────── */
  const LAMA_TAMPIL = 4200;
  function wadahToast() {
    let w = document.querySelector(".notifikasi");
    if (!w) {
      w = document.createElement("div");
      w.className = "notifikasi"; w.setAttribute("role", "status"); w.setAttribute("aria-live", "polite");
      document.body.appendChild(w);
    }
    return w;
  }
  function toast(pesan, jenis = "berhasil") {
    const w = wadahToast();
    while (w.children.length >= 3) w.firstElementChild.remove();
    const el = document.createElement("div");
    el.className = `notifikasi__item notifikasi__item--${jenis}`;
    el.innerHTML = `<span class="notifikasi__ikon" aria-hidden="true">${jenis === "berhasil" ? "✓" : "i"}</span>` +
      `<span class="notifikasi__pesan"></span><button type="button" class="notifikasi__tutup" aria-label="Tutup notifikasi">×</button>`;
    el.querySelector(".notifikasi__pesan").textContent = pesan;
    const tutup = () => { el.dataset.keluar = "true"; setTimeout(() => el.remove(), 260); };
    el.querySelector("button").addEventListener("click", tutup);
    w.appendChild(el);
    setTimeout(tutup, LAMA_TAMPIL);
  }
  window.rajawaliToast = toast;
  function toastAwal() {
    const t = document.body.dataset.toast;
    if (t) toast(t, document.body.dataset.toastJenis || "berhasil");
  }

  /* ── FR-04: pemantau notifikasi loket (setiap 10 detik) ──────────────────────────────────── */
  function pemantau() {
    if (document.body.dataset.pantau !== "true") return;
    let terakhir = null;
    const lencana = () => document.querySelector('[data-lencana="notifikasi"]');
    async function periksa() {
      try {
        const r = await fetch(`/api/notifikasi${terakhir ? `?sejak=${encodeURIComponent(terakhir)}` : ""}`, { cache: "no-store", headers: { Accept: "application/json" } });
        if (!r.ok) return;
        const d = await r.json();
        if (terakhir && d.baru.length) {
          d.baru.slice(0, 3).forEach((n) => toast(n.pesan, n.jenis === "Dibuka Kembali" ? "berhasil" : "info"));
          // Papan status dan daftar notifikasi ikut berubah: muat ulang bagian halaman saat ini.
          if (document.querySelector("[data-segarkan]")) setTimeout(() => location.reload(), 1600);
        }
        const l = lencana();
        if (l) { l.textContent = d.belum; l.hidden = !d.belum; }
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
    const prat = form.querySelector(".pratinjau-hasil");
    const catatan = form.querySelector("[data-catatan]");
    const total = form.querySelectorAll(".checklist__item").length;
    function hitung() {
      const dipilih = [...form.querySelectorAll(".checklist__pilih input:checked")];
      const gagal = dipilih.filter((i) => i.value === "tidak").map((i) => i.closest(".checklist__item").dataset.label);
      let hasil = "", teks;
      if (gagal.length) { hasil = "Tidak Layak"; teks = `<b>Tidak Layak</b> — ${gagal.join(", ")} tidak lolos. Wahana akan ditutup sementara.`; }
      else if (dipilih.length === total) { hasil = "Layak"; teks = "<b>Layak</b> — kelima item OK. Wahana boleh beroperasi."; }
      else teks = `${dipilih.length} dari ${total} item terisi.`;
      prat.dataset.hasil = hasil;
      prat.querySelector("span").innerHTML = teks;
      if (catatan) catatan.hidden = !gagal.length;
    }
    form.addEventListener("change", hitung);
    form.querySelector("[data-semua-ok]")?.addEventListener("click", () => {
      form.querySelectorAll('.checklist__pilih input[value="ok"]').forEach((i) => (i.checked = true));
      hitung();
    });
    hitung();
  }

  /* ── Hero halaman masuk: pasang data-siap satu frame setelah dilukis ─────────────────────── */
  function hero() {
    const h = document.querySelector(".hero-wahana");
    if (h) requestAnimationFrame(() => requestAnimationFrame(() => (h.dataset.siap = "true")));
  }

  /* ── Tombol kirim: cegah klik ganda dan beri tanda sedang diproses ───────────────────────── */
  function kirimSekali() {
    document.addEventListener("submit", (e) => {
      const f = e.target;
      if (!(f instanceof HTMLFormElement) || f.dataset.bebas !== undefined) return;
      if (f.dataset.terkirim) { e.preventDefault(); return; }
      f.dataset.terkirim = "1";
      f.querySelectorAll('button[type="submit"]').forEach((b) => {
        b.classList.add("btn-plain--disabled");
        const t = b.querySelector(".btn-plain__text");
        if (t && b.dataset.proses) t.textContent = b.dataset.proses;
      });
    });
  }

  /* ── Pilihan pada form admin: wahana hanya untuk peran operator ──────────────────────────── */
  function peranOperator() {
    document.querySelectorAll("[data-peran]").forEach((sel) => {
      const kotak = sel.form?.querySelector("[data-hanya-operator]");
      if (!kotak) return;
      const set = () => (kotak.hidden = sel.value !== "operator");
      sel.addEventListener("change", set); set();
    });
  }

  document.addEventListener("DOMContentLoaded", () => {
    reveal(); gerakMasuk(); sidebar(); toastAwal(); pemantau(); checklist(); hero(); kirimSekali(); peranOperator();
  });
})();
