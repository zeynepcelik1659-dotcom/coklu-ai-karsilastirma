using System.Text.Json.Serialization;

namespace CokluAI.Core;

/// <summary>Bir cevabin veya istegin durumu (veritabaninda da bu degerler tutulur).</summary>
public static class Statuses
{
    public const string Success = "success";
    public const string Timeout = "timeout";
    public const string RateLimited = "rate_limited";
    public const string PaymentRequired = "payment_required";   // anahtar var, kredi/abonelik yok
    public const string PurchaseRequired = "purchase_required"; // ucretli sistem, anahtar hic girilmemis
    public const string AuthError = "auth_error";
    public const string ConnectionError = "connection_error";
    public const string Empty = "empty";
    public const string Error = "error";
    public const string NotConfigured = "not_configured";
}

/// <summary>Kullaniciya gosterilebilecek, siniflandirilmis hata.</summary>
public sealed class ProviderException : Exception
{
    public ProviderException(string status, string message, int? httpCode = null) : base(message)
    {
        Status = status;
        HttpCode = httpCode;
    }

    public string Status { get; }
    public int? HttpCode { get; }
}

public sealed record ChatMessage(string Role, string Content);

/// <summary>Bir yapay zekanin cevabi ve cevabi gercekte ureten model.</summary>
public sealed record AnswerResult(string Text, string Model, bool FallbackUsed);

public sealed record HealthResult(string Id, string Status, string Text, long? Ms);

/// <summary>Bir yapay zekanin bir soruya verdigi cevap (basarisiz olsa bile).</summary>
public sealed class ProviderResult
{
    public string ProviderId { get; set; } = "";
    public string ProviderName { get; set; } = "";
    public string Model { get; set; } = "";
    public string Color { get; set; } = "#7c8aa5";
    public string Status { get; set; } = Statuses.Error;
    public string? Answer { get; set; }
    public string? Error { get; set; }
    public long? DurationMs { get; set; }
    public bool FallbackUsed { get; set; }
    public long ResponseId { get; set; }
    public bool IsSuccess => Status == Statuses.Success;
}

// ---------------------------------------------------------------- karsilastirma

public sealed class CommonPoint
{
    [JsonPropertyName("madde")] public string Madde { get; set; } = "";
    [JsonPropertyName("destekleyenler")] public List<string> Destekleyenler { get; set; } = new();
}

public sealed class ViewPoint
{
    [JsonPropertyName("sistem")] public string Sistem { get; set; } = "";
    [JsonPropertyName("gorus")] public string Gorus { get; set; } = "";
}

public sealed class DifferentView
{
    [JsonPropertyName("konu")] public string Konu { get; set; } = "";
    [JsonPropertyName("gorusler")] public List<ViewPoint> Gorusler { get; set; } = new();
}

public sealed class Conflict
{
    [JsonPropertyName("konu")] public string Konu { get; set; } = "";
    [JsonPropertyName("aciklama")] public string Aciklama { get; set; } = "";
    [JsonPropertyName("sistemler")] public List<string> Sistemler { get; set; } = new();
}

public sealed class MissingInfo
{
    [JsonPropertyName("sistem")] public string Sistem { get; set; } = "";
    [JsonPropertyName("eksik")] public string Eksik { get; set; } = "";
}

public sealed class Consistency
{
    [JsonPropertyName("puan")] public int? Puan { get; set; }
    [JsonPropertyName("aciklama")] public string Aciklama { get; set; } = "";
}

public sealed class ComparisonResult
{
    [JsonPropertyName("ortak_noktalar")] public List<CommonPoint> OrtakNoktalar { get; set; } = new();
    [JsonPropertyName("farkli_gorusler")] public List<DifferentView> FarkliGorusler { get; set; } = new();
    [JsonPropertyName("celiskiler")] public List<Conflict> Celiskiler { get; set; } = new();
    [JsonPropertyName("eksik_bilgiler")] public List<MissingInfo> EksikBilgiler { get; set; } = new();
    [JsonPropertyName("tutarlilik")] public Consistency Tutarlilik { get; set; } = new();
    [JsonPropertyName("ortak_cevap")] public string OrtakCevap { get; set; } = "";
}

public sealed class SummaryResult
{
    public string Status { get; set; } = "skipped"; // success, error, skipped
    public string? Model { get; set; }
    public ComparisonResult? Comparison { get; set; }
    public string? FinalAnswer { get; set; }
    public List<string> UsedProviders { get; set; } = new();
    public List<string> MissingProviders { get; set; } = new();
    public string? Error { get; set; }
    public long DurationMs { get; set; }
}

// ---------------------------------------------------------------- akis olaylari

public enum QueryEventType { Start, Response, SummaryStart, Summary, Done }

public sealed record QueryEvent(QueryEventType Type, long QueryId, ProviderResult? Response = null, SummaryResult? Summary = null);

// ---------------------------------------------------------------- gecmis ve geri bildirim

public sealed record HistoryItem(long Id, string Question, string CreatedAt, int Total, int Success, string? SummaryStatus);

public sealed record QueryDetail(long Id, string Question, string CreatedAt, List<ProviderResult> Responses, SummaryResult? Summary);

public sealed class FeedbackInput
{
    public long QueryId { get; set; }
    public string Target { get; set; } = "general"; // response, summary, general
    public long? ResponseId { get; set; }
    public int? Vote { get; set; }                  // -1 veya 1
    public int? Rating { get; set; }                // 1-5
    public bool IsWrong { get; set; }
    public bool IsMissing { get; set; }
    public string? Comment { get; set; }
}

public sealed record FeedbackItem(long Id, long QueryId, string Target, string? ProviderName, int? Vote, int? Rating,
    bool IsWrong, bool IsMissing, string? Comment, string CreatedAt, string Question);

public sealed record ProviderStat(string ProviderId, string ProviderName, int Total, int Success, long? AvgMs,
    int Likes, int Dislikes, int Wrong, int Missing);

public sealed record StatsSummary(List<ProviderStat> Providers, int SummaryRatingCount, double? SummaryAvgRating,
    int QueryCount, int FeedbackCount);
