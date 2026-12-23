"""Yapay zeka baglantilarinin cevap ve hata durumlarini test eder."""

import asyncio
import json

import httpx
import pytest
import respx

from app import config, providers
from app.providers import ProviderError, ask, check_health
from tests.conftest import chat_response


@pytest.fixture(autouse=True)
def fast_retry(monkeypatch):
    monkeypatch.setattr(providers, "RETRY_DELAY", 0)

MESSAGES = [{"role": "system", "content": "talimat"}, {"role": "user", "content": "Merhaba?"}]


def provider(pid):
    return next(p for p in config.load_providers() if p.id == pid)


def run(coro):
    return asyncio.run(coro)


async def ask_once(pid):
    async with httpx.AsyncClient() as client:
        return await ask(provider(pid), MESSAGES, client)


@respx.mock
def test_basarili_cevap_ve_dusunme_etiketi_temizlenir():
    route = respx.post("https://a.test/v1/chat/completions").mock(
        return_value=chat_response("<think>ic dusunce</think>  Merhaba!"))
    result = run(ask_once("a"))
    assert result.text == "Merhaba!" and result.model == "model-a" and not result.fallback_used
    sent = route.calls.last.request
    assert sent.headers["Authorization"] == "Bearer gizli-test_key_a"


@respx.mock
def test_cevap_uzunlugu_siniri_yalnizca_tanimli_sistemlere_gonderilir():
    # Cloudflare max_tokens yazilmazsa cevabi ~256 token'da keser; OpenAI'nin yeni modelleri
    # ise bu alani reddeder. Bu yuzden yalnizca providers.json'da tanimli olan sisteme gider.
    route_a = respx.post("https://a.test/v1/chat/completions").mock(return_value=chat_response("A"))
    route_b = respx.post("https://b.test/v1/chat/completions").mock(return_value=chat_response("B"))
    run(ask_once("a"))
    run(ask_once("b"))
    assert "max_tokens" not in json.loads(route_a.calls.last.request.content)
    assert json.loads(route_b.calls.last.request.content)["max_tokens"] == 2048


@respx.mock
def test_kota_doldu_429():
    respx.post("https://a.test/v1/chat/completions").mock(
        return_value=httpx.Response(429, headers={"retry-after": "30"}, json={"error": {"message": "limit"}}))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert exc.value.status == "rate_limited"
    assert "30" in exc.value.message


@respx.mock
def test_gecersiz_anahtar_401():
    respx.post("https://a.test/v1/chat/completions").mock(
        return_value=httpx.Response(401, json={"error": {"message": "Invalid API key"}}))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert exc.value.status == "auth_error"


@respx.mock
def test_zaman_asimi():
    respx.post("https://a.test/v1/chat/completions").mock(side_effect=httpx.ReadTimeout("yavas"))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert exc.value.status == "timeout"


@respx.mock
def test_baglanti_hatasi():
    respx.post("https://a.test/v1/chat/completions").mock(side_effect=httpx.ConnectError("yok"))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert exc.value.status == "connection_error"


def test_anahtar_yoksa_istek_gonderilmez():
    with pytest.raises(ProviderError) as exc:
        run(ask_once("d"))
    assert exc.value.status == "not_configured"


@respx.mock
def test_hata_mesajinda_anahtar_gorunmez():
    respx.post("https://a.test/v1/chat/completions").mock(
        return_value=httpx.Response(400, json={"error": {"message": "bad key gizli-test_key_a"}}))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert "gizli-test_key_a" not in exc.value.message
    assert "***" in exc.value.message


@respx.mock
def test_claude_formati():
    route = respx.post("https://anthropic.test/v1/messages").mock(return_value=httpx.Response(
        200, json={"content": [{"type": "text", "text": "Claude cevabi"}]}))
    assert run(ask_once("claude-test")).text == "Claude cevabi"
    request = route.calls.last.request
    assert request.headers["x-api-key"] == "gizli-test_key_e"
    assert b'"system":"talimat"' in request.content.replace(b" ", b"")


@respx.mock
def test_abonelik_gerekli_402():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=httpx.Response(
        402, json={"object": "error", "message": "You need a subscription to access this API."}))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("a"))
    assert exc.value.status == "payment_required"
    assert "subscription" in exc.value.message


@respx.mock
def test_ana_model_mesgulse_yedek_model_kullanilir():
    def reply(request):
        model = json.loads(request.content)["model"]
        return httpx.Response(503) if model == "model-f" else chat_response("yedek cevap")

    respx.post("https://f.test/v1/chat/completions").mock(side_effect=reply)
    result = run(ask_once("f"))
    assert result.text == "yedek cevap" and result.model == "model-f-lite" and result.fallback_used


@respx.mock
def test_yedek_model_de_basarisizsa_iki_hata_birlikte_bildirilir():
    respx.post("https://f.test/v1/chat/completions").mock(return_value=httpx.Response(503))
    with pytest.raises(ProviderError) as exc:
        run(ask_once("f"))
    assert "Yedek model (model-f-lite)" in exc.value.message


@respx.mock
def test_sunucu_hatasinda_bir_kez_tekrar_denenir():
    route = respx.post("https://b.test/v1/chat/completions").mock(
        side_effect=[httpx.Response(503), chat_response("ikinci denemede geldi")])
    assert run(ask_once("b")).text == "ikinci denemede geldi"
    assert route.call_count == 2


@respx.mock
def test_baglanti_testi_model_listesi():
    respx.get("https://a.test/v1/models").mock(return_value=httpx.Response(
        200, json={"data": [{"id": "model-a"}, {"id": "baska"}]}))
    respx.get("https://b.test/v1/models").mock(return_value=httpx.Response(
        200, json={"data": [{"id": "baska"}]}))

    async def check(pid):
        async with httpx.AsyncClient() as client:
            return await check_health(provider(pid), client)

    assert run(check("a"))["status"] == "ok"
    assert run(check("b"))["status"] == "warning"      # model listede yok
    assert run(check("d"))["status"] == "missing_key"  # anahtar yok, istek gonderilmez


@respx.mock
def test_baglanti_testi_cloudflare_formati():
    """Cloudflare model aramasi {"result": [{"name": ...}]} biciminde doner."""
    respx.get("https://c.test/v1/models").mock(return_value=httpx.Response(
        200, json={"success": True, "result": [{"name": "baska-model"}, {"name": "model-c"}]}))

    async def check():
        async with httpx.AsyncClient() as client:
            return await check_health(provider("c"), client)

    assert run(check())["status"] == "ok"
