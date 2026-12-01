// Arayuzun ana mantigi: sistem listesi, sorgu akisi, cevap kartlari, karsilastirma,
// ortak cevap, geri bildirim, gecmis ve istatistik ekranlari.

import { getJSON, postJSON, streamQuery } from "./api.js";
import { icons } from "./icons.js";
import { renderMarkdown } from "./markdown.js";

const $ = (id) => document.getElementById(id);

const EXAMPLES = [
  "Yapay zekâ eğitimde nasıl kullanılabilir?",
  "Bugün Düzce'de hava kaç derece?",
  "Kuantum bilgisayar nedir? Basitçe anlat.",
  "Güneş enerjisinin avantajları ve dezavantajları nelerdir?",
];

const RESPONSE_STATUS = {
  success: { label: "Başarılı", cls: "success" },
  timeout: { label: "Zaman aşımı", cls: "fail" },
  rate_limited: { label: "Kota doldu", cls: "limit" },
  payment_required: { label: "Abonelik gerekli", cls: "limit" },
  auth_error: { label: "Anahtar hatası", cls: "fail" },
  connection_error: { label: "Bağlantı yok", cls: "fail" },
  empty: { label: "Boş cevap", cls: "limit" },
  not_configured: { label: "Yapılandırılmamış", cls: "fail" },
  error: { label: "Hata", cls: "fail" },
};

const HEALTH_DOT = {
  ok: "ok", warning: "warning", rate_limited: "warning", payment_required: "warning",
  missing_key: "muted", disabled: "muted",
  auth_error: "error", connection_error: "error", timeout: "error", error: "error",
};

// ------------------------------------------------------------------ durum

const state = {
  providers: [],
  health: new Map(),            // id -> {status, text, ms}
  maxChars: 4000,
  turnedOff: loadSet("kapaliSistemler"),   // kullanicinin kapattiklari (tarayicida hatirlanir)
  sessionOff: new Set(),        // baglanti testi basarisiz olanlar (sadece bu oturum)
  running: false,
  current: null,                // { queryId, total, done, ok, startedAt, timer }
};

function loadSet(key) {
  try { return new Set(JSON.parse(localStorage.getItem(key) || "[]")); } catch { return new Set(); }
}

function saveSet(key, set) {
  try { localStorage.setItem(key, JSON.stringify([...set])); } catch { /* depolama kapali olabilir */ }
}

// ------------------------------------------------------------------ yardimcilar

function el(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined && text !== null) node.textContent = text;
  return node;
}

function html(tag, className, markup) {
  const node = el(tag, className);
  node.innerHTML = markup;   // yalnizca guvenli icerik (ikonlar, renderMarkdown ciktisi)
  return node;
}

const fmtSec = (ms) =>
  ms == null ? "" : (ms / 1000).toLocaleString("tr-TR", { minimumFractionDigits: 1, maximumFractionDigits: 1 }) + " sn";

function fmtDate(value) {
  const d = new Date(String(value).replace(" ", "T"));
  return isNaN(d) ? value : d.toLocaleString("tr-TR", { dateStyle: "medium", timeStyle: "short" });
}

function initial(name) {
  const inParens = name.match(/\(([^)]+)\)/);
  const word = inParens ? inParens[1] : name.trim().split(/\s+/).pop();
  return (word[0] || "?").toUpperCase();
}

function providerInfo(idOrName) {
  return state.providers.find((p) => p.id === idOrName || p.name === idOrName);
}

function colorOf(idOrName) {
  return providerInfo(idOrName)?.color || "#7c8aa5";
}

function avatar(name, color, size = "") {
  const node = el("span", size ? `avatar ${size}` : "avatar", initial(name));
  node.style.setProperty("--c", color);
  node.setAttribute("aria-hidden", "true");
  return node;
}

function sourceChip(name) {
  const chip = el("span", "src-chip");
  chip.style.setProperty("--c", colorOf(name));
  chip.append(avatar(name, colorOf(name), "sm"), document.createTextNode(name));
  return chip;
}

let toastTimer;
function toast(message, isError = false) {
  const box = $("toast");
  box.textContent = message;
  box.classList.toggle("error", isError);
  box.classList.add("show");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => box.classList.remove("show"), 2600);
}

function setBusy(button, busy) {
  button.disabled = busy;
  button.classList.toggle("busy", busy);
}

async function copyText(text) {
  try {
    await navigator.clipboard.writeText(text);
    toast("Panoya kopyalandı");
  } catch {
    toast("Kopyalanamadı", true);
  }
}

// ------------------------------------------------------------------ tema ve sekmeler

