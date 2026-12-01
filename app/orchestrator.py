"""Soruyu secili butun yapay zekalara AYNI ANDA gonderir.

- Her yapay zeka soruyu bagimsiz olarak alir; birinin cevabi digerine verilmez.
- Gelen her cevap beklemeden arayuze iletilir (yavas olan digerlerini bekletmez).
- Bir sistemin hatasi digerlerini durdurmaz; basarisiz istekler de kaydedilir.
- Hepsi bitince merkezi karsilastirma (compare.summarize) calisir.
"""

import asyncio
import logging
import time
from collections.abc import AsyncIterator

import httpx

from app import compare, db
from app.config import Provider
from app.providers import SYSTEM_PROMPT, ProviderError, ask

log = logging.getLogger("app")


async def call_provider(provider: Provider, question: str, client: httpx.AsyncClient) -> dict:
    """Tek bir yapay zekaya soruyu sorar. Hata olsa bile her zaman bir sonuc dondurur."""
    messages = [{"role": "system", "content": SYSTEM_PROMPT}, {"role": "user", "content": question}]
    start = time.perf_counter()
    answer, error, model, fallback_used = None, None, provider.model, False
    try:
        result = await ask(provider, messages, client)
        answer, model, fallback_used = result.text, result.model, result.fallback_used
        status = "success" if answer else "empty"
        if not answer:
            error = "Sistem boş bir cevap döndürdü."
    except ProviderError as exc:
        status, error = exc.status, exc.message
    except Exception as exc:  # beklenmeyen hata da diger sistemleri etkilememeli
        status, error = "error", f"Beklenmeyen hata: {type(exc).__name__}"
        log.exception("Beklenmeyen hata | %s", provider.id)
    return {
        "provider_id": provider.id,
        "provider_name": provider.name,
        "model": model,
        "fallback_used": fallback_used,
        "color": provider.color,
        "status": status,
        "answer": answer,
        "error": error,
        "duration_ms": round((time.perf_counter() - start) * 1000),
    }


async def run_query(question: str, providers: list[Provider]) -> AsyncIterator[dict]:
    """Sorgu boyunca olaylari (start, response, summary_start, summary, done) sirayla uretir."""
    query_id = db.create_query(question)
    yield {"type": "start", "query_id": query_id, "providers": [p.public_info() for p in providers]}

    results = []
    async with httpx.AsyncClient() as client:
        tasks = [asyncio.create_task(call_provider(p, question, client)) for p in providers]
        try:
            for finished in asyncio.as_completed(tasks):
                result = await finished
                result["response_id"] = db.save_response(query_id, result)
                if result["status"] != "success":
                    log.warning("Basarisiz istek | sorgu=%s | %s | %s | %s",
                                query_id, result["provider_id"], result["status"], result["error"])
                results.append(result)
                yield {"type": "response", **result}

            yield {"type": "summary_start"}
            summary = await compare.summarize(question, results, client)
            db.save_summary(query_id, summary)
            yield {"type": "summary", **summary}
        finally:
            for task in tasks:  # kullanici sayfayi kapatirsa yarim kalan istekleri iptal et
                task.cancel()

    yield {"type": "done", "query_id": query_id}
