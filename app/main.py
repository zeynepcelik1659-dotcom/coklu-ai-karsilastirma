"""Web sunucusu: arayuzu ve API uclarini sunar."""

from contextlib import asynccontextmanager

from fastapi import FastAPI
from fastapi.responses import FileResponse
from fastapi.staticfiles import StaticFiles

from app import config, db

STATIC_DIR = config.ROOT / "static"


@asynccontextmanager
async def lifespan(app: FastAPI):
    db.init_db()
    yield


app = FastAPI(title="Coklu AI Karsilastirma", lifespan=lifespan)
app.mount("/static", StaticFiles(directory=STATIC_DIR), name="static")


@app.get("/")
def index():
    return FileResponse(STATIC_DIR / "index.html")


@app.get("/api/config")
def get_config():
    """Arayuzun ihtiyac duydugu ayarlar ve sistem listesi (anahtarlar haric)."""
    return {
        "max_question_chars": config.MAX_QUESTION_CHARS,
        "providers": [p.public_info() for p in config.load_providers()],
    }