function currentTheme() {
  const set = document.documentElement.dataset.theme;
  if (set) return set;
  return matchMedia("(prefers-color-scheme: light)").matches ? "light" : "dark";
}

function paintThemeButton() {
  $("theme-toggle").innerHTML = currentTheme() === "dark" ? icons.sun : icons.moon;
}

$("theme-toggle").addEventListener("click", () => {
  const next = currentTheme() === "dark" ? "light" : "dark";
  document.documentElement.dataset.theme = next;
  try { localStorage.setItem("tema", next); } catch { /* yok say */ }
  paintThemeButton();
});

function switchTab(name) {
  document.querySelectorAll(".tab").forEach((t) => t.classList.toggle("active", t.dataset.tab === name));
  document.querySelectorAll(".view").forEach((v) => v.classList.toggle("active", v.id === `view-${name}`));
  if (name === "history") loadHistory();
  if (name === "feedback") loadFeedbackView();
  window.scrollTo({ top: 0, behavior: "smooth" });
}

document.querySelectorAll(".tab").forEach((t) => t.addEventListener("click", () => switchTab(t.dataset.tab)));
document.querySelector("[data-tab-link]").addEventListener("click", (e) => {
  e.preventDefault();
  switchTab("ask");
});

// ------------------------------------------------------------------ sistemler

const isUsable = (p) => p.status === "configured" || p.status === "no_key_needed";
const isActive = (p) => isUsable(p) && !state.turnedOff.has(p.id) && !state.sessionOff.has(p.id);
const activeProviders = () => state.providers.filter(isActive);

function dotClass(p) {
  const h = state.health.get(p.id);
  if (h) return HEALTH_DOT[h.status] || "muted";
  return isUsable(p) ? "checking" : "muted";
}

function toggleProvider(p) {
  if (isActive(p)) {
    state.turnedOff.add(p.id);
  } else {
    state.turnedOff.delete(p.id);
    state.sessionOff.delete(p.id);
  }
  saveSet("kapaliSistemler", state.turnedOff);
  renderProviders();
}

function renderProviders() {
  const list = $("provider-list");
  list.replaceChildren();
  for (const p of state.providers) {
    const usable = isUsable(p);
    const active = isActive(p);
    const pill = el("button", `pill ${active ? "on" : "off"}`);
    pill.type = "button";
    pill.disabled = !usable;
    pill.style.setProperty("--c", p.color);
    pill.setAttribute("aria-pressed", String(active));
    const health = state.health.get(p.id);
    pill.title = `${p.name} — ${health ? health.text : p.status_text}` +
      (usable ? (active ? "\nBu sorguda kullanılacak (çıkarmak için tıklayın)" : "\nBu sorgudan çıkarıldı (eklemek için tıklayın)") : "");

    const text = el("span", "pill-text");
    const title = el("strong", null, p.name);
    text.append(title, el("small", null, usable ? p.model : p.status_text));
    pill.append(avatar(p.name, p.color), text);
    if (p.paid) pill.append(el("span", "paid-tag", "Ücretli"));
    pill.append(el("i", `dot ${dotClass(p)}`));
    pill.addEventListener("click", () => toggleProvider(p));
    list.append(pill);
  }
  updateProviderSummary();
}

function updateProviderSummary() {
  const usable = state.providers.filter(isUsable).length;
  const connected = [...state.health.values()].filter((h) => h.status === "ok").length;
  const active = activeProviders().length;
  const parts = [`${state.providers.length} sistem tanımlı`, `${usable} tanesinin ayarı tamam`];
  if (state.health.size) parts.push(`${connected} tanesi bağlı`);
  $("provider-summary").textContent = parts.join(" · ");
  $("active-count").textContent = active ? `${active} yapay zekâ cevap verecek` : "Aktif sistem yok";
}

async function runHealthCheck() {
  const button = $("health-button");
  setBusy(button, true);
  state.health.clear();
  renderProviders();
  try {
    const data = await getJSON("/api/health");
    for (const h of data.providers) {
      state.health.set(h.id, h);
      // Baglanamayan sistemleri bu oturumda varsayilan olarak sorgudan cikar
      if (["auth_error", "connection_error"].includes(h.status)) state.sessionOff.add(h.id);
    }
  } catch (err) {
    toast("Bağlantı testi yapılamadı: " + err.message, true);
  } finally {
    setBusy(button, false);
    renderProviders();
  }
}

$("health-button").addEventListener("click", runHealthCheck);

// ------------------------------------------------------------------ soru kutusu

