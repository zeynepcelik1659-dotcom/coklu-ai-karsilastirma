"""Test ortami: her test gecici bir veritabani ve test sistem listesi kullanir.

Testlerde yapay zeka servisleri 'respx' ile taklit edilir; gercek internete istek gitmez.
Bu taklit cevaplar YALNIZCA testlerde kullanilir, uygulamada asla gosterilmez.
"""

import json

import httpx
import pytest

from app import config, db

TEST_PROVIDERS = [
    {"id": "a", "name": "Sistem A", "company": "Test", "model": "model-a",
     "base_url": "https://a.test/v1", "api_key_env": "TEST_KEY_A", "supports_json": True},
    {"id": "b", "name": "Sistem B", "company": "Test", "model": "model-b",
     "base_url": "https://b.test/v1", "api_key_env": "TEST_KEY_B", "max_tokens": 2048},
    {"id": "c", "name": "Sistem C", "company": "Test", "model": "model-c",
     "base_url": "https://c.test/v1", "api_key_env": "TEST_KEY_C"},
    {"id": "d", "name": "Sistem D", "company": "Test", "model": "model-d",
     "base_url": "https://d.test/v1", "api_key_env": "TEST_KEY_D_YOK"},
    {"id": "claude-test", "name": "Claude Test", "company": "Test", "model": "claude-x", "type": "anthropic",
     "base_url": "https://anthropic.test/v1", "api_key_env": "TEST_KEY_E"},
    {"id": "f", "name": "Sistem F", "company": "Test", "model": "model-f", "fallback_model": "model-f-lite",
     "base_url": "https://f.test/v1", "api_key_env": "TEST_KEY_A"},
]


@pytest.fixture(autouse=True)
def isolated(tmp_path, monkeypatch):
    providers_file = tmp_path / "providers.json"
    providers_file.write_text(json.dumps({"providers": TEST_PROVIDERS}), encoding="utf-8")
    monkeypatch.setattr(config, "PROVIDERS_FILE", providers_file)
    monkeypatch.setattr(config, "DB_PATH", tmp_path / "test.db")
    monkeypatch.setattr(config, "LOG_DIR", tmp_path / "logs")
    monkeypatch.setattr(config, "SUMMARY_PROVIDERS", ["a", "b"])
    for name in ("TEST_KEY_A", "TEST_KEY_B", "TEST_KEY_C", "TEST_KEY_E"):
        monkeypatch.setenv(name, f"gizli-{name.lower()}")
    monkeypatch.delenv("TEST_KEY_D_YOK", raising=False)
    db.init_db()


def chat_response(text: str) -> httpx.Response:
    return httpx.Response(200, json={"choices": [{"message": {"role": "assistant", "content": text}}]})


VALID_SUMMARY = {
    "ortak_noktalar": [{"madde": "Ortak bilgi", "destekleyenler": ["Sistem A", "sistem b"]}],
    "farkli_gorusler": [],
    "celiskiler": [{"konu": "Sayi", "aciklama": "A 5 diyor, B 6 diyor", "sistemler": ["Sistem A", "Sistem B"]}],
    "eksik_bilgiler": [],
    "tutarlilik": {"puan": 82, "aciklama": "Buyuk olcude uyumlu"},
    "ortak_cevap": "Birlesik cevap metni",
}


def is_summary_request(request: httpx.Request) -> bool:
    return "GÖREVLER" in request.content.decode("utf-8")
