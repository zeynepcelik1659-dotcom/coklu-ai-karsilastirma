using System.Diagnostics;

namespace CokluAI.Core;

/// <summary>
/// Soruyu secili butun yapay zekalara AYNI ANDA gonderir.
/// - Her yapay zeka soruyu bagimsiz alir; birinin cevabi digerine verilmez.
/// - Gelen her cevap beklemeden arayuze iletilir (yavas olan digerlerini bekletmez).
/// - Bir sistemin hatasi digerlerini durdurmaz; basarisiz istekler de kaydedilir.
/// - Ucretli ve anahtari olmayan sisteme istek gonderilmez; "satin alma gerekli" denir.
/// - Hepsi bitince merkezi karsilastirma calisir.
/// </summary>
public sealed class Orchestrator
{
    private readonly AiClient _client;
    private readonly Comparer _comparer;
    private readonly Database _db;
    private readonly AppSettings _settings;
    private readonly AppLog _log;

    public Orchestrator(AiClient client, Comparer comparer, Database db, AppSettings settings, AppLog log)
    {
        _client = client;
        _comparer = comparer;
        _db = db;
        _settings = settings;
        _log = log;
    }

    /// <summary>Soru gecersizse kullaniciya gosterilecek mesaji, gecerliyse null dondurur.</summary>
    public static string? ValidateQuestion(string? question, int maxChars)
    {
        var q = (question ?? "").Trim();
        if (q.Length == 0) return "Soru boş olamaz. Lütfen bir soru yazın.";
        if (q.Length > maxChars) return $"Soru en fazla {maxChars} karakter olabilir (şu an {q.Length} karakter).";
        return null;
    }

    public async Task<long> RunQueryAsync(string question, IReadOnlyList<ProviderConfig> providers,
        Action<QueryEvent> onEvent, CancellationToken ct = default)
    {
        question = question.Trim();
        var error = ValidateQuestion(question, _settings.MaxQuestionChars);
        if (error is not null) throw new ArgumentException(error);
        if (providers.Count == 0)
            throw new ArgumentException("Bu sorguda kullanılacak yapay zekâ sistemi yok. .env dosyasına API anahtarı ekleyin veya Ollama'yı çalıştırın.");

        var queryId = _db.CreateQuery(question);
        onEvent(new QueryEvent(QueryEventType.Start, queryId));

        var pending = providers.Select(p => CallProviderAsync(p, question, ct)).ToList();
        var results = new List<ProviderResult>();
        while (pending.Count > 0)
        {
            var finished = await Task.WhenAny(pending);
            pending.Remove(finished);
            var result = await finished;
            result.ResponseId = _db.SaveResponse(queryId, result);
            if (!result.IsSuccess)
                _log.Warn($"Basarisiz istek | sorgu={queryId} | {result.ProviderId} | {result.Status} | {result.Error}");
            results.Add(result);
            onEvent(new QueryEvent(QueryEventType.Response, queryId, Response: result));
        }

        onEvent(new QueryEvent(QueryEventType.SummaryStart, queryId));
        var summary = await _comparer.SummarizeAsync(question, results, ct);
        _db.SaveSummary(queryId, summary);
        onEvent(new QueryEvent(QueryEventType.Summary, queryId, Summary: summary));
        onEvent(new QueryEvent(QueryEventType.Done, queryId));
        return queryId;
    }

    /// <summary>Tek bir yapay zekaya soruyu sorar. Hata olsa bile her zaman bir sonuc dondurur.</summary>
    public async Task<ProviderResult> CallProviderAsync(ProviderConfig p, string question, CancellationToken ct = default)
    {
        var result = new ProviderResult { ProviderId = p.Id, ProviderName = p.Name, Model = p.Model, Color = p.Color };

        if (p.NeedsPurchase(_settings.Env))
        {
            result.Status = Statuses.PurchaseRequired;
            result.Error = "Bu yapay zekâ ücretli. Cevap almak için kredi yükleyip API anahtarı eklemelisiniz.";
            result.DurationMs = 0;
            return result;
        }

        var watch = Stopwatch.StartNew();
        try
        {
            var answer = await _client.AskAsync(p, new[]
            {
                new ChatMessage("system", AiClient.SystemPrompt),
                new ChatMessage("user", question),
            }, ct: ct);
            result.Model = answer.Model;
            result.FallbackUsed = answer.FallbackUsed;
            result.Answer = answer.Text;
            result.Status = answer.Text.Length > 0 ? Statuses.Success : Statuses.Empty;
            if (answer.Text.Length == 0) result.Error = "Sistem boş bir cevap döndürdü.";
        }
        catch (ProviderException ex)
        {
            result.Status = ex.Status;
            result.Error = ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Beklenmeyen hata da diger sistemleri etkilememeli.
            result.Status = Statuses.Error;
            result.Error = $"Beklenmeyen hata: {ex.GetType().Name}";
            _log.Error($"Beklenmeyen hata | {p.Id} | {ex}");
        }
        result.DurationMs = watch.ElapsedMilliseconds;
        return result;
    }
}
