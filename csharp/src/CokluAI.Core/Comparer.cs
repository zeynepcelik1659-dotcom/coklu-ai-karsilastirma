using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CokluAI.Core;

/// <summary>
/// Merkezi karsilastirma ve ortak cevap. Butun cevaplar toplandiktan sonra calisir.
/// Cevaplari tek bir yapay zekaya (SUMMARY_PROVIDERS sirasina gore ilk calisan) verir ve
/// ondan JSON formatinda karsilastirma + ortak cevap ister. Yapay zekalar birbiriyle konusmaz.
/// </summary>
public sealed class Comparer
{
    public const int MaxCharsPerAnswer = 4000;   // cok uzun cevaplar kirpilir (servis limitleri icin)
    public const int SummaryTimeout = 60;        // ortak cevap icin zaman asimi siniri (sn); normalde 5-12 sn surer

    public const string SystemText =
        "Sen tarafsız bir karşılaştırma uzmanısın. Sana bir soru ve farklı yapay zekâ " +
        "sistemlerinin bu soruya verdiği bağımsız cevaplar verilecek. Cevapları karşılaştırıp " +
        "tek bir ortak cevap yazacaksın. Yalnızca geçerli JSON döndür.";

    private const string Template = """
        SORU:
        {question}

        CEVAPLAR:
        {answers}

        GÖREVLER:
        1. Cevapları karşılaştır: ortak noktalar, farklı görüşler, çelişkili bilgiler ve tutarlılık.
        2. Tek bir ortak cevap yaz. Kurallar:
           - Cevapların ortak noktalarını içersin ve önemli bilgiyi kaybetmesin.
           - Gereksiz tekrar içermesin.
           - Çelişkili bilgileri gizlemesin, açıkça belirtsin.
           - Farklı ama değerli görüşleri korusun.
           - Cevaplarda olmayan bir bilgiyi kesin gerçek gibi sunmasın.
           - Sistemlerden biri anlık bilgiye erişemediğini söylediyse bunu belirtsin.
           - Sorunun dilinde yazılsın; Markdown (başlık, liste, kalın yazı) kullanılabilir.
        3. Sistem adı olarak yalnızca şu adları kullan: {names}

        Yalnızca şu yapıda geçerli bir JSON döndür (boş kalan listeler için [] kullan):
        {
          "ortak_noktalar": [{"madde": "...", "destekleyenler": ["Sistem adı"]}],
          "farkli_gorusler": [{"konu": "...", "gorusler": [{"sistem": "Sistem adı", "gorus": "..."}]}],
          "celiskiler": [{"konu": "...", "aciklama": "...", "sistemler": ["Sistem adı"]}],
          "tutarlilik": {"puan": 0, "aciklama": "..."},
          "ortak_cevap": "..."
        }
        "tutarlilik.puan" 0 ile 100 arasında bir tam sayı olmalı (100 = cevaplar tamamen uyumlu).
        """;

    private static readonly Regex Fences = new(@"^```(?:json)?\s*|\s*```$", RegexOptions.IgnoreCase);

    private readonly AiClient _client;
    private readonly AppSettings _settings;
    private readonly AppLog _log;

    public Comparer(AiClient client, AppSettings settings, AppLog log)
    {
        _client = client;
        _settings = settings;
        _log = log;
    }

    public static string BuildPrompt(string question, IReadOnlyList<ProviderResult> successes)
    {
        var blocks = new StringBuilder();
        foreach (var r in successes)
        {
            var answer = r.Answer ?? "";
            if (answer.Length > MaxCharsPerAnswer) answer = answer[..MaxCharsPerAnswer] + " …(kısaltıldı)";
            if (blocks.Length > 0) blocks.Append("\n\n");
            blocks.Append("### ").Append(r.ProviderName).Append('\n').Append(answer);
        }
        return Template.Replace("{question}", question)
            .Replace("{answers}", blocks.ToString())
            .Replace("{names}", string.Join(", ", successes.Select(s => s.ProviderName)));
    }

    /// <summary>Model cevabindaki JSON'u bulur (``` isaretleri veya ek metin olsa bile).</summary>
    public static JsonObject? ExtractJson(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var cleaned = Fences.Replace(text.Trim(), "");
        var start = cleaned.IndexOf('{');
        var end = cleaned.LastIndexOf('}');
        foreach (var candidate in new[] { cleaned, start >= 0 && end > start ? cleaned[start..(end + 1)] : "" })
        {
            if (candidate.Length == 0) continue;
            try
            {
                if (JsonNode.Parse(candidate) is JsonObject obj) return obj;
            }
            catch (JsonException)
            {
                // sonraki adayi dene
            }
        }
        return null;
    }

