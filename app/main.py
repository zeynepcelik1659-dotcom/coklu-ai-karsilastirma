"""Web sunucusu: arayuzu ve API uclarini sunar."""

import asyncio
import json
import logging
from contextlib import asynccontextmanager
from logging.handlers import RotatingFileHandler
from typing import Literal

import httpx
from fastapi import FastAPI, HTTPException
from fastapi.responses import FileResponse, StreamingResponse
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel, Field

from app import config, db
from app.orchestrator import run_query
from app.providers import check_health

STATIC_DIR = config.ROOT / "static"
log = logging.getLogger("app")


def setup_logging() -> None:
    """Basarisiz istekler ve hatalar logs/app.log dosyasina yazilir (anahtarlar yazilmaz)."""
    if log.handlers:
        return
    config.LOG_DIR.mkdir(parents=True, exist_ok=True)
    handler = RotatingFileHandler(config.LOG_DIR / "app.log", maxBytes=1_000_000, backupCount=3, encoding="utf-8")
    handler.setFormatter(logging.Formatter("%(asctime)s | %(levelname)s | %(message)s"))
    log.addHandler(handler)
    log.setLevel(logging.INFO)


@asynccontextmanager
async def lifespan(app: FastAPI):
    setup_logging()
    db.init_db()
    yield


app = FastAPI(title="Coklu AI Karsilastirma", lifespan=lifespan)
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")


@app.get("/")
def index():
    return FileResponse(STATIC_DIR / "index.html")


# ---------------------------------------------------------------- sistemler

@app.get("/api/config")
def get_config():
    """Arayuzun ihtiyac duydugu ayarlar ve sistem listesi (anahtarlar haric)."""
    return {
        "max_question_chars": config.MAX_QUESTION_CHARS,
        "summary_providers": config.SUMMARY_PROVIDERS,
        "providers": [p.public_info() for p in config.load_providers()],
    }


@app.get("/api/health")
async def health():
    """Butun sistemlerin baglantisini soru sormadan test eder."""
    providers = config.load_providers()
    async with httpx.AsyncClient() as client:
        results = await asyncio.gather(*(check_health(p, client) for p in providers))
    return {"providers": results}


# ---------------------------------------------------------------- sorgu

class QueryIn(BaseModel):
    question: str
    providers: list[str] | None = None   # None = kullanilabilir olan hepsi


@app.post("/api/query")
async def query(body: QueryIn):
    """Soruyu secili sistemlere gonderir; sonuclari satir satir JSON (NDJSON) olarak akitir."""
    question = body.question.strip()
    if not question:
        raise HTTPException(400, "Soru boş olamaz.")
    if len(question) > config.MAX_QUESTION_CHARS:
        raise HTTPException(400, f"Soru en fazla {config.MAX_QUESTION_CHARS} karakter olabilir "
                                 f"(şu an {len(question)} karakter).")

    selected = [p for p in config.load_providers()
                if p.usable and (body.providers is None or p.id in body.providers)]
    if not selected:
        raise HTTPException(400, "Kullanılabilir yapay zekâ sistemi yok. .env dosyasına en az bir API "
                                 "anahtarı ekleyin veya Ollama'yı çalıştırın.")

    async def stream():
        async for event in run_query(question, selected):
            yield json.dumps(event, ensure_ascii=False) + "\n"

    return StreamingResponse(stream(), media_type="application/x-ndjson")


# ---------------------------------------------------------------- gecmis

@app.get("/api/history")
def history():
    return {"items": db.list_history()}


@app.get("/api/history/{query_id}")
def history_detail(query_id: int):
    item = db.get_query(query_id)
    if item is None:
        raise HTTPException(404, "Sorgu bulunamadı.")
    return item


# ---------------------------------------------------------------- geri bildirim

class FeedbackIn(BaseModel):
    query_id: int
    target: Literal["response", "summary", "general"]
    response_id: int | None = None
    vote: Literal[-1, 1] | None = None
    rating: int | None = Field(default=None, ge=1, le=5)
    is_wrong: bool = False
    is_missing: bool = False
    comment: str | None = Field(default=None, max_length=2000)


@app.post("/api/feedback")
def add_feedback(fb: FeedbackIn):
    if not db.query_exists(fb.query_id):
        raise HTTPException(404, "Sorgu bulunamadı.")
    if fb.target == "response":
        if fb.response_id is None or not db.response_belongs_to(fb.response_id, fb.query_id):
            raise HTTPException(400, "Geri bildirim verilen cevap bulunamadı.")
    else:
        fb.response_id = None
    comment = (fb.comment or "").strip()
    if fb.vote is None and fb.rating is None and not fb.is_wrong and not fb.is_missing and not comment:
        raise HTTPException(400, "Geri bildirim boş olamaz.")
    feedback_id = db.add_feedback({**fb.model_dump(), "comment": comment})
    return {"id": feedback_id, "message": "Geri bildiriminiz kaydedildi."}


@app.get("/api/feedback")
def list_feedback():
    return {"items": db.list_feedback()}


@app.get("/api/stats")
def stats():
    return db.provider_stats()
