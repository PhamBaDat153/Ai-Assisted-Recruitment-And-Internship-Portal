/* UEF Network (user-theme) — page interactions (no dependencies besides Bootstrap's bundle for dropdowns/modals) */
"use strict";

(function () {
  var $ = function (sel, root) { return (root || document).querySelector(sel); };
  var $$ = function (sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); };

  /* Toast ------------------------------------------------------------------ */
  var toastTimer;
  function toast(message) {
    var el = $(".ut-toast");
    if (!el) {
      el = document.createElement("div");
      el.className = "ut-toast";
      el.setAttribute("role", "status");
      el.setAttribute("aria-live", "polite");
      document.body.appendChild(el);
    }
    el.innerHTML = '<i class="bi bi-check-circle-fill" aria-hidden="true"></i><span></span>';
    el.querySelector("span").textContent = message;
    el.classList.add("is-show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.classList.remove("is-show"); }, 2400);
  }
  window.utToast = toast;

  /* Mobile rail ------------------------------------------------------------ */
  function setRail(open) {
    document.body.classList.toggle("ut-rail-open", open);
    $$("[data-rail-toggle]").forEach(function (b) { b.setAttribute("aria-expanded", String(open)); });
  }
  document.addEventListener("click", function (e) {
    if (e.target.closest("[data-rail-toggle]")) { setRail(!document.body.classList.contains("ut-rail-open")); }
    if (e.target.closest(".ut-rail-backdrop")) { setRail(false); }
  });
  document.addEventListener("keydown", function (e) { if (e.key === "Escape") { setRail(false); setAssistant(false); } });

  /* Chips & segmented controls (single choice per group) ------------------- */
  document.addEventListener("click", function (e) {
    var chip = e.target.closest(".ut-chips .ut-chip, .ut-segment button");
    if (!chip) return;
    var group = chip.parentElement;
    $$(".ut-chip, button", group).forEach(function (c) {
      c.classList.toggle("active", c === chip);
      c.setAttribute("aria-pressed", String(c === chip));
    });
    group.dispatchEvent(new CustomEvent("ut:change", { bubbles: true, detail: { value: chip.dataset.value || chip.textContent.trim() } }));
  });

  /* Toggle buttons: like / save / follow / bookmark ------------------------ */
  document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-toggle-press]");
    if (!btn) return;
    var on = btn.getAttribute("aria-pressed") !== "true";
    btn.setAttribute("aria-pressed", String(on));
    var icon = btn.querySelector("i");
    if (icon && btn.dataset.iconOn) {
      icon.className = "bi " + (on ? btn.dataset.iconOn : btn.dataset.iconOff);
    }
    var count = btn.querySelector("[data-count]");
    if (count) {
      var n = parseInt(count.textContent, 10) || 0;
      count.textContent = on ? n + 1 : Math.max(0, n - 1);
    }
    if (btn.dataset.toastOn && on) toast(btn.dataset.toastOn);
  });

  document.addEventListener("click", function (e) {
    var btn = e.target.closest(".ut-follow");
    if (!btn) return;
    var on = !btn.classList.contains("is-on");
    btn.classList.toggle("is-on", on);
    btn.innerHTML = on ? '<i class="bi bi-check-lg" aria-hidden="true"></i>' : '<i class="bi bi-plus-lg" aria-hidden="true"></i>';
    btn.setAttribute("aria-label", on ? "Bỏ theo dõi chủ đề" : "Theo dõi chủ đề");
  });

  /* One-shot action buttons ("Connect", "Save code", "Register") ------------ */
  document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-done-text]");
    if (!btn || btn.classList.contains("is-done")) return;
    btn.classList.add("is-done");
    btn.innerHTML = '<i class="bi bi-check2" aria-hidden="true"></i> ' + btn.dataset.doneText;
    if (btn.dataset.toast) toast(btn.dataset.toast);
  });

  /* Copy voucher code ------------------------------------------------------- */
  document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-copy]");
    if (!btn) return;
    var text = btn.dataset.copy;
    var done = function () { toast("Đã sao chép mã " + text); };
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(text).then(done, done);
    } else { done(); }
  });

  /* "See more" ------------------------------------------------------------- */
  document.addEventListener("click", function (e) {
    var btn = e.target.closest(".ut-see-more");
    if (!btn) return;
    var body = btn.previousElementSibling;
    var open = body.classList.toggle("is-open");
    btn.textContent = open ? "Thu gọn" : "Xem thêm";
  });

  /* Sub-tabs (profile) ----------------------------------------------------- */
  document.addEventListener("click", function (e) {
    var tab = e.target.closest(".ut-subtab");
    if (!tab) return;
    var bar = tab.parentElement;
    $$(".ut-subtab", bar).forEach(function (t) {
      var on = t === tab;
      t.classList.toggle("active", on);
      t.setAttribute("aria-selected", String(on));
      var panel = document.getElementById(t.getAttribute("aria-controls"));
      if (panel) panel.hidden = !on;
    });
  });

  /* Filterable lists -------------------------------------------------------
     <form data-filter-target="#jobList"> with inputs named after data-* keys
     on the items. Text inputs search the item's text. */
  $$("[data-filter-target]").forEach(function (form) {
    var list = $(form.dataset.filterTarget);
    if (!list) return;
    var items = $$("[data-item]", list);
    var countEl = $(form.dataset.filterCount || "#resultCount");
    var empty = $(form.dataset.filterEmpty || "#emptyState");

    function apply() {
      var shown = 0;
      var fields = $$("input, select", form);
      items.forEach(function (item) {
        var ok = fields.every(function (f) {
          var v = (f.value || "").trim().toLowerCase();
          if (!v || v === "all") return true;
          if (f.type === "search" || f.type === "text") return item.textContent.toLowerCase().indexOf(v) !== -1;
          var attr = (item.dataset[f.name] || "").toLowerCase();
          return attr.split(" ").indexOf(v) !== -1;
        });
        var chipGroup = form.dataset.chipGroup ? $(form.dataset.chipGroup) : null;
        if (ok && chipGroup) {
          var active = $(".ut-chip.active", chipGroup);
          var cv = active && active.dataset.value;
          if (cv && cv !== "all") ok = (item.dataset.category || "").split(" ").indexOf(cv) !== -1;
        }
        item.hidden = !ok;
        if (ok) shown++;
      });
      if (countEl) countEl.textContent = shown;
      if (empty) empty.hidden = shown !== 0;
    }

    form.addEventListener("input", apply);
    form.addEventListener("change", apply);
    form.addEventListener("submit", function (e) { e.preventDefault(); apply(); });
    form.addEventListener("reset", function () { setTimeout(apply, 0); });
    if (form.dataset.chipGroup) {
      var g = $(form.dataset.chipGroup);
      if (g) g.addEventListener("ut:change", apply);
    }
    apply();
  });

  /* Sort job cards ---------------------------------------------------------- */
  $$("[data-sort-target]").forEach(function (select) {
    select.addEventListener("change", function () {
      var list = $(select.dataset.sortTarget);
      var key = select.value;
      var items = $$("[data-item]", list);
      items.sort(function (a, b) {
        if (key === "deadline") return (a.dataset.deadline || "").localeCompare(b.dataset.deadline || "");
        if (key === "match") return (parseInt(b.dataset.match, 10) || 0) - (parseInt(a.dataset.match, 10) || 0);
        return (parseInt(a.dataset.order, 10) || 0) - (parseInt(b.dataset.order, 10) || 0);
      });
      items.forEach(function (i) { list.appendChild(i); });
    });
  });

  /* Forms that only show a confirmation in this static theme ---------------- */
  $$("form[data-demo-submit]").forEach(function (form) {
    form.addEventListener("submit", function (e) {
      e.preventDefault();
      if (!form.checkValidity()) { form.classList.add("was-validated"); return; }
      var modalEl = form.closest(".modal");
      if (modalEl && window.bootstrap) { window.bootstrap.Modal.getOrCreateInstance(modalEl).hide(); }
      toast(form.dataset.demoSubmit);
      if (form.dataset.redirect) { setTimeout(function () { window.location.href = form.dataset.redirect; }, 700); }
      form.reset();
      form.classList.remove("was-validated");
    });
  });

  /* Password visibility ----------------------------------------------------- */
  document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-toggle-password]");
    if (!btn) return;
    var input = btn.parentElement.querySelector("input");
    var show = input.type === "password";
    input.type = show ? "text" : "password";
    btn.innerHTML = show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
    btn.setAttribute("aria-label", show ? "Ẩn mật khẩu" : "Hiện mật khẩu");
  });

  /* CV dropzone ------------------------------------------------------------- */
  $$(".ut-dropzone").forEach(function (zone) {
    var input = zone.querySelector("input[type=file]");
    var label = zone.querySelector("[data-file-name]");
    function setFile(name) { if (label) label.textContent = name; toast("Đã tải CV lên — AI đang phân tích"); }
    zone.addEventListener("click", function (e) { if (e.target !== input && input) input.click(); });
    zone.addEventListener("keydown", function (e) { if ((e.key === "Enter" || e.key === " ") && input) { e.preventDefault(); input.click(); } });
    if (input) input.addEventListener("change", function () { if (input.files[0]) setFile(input.files[0].name); });
    ["dragenter", "dragover"].forEach(function (t) { zone.addEventListener(t, function (e) { e.preventDefault(); zone.classList.add("is-over"); }); });
    ["dragleave", "drop"].forEach(function (t) { zone.addEventListener(t, function (e) { e.preventDefault(); zone.classList.remove("is-over"); }); });
    zone.addEventListener("drop", function (e) { if (e.dataTransfer.files[0]) setFile(e.dataTransfer.files[0].name); });
  });

  /* Chat -------------------------------------------------------------------- */
  $$("[data-chat-form]").forEach(function (form) {
    form.addEventListener("submit", function (e) {
      e.preventDefault();
      var input = form.querySelector("input");
      var text = input.value.trim();
      if (!text) return;
      var body = $(form.dataset.chatForm);
      var msg = document.createElement("div");
      msg.className = "ut-msg is-me";
      msg.textContent = text;
      var time = document.createElement("time");
      var d = new Date();
      time.textContent = ("0" + d.getHours()).slice(-2) + ":" + ("0" + d.getMinutes()).slice(-2);
      msg.appendChild(time);
      body.appendChild(msg);
      body.scrollTop = body.scrollHeight;
      input.value = "";
    });
  });
  document.addEventListener("click", function (e) {
    var t = e.target.closest(".ut-thread");
    if (!t) return;
    $$(".ut-thread").forEach(function (x) { x.classList.toggle("active", x === t); });
    var name = $("[data-chat-name]");
    if (name) name.textContent = t.querySelector("strong").textContent;
  });

  /* Floating AI assistant --------------------------------------------------- */
  function setAssistant(open) {
    var panel = $(".ut-assistant");
    var fab = $(".ut-fab");
    if (!panel || !fab) return;
    panel.hidden = !open;
    fab.setAttribute("aria-expanded", String(open));
  }
  document.addEventListener("click", function (e) {
    if (e.target.closest(".ut-fab")) { var p = $(".ut-assistant"); setAssistant(p && p.hidden); }
    if (e.target.closest("[data-assistant-close]")) setAssistant(false);
  });
})();