    /// <summary>JSON'u dogrular ve arayuzun bekledigi temiz bicime getirir. Gecersizse null.</summary>
    public static ComparisonResult? Normalize(JsonObject? data, IReadOnlyList<string> known)
    {
        if (data is null || Text(data["ortak_cevap"]).Length == 0) return null;

        IEnumerable<JsonObject> Items(string key) =>
            data[key] is JsonArray arr ? arr.OfType<JsonObject>() : Enumerable.Empty<JsonObject>();

        int? score = null;
        var consistency = data["tutarlilik"] as JsonObject;
        if (consistency?["puan"] is JsonValue v)
        {
            if (v.TryGetValue<double>(out var d)) score = (int)Math.Round(Math.Clamp(d, 0, 100));
            else if (double.TryParse(v.ToString(), System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                score = (int)Math.Round(Math.Clamp(parsed, 0, 100));
        }

        return new ComparisonResult
        {
            OrtakNoktalar = Items("ortak_noktalar")
                .Where(x => Text(x["madde"]).Length > 0)
                .Select(x => new CommonPoint { Madde = Text(x["madde"]), Destekleyenler = Names(x["destekleyenler"], known) })
                .ToList(),
            FarkliGorusler = Items("farkli_gorusler")
                .Where(x => Text(x["konu"]).Length > 0)
                .Select(x => new DifferentView
                {
                    Konu = Text(x["konu"]),
                    Gorusler = (x["gorusler"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
                        .Where(g => Text(g["gorus"]).Length > 0)
                        .Select(g => new ViewPoint { Sistem = OneName(g["sistem"], known), Gorus = Text(g["gorus"]) })
                        .ToList(),
                })
                .ToList(),
            Celiskiler = Items("celiskiler")
                .Where(x => Text(x["konu"]).Length > 0 || Text(x["aciklama"]).Length > 0)
                .Select(x => new Conflict { Konu = Text(x["konu"]), Aciklama = Text(x["aciklama"]), Sistemler = Names(x["sistemler"], known) })
                .ToList(),
            Tutarlilik = new Consistency { Puan = score, Aciklama = Text(consistency?["aciklama"]) },
            OrtakCevap = Text(data["ortak_cevap"]),
        };
    }

    private static string Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var s) ? s.Trim() : "";

    private static string OneName(JsonNode? node, IReadOnlyList<string> known)
    {
        var name = Text(node);
        return name.Length == 0 ? "" : Match(name, known);
    }

    /// <summary>Modelin yazdigi sistem adlarini bilinen adlarla eslestirir.</summary>
    private static List<string> Names(JsonNode? node, IReadOnlyList<string> known)
    {
        var result = new List<string>();
        if (node is not JsonArray arr) return result;
        foreach (var item in arr)
        {
            var name = Text(item);
            if (name.Length == 0) continue;
            var match = Match(name, known);
            if (!result.Contains(match)) result.Add(match);
        }
        return result;
    }

    private static string Match(string name, IReadOnlyList<string> known)
    {
        var exact = known.FirstOrDefault(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;
        return known.FirstOrDefault(k => k.Contains(name, StringComparison.OrdinalIgnoreCase)
                                         || name.Contains(k, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>Basarili cevaplari karsilastirir ve ortak cevabi uretir. Asla istisna firlatmaz.</summary>
    public async Task<SummaryResult> SummarizeAsync(string question, IReadOnlyList<ProviderResult> results, CancellationToken ct = default)
    {
        var successes = results.Where(r => r.IsSuccess).ToList();
        var summary = new SummaryResult
        {
            UsedProviders = successes.Select(r => r.ProviderName).ToList(),
            MissingProviders = results.Where(r => !r.IsSuccess).Select(r => r.ProviderName).ToList(),
        };

        if (successes.Count < 2)
        {
            summary.Status = "skipped";
            summary.Error = successes.Count == 0
                ? "Hiçbir sistem başarılı cevap vermediği için karşılaştırma yapılamadı."
                : $"Karşılaştırma için en az 2 başarılı cevap gerekir; yalnızca {successes[0].ProviderName} cevap verdi.";
            return summary;
        }

        // Sira SUMMARY_PROVIDERS ayarindan gelir. Bu soruda az once hata veren sistem buyuk olasilikla
        // yine cevap veremez; kullanici bosuna beklemesin diye sona birakilir (OrderBy sirayi korur).
        var providers = _settings.LoadProviders().ToDictionary(p => p.Id);
        var failed = results.Where(r => !r.IsSuccess).Select(r => r.ProviderId).ToHashSet();
        var candidates = _settings.SummaryProviders
            .Where(id => providers.TryGetValue(id, out var p) && p.IsUsable(_settings.Env))
            .Select(id => providers[id])
            .OrderBy(p => failed.Contains(p.Id))
            .ToList();
        if (candidates.Count == 0)
        {
            summary.Status = "error";
            summary.Error = "Ortak cevabı oluşturacak kullanılabilir sistem yok (.env içindeki SUMMARY_PROVIDERS ayarına bakın).";
            return summary;
        }

        var known = summary.UsedProviders;
        var messages = new[]
        {
            new ChatMessage("system", SystemText),
            new ChatMessage("user", BuildPrompt(question, successes)),
        };
        var errors = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (var provider in candidates)
        {
            var summarizer = provider.WithTimeout(Math.Max(provider.Timeout, SummaryTimeout));
            var valid = false;
            for (var attempt = 1; attempt <= 2 && !valid; attempt++) // gecersiz JSON ara sira olur; bir kez daha denenir
            {
                AnswerResult answer;
                try
                {
                    answer = await _client.AskAsync(summarizer, messages, jsonMode: true, ct);
                }
                catch (ProviderException ex)
                {
                    errors.Add($"{provider.Name}: {ex.Message}");
                    _log.Warn($"Ortak cevap hatasi | {provider.Id} | {ex.Status} | {ex.Message}");
                    break;
                }

                var data = Normalize(ExtractJson(answer.Text), known);
                if (data is not null)
                {
                    summary.Status = "success";
                    summary.Model = $"{provider.Name} · {answer.Model}";
                    summary.Comparison = data;
                    summary.FinalAnswer = data.OrtakCevap;
                    summary.DurationMs = watch.ElapsedMilliseconds;
                    return summary;
                }
                _log.Warn($"Ortak cevap gecersiz JSON | {provider.Id} | deneme {attempt}");
                if (attempt == 2) errors.Add($"{provider.Name}: geçerli bir JSON üretmedi");
            }
        }

        summary.Status = "error";
        summary.Error = "Ortak cevap oluşturulamadı. " + string.Join(" | ", errors);
        summary.DurationMs = watch.ElapsedMilliseconds;
        return summary;
    }
}
