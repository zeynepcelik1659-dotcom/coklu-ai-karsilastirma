"""SQLite veritabani. Ayri bir veritabani sunucusu gerekmez;
her sey data/app.db dosyasinda tutulur ve dosya ilk calistirmada otomatik olusur.
"""

import json
import sqlite3

from app import config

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
    status         TEXT NOT NULL,   -- success, timeout, rate_limited, auth_error, connection_error, empty, error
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
    conn = sqlite3.connect(config.DB_PATH)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA foreign_keys = ON")
    return conn


def init_db() -> None:
    """data klasorunu ve tablolari (yoksa) olusturur."""
    config.DB_PATH.parent.mkdir(parents=True, exist_ok=True)
    with connect() as conn:
        conn.executescript(SCHEMA)


# ---------------------------------------------------------------- kayit

def create_query(question: str) -> int:
    with connect() as conn:
        return conn.execute("INSERT INTO queries (question) VALUES (?)", (question,)).lastrowid


def save_response(query_id: int, r: dict) -> int:
    with connect() as conn:
        return conn.execute(
            """INSERT INTO responses (query_id, provider_id, provider_name, model, status,
                                      answer, error_message, duration_ms)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?)""",
            (query_id, r["provider_id"], r["provider_name"], r["model"], r["status"],
             r.get("answer"), r.get("error"), r.get("duration_ms")),
        ).lastrowid


def save_summary(query_id: int, s: dict) -> None:
    with connect() as conn:
        conn.execute(
            """INSERT INTO summaries (query_id, model, status, comparison_json, final_answer,
                                      used_providers, missing_providers, error_message, duration_ms)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)""",
            (query_id, s.get("model"), s["status"],
             json.dumps(s.get("comparison"), ensure_ascii=False) if s.get("comparison") else None,
             s.get("final_answer"),
             json.dumps(s.get("used_providers", []), ensure_ascii=False),
             json.dumps(s.get("missing_providers", []), ensure_ascii=False),
             s.get("error"), s.get("duration_ms")),
        )


def add_feedback(fb: dict) -> int:
    with connect() as conn:
        return conn.execute(
            """INSERT INTO feedback (query_id, target, response_id, vote, rating,
                                     is_wrong, is_missing, comment)
               VALUES (?, ?, ?, ?, ?, ?, ?, ?)""",
            (fb["query_id"], fb["target"], fb.get("response_id"), fb.get("vote"), fb.get("rating"),
             int(bool(fb.get("is_wrong"))), int(bool(fb.get("is_missing"))), fb.get("comment") or None),
        ).lastrowid


# ---------------------------------------------------------------- okuma

def query_exists(query_id: int) -> bool:
    with connect() as conn:
        return conn.execute("SELECT 1 FROM queries WHERE id = ?", (query_id,)).fetchone() is not None


def response_belongs_to(response_id: int, query_id: int) -> bool:
    with connect() as conn:
        row = conn.execute("SELECT 1 FROM responses WHERE id = ? AND query_id = ?", (response_id, query_id))
        return row.fetchone() is not None


def _summary_dict(row: sqlite3.Row | None) -> dict | None:
    if row is None:
        return None
    s = dict(row)
    s["comparison"] = json.loads(s.pop("comparison_json")) if s.get("comparison_json") else None
    s["used_providers"] = json.loads(s["used_providers"] or "[]")
    s["missing_providers"] = json.loads(s["missing_providers"] or "[]")
    s["error"] = s.pop("error_message")
    return s


def list_history(limit: int = 50) -> list[dict]:
    with connect() as conn:
        rows = conn.execute(
            """SELECT q.id, q.question, q.created_at,
                      COUNT(r.id) AS total,
                      SUM(CASE WHEN r.status = 'success' THEN 1 ELSE 0 END) AS success,
                      (SELECT status FROM summaries s WHERE s.query_id = q.id) AS summary_status
               FROM queries q LEFT JOIN responses r ON r.query_id = q.id
               GROUP BY q.id ORDER BY q.id DESC LIMIT ?""",
            (limit,),
        ).fetchall()
    return [dict(r) for r in rows]


def get_query(query_id: int) -> dict | None:
    with connect() as conn:
        q = conn.execute("SELECT * FROM queries WHERE id = ?", (query_id,)).fetchone()
        if q is None:
            return None
        responses = conn.execute(
            "SELECT * FROM responses WHERE query_id = ? ORDER BY id", (query_id,)).fetchall()
        summary = conn.execute("SELECT * FROM summaries WHERE query_id = ?", (query_id,)).fetchone()
        feedback = conn.execute(
            "SELECT * FROM feedback WHERE query_id = ? ORDER BY id", (query_id,)).fetchall()
    result = dict(q)
    result["responses"] = [
        {**dict(r), "error": r["error_message"], "response_id": r["id"]} for r in responses
    ]
    result["summary"] = _summary_dict(summary)
    result["feedback"] = [dict(f) for f in feedback]
    return result


def list_feedback(limit: int = 100) -> list[dict]:
    with connect() as conn:
        rows = conn.execute(
            """SELECT f.*, q.question, r.provider_name
               FROM feedback f
               JOIN queries q ON q.id = f.query_id
               LEFT JOIN responses r ON r.id = f.response_id
               ORDER BY f.id DESC LIMIT ?""",
            (limit,),
        ).fetchall()
    return [dict(r) for r in rows]


def provider_stats() -> dict:
    """Her yapay zeka icin basari orani, ortalama sure ve kullanici degerlendirmeleri."""
    with connect() as conn:
        rows = conn.execute(
            """SELECT r.provider_id, r.provider_name,
                      COUNT(*) AS total,
                      SUM(CASE WHEN r.status = 'success' THEN 1 ELSE 0 END) AS success,
                      CAST(AVG(CASE WHEN r.status = 'success' THEN r.duration_ms END) AS INTEGER) AS avg_ms,
                      (SELECT COUNT(*) FROM feedback f JOIN responses x ON x.id = f.response_id
                        WHERE x.provider_id = r.provider_id AND f.vote = 1) AS likes,
                      (SELECT COUNT(*) FROM feedback f JOIN responses x ON x.id = f.response_id
                        WHERE x.provider_id = r.provider_id AND f.vote = -1) AS dislikes,
                      (SELECT COUNT(*) FROM feedback f JOIN responses x ON x.id = f.response_id
                        WHERE x.provider_id = r.provider_id AND f.is_wrong = 1) AS wrong,
                      (SELECT COUNT(*) FROM feedback f JOIN responses x ON x.id = f.response_id
                        WHERE x.provider_id = r.provider_id AND f.is_missing = 1) AS missing
               FROM responses r GROUP BY r.provider_id ORDER BY r.provider_name"""
        ).fetchall()
        summary = conn.execute(
            """SELECT COUNT(*) AS count, ROUND(AVG(rating), 2) AS avg_rating
               FROM feedback WHERE target = 'summary' AND rating IS NOT NULL"""
        ).fetchone()
        totals = conn.execute(
            """SELECT (SELECT COUNT(*) FROM queries) AS queries,
                      (SELECT COUNT(*) FROM feedback) AS feedback"""
        ).fetchone()
    return {
        "providers": [dict(r) for r in rows],
        "summary_rating": dict(summary),
        "totals": dict(totals),
    }