function renderExamples() {
  const box = $("examples");
  for (const q of EXAMPLES) {
    const chip = el("button", "chip", q);
    chip.type = "button";
    chip.addEventListener("click", () => {
      $("question").value = q;
      updateCounter();
      $("question").focus();
    });
    box.append(chip);
  }
}

function updateCounter() {
  const length = $("question").value.length;
  const counter = $("char-counter");
  counter.textContent = `${length.toLocaleString("tr-TR")} / ${state.maxChars.toLocaleString("tr-TR")}`;
  counter.classList.toggle("over-limit", length > state.maxChars);
}

function showError(message) {
  const box = $("error-box");
  box.textContent = message;
  box.hidden = !message;
}

$("question").addEventListener("input", updateCounter);
$("question").addEventListener("keydown", (e) => {
  if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) {
    e.preventDefault();
    $("question-form").requestSubmit();
  }
});
$("question-form").addEventListener("submit", (e) => {
  e.preventDefault();
  sendQuestion();
});

// ------------------------------------------------------------------ sorgu akisi

async function sendQuestion() {
  if (state.running) return;
  const question = $("question").value.trim();
  if (!question) return showError("Lütfen bir soru yazın. Boş soru gönderilemez.");
  if (question.length > state.maxChars) {
    return showError(`Soru en fazla ${state.maxChars} karakter olabilir (şu an ${question.length}).`);
  }
  const providers = activeProviders();
  if (!providers.length) {
    return showError("Bu sorguda kullanılacak yapay zekâ sistemi yok. .env dosyasına API anahtarı ekleyin " +
      "veya kapattığınız sistemleri yukarıdan yeniden açın.");
  }

  showError("");
  state.running = true;
  setBusy($("send-button"), true);
  prepareResults(question, providers, "Az önce soruldu");
  startTimer();

  try {
    await streamQuery({ question, providers: providers.map((p) => p.id) }, handleEvent);
  } catch (err) {
    showError("Sorgu tamamlanamadı: " + err.message);
    markPendingAsFailed("Sunucu bağlantısı kesildi.");
  } finally {
    stopTimer();
    state.running = false;
    setBusy($("send-button"), false);
  }
}

function handleEvent(event) {
  switch (event.type) {
    case "start":
      state.current.queryId = event.query_id;
      break;
    case "response":
      fillAnswerCard(event);
      advanceProgress(event);
      break;
    case "summary_start":
      showSummaryLoading("Bütün cevaplar geldi. Merkezi sistem cevapları karşılaştırıyor…");
      break;
    case "summary":
      renderComparison(event);
      renderSummary(event);
      break;
    case "done":
      toast("Sorgu tamamlandı");
      break;
  }
}

function prepareResults(question, providers, meta) {
  $("results").hidden = false;
  $("asked-question").textContent = question;
  $("asked-meta").textContent = `${meta} · ${providers.length} yapay zekâya gönderildi`;
  $("general-comment").value = "";

  const grid = $("answer-grid");
  const bar = $("progress-bar");
  grid.replaceChildren();
  bar.replaceChildren();
  for (const p of providers) {
    grid.append(createPendingCard(p));
    const seg = el("span", "seg");
    seg.dataset.id = p.id;
    seg.style.setProperty("--c", p.color);
    seg.title = p.name;
    bar.append(seg);
  }
  state.current = { queryId: null, total: providers.length, done: 0, ok: 0, startedAt: performance.now(), timer: null };
  $("progress-text").textContent = `0 / ${providers.length} yapay zekâ cevap verdi`;
  $("progress-time").textContent = "";
  showSummaryLoading("Cevaplar toplanıyor. Hepsi gelince karşılaştırma başlayacak.");
  $("results").scrollIntoView({ behavior: "smooth", block: "start" });
}

function startTimer() {
  state.current.timer = setInterval(() => {
    const elapsed = performance.now() - state.current.startedAt;
    $("progress-time").textContent = fmtSec(elapsed);
    document.querySelectorAll(".answer-card.pending .timer").forEach((t) => { t.textContent = fmtSec(elapsed); });
  }, 100);
}

function stopTimer() {
  if (state.current?.timer) clearInterval(state.current.timer);
}

function advanceProgress(result) {
  const c = state.current;
  c.done += 1;
  if (result.status === "success") c.ok += 1;
  const seg = $("progress-bar").querySelector(`[data-id="${CSS.escape(result.provider_id)}"]`);
  if (seg) seg.classList.add(result.status === "success" ? "done" : "failed");
  $("progress-text").textContent = c.done < c.total
    ? `${c.done} / ${c.total} yapay zekâ cevap verdi`
    : `Bütün cevaplar geldi · ${c.ok} başarılı, ${c.total - c.ok} başarısız`;
}

