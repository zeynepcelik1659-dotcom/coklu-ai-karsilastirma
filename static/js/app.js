// Arayuz mantigi. API anahtarlari burada YOKTUR; tum yapay zeka istekleri sunucudan yapilir.

const STATUS_LABELS = {
  configured: { label: "Anahtar tanımlı", cls: "ok" },
  no_key_needed: { label: "Anahtar gerekmez", cls: "ok" },
  missing_key: { label: "Anahtar yok", cls: "muted" },
  disabled: { label: "Kapalı", cls: "muted" },
};

// Kullanicinin kapattigi sistemler tarayicida hatirlanir (varsayilan: hepsi acik).
const STORAGE_KEY = "kapaliSistemler";

const state = {
  providers: [],
  maxChars: 4000,
  turnedOff: loadTurnedOff(),
};

function loadTurnedOff() {
  try {
    return new Set(JSON.parse(localStorage.getItem(STORAGE_KEY) || "[]"));
  } catch {
    return new Set();
  }
}

function saveTurnedOff() {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify([...state.turnedOff]));
  } catch {
    // Tarayici depolamaya izin vermiyorsa secim sadece bu oturumda gecerli olur.
  }
}

function isUsable(provider) {
  return provider.status === "configured" || provider.status === "no_key_needed";
}

function el(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
}

function renderProviders() {
  const list = document.getElementById("provider-list");
  list.replaceChildren();

  for (const p of state.providers) {
    const usable = isUsable(p);
    const card = el("article", usable ? "provider" : "provider unusable");

    const top = el("div", "provider-top");
    top.append(el("h3", null, p.name));

    const toggle = el("label", "toggle");
    const checkbox = document.createElement("input");
    checkbox.type = "checkbox";
    checkbox.disabled = !usable;
    checkbox.checked = usable && !state.turnedOff.has(p.id);
    checkbox.addEventListener("change", () => {
      if (checkbox.checked) state.turnedOff.delete(p.id);
      else state.turnedOff.add(p.id);
      saveTurnedOff();
      updateSummary();
    });
    toggle.append(checkbox, document.createTextNode("Kullan"));
    top.append(toggle);

    const info = STATUS_LABELS[p.status] || { label: p.status, cls: "muted" };
    const badges = el("div", "badges");
    const statusBadge = el("span", "badge " + info.cls, info.label);
    statusBadge.title = p.status_text;
    badges.append(statusBadge);
    if (p.paid) badges.append(el("span", "badge paid", "Ücretli"));

    card.append(top, el("p", "company", p.company), el("code", "model", p.model), badges);
    list.append(card);
  }
  updateSummary();
}

function activeProviders() {
  return state.providers.filter((p) => isUsable(p) && !state.turnedOff.has(p.id));
}

function updateSummary() {
  const usable = state.providers.filter(isUsable).length;
  const active = activeProviders().length;
  document.getElementById("provider-summary").textContent =
    `${state.providers.length} sistemden ${usable} tanesinin ayarları tamam, ${active} tanesi bu sorguda kullanılacak`;
}

function updateCounter() {
  const length = document.getElementById("question").value.length;
  const counter = document.getElementById("char-counter");
  counter.textContent = `${length} / ${state.maxChars}`;
  counter.classList.toggle("over-limit", length > state.maxChars);
}

async function loadConfig() {
  try {
    const response = await fetch("/api/config");
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    const data = await response.json();
    state.providers = data.providers;
    state.maxChars = data.max_question_chars;
    renderProviders();
    updateCounter();
  } catch (err) {
    const box = document.getElementById("provider-error");
    box.textContent = "Sunucudan sistem listesi alınamadı: " + err.message;
    box.hidden = false;
    document.getElementById("provider-summary").textContent = "";
  }
}

document.getElementById("question").addEventListener("input", updateCounter);
document.getElementById("question-form").addEventListener("submit", (event) => {
  event.preventDefault(); // Soru gonderme 2. asamada eklenecek.
});

loadConfig();
