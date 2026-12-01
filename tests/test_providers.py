"""Yapay zeka baglantilarinin cevap ve hata durumlarini test eder."""

import asyncio

import httpx
import pytest
import respx

from app import config
from app.providers import ProviderError, ask, check_health
from tests.conftest import chat_response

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
    assert run(ask_once("a")) == "Merhaba!"
    sent = route.calls.last.request
    assert sent.headers["Authorization"] == "Bearer gizli-test_key_a"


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
    assert run(ask_once("claude-test")) == "Claude cevabi"
    request = route.calls.last.request
    assert request.headers["x-api-key"] == "gizli-test_key_e"
    assert b'"system":"talimat"' in request.content.replace(b" ", b"")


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