function markPendingAsFailed(message) {
  document.querySelectorAll(".answer-card.pending").forEach((card) => {
    fillAnswerCard({
      provider_id: card.dataset.id, provider_name: card.dataset.name, model: card.dataset.model,
      status: "connection_error", error: message, duration_ms: null,
    });
  });
}

// ------------------------------------------------------------------ cevap kartlari

function cardShell(p) {
  const card = el("article", "answer-card");
  card.id = `card-${p.id}`;
  card.dataset.id = p.id;
  card.dataset.name = p.name;
  card.dataset.model = p.model;
  card.style.setProperty("--c", p.color);

  const head = el("div", "card-head");
  const title = el("div", "card-title");
  title.append(el("strong", null, p.name), el("code", null, p.model));
  head.append(avatar(p.name, p.color), title);
  card.append(head);
  return card;
}

function createPendingCard(p) {
  const card = cardShell(p);
  card.classList.add("pending");
  const status = el("span", "status pending");
  status.append(el("i", "dot checking"), el("span", "timer", "0,0 sn"));
  card.querySelector(".card-head").append(status);
  const body = el("div", "card-body");
  body.append(html("div", "skeleton", "<i></i><i></i><i></i><i></i>"));
  card.append(body);
  return card;
}

function fillAnswerCard(r) {
  const p = {
    id: r.provider_id, name: r.provider_name, color: r.color || colorOf(r.provider_id),
    model: r.fallback_used ? `${r.model} (yedek model)` : r.model,
  };
  const card = cardShell(p);
  const info = RESPONSE_STATUS[r.status] || RESPONSE_STATUS.error;
  const status = el("span", `status ${info.cls}`);
  if (r.status === "success") status.innerHTML = icons.check;
  status.append(document.createTextNode(info.label + (r.duration_ms != null ? ` · ${fmtSec(r.duration_ms)}` : "")));
  card.querySelector(".card-head").append(status);

  const body = el("div", "card-body");
  if (r.status === "success") {
    body.append(html("div", "markdown", renderMarkdown(r.answer)));
  } else {
    body.append(el("p", "error-text", r.error || "Bilinmeyen hata"));
  }
  card.append(body);

  if (r.status === "success") {
    const expand = el("button", "expand-btn", "Devamını göster");
    expand.type = "button";
    expand.hidden = true;
    expand.addEventListener("click", () => {
      const clamped = body.classList.toggle("clamped");
      expand.textContent = clamped ? "Devamını göster" : "Daha az göster";
    });
    card.append(expand);
    requestAnimationFrame(() => {
      if (body.scrollHeight > 380) {
        body.classList.add("clamped");
        expand.hidden = false;
      }
    });
    if (r.response_id) card.append(answerFeedback(r));
  }

  const old = $(`card-${r.provider_id}`);
  if (old) old.replaceWith(card);
  else $("answer-grid").append(card);
}

function feedbackButton(icon, label, extraClass = "") {
  const b = el("button", `fb-btn ${extraClass}`.trim());
  b.type = "button";
  b.innerHTML = icon;
  b.append(document.createTextNode(label));
  return b;
}

function answerFeedback(r) {
  const foot = el("div", "card-foot");
  const like = feedbackButton(icons.thumbsUp, "Beğen");
  const dislike = feedbackButton(icons.thumbsDown, "Beğenme");
  const wrong = feedbackButton(icons.alert, "Hatalı");
  const missing = feedbackButton(icons.puzzle, "Eksik");
  const copy = feedbackButton(icons.copy, "Kopyala", "push");

  const form = el("div", "fb-form");
  const input = el("input");
  input.maxLength = 2000;
  const save = el("button", "btn-secondary", "Kaydet");
  save.type = "button";
  form.append(input, save);
  let flag = null;

  const vote = async (value, button) => {
    try {
      await sendFeedback({ target: "response", response_id: r.response_id, vote: value });
      button.classList.add("active");
      like.disabled = dislike.disabled = true;
      toast("Geri bildiriminiz kaydedildi");
    } catch (err) {
      toast(err.message, true);
    }
  };

  const openForm = (which) => {
    flag = which;
    input.placeholder = which === "wrong"
      ? "Cevabın neresi hatalı? (isteğe bağlı)"
      : "Hangi bilgi eksik? (isteğe bağlı)";
    form.classList.add("open");
    input.focus();
  };

  like.addEventListener("click", () => vote(1, like));
  dislike.addEventListener("click", () => vote(-1, dislike));
  wrong.addEventListener("click", () => openForm("wrong"));
  missing.addEventListener("click", () => openForm("missing"));
  copy.addEventListener("click", () => copyText(r.answer));
  save.addEventListener("click", async () => {
    try {
      await sendFeedback({
        target: "response", response_id: r.response_id,
        is_wrong: flag === "wrong", is_missing: flag === "missing", comment: input.value,
      });
      (flag === "wrong" ? wrong : missing).classList.add("active");
      form.classList.remove("open");
      input.value = "";
      toast("Geri bildiriminiz kaydedildi");
    } catch (err) {
      toast(err.message, true);
    }
  });

  foot.append(like, dislike, wrong, missing, copy, form);
  return foot;
}

