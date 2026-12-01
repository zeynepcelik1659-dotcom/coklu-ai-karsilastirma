"""Uygulamanin API uclarini bastan sona test eder (sorgu, gecmis, geri bildirim)."""

import json

import httpx
import respx
from fastapi.testclient import TestClient

import pytest

from app import config, providers
from app.main import app
from tests.conftest import VALID_SUMMARY, chat_response, is_summary_request


@pytest.fixture(autouse=True)
def fast_retry(monkeypatch):
    monkeypatch.setattr(providers, "RETRY_DELAY", 0)


def events_of(response):
    return [json.loads(line) for line in response.text.splitlines() if line.strip()]


def ask(client, question, providers=None):
    return client.post("/api/query", json={"question": question, "providers": providers})


def test_bos_soru_reddedilir():
    with TestClient(app) as client:
        r = ask(client, "   ")
    assert r.status_code == 400
    assert "boş" in r.json()["detail"]


def test_cok_uzun_soru_reddedilir():
    with TestClient(app) as client:
        r = ask(client, "a" * (config.MAX_QUESTION_CHARS + 1))
    assert r.status_code == 400
    assert "en fazla" in r.json()["detail"]


def test_kullanilabilir_sistem_yoksa_hata():
    with TestClient(app) as client:
        r = ask(client, "Merhaba", providers=["d"])   # d'nin anahtari yok
    assert r.status_code == 400


def test_ayarlar_anahtar_sizdirmaz():
    with TestClient(app) as client:
        body = client.get("/api/config").text
    assert "gizli-" not in body
    data = json.loads(body)
    statuses = {p["id"]: p["status"] for p in data["providers"]}
    assert statuses["a"] == "configured" and statuses["d"] == "missing_key"


@respx.mock
def test_butun_sistemler_cevap_verdiginde():
    def answer_a(request):
        return chat_response(json.dumps(VALID_SUMMARY) if is_summary_request(request) else "A cevabi")

    respx.post("https://a.test/v1/chat/completions").mock(side_effect=answer_a)
    respx.post("https://b.test/v1/chat/completions").mock(return_value=chat_response("B cevabi"))
    respx.post("https://c.test/v1/chat/completions").mock(return_value=chat_response("C cevabi"))

    with TestClient(app) as client:
        r = ask(client, "Soru?", providers=["a", "b", "c"])
        events = events_of(r)
        query_id = events[0]["query_id"]
        detail = client.get(f"/api/history/{query_id}").json()

    types = [e["type"] for e in events]
    assert types[0] == "start" and types[-1] == "done"
    responses = [e for e in events if e["type"] == "response"]
    assert {e["status"] for e in responses} == {"success"}
    summary = next(e for e in events if e["type"] == "summary")
    assert summary["status"] == "success" and summary["missing_providers"] == []
    assert len(detail["responses"]) == 3 and detail["summary"]["status"] == "success"


@respx.mock
def test_bir_sistem_kota_bir_sistem_zaman_asimi_digerleri_devam_eder():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=chat_response("A cevabi"))
    respx.post("https://b.test/v1/chat/completions").mock(return_value=httpx.Response(429))
    respx.post("https://c.test/v1/chat/completions").mock(side_effect=httpx.ReadTimeout("yavas"))

    with TestClient(app) as client:
        events = events_of(ask(client, "Soru?", providers=["a", "b", "c"]))
        history = client.get("/api/history").json()["items"]

    statuses = {e["provider_id"]: e["status"] for e in events if e["type"] == "response"}
    assert statuses == {"a": "success", "b": "rate_limited", "c": "timeout"}
    summary = next(e for e in events if e["type"] == "summary")
    assert summary["status"] == "skipped"                      # tek basarili cevap var
    assert history[0]["total"] == 3 and history[0]["success"] == 1   # basarisizlar da kaydedildi


@respx.mock
def test_eksik_verilerle_ortak_cevap_uyarisi():
    def answer_a(request):
        return chat_response(json.dumps(VALID_SUMMARY) if is_summary_request(request) else "A cevabi")

    respx.post("https://a.test/v1/chat/completions").mock(side_effect=answer_a)
    respx.post("https://b.test/v1/chat/completions").mock(return_value=chat_response("B cevabi"))
    respx.post("https://c.test/v1/chat/completions").mock(return_value=httpx.Response(503))

    with TestClient(app) as client:
        events = events_of(ask(client, "Soru?", providers=["a", "b", "c"]))

    summary = next(e for e in events if e["type"] == "summary")
    assert summary["status"] == "success"
    assert summary["missing_providers"] == ["Sistem C"]


@respx.mock
def test_bos_cevap_algilanir():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=chat_response("   "))
    with TestClient(app) as client:
        events = events_of(ask(client, "Soru?", providers=["a"]))
    response = next(e for e in events if e["type"] == "response")
    assert response["status"] == "empty"


@respx.mock
def test_geri_bildirim_kaydi_ve_istatistik():
    respx.post("https://a.test/v1/chat/completions").mock(return_value=chat_response("A cevabi"))
    with TestClient(app) as client:
        events = events_of(ask(client, "Soru?", providers=["a"]))
        query_id = events[0]["query_id"]
        response_id = next(e for e in events if e["type"] == "response")["response_id"]

        empty = client.post("/api/feedback", json={"query_id": query_id, "target": "general"})
        wrong_target = client.post("/api/feedback", json={"query_id": query_id, "target": "response",
                                                          "response_id": 9999, "vote": 1})
        like = client.post("/api/feedback", json={"query_id": query_id, "target": "response",
                                                  "response_id": response_id, "vote": 1})
        flag = client.post("/api/feedback", json={"query_id": query_id, "target": "response",
                                                  "response_id": response_id, "is_missing": True,
                                                  "comment": "Ornek eksik"})
        rating = client.post("/api/feedback", json={"query_id": query_id, "target": "summary", "rating": 4})
        bad_rating = client.post("/api/feedback", json={"query_id": query_id, "target": "summary", "rating": 9})
        stats = client.get("/api/stats").json()
        listed = client.get("/api/feedback").json()["items"]

    assert empty.status_code == 400
    assert wrong_target.status_code == 400
    assert like.status_code == flag.status_code == rating.status_code == 200
    assert bad_rating.status_code == 422
    a = next(p for p in stats["providers"] if p["provider_id"] == "a")
    assert a["likes"] == 1 and a["missing"] == 1
    assert stats["summary_rating"]["avg_rating"] == 4
    assert len(listed) == 3
