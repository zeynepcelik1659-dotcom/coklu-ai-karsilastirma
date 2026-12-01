"""SQLite veritabani. Ayri bir veritabani sunucusu gerekmez;
her sey data/app.db dosyasinda tutulur ve dosya ilk calistirmada otomatik olusur.
"""

import sqlite3

from app.config import DB_PATH

SCHEMA = """
-- Kullanicinin sordugu her soru
CREATE TABLE IF NOT EXISTS queries (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    question    TEXT NOT NULL,
    created_at  TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

-- Her yapay zekanin o soruya verdigi cevap (basarisiz istekler dahil)
CREATE TABLE IF NOT EXISTS responses (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    query_id       INTEGER NOT NULL REFERENCES queries(id) ON DELETE CASCADE,
    provider_id    TEXT NOT NULL,
    provider_name  TEXT NOT NULL,
    model          TEXT NOT NULL,
    status         TEXT NOT NULL,   -- success, timeout, rate_limited, auth_error, empty, error
    answer         TEXT,
    error_message  TEXT,
    duration_ms    INTEGER,
    created_at     TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

-- Karsilastirma sonucu ve ortak cevap
CREATE TABLE IF NOT EXISTS summaries (
    id                 INTEGER PRIMARY KEY AUTOINCREMENT,
    query_id           INTEGER NOT NULL UNIQUE REFERENCES queries(id) ON DELETE CASCADE,
    model              TEXT,
    status             TEXT NOT NULL,   -- success, error, skipped
    comparison_json    TEXT,
    final_answer       TEXT,
    used_providers     TEXT,
    missing_providers  TEXT,
    error_message      TEXT,
    duration_ms        INTEGER,
    created_at         TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);

-- Kullanici geri bildirimleri
CREATE TABLE IF NOT EXISTS feedback (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    query_id     INTEGER NOT NULL REFERENCES queries(id) ON DELETE CASCADE,
    target       TEXT NOT NULL CHECK (target IN ('response', 'summary', 'general')),
    response_id  INTEGER REFERENCES responses(id) ON DELETE CASCADE,
    vote         INTEGER CHECK (vote IN (-1, 1)),
    rating       INTEGER CHECK (rating BETWEEN 1 AND 5),
    is_wrong     INTEGER NOT NULL DEFAULT 0,
    is_missing   INTEGER NOT NULL DEFAULT 0,
    comment      TEXT,
    created_at   TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
);
"""


def connect() -> sqlite3.Connection:
    conn = sqlite3.connect(DB_PATH)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA foreign_keys = ON")
    return conn


def init_db() -> None:
    """data klasorunu ve tablolari (yoksa) olusturur."""
    DB_PATH.parent.mkdir(parents=True, exist_ok=True)
    with connect() as conn:
        conn.executescript(SCHEMA)