function sendFeedback(body) {
  return postJSON("/api/feedback", { query_id: state.current.queryId, ...body });
}

// ------------------------------------------------------------------ karsilastirma

function showSummaryLoading(text) {
  for (const id of ["comparison", "summary"]) {
    const box = $(id);
    box.replaceChildren();
    const card = el("div", "glass loading-card");
    card.append(el("span", "orb"), el("p", "muted", text));
    box.append(card);
  }
}

function notice(container, kind, message) {
  container.replaceChildren(el("div", `alert alert-${kind}`, message));
}

function gauge(score) {
  const r = 52;
  const circumference = 2 * Math.PI * r;
  const value = score ?? 0;
  const color = score == null ? "var(--muted)" : value >= 70 ? "var(--ok)" : value >= 40 ? "var(--warn)" : "var(--err)";
  const wrap = el("div", "gauge");
  wrap.innerHTML = `
    <svg viewBox="0 0 120 120" aria-hidden="true">
      <circle class="track" cx="60" cy="60" r="${r}" fill="none" stroke-width="10"/>
      <circle class="value" cx="60" cy="60" r="${r}" fill="none" stroke-width="10" stroke-linecap="round"
        stroke="${color}" stroke-dasharray="${circumference}" stroke-dashoffset="${circumference}"/>
    </svg>`;
  const label = el("div", "gauge-label");
  label.append(el("b", null, score == null ? "—" : String(score)), el("span", null, "/ 100"));
  wrap.append(label);
  requestAnimationFrame(() => requestAnimationFrame(() => {
    wrap.querySelector(".value").style.strokeDashoffset = String(circumference * (1 - value / 100));
  }));
  return wrap;
}

function miniKpi(value, label, kind) {
  const box = el("div", `mini-kpi ${kind}`);
  box.append(el("b", null, String(value)), el("span", null, label));
  return box;
}

function titled(tag, icon, text) {
  const node = el(tag);
  node.innerHTML = icon;
  node.append(document.createTextNode(text));
  return node;
}

