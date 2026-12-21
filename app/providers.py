"""Yapay zeka servislerine baglanti.

Gemini, Groq, Cloudflare, Mistral, Ollama ve OpenAI ayni "OpenAI uyumlu" formati
kullandigi icin hepsi tek bir fonksiyonla (_ask_openai_compat) cagrilir.
Claude farkli bir format kullandigi icin ayri bir fonksiyonu vardir.

Her hata, kullaniciya gosterilebilecek anlasilir bir ProviderError'a cevrilir.
"""

import asyncio
import dataclasses
import re
import time
from dataclasses import dataclass

import httpx

from app.config import Provider

# Bu HTTP kodlarinda servis gecici olarak mesgul/limitli demektir: yedek model veya tekrar denenir.
RETRYABLE_CODES = {429, 500, 502, 503, 504}
RETRY_DELAY = 1.5

# Her yapay zekaya ayni talimat verilir; cevaplar birbirinden bagimsizdir.
SYSTEM_PROMPT = (
    "Sen yardımcı bir asistansın. Soruyu, soru hangi dilde sorulduysa o dilde, açık ve "
    "doğru şekilde cevapla. Anlık veya gerçek zamanlı bilgiye (hava durumu, döviz kuru, "
    "güncel haberler gibi) erişimin yoksa bunu açıkça belirt ve tahmin uydurma. "
    "Emin olmadığın bilgileri kesinmiş gibi sunma."
)

ANTHROPIC_VERSION = "2023-06-01"
MAX_OUTPUT_TOKENS = 2048

# Bazi modeller dusunme surecini <think>...</think> icinde cevaba ekler; bunu temizleriz.
_THINK_BLOCK = re.compile(r"<think>.*?</think>", re.DOTALL | re.IGNORECASE)


class ProviderError(Exception):
    """Kullaniciya gosterilebilecek, siniflandirilmis hata."""

    def __init__(self, status: str, message: str, code: int | None = None):
        super().__init__(message)
        # timeout, rate_limited, payment_required, auth_error, connection_error, error
        self.status = status
        self.message = message
        self.code = code          # HTTP durum kodu (varsa)


@dataclass
class Answer:
    text: str
    model: str                    # cevabi gercekte ureten model
    fallback_used: bool = False   # ana model yerine yedek model mi kullanildi


def _clean_answer(text: str) -> str:
    return _THINK_BLOCK.sub("", text or "").strip()


def _error_detail(response: httpx.Response) -> str:
    """Servisin hata mesajini kisa ve guvenli bicimde cikarir."""
    try:
        data = response.json()
    except ValueError:
        return response.text[:200]
    if isinstance(data, list) and data:
        data = data[0]
    if not isinstance(data, dict):
        return str(data)[:200]
    if isinstance(data.get("errors"), list) and data["errors"]:          # Cloudflare
        first = data["errors"][0]
        return str(first.get("message", first) if isinstance(first, dict) else first)[:200]
    err = data.get("error")
    if isinstance(err, dict):                                            # OpenAI, Groq, Gemini, Claude
        return str(err.get("message") or err.get("code") or err)[:200]
    if err:
        return str(err)[:200]
    return str(data.get("message") or data.get("detail") or data)[:200]  # Mistral


def _raise_for_status(response: httpx.Response, provider: Provider) -> None:
    code = response.status_code
    if code < 400:
        return
    detail = _error_detail(response)
    if provider.api_key:
        detail = detail.replace(provider.api_key, "***")  # anahtar asla mesajda gorunmesin
    if code == 429:
        retry = response.headers.get("retry-after")
        extra = f" Yaklaşık {retry} sn sonra tekrar deneyin." if retry else ""
        raise ProviderError("rate_limited", "Kullanım limiti doldu (HTTP 429)." + extra, code)
    if code == 402:
        raise ProviderError("payment_required",
                            f"Bu servis için abonelik veya kredi gerekiyor (HTTP 402): {detail} "
                            "Servis panelinden ücretsiz planın etkinleştirildiğini kontrol edin.", code)
    if code in (401, 403):
        raise ProviderError("auth_error", f"API anahtarı geçersiz veya yetkisiz (HTTP {code}). {detail}", code)
    if code == 404:
        raise ProviderError("error", f"Model veya adres bulunamadı (HTTP 404). providers.json'daki model adını kontrol edin. {detail}", code)
    if code == 503:
        raise ProviderError("error", "Servis şu an çok yoğun veya geçici olarak kullanılamıyor (HTTP 503).", code)
    if code >= 500:
        raise ProviderError("error", f"Servis geçici olarak hata verdi (HTTP {code}).", code)
    raise ProviderError("error", f"İstek reddedildi (HTTP {code}). {detail}", code)


async def _post(client: httpx.AsyncClient, provider: Provider, url: str, headers: dict, body: dict) -> dict:
    try:
        response = await client.post(url, headers=headers, json=body, timeout=provider.timeout)
    except httpx.TimeoutException:
        raise ProviderError("timeout", f"Zaman aşımı: {provider.timeout} saniye içinde cevap gelmedi.")
    except httpx.ConnectError:
        if provider.id == "ollama":
            raise ProviderError("connection_error", "Ollama çalışmıyor veya kurulu değil.")
        raise ProviderError("connection_error", "Servise bağlanılamadı. İnternet bağlantınızı kontrol edin.")
    except httpx.HTTPError as exc:
        raise ProviderError("connection_error", f"Bağlantı hatası: {type(exc).__name__}")
    _raise_for_status(response, provider)
    try:
        return response.json()
    except ValueError:
        raise ProviderError("error", "Servis geçersiz (JSON olmayan) bir cevap döndürdü.")


