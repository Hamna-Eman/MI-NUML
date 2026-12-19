(function () {
  var $ = function (s, e) { return (e || document).querySelector(s); };
  var $$ = function (s, e) { return Array.prototype.slice.call((e || document).querySelectorAll(s)); };

  /* ---- toast (message comes from TempData via data-toast on <body>) ---- */
  function toast(t) {
    var e = $("#toast"); if (!e) return;
    e.textContent = t; e.className = "on";
    clearTimeout(toast.t); toast.t = setTimeout(function () { e.className = ""; }, 3200);
  }
  window.miToast = toast;
  if (document.body.dataset.toast) toast(document.body.dataset.toast);

  /* ---- pop-out menu ---- */
  var btn = $("#menuBtn"), menu = $("#menu");
  if (btn && menu) {
    btn.addEventListener("click", function (e) { e.stopPropagation(); menu.classList.toggle("on"); });
    document.addEventListener("click", function (e) { if (!e.target.closest("#menu")) menu.classList.remove("on"); });
    document.addEventListener("keydown", function (e) { if (e.key === "Escape") menu.classList.remove("on"); });
  }

  /* ---- landing page: smooth scroll + reveal on scroll ---- */
  $$("[data-go]").forEach(function (b) {
    b.addEventListener("click", function () {
      var t = document.getElementById(b.dataset.go); if (!t) return;
      var h = $("header") ? $("header").offsetHeight : 0;
      window.scrollTo({ top: t.getBoundingClientRect().top + window.scrollY - h - 16, behavior: "smooth" });
    });
  });
  if ("IntersectionObserver" in window) {
    var io = new IntersectionObserver(function (es) {
      es.forEach(function (e) { if (e.isIntersecting) e.target.classList.add("in"); });
    }, { threshold: .2 });
    $$(".rv").forEach(function (e) { io.observe(e); });
  } else { $$(".rv").forEach(function (e) { e.classList.add("in"); }); }

  /* ---- animated bars, columns and counters ---- */
  requestAnimationFrame(function () {
    setTimeout(function () {
      $$(".bar i[data-w]").forEach(function (i) { i.style.width = i.dataset.w; });
      $$("i[data-h2]").forEach(function (i) { i.style.height = i.dataset.h2; });
    }, 60);
  });
  $$("[data-n]").forEach(function (e) {
    var n = +e.dataset.n, t0 = performance.now();
    (function f(t) {
      var k = Math.min(1, (t - t0) / 900);
      e.textContent = Math.round(n * k);
      if (k < 1) requestAnimationFrame(f);
    })(t0);
  });

  /* ---- live table search ---- */
  var q = $("#q");
  if (q) q.addEventListener("input", function () {
    $$(".t tr").forEach(function (r, i) {
      if (i) r.style.display = r.textContent.toLowerCase().indexOf(q.value.toLowerCase()) > -1 ? "" : "none";
    });
  });
    /* ---- dismissible stock alert ---- */
    var dm = $("#dm");
    if (dm) dm.addEventListener("click", function () {
        var a = $(".alert"); if (!a) return;
        a.classList.add("out");
        a.addEventListener("animationend", function () { a.remove(); });
        setTimeout(function () { a.remove(); }, 400);   // fallback if animations are off
    });

  /* ---- print buttons ---- */
  $$("[data-print]").forEach(function (b) { b.addEventListener("click", function () { window.print(); }); });

  /* ---- clickable table rows ---- */
  $$("tr[data-href]").forEach(function (r) {
    r.addEventListener("click", function (e) {
      if (e.target.closest("a,button,form")) return;
      location.href = r.dataset.href;
    });
  });

  /* ---- profile picture: validate size and auto-submit ---- */
  var pi = $("#pi");
  if (pi) pi.addEventListener("change", function () {
    var f = pi.files[0]; if (!f) return;
    if (f.size > 2097152) { toast("Picture must be under 2 MB"); pi.value = ""; return; }
    pi.form.submit();
  });

  /* ---- Medico: "Analyze inventory" walkthrough ---- */
  var an = $("#an");
if (an) an.addEventListener("click", async function () {
  var msg = $("#steps");
  an.disabled = true;
  msg.textContent = "Getting the latest forecast…";
  try {
    var res = await fetch("/api/medico/forecast");
    if (res.status === 401) throw new Error("Please sign in again.");
    if (!res.ok) throw new Error("Forecast unavailable. Please try again.");
    var data = await res.json();

    data.forEach(function (f) {
      var row = $("tr[data-id='" + f.medicineId + "']");
      if (!row) return;
      row.cells[1].textContent = f.stock;
      row.cells[2].textContent = f.predictedDemand;
      var order = row.querySelector(".ord");
      if (order) order.textContent = "Order " + f.suggestedOrder;
      row.classList.toggle("hl", !!order && f.suggestedOrder > 0);
    });
    msg.textContent = "Forecast updated. You approve every order.";
          var n = $$("tr.hl").length, bub = $("#bub");
      if (bub) bub.textContent = n
        ? "I found " + n + " medicines that need restocking. Approve the orders below."
        : "Stock covers next month’s demand.";
  } catch (e) {
    msg.textContent = e.message;
  } finally {
    an.disabled = false;
  }
});
    /* ---- Medico: change medicine without reloading the page ---- */
    var med = $("#med"), fcTok = 0;
    if (med) med.addEventListener("change", async function () {
        var box = $("#fcbox"), msg = $("#fc-msg"), tok = ++fcTok;
        box.classList.add("busy");
        msg.textContent = "Analyzing…";
        try {
            var res = await fetch("/api/medico/forecast/summary?medicine=" + encodeURIComponent(med.value));
            if (!res.ok) throw new Error("bad response");
            var d = await res.json();
            if (tok !== fcTok) return;
            $("#fc-pred").textContent = d.predicted;
            $("#fc-name").textContent = d.name;
            $("#fc-stock").textContent = d.stock;
            $("#fc-sug").textContent = d.suggestedOrder;
            msg.textContent = "";
        } catch (e) {
            if (tok === fcTok) msg.textContent = "Forecast unavailable. Try again.";
        } finally {
            if (tok === fcTok) box.classList.remove("busy");
        }
    });
})();