function renderComparison(summary) {
  const box = $("comparison");
  if (summary.status !== "success" || !summary.comparison) {
    const kind = summary.status === "skipped" ? "warn" : "error";
    return notice(box, kind, summary.error || "Karşılaştırma yapılamadı.");
  }
  const c = summary.comparison;
  const used = summary.used_providers || [];
  box.replaceChildren();

  // Ust kisim: tutarlilik gostergesi + sayilar
  const top = el("div", "compare-top");
  const gaugeCard = el("div", "glass gauge-card");
  gaugeCard.append(gauge(c.tutarlilik?.puan ?? null), el("strong", null, "Tutarlılık puanı"),
    el("p", "muted small", c.tutarlilik?.aciklama || ""));
  const kpis = el("div", "mini-kpis");
  kpis.append(
    miniKpi(c.ortak_noktalar.length, "Ortak nokta", "k-ok"),
    miniKpi(c.farkli_gorusler.length, "Farklı görüş", "k-info"),
    miniKpi(c.celiskiler.length, "Çelişki", "k-err"),
    miniKpi(c.eksik_bilgiler.length, "Eksik bilgi", "k-warn"),
  );
  top.append(gaugeCard, kpis);
  box.append(top);

  // Kim neye katiliyor? (ortak noktalar x sistemler)
  if (c.ortak_noktalar.length && used.length) {
    const card = el("div", "glass");
    card.append(titled("h3", icons.check, " Hangi sistem hangi noktada hemfikir?"));
    const wrap = el("div", "table-wrap");
    const table = el("table", "matrix");
    const headRow = el("tr");
    headRow.append(el("th", null, "Ortak nokta"));
    for (const name of used) {
      const th = el("th");
      th.title = name;
      th.append(avatar(name, colorOf(name), "sm"));
      headRow.append(th);
    }
    table.append(el("thead"), el("tbody"));
    table.tHead.append(headRow);
    for (const item of c.ortak_noktalar) {
      const row = el("tr");
      row.append(el("td", null, item.madde));
      for (const name of used) {
        const td = el("td", "cell");
        if (item.destekleyenler.includes(name)) {
          const mark = el("span", "agree", "✓");
          mark.style.setProperty("--c", colorOf(name));
          mark.title = `${name} bu noktaya katılıyor`;
          td.append(mark);
        } else {
          const mark = el("span", "disagree");
          mark.title = `${name} bu noktadan bahsetmedi`;
          td.append(mark);
        }
        row.append(td);
      }
      table.tBodies[0].append(row);
    }
    wrap.append(table);
    card.append(wrap);
    box.append(card);
  }

  // Farkli gorusler, celiskiler, eksik bilgiler
  const grid = el("div", "compare-grid");

  const views = el("div", "glass");
  views.append(titled("h3", icons.split, " Farklı görüşler"));
  if (!c.farkli_gorusler.length) views.append(el("p", "empty-note", "Belirgin bir görüş farkı bulunmadı."));
  for (const item of c.farkli_gorusler) {
    const block = el("div", "list-item");
    block.append(el("strong", null, item.konu));
    for (const g of item.gorusler) {
      const row = el("div", "view-row");
      if (g.sistem) row.append(avatar(g.sistem, colorOf(g.sistem), "sm"));
      row.append(el("p", null, (g.sistem ? `${g.sistem}: ` : "") + g.gorus));
      block.append(row);
    }
    views.append(block);
  }

  const conflicts = el("div", "glass");
  conflicts.append(titled("h3", icons.zap, " Çelişkiler"));
  if (!c.celiskiler.length) conflicts.append(el("p", "empty-note", "Cevaplar arasında çelişki bulunmadı."));
  for (const item of c.celiskiler) {
    const block = el("div", "conflict");
    block.append(el("strong", null, item.konu || "Çelişki"), el("p", null, item.aciklama));
    const chips = el("div", "chips");
    item.sistemler.forEach((n) => chips.append(sourceChip(n)));
    block.append(chips);
    conflicts.append(block);
  }

  const gaps = el("div", "glass");
  gaps.append(titled("h3", icons.search, " Eksik bilgiler"));
  if (!c.eksik_bilgiler.length) gaps.append(el("p", "empty-note", "Belirgin bir eksik bulunmadı."));
  for (const item of c.eksik_bilgiler) {
    const row = el("div", "view-row list-item");
    if (item.sistem) row.append(avatar(item.sistem, colorOf(item.sistem), "sm"));
    row.append(el("p", null, (item.sistem ? `${item.sistem}: ` : "") + item.eksik));
    gaps.append(row);
  }

  grid.append(views, conflicts, gaps);
  box.append(grid);
}

// ------------------------------------------------------------------ ortak cevap

function renderSummary(summary) {
  const box = $("summary");
  if (summary.status !== "success") {
    const kind = summary.status === "skipped" ? "warn" : "error";
    return notice(box, kind, (summary.error || "Ortak cevap oluşturulamadı.") +
      " Yapay zekâların tekil cevapları yukarıda görüntülenmeye devam ediyor.");
  }
  const used = summary.used_providers || [];
  const missing = summary.missing_providers || [];

  const outer = el("article", "summary-card");
  const inner = el("div", "summary-inner");
  const head = el("div", "summary-head");
  head.append(html("span", "spark", icons.sparkles), el("h3", null, "Ortak Cevap"));
  const copy = feedbackButton(icons.copy, "Kopyala");
  copy.addEventListener("click", () => copyText(summary.final_answer));
  head.append(copy);
  inner.append(head);

  if (missing.length) {
    inner.append(el("div", "alert alert-warn",
      `Bu ortak cevap ${used.length + missing.length} sistemden ${used.length} tanesinin cevabıyla oluşturuldu. ` +
      `Cevap vermeyen: ${missing.join(", ")}.`));
  }

  inner.append(html("div", "markdown", renderMarkdown(summary.final_answer)));

  const meta = el("div", "summary-meta");
  const sources = el("div", "chips");
  sources.append(el("span", null, "Yararlanılan cevaplar:"));
  used.forEach((n) => sources.append(sourceChip(n)));
  meta.append(sources, el("span", null, `Oluşturan: ${summary.model || "—"}` +
    (summary.duration_ms ? ` · ${fmtSec(summary.duration_ms)}` : "")));
  inner.append(meta, ratingBox());

  outer.append(inner);
  box.replaceChildren(outer);
}

