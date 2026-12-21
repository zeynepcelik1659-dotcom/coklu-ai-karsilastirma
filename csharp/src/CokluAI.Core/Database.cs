using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace CokluAI.Core;

/// <summary>
/// SQLite veritabani. Ayri bir veritabani sunucusu gerekmez; her sey data\app.db
/// dosyasinda tutulur ve dosya ilk calistirmada otomatik olusur.
/// </summary>
public sealed class Database
{
    private const string Schema = """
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
            status         TEXT NOT NULL,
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
            status             TEXT NOT NULL,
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
        """;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    private readonly string _connectionString;

    public Database(string dbPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath, Pooling = false }.ToString();
        using var conn = Open();
        Execute(conn, Schema);
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        Execute(conn, "PRAGMA foreign_keys = ON;");
        return conn;
    }

    private static void Execute(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static SqliteCommand Command(SqliteConnection conn, string sql, params (string Name, object? Value)[] args)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private static long Insert(SqliteConnection conn, string sql, params (string, object?)[] args)
    {
        using var cmd = Command(conn, sql + "; SELECT last_insert_rowid();", args);
        return (long)cmd.ExecuteScalar()!;
    }

    // ------------------------------------------------------------------ kayit

    public long CreateQuery(string question)
    {
        using var conn = Open();
        return Insert(conn, "INSERT INTO queries (question) VALUES ($q)", ("$q", question));
    }

    public long SaveResponse(long queryId, ProviderResult r)
    {
        using var conn = Open();
        return Insert(conn,
            """
            INSERT INTO responses (query_id, provider_id, provider_name, model, status, answer, error_message, duration_ms)
            VALUES ($qid, $pid, $pname, $model, $status, $answer, $error, $ms)
            """,
            ("$qid", queryId), ("$pid", r.ProviderId), ("$pname", r.ProviderName), ("$model", r.Model),
            ("$status", r.Status), ("$answer", r.Answer), ("$error", r.Error), ("$ms", r.DurationMs));
    }

    public void SaveSummary(long queryId, SummaryResult s)
    {
        using var conn = Open();
        using var cmd = Command(conn,
            """
            INSERT INTO summaries (query_id, model, status, comparison_json, final_answer, used_providers,
                                   missing_providers, error_message, duration_ms)
            VALUES ($qid, $model, $status, $comp, $final, $used, $missing, $error, $ms)
            """,
            ("$qid", queryId), ("$model", s.Model), ("$status", s.Status),
            ("$comp", s.Comparison is null ? null : JsonSerializer.Serialize(s.Comparison, Json)),
            ("$final", s.FinalAnswer), ("$used", JsonSerializer.Serialize(s.UsedProviders, Json)),
            ("$missing", JsonSerializer.Serialize(s.MissingProviders, Json)), ("$error", s.Error), ("$ms", s.DurationMs));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Geri bildirimi dogrular ve kaydeder. Gecersizse ArgumentException (Turkce mesajla).</summary>
    public long AddFeedback(FeedbackInput fb)
    {
        if (fb.Target is not ("response" or "summary" or "general"))
            throw new ArgumentException("Geçersiz geri bildirim türü.");
        if (fb.Vote is not (null or 1 or -1)) throw new ArgumentException("Oy yalnızca beğen veya beğenme olabilir.");
        if (fb.Rating is < 1 or > 5) throw new ArgumentException("Puan 1 ile 5 arasında olmalı.");
        var comment = (fb.Comment ?? "").Trim();
        if (comment.Length > 2000) throw new ArgumentException("Yorum en fazla 2000 karakter olabilir.");
        if (fb.Vote is null && fb.Rating is null && !fb.IsWrong && !fb.IsMissing && comment.Length == 0)
            throw new ArgumentException("Geri bildirim boş olamaz.");

        using var conn = Open();
        using (var check = Command(conn, "SELECT 1 FROM queries WHERE id = $id", ("$id", fb.QueryId)))
            if (check.ExecuteScalar() is null) throw new ArgumentException("Sorgu bulunamadı.");

        long? responseId = null;
        if (fb.Target == "response")
        {
            using var check = Command(conn, "SELECT 1 FROM responses WHERE id = $rid AND query_id = $qid",
                ("$rid", fb.ResponseId), ("$qid", fb.QueryId));
            if (fb.ResponseId is null || check.ExecuteScalar() is null)
                throw new ArgumentException("Geri bildirim verilen cevap bulunamadı.");
            responseId = fb.ResponseId;
        }

        return Insert(conn,
            """
            INSERT INTO feedback (query_id, target, response_id, vote, rating, is_wrong, is_missing, comment)
            VALUES ($qid, $target, $rid, $vote, $rating, $wrong, $missing, $comment)
            """,
            ("$qid", fb.QueryId), ("$target", fb.Target), ("$rid", responseId), ("$vote", fb.Vote),
            ("$rating", fb.Rating), ("$wrong", fb.IsWrong ? 1 : 0), ("$missing", fb.IsMissing ? 1 : 0),
            ("$comment", comment.Length == 0 ? null : comment));
    }

    // ------------------------------------------------------------------ okuma

    private static string? Str(SqliteDataReader r, string col) => r[col] is DBNull ? null : Convert.ToString(r[col]);
    private static long? Long(SqliteDataReader r, string col) => r[col] is DBNull ? null : Convert.ToInt64(r[col]);

    public List<HistoryItem> ListHistory(int limit = 100)
    {
        using var conn = Open();
        using var cmd = Command(conn,
            """
            SELECT q.id, q.question, q.created_at,
                   COUNT(r.id) AS total,
                   COALESCE(SUM(CASE WHEN r.status = 'success' THEN 1 ELSE 0 END), 0) AS success,
                   (SELECT status FROM summaries s WHERE s.query_id = q.id) AS summary_status
            FROM queries q LEFT JOIN responses r ON r.query_id = q.id
            GROUP BY q.id ORDER BY q.id DESC LIMIT $limit
            """, ("$limit", limit));
        using var r = cmd.ExecuteReader();
        var list = new List<HistoryItem>();
        while (r.Read())
            list.Add(new HistoryItem(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4), Str(r, "summary_status")));
        return list;
    }

    public QueryDetail? GetQuery(long id)
    {
        using var conn = Open();
        string question, created;
        using (var q = Command(conn, "SELECT question, created_at FROM queries WHERE id = $id", ("$id", id)))
        using (var r = q.ExecuteReader())
        {
            if (!r.Read()) return null;
            question = r.GetString(0);
            created = r.GetString(1);
        }

        var responses = new List<ProviderResult>();
        using (var q = Command(conn, "SELECT * FROM responses WHERE query_id = $id ORDER BY id", ("$id", id)))
        using (var r = q.ExecuteReader())
        {
            while (r.Read())
            {
                responses.Add(new ProviderResult
                {
                    ResponseId = r.GetInt64(r.GetOrdinal("id")),
                    ProviderId = r.GetString(r.GetOrdinal("provider_id")),
                    ProviderName = r.GetString(r.GetOrdinal("provider_name")),
                    Model = r.GetString(r.GetOrdinal("model")),
                    Status = r.GetString(r.GetOrdinal("status")),
                    Answer = Str(r, "answer"),
                    Error = Str(r, "error_message"),
                    DurationMs = Long(r, "duration_ms"),
                });
            }
        }

        SummaryResult? summary = null;
        using (var q = Command(conn, "SELECT * FROM summaries WHERE query_id = $id", ("$id", id)))
        using (var r = q.ExecuteReader())
        {
            if (r.Read())
            {
                var comparison = Str(r, "comparison_json");
                summary = new SummaryResult
                {
                    Status = r.GetString(r.GetOrdinal("status")),
                    Model = Str(r, "model"),
                    Comparison = comparison is null ? null : JsonSerializer.Deserialize<ComparisonResult>(comparison, Json),
                    FinalAnswer = Str(r, "final_answer"),
                    UsedProviders = JsonSerializer.Deserialize<List<string>>(Str(r, "used_providers") ?? "[]", Json) ?? new(),
                    MissingProviders = JsonSerializer.Deserialize<List<string>>(Str(r, "missing_providers") ?? "[]", Json) ?? new(),
                    Error = Str(r, "error_message"),
                    DurationMs = Long(r, "duration_ms") ?? 0,
                };
            }
        }
        return new QueryDetail(id, question, created, responses, summary);
    }

    public List<FeedbackItem> ListFeedback(int limit = 200)
    {
        using var conn = Open();
        using var cmd = Command(conn,
            """
            SELECT f.*, q.question, r.provider_name
            FROM feedback f
            JOIN queries q ON q.id = f.query_id
            LEFT JOIN responses r ON r.id = f.response_id
            ORDER BY f.id DESC LIMIT $limit
            """, ("$limit", limit));
        using var r = cmd.ExecuteReader();
        var list = new List<FeedbackItem>();
        while (r.Read())
        {
            list.Add(new FeedbackItem(
                r.GetInt64(r.GetOrdinal("id")), r.GetInt64(r.GetOrdinal("query_id")), r.GetString(r.GetOrdinal("target")),
                Str(r, "provider_name"), (int?)Long(r, "vote"), (int?)Long(r, "rating"),
                r.GetInt64(r.GetOrdinal("is_wrong")) == 1, r.GetInt64(r.GetOrdinal("is_missing")) == 1,
                Str(r, "comment"), r.GetString(r.GetOrdinal("created_at")), r.GetString(r.GetOrdinal("question"))));
        }
        return list;
    }

    /// <summary>Her yapay zeka icin basari orani, ortalama sure ve kullanici degerlendirmeleri.</summary>
    public StatsSummary GetStats()
    {
        using var conn = Open();
        var providers = new List<ProviderStat>();
        using (var cmd = Command(conn,
                   """
                   SELECT r.provider_id, r.provider_name,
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
                   FROM responses r GROUP BY r.provider_id ORDER BY r.provider_name
                   """))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                providers.Add(new ProviderStat(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3),
                    r.IsDBNull(4) ? null : r.GetInt64(4), r.GetInt32(5), r.GetInt32(6), r.GetInt32(7), r.GetInt32(8)));
            }
        }

        int ratingCount = 0, queries = 0, feedback = 0;
        double? avgRating = null;
        using (var cmd = Command(conn,
                   "SELECT COUNT(*), AVG(rating) FROM feedback WHERE target = 'summary' AND rating IS NOT NULL"))
        using (var r = cmd.ExecuteReader())
        {
            if (r.Read())
            {
                ratingCount = r.GetInt32(0);
                avgRating = r.IsDBNull(1) ? null : Math.Round(r.GetDouble(1), 2);
            }
        }
        using (var cmd = Command(conn, "SELECT (SELECT COUNT(*) FROM queries), (SELECT COUNT(*) FROM feedback)"))
        using (var r = cmd.ExecuteReader())
        {
            if (r.Read())
            {
                queries = r.GetInt32(0);
                feedback = r.GetInt32(1);
            }
        }
        return new StatsSummary(providers, ratingCount, avgRating, queries, feedback);
    }
}
