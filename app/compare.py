"""Merkezi karsilastirma ve ortak cevap.

Butun cevaplar toplandiktan sonra calisir. Cevaplari tek bir yapay zekaya
(SUMMARY_PROVIDERS sirasina gore ilk calisan) verir ve ondan JSON formatinda
karsilastirma + ortak cevap ister. Yapay zekalar birbiriyle konusmaz;
bu adimi merkezi uygulama yonetir.
"""

import dataclasses
import json
import logging
import re
import time

import httpx

from app import config
from app.providers import ProviderError, ask

log = logging.getLogger("app")

MAX_CHARS_PER_ANSWER = 4000   # cok uzun cevaplar kirpilir (servis limitlerini asmamak icin)
SUMMARY_TIMEOUT = 120

SYSTEM = (
    "Sen tarafsız bir karşılaştırma uzmanısın. Sana bir soru ve farklı yapay zekâ "
    "sistemlerinin bu soruya verdiği bağımsız cevaplar verilecek. Cevapları karşılaştırıp "
    "tek bir ortak cevap yazacaksın. Yalnızca geçerli JSON döndür."
)

TEMPLATE = """SORU:
{question}

CEVAPLAR:
{answers}

GÖREVLER:
1. Cevapları karşılaştır: ortak noktalar, farklı görüşler, çelişkili bilgiler, eksik bilgiler ve tutarlılık.
2. Tek bir ortak cevap yaz. Kurallar:
   - Cevapların ortak noktalarını içersin ve önemli bilgiyi kaybetmesin.
   - Gereksiz tekrar içermesin.
   - Çelişkili bilgileri gizlemesin, açıkça belirtsin.
   - Farklı ama değerli görüşleri korusun.
   - Cevaplarda olmayan bir bilgiyi kesin gerçek gibi sunmasın.
   - Sistemlerden biri anlık bilgiye erişemediğini söylediyse bunu belirtsin.
   - Sorunun dilinde yazılsın; Markdown (başlık, liste, kalın yazı) kullanılabilir.
3. Sistem adı olarak yalnızca şu adları kullan: {names}

Yalnızca şu yapıda geçerli bir JSON döndür (boş kalan listeler için [] kullan):
{{
  "ortak_noktalar": [{{"madde": "...", "destekleyenler": ["Sistem adı"]}}],
  "farkli_gorusler": [{{"konu": "...", "gorusler": [{{"sistem": "Sistem adı", "gorus": "..."}}]}}],
  "celiskiler": [{{"konu": "...", "aciklama": "...", "sistemler": ["Sistem adı"]}}],
  "eksik_bilgiler": [{{"sistem": "Sistem adı", "eksik": "..."}}],
  "tutarlilik": {{"puan": 0, "aciklama": "..."}},
  "ortak_cevap": "..."
}}
"tutarlilik.puan" 0 ile 100 arasında bir tam sayı olmalı (100 = cevaplar tamamen uyumlu)."""


def build_prompt(question: str, successes: list[dict]) -> str:
    blocks = []
    for r in successes:
        answer = r["answer"]
        if len(answer) > MAX_CHARS_PER_ANSWER:
            answer = answer[:MAX_CHARS_PER_ANSWER] + " …(kısaltıldı)"
        blocks.append(f"### {r['provider_name']}\n{answer}")
    names = ", ".join(r["provider_name"] for r in successes)
    return TEMPLATE.format(question=question, answers="\n\n".join(blocks), names=names)


def extract_json(text: str) -> dict | None:
    """Model cevabindaki JSON'u bulur (``` isaretleri veya ek metin olsa bile)."""
    if not text:
        return None
    cleaned = re.sub(r"^```(?:json)?\s*|\s*```$", "", text.strip(), flags=re.IGNORECASE)
    for candidate in (cleaned, cleaned[cleaned.find("{"): cleaned.rfind("}") + 1]):
        try:
            data = json.loads(candidate)
            if isinstance(data, dict):
                return data
        except (ValueError, TypeError):
            continue
    return None


def _text(value) -> str:
    return value.strip() if isinstance(value, str) else ""


def _names(value, known: list[str]) -> list[str]:
    """Modelin yazdigi sistem adlarini bilinen adlarla eslestirir."""
    if not isinstance(value, list):
        return []
    lookup = {k.lower(): k for k in known}
    result = []
    for item in value:
        name = _text(item)
        if not name:
            continue
        match = lookup.get(name.lower()) or next(
            (k for k in known if name.lower() in k.lower() or k.lower() in name.lower()), name)
        if match not in result:
            result.append(match)
    return result