async def _ask_openai_compat(provider, messages, client, json_mode) -> str:
    headers = {"Content-Type": "application/json"}
    if provider.api_key:
        headers["Authorization"] = f"Bearer {provider.api_key}"
    body = {"model": provider.model, "messages": messages}
    if json_mode and provider.supports_json:
        body["response_format"] = {"type": "json_object"}
    if provider.max_tokens:
        body["max_tokens"] = provider.max_tokens
    data = await _post(client, provider, provider.resolved_base_url + "/chat/completions", headers, body)
    try:
        return data["choices"][0]["message"].get("content") or ""
    except (KeyError, IndexError, TypeError):
        raise ProviderError("error", "Servisin cevap formatı beklenenden farklı.")


async def _ask_anthropic(provider, messages, client, json_mode) -> str:
    headers = {
        "x-api-key": provider.api_key,
        "anthropic-version": ANTHROPIC_VERSION,
        "content-type": "application/json",
    }
    system = "\n\n".join(m["content"] for m in messages if m["role"] == "system")
    chat = [m for m in messages if m["role"] != "system"]
    body = {"model": provider.model, "max_tokens": MAX_OUTPUT_TOKENS, "system": system, "messages": chat}
    data = await _post(client, provider, provider.resolved_base_url + "/messages", headers, body)
    try:
        return "".join(block.get("text", "") for block in data["content"] if block.get("type") == "text")
    except (KeyError, TypeError):
        raise ProviderError("error", "Servisin cevap formatı beklenenden farklı.")


async def _ask_once(provider: Provider, messages, client, json_mode) -> str:
    if provider.type == "anthropic":
        text = await _ask_anthropic(provider, messages, client, json_mode)
    else:
        text = await _ask_openai_compat(provider, messages, client, json_mode)
    return _clean_answer(text)


async def ask(provider: Provider, messages: list[dict], client: httpx.AsyncClient, json_mode: bool = False) -> Answer:
    """Bir yapay zekaya mesaj gonderir ve temizlenmis cevabi dondurur.

    Servis gecici olarak mesgulse (503 vb.) veya limiti dolduysa (429):
      - providers.json'da fallback_model tanimliysa o model denenir,
      - tanimli degilse sunucu hatalarinda (5xx) ayni model bir kez daha denenir.
    """
    if not provider.usable:
        raise ProviderError("not_configured", provider.config_status()[1])
    try:
        return Answer(await _ask_once(provider, messages, client, json_mode), provider.model)
    except ProviderError as first:
        if first.code not in RETRYABLE_CODES:
            raise
        if provider.fallback_model:
            backup = dataclasses.replace(provider, model=provider.fallback_model)
            try:
                return Answer(await _ask_once(backup, messages, client, json_mode), backup.model, True)
            except ProviderError as second:
                raise ProviderError(second.status, f"{first.message} Yedek model ({backup.model}) de "
                                                   f"başarısız oldu: {second.message}", second.code)
        if first.code == 429:
            raise   # ayni modelde hemen tekrar denemek limiti asmaz
        await asyncio.sleep(RETRY_DELAY)
        return Answer(await _ask_once(provider, messages, client, json_mode), provider.model)


async def check_health(provider: Provider, client: httpx.AsyncClient) -> dict:
    """Soru sormadan baglantiyi test eder (model listesi istenir; kota harcamaz)."""
    status, text = provider.config_status()
    result = {"id": provider.id, "status": status, "text": text, "ms": None}
    if not provider.usable:
        return result

    headers = {}
    if provider.type == "anthropic":
        headers = {"x-api-key": provider.api_key, "anthropic-version": ANTHROPIC_VERSION}
    elif provider.api_key:
        headers = {"Authorization": f"Bearer {provider.api_key}"}

    start = time.perf_counter()
    try:
        response = await client.get(provider.resolved_health_url, headers=headers, timeout=15)
        _raise_for_status(response, provider)
        result.update(status="ok", text="Bağlantı başarılı")
        model_ids = _model_ids(response)
        if model_ids and not any(_same_model(provider.model, m) for m in model_ids):
            if provider.id == "ollama":
                text = f"Ollama çalışıyor ama model indirilmemiş. Komut: ollama pull {provider.model}"
            else:
                text = f"Bağlantı var ama '{provider.model}' modeli listede yok."
            result.update(status="warning", text=text)
    except ProviderError as exc:
        result.update(status=exc.status, text=exc.message)
    except httpx.TimeoutException:
        result.update(status="timeout", text="Bağlantı testi zaman aşımına uğradı.")
    except httpx.ConnectError:
        text = "Ollama çalışmıyor veya kurulu değil." if provider.id == "ollama" else "Servise bağlanılamadı."
        result.update(status="connection_error", text=text)
    except httpx.HTTPError as exc:
        result.update(status="connection_error", text=f"Bağlantı hatası: {type(exc).__name__}")
    result["ms"] = round((time.perf_counter() - start) * 1000)
    return result


def _model_ids(response: httpx.Response) -> list[str]:
    """/models cevabindan model adlarini cikarir (format servise gore degisebilir)."""
    try:
        data = response.json()
    except ValueError:
        return []
    if not isinstance(data, dict):
        return []
    if isinstance(data.get("data"), list):        # OpenAI uyumlu servisler: {"data": [{"id": ...}]}
        items, field = data["data"], "id"
    elif isinstance(data.get("result"), list):    # Cloudflare model aramasi: {"result": [{"name": ...}]}
        items, field = data["result"], "name"
    else:
        return []
    return [str(item.get(field, "")) for item in items if isinstance(item, dict) and item.get(field)]


def _same_model(wanted: str, listed: str) -> bool:
    # Gemini "models/gemini-..." seklinde dondurur
    return listed == wanted or listed.endswith("/" + wanted)
