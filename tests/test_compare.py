"""Karsilastirma ve ortak cevap mekanizmasini test eder."""

import asyncio
import json

import httpx
import pytest
import respx

from app import providers
from app.compare import extract_json, normalize, summarize
from tests.conftest import VALID_SUMMARY, chat_response


@pytest.fixture(autouse=True)
def fast_retry(monkeypatch):
    monkeypatch.setattr(providers, "RETRY_DELAY", 0)


def result(pid, name, status="success", answer="cevap"):
    return {"provider_id": pid, "provider_name": name, "model": "m", "status": status,
            "answer": answer if status == "success" else None, "error": None if status == "success" else "x"}


def run_summary(results):
    async def go():
        async with httpx.AsyncClient() as client:
            return await summarize("Soru?", results, client)
    return asyncio.run(go())


def test_json_kod_blogu_icinden_cikarilir():
    text = "Iste sonuc:\n```json\n" + json.dumps(VALID_SUMMARY) + "\n```"
    assert extract_json(text)["ortak_cevap"] == "Birlesik cevap metni"
    assert extract_json("json degil") is None


def test_normalize_sistem_adlarini_eslestirir_ve_puani_sinirlar():
    data = normalize({**VALID_SUMMARY, "tutarlilik": {"puan": 150}}, ["Sistem A", "Sistem B"])
    assert data["ortak_noktalar"][0]["destekleyenler"] == ["Sistem A", "Sistem B"]
    assert data["tutarlilik"]["puan"] == 100
    assert normalize({"ortak_cevap": ""}, []) is None


def test_tek_basarili_cevapta_karsilastirma_atlanir():
    s = run_summary([result("a", "Sistem A"), result("b", "Sistem B", status="timeout")])
    assert s["status"] == "skipped"
    assert "en az 2" in s["error"]
    assert s["missing_providers"] == ["Sistem B"]


def test_hic_cevap_yoksa_karsilastirma_atlanir():
    s = run_summary([result("a", "Sistem A", status="error"), result("b", "Sistem B", status="error")])
    assert s["status"] == "skipped"


@respx.mock
def test_ilk_ozetleyici_gecersiz_json_verirse_sonraki_denenir():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=chat_response("bu json degil"))
    respx.post("https://b.test/v1/chat/completions").mock(return_value=chat_response(json.dumps(VALID_SUMMARY)))
    s = run_summary([result("a", "Sistem A"), result("b", "Sistem B"), result("c", "Sistem C", status="rate_limited")])
    assert s["status"] == "success"
    assert s["model"].startswith("Sistem B")
    assert s["final_answer"] == "Birlesik cevap metni"
    assert s["used_providers"] == ["Sistem A", "Sistem B"]
    assert s["missing_providers"] == ["Sistem C"]


@respx.mock
def test_gecersiz_json_gelirse_ayni_sistem_bir_kez_daha_denenir():
    route = respx.post("https://a.test/v1/chat/completions").mock(
        side_effect=[chat_response("yarim kalmis { json"), chat_response(json.dumps(VALID_SUMMARY))])
    s = run_summary([result("a", "Sistem A"), result("b", "Sistem B")])
    assert s["status"] == "success" and s["model"].startswith("Sistem A")
    assert route.call_count == 2


@respx.mock
def test_ortak_cevap_olusturulamazsa_hata_doner():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=httpx.Response(429))
    respx.post("https://b.test/v1/chat/completions").mock(return_value=httpx.Response(500))
    s = run_summary([result("a", "Sistem A"), result("b", "Sistem B")])
    assert s["status"] == "error"
    assert "Ortak cevap oluşturulamadı" in s["error"]
    assert s["final_answer"] is None