def normalize(data: dict | None, known: list[str]) -> dict | None:
    """JSON'u dogrular ve arayuzun bekledigi temiz bicime getirir. Gecersizse None."""
    if not isinstance(data, dict) or not _text(data.get("ortak_cevap")):
        return None

    def items(key):
        value = data.get(key)
        return [x for x in value if isinstance(x, dict)] if isinstance(value, list) else []

    consistency = data.get("tutarlilik") if isinstance(data.get("tutarlilik"), dict) else {}
    try:
        score = max(0, min(100, int(round(float(consistency.get("puan"))))))
    except (TypeError, ValueError):
        score = None

    return {
        "ortak_noktalar": [
            {"madde": _text(x.get("madde")), "destekleyenler": _names(x.get("destekleyenler"), known)}
            for x in items("ortak_noktalar") if _text(x.get("madde"))
        ],
        "farkli_gorusler": [
            {"konu": _text(x.get("konu")),
             "gorusler": [{"sistem": _names([g.get("sistem")], known)[0] if _text(g.get("sistem")) else "",
                           "gorus": _text(g.get("gorus"))}
                          for g in x.get("gorusler", []) if isinstance(g, dict) and _text(g.get("gorus"))]}
            for x in items("farkli_gorusler") if _text(x.get("konu"))
        ],
        "celiskiler": [
            {"konu": _text(x.get("konu")), "aciklama": _text(x.get("aciklama")),
             "sistemler": _names(x.get("sistemler"), known)}
            for x in items("celiskiler") if _text(x.get("konu")) or _text(x.get("aciklama"))
        ],
        "eksik_bilgiler": [
            {"sistem": (_names([x.get("sistem")], known) or [""])[0], "eksik": _text(x.get("eksik"))}
            for x in items("eksik_bilgiler") if _text(x.get("eksik"))
        ],
        "tutarlilik": {"puan": score, "aciklama": _text(consistency.get("aciklama"))},
        "ortak_cevap": _text(data["ortak_cevap"]),
    }


async def summarize(question: str, results: list[dict], client: httpx.AsyncClient) -> dict:
    """Basarili cevaplari karsilastirir ve ortak cevabi uretir. Asla istisna firlatmaz."""
    successes = [r for r in results if r["status"] == "success"]
    base = {
        "used_providers": [r["provider_name"] for r in successes],
        "missing_providers": [r["provider_name"] for r in results if r["status"] != "success"],
        "model": None, "comparison": None, "final_answer": None, "error": None, "duration_ms": 0,
    }

    if len(successes) < 2:
        if not successes:
            reason = "Hiçbir sistem başarılı cevap vermediği için karşılaştırma yapılamadı."
        else:
            reason = (f"Karşılaştırma için en az 2 başarılı cevap gerekir; "
                      f"yalnızca {successes[0]['provider_name']} cevap verdi.")
        return {**base, "status": "skipped", "error": reason}

    providers = {p.id: p for p in config.load_providers()}
    candidates = [providers[pid] for pid in config.SUMMARY_PROVIDERS if pid in providers and providers[pid].usable]
    if not candidates:
        return {**base, "status": "error",
                "error": "Ortak cevabı oluşturacak kullanılabilir sistem yok (.env içindeki SUMMARY_PROVIDERS ayarına bakın)."}

    known = base["used_providers"]
    messages = [{"role": "system", "content": SYSTEM},
                {"role": "user", "content": build_prompt(question, successes)}]
    errors = []
    start = time.perf_counter()

    for provider in candidates:
        summarizer = dataclasses.replace(provider, timeout=max(provider.timeout, SUMMARY_TIMEOUT))
        for attempt in (1, 2):   # gecersiz JSON ara sira olur; ayni sistem bir kez daha denenir
            try:
                result = await ask(summarizer, messages, client, json_mode=True)
            except ProviderError as exc:
                errors.append(f"{provider.name}: {exc.message}")
                log.warning("Ortak cevap hatasi | %s | %s | %s", provider.id, exc.status, exc.message)
                break
            data = normalize(extract_json(result.text), known)
            if data is not None:
                return {**base, "status": "success", "model": f"{provider.name} · {result.model}",
                        "comparison": data, "final_answer": data["ortak_cevap"],
                        "duration_ms": round((time.perf_counter() - start) * 1000)}
            log.warning("Ortak cevap gecersiz JSON | %s | deneme %s | %s",
                        provider.id, attempt, result.text[:150].replace("\n", " "))
        else:
            errors.append(f"{provider.name}: geçerli bir JSON üretmedi")

    return {**base, "status": "error",
            "error": "Ortak cevap oluşturulamadı. " + " | ".join(errors),
            "duration_ms": round((time.perf_counter() - start) * 1000)}