function ratingBox() {
  const box = el("div", "rating-box");
  box.append(el("strong", null, "Ortak cevabı puanlayın"));
  const stars = el("div", "stars");
  let rating = 0;
  const paint = () => stars.querySelectorAll(".star").forEach((s, i) => s.classList.toggle("on", i < rating));
  for (let i = 1; i <= 5; i++) {
    const star = el("button", "star", "★");
    star.type = "button";
    star.setAttribute("aria-label", `${i} yıldız`);
    star.addEventListener("click", () => { rating = i; paint(); });
    stars.append(star);
  }
  const comment = el("textarea");
  comment.rows = 2;
  comment.maxLength = 2000;
  comment.placeholder = "Ortak cevap hakkındaki yorumunuz (isteğe bağlı)";
  const save = el("button", "btn-secondary", "Puanı kaydet");
  save.type = "button";
  save.addEventListener("click", async () => {
    if (!rating && !comment.value.trim()) return toast("Önce bir puan seçin veya yorum yazın", true);
    try {
      await sendFeedback({ target: "summary", rating: rating || null, comment: comment.value });
      save.disabled = true;
      save.textContent = "Kaydedildi";
      toast("Ortak cevap değerlendirmeniz kaydedildi");
    } catch (err) {
      toast(err.message, true);
    }
  });
  const row = el("div", "right");
  row.append(save);
  box.append(stars, comment, row);
  return box;
}

$("general-save").addEventListener("click", async () => {
  const comment = $("general-comment").value.trim();
  if (!comment) return toast("Lütfen bir değerlendirme yazın", true);
  if (!state.current?.queryId) return toast("Önce bir sorgu yapın", true);
  try {
    await sendFeedback({ target: "general", comment });
    $("general-comment").value = "";
    toast("Genel değerlendirmeniz kaydedildi");
  } catch (err) {
    toast(err.message, true);
  }
});

// ------------------------------------------------------------------ gecmis

function miniRing(success, total) {
  const ratio = total ? success / total : 0;
  const color = ratio >= 0.7 ? "var(--ok)" : ratio >= 0.4 ? "var(--warn)" : "var(--err)";
  const c = 2 * Math.PI * 18;
  return html("span", "ring-mini", `
    <svg viewBox="0 0 44 44" aria-hidden="true">
      <circle cx="22" cy="22" r="18" fill="none" stroke="var(--surface-2)" stroke-width="5"/>
      <circle cx="22" cy="22" r="18" fill="none" stroke="${color}" stroke-width="5" stroke-linecap="round"
        stroke-dasharray="${c}" stroke-dashoffset="${c * (1 - ratio)}" transform="rotate(-90 22 22)"/>
    </svg>`);
}

async function loadHistory() {
  const list = $("history-list");
  try {
    const data = await getJSON("/api/history");
    list.replaceChildren();
    if (!data.items.length) {
      list.append(el("div", "alert alert-info", "Henüz sorgu yapılmadı."));
      return;
    }
    for (const item of data.items) {
      const button = el("button", "glass history-item");
      button.type = "button";
      const main = el("div", "h-main");
      main.append(el("div", "h-q", item.question), el("span", "muted small", fmtDate(item.created_at)));
      const side = el("div", "h-side");
      side.append(el("span", "badge", `${item.success ?? 0} / ${item.total} cevap`));
      const s = item.summary_status;
      side.append(el("span", s === "success" ? "badge ok" : s === "error" ? "badge err" : "badge warn",
        s === "success" ? "Ortak cevap var" : s === "error" ? "Ortak cevap hatası" : "Ortak cevap yok"));
      button.append(miniRing(item.success ?? 0, item.total), main, side);
      button.addEventListener("click", () => openQuery(item.id));
      list.append(button);
    }
  } catch (err) {
    list.replaceChildren(el("div", "alert alert-error", "Geçmiş yüklenemedi: " + err.message));
  }
}

async function openQuery(id) {
  try {
    const q = await getJSON(`/api/history/${id}`);
    switchTab("ask");
    const providers = q.responses.map((r) => ({
      id: r.provider_id, name: r.provider_name, model: r.model, color: colorOf(r.provider_id),
    }));
    showError("");
    prepareResults(q.question, providers, `Geçmiş sorgu · ${fmtDate(q.created_at)}`);
    state.current.queryId = q.id;
    for (const r of q.responses) {
      fillAnswerCard(r);
      advanceProgress(r);
    }
    if (q.summary) {
      renderComparison(q.summary);
      renderSummary(q.summary);
    } else {
      notice($("comparison"), "info", "Bu sorgu için karşılaştırma kaydı bulunmuyor.");
      notice($("summary"), "info", "Bu sorgu için ortak cevap kaydı bulunmuyor.");
    }
  } catch (err) {
    toast("Sorgu açılamadı: " + err.message, true);
  }
}

// ------------------------------------------------------------------ geri bildirim ekrani

function kpi(value, label) {
  const box = el("div", "glass kpi");
  box.append(el("b", "grad-text", String(value)), el("span", null, label));
  return box;
}

async function loadFeedbackView() {
  try {
    const [stats, feedback] = await Promise.all([getJSON("/api/stats"), getJSON("/api/feedback")]);
    const providers = stats.providers;
    const total = providers.reduce((a, p) => a + p.total, 0);
    const success = providers.reduce((a, p) => a + (p.success || 0), 0);

    const kpis = $("kpis");
    kpis.replaceChildren(
      kpi(stats.totals.queries, "Toplam sorgu"),
      kpi(total ? `%${Math.round((success / total) * 100)}` : "—", "Genel cevap başarı oranı"),
      kpi(stats.summary_rating.avg_rating ? `${stats.summary_rating.avg_rating} ★` : "—",
        `Ortak cevap puanı (${stats.summary_rating.count} oy)`),
      kpi(stats.totals.feedback, "Toplam geri bildirim"),
    );

    const tableBox = $("stats-table");
    if (!providers.length) {
      tableBox.replaceChildren(el("p", "empty-note", "Henüz istatistik yok. Bir sorgu yaptıktan sonra burada görünecek."));
    } else {
      const table = el("table", "stats");
      table.innerHTML = "<thead><tr><th>Sistem</th><th>Başarı oranı</th><th>Ort. süre</th>" +
        "<th>Beğeni</th><th>Beğenmeme</th><th>Hatalı</th><th>Eksik</th></tr></thead><tbody></tbody>";
      for (const p of providers) {
        const rate = p.total ? Math.round(((p.success || 0) / p.total) * 100) : 0;
        const row = el("tr");
        const who = el("td");
        const whoBox = el("div", "who");
        whoBox.append(avatar(p.provider_name, colorOf(p.provider_id), "sm"), document.createTextNode(p.provider_name));
        who.append(whoBox);
        const rateCell = el("td");
        const barRow = el("div", "bar-row");
        const bar = el("div", "bar");
        bar.style.setProperty("--c", colorOf(p.provider_id));
        const fill = el("i");
        fill.style.width = `${rate}%`;
        bar.append(fill);
        barRow.append(bar, el("span", "small", `%${rate} (${p.success || 0}/${p.total})`));
        rateCell.append(barRow);
        row.append(who, rateCell, el("td", null, p.avg_ms ? fmtSec(p.avg_ms) : "—"),
          el("td", null, String(p.likes)), el("td", null, String(p.dislikes)),
          el("td", null, String(p.wrong)), el("td", null, String(p.missing)));
        table.tBodies[0].append(row);
      }
      tableBox.replaceChildren(table);
    }

    const list = $("feedback-list");
    list.replaceChildren();
    if (!feedback.items.length) {
      list.append(el("p", "empty-note", "Henüz geri bildirim yok."));
    }
    for (const f of feedback.items) {
      const item = el("div", "fb-item");
      const head = el("div", "fb-item-head");
      if (f.target === "response") {
        head.append(sourceChip(f.provider_name || "?"));
      } else {
        head.append(el("span", "badge", f.target === "summary" ? "Ortak cevap" : "Genel değerlendirme"));
      }
      if (f.vote === 1) head.append(el("span", "badge ok", "Beğendi"));
      if (f.vote === -1) head.append(el("span", "badge err", "Beğenmedi"));
      if (f.rating) head.append(el("span", "badge warn", "★".repeat(f.rating)));
      if (f.is_wrong) head.append(el("span", "badge err", "Hatalı"));
      if (f.is_missing) head.append(el("span", "badge warn", "Eksik"));
      head.append(el("span", "muted small", fmtDate(f.created_at)));
      item.append(head);
      if (f.comment) item.append(el("p", null, f.comment));
      item.append(el("p", "q", "Soru: " + f.question));
      list.append(item);
    }
  } catch (err) {
    $("kpis").replaceChildren(el("div", "alert alert-error", "İstatistikler yüklenemedi: " + err.message));
  }
}

// ------------------------------------------------------------------ baslangic

async function init() {
  paintThemeButton();
  renderExamples();
  try {
    const data = await getJSON("/api/config");
    state.providers = data.providers;
    state.maxChars = data.max_question_chars;
    $("question").maxLength = data.max_question_chars + 500; // sinir asimini kullaniciya gosterebilmek icin
    renderProviders();
    updateCounter();
    runHealthCheck();
  } catch (err) {
    $("provider-summary").textContent = "";
    showError("Sunucudan sistem listesi alınamadı: " + err.message);
  }
}

init();
