using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CokluAI.Core;

/// <summary>
/// Yapay zeka servislerine baglanti.
/// Gemini, Groq, Cloudflare, Ollama, OpenAI ve DeepSeek ayni "OpenAI uyumlu" formati
/// kullandigi icin hepsi tek bir yontemle cagrilir; Claude'un ayri bir yontemi vardir.
/// Her hata, kullaniciya gosterilebilecek anlasilir bir ProviderException'a cevrilir.
/// </summary>
public sealed class AiClient
{
    /// <summary>Her yapay zekaya ayni talimat verilir; cevaplar birbirinden bagimsizdir.</summary>
    public const string SystemPrompt =
        "Sen yardımcı bir asistansın. Soruyu, soru hangi dilde sorulduysa o dilde, açık ve " +
        "doğru şekilde cevapla. Anlık veya gerçek zamanlı bilgiye (hava durumu, döviz kuru, " +
        "güncel haberler gibi) erişimin yoksa bunu açıkça belirt ve tahmin uydurma. " +
        "Emin olmadığın bilgileri kesinmiş gibi sunma.";

    public const string AnthropicVersion = "2023-06-01";
    public const int MaxOutputTokens = 2048;

    // Bu HTTP kodlarinda servis gecici olarak mesgul/limitli demektir: yedek model veya tekrar denenir.
    private static readonly HashSet<int> RetryableCodes = new() { 429, 500, 502, 503, 504 };
    private static readonly Regex ThinkBlock = new("<think>.*?</think>", RegexOptions.Singleline | RegexOptions.IgnoreCase);

    private readonly HttpClient _http;
    private readonly EnvFile _env;

    public AiClient(HttpClient http, EnvFile env)
    {
        _http = http;
        _env = env;
    }

    /// <summary>Sunucu hatasinda tekrar denemeden once beklenen sure (testlerde 0 yapilir).</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1.5);

    // ------------------------------------------------------------------ soru sorma

    /// <summary>
    /// Bir yapay zekaya mesaj gonderir ve temizlenmis cevabi dondurur.
    /// Servis gecici olarak mesgulse (503 vb.) veya limiti dolduysa (429):
    /// fallback_model tanimliysa o denenir, degilse sunucu hatalarinda ayni model bir kez daha denenir.
    /// </summary>
    public async Task<AnswerResult> AskAsync(ProviderConfig p, IReadOnlyList<ChatMessage> messages,
        bool jsonMode = false, CancellationToken ct = default)
    {
        if (!p.IsUsable(_env))
            throw new ProviderException(Statuses.NotConfigured, p.ConfigStatus(_env).Text);

        try
        {
            return new AnswerResult(await AskOnceAsync(p, messages, jsonMode, ct), p.Model, false);
        }
        catch (ProviderException first) when (first.HttpCode is int code && RetryableCodes.Contains(code)
                                              && first.Status != Statuses.PaymentRequired)
        {
            if (!string.IsNullOrEmpty(p.FallbackModel))
            {
                var backup = p.WithModel(p.FallbackModel);
                try
                {
                    return new AnswerResult(await AskOnceAsync(backup, messages, jsonMode, ct), backup.Model, true);
                }
                catch (ProviderException second)
                {
                    throw new ProviderException(second.Status,
                        $"{first.Message} Yedek model ({backup.Model}) de başarısız oldu: {second.Message}", second.HttpCode);
                }
            }
            if (first.HttpCode == 429) throw; // ayni modelde hemen tekrar denemek limiti asmaz
            await Task.Delay(RetryDelay, ct);
            return new AnswerResult(await AskOnceAsync(p, messages, jsonMode, ct), p.Model, false);
        }
    }

    private async Task<string> AskOnceAsync(ProviderConfig p, IReadOnlyList<ChatMessage> messages, bool jsonMode, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(p.Timeout));

        using var request = BuildRequest(p, messages, jsonMode);
        string body;
        int status;
        string? retryAfter;
        try
        {
            using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
            body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            status = (int)response.StatusCode;
            retryAfter = response.Headers.RetryAfter?.Delta?.TotalSeconds.ToString("0");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ProviderException(Statuses.Timeout, $"Zaman aşımı: {p.Timeout} saniye içinde cevap gelmedi.");
        }
        catch (HttpRequestException ex)
        {
            throw ConnectionError(p, ex);
        }

        RaiseForStatus(status, body, retryAfter, p);
        return CleanAnswer(ExtractText(p, body));
    }

    private HttpRequestMessage BuildRequest(ProviderConfig p, IReadOnlyList<ChatMessage> messages, bool jsonMode)
    {
        var apiKey = p.ApiKey(_env);
        JsonObject body;
        HttpRequestMessage request;

        if (p.Type == "anthropic")
        {
            var system = string.Join("\n\n", messages.Where(m => m.Role == "system").Select(m => m.Content));
            var chat = new JsonArray(messages.Where(m => m.Role != "system")
                .Select(m => (JsonNode)new JsonObject { ["role"] = m.Role, ["content"] = m.Content }).ToArray());
            body = new JsonObject
            {
                ["model"] = p.Model,
                ["max_tokens"] = MaxOutputTokens,
                ["system"] = system,
                ["messages"] = chat,
            };
            request = new HttpRequestMessage(HttpMethod.Post, p.ResolvedBaseUrl(_env) + "/messages");
            request.Headers.Add("x-api-key", apiKey);
            request.Headers.Add("anthropic-version", AnthropicVersion);
        }
        else
        {
            var chat = new JsonArray(messages
                .Select(m => (JsonNode)new JsonObject { ["role"] = m.Role, ["content"] = m.Content }).ToArray());
            body = new JsonObject { ["model"] = p.Model, ["messages"] = chat };
            if (p.MaxTokens is int maxTokens) body["max_tokens"] = maxTokens;
            if (jsonMode && p.SupportsJson) body["response_format"] = new JsonObject { ["type"] = "json_object" };
            request = new HttpRequestMessage(HttpMethod.Post, p.ResolvedBaseUrl(_env) + "/chat/completions");
            if (apiKey.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        return request;
    }

    private static string ExtractText(ProviderConfig p, string body)
    {
        try
        {
            var root = JsonNode.Parse(body);
            if (p.Type == "anthropic")
            {
                var blocks = root?["content"]?.AsArray() ?? throw new FormatException();
                return string.Concat(blocks.Where(b => b?["type"]?.GetValue<string>() == "text")
                    .Select(b => b?["text"]?.GetValue<string>() ?? ""));
            }
            var content = root?["choices"]?[0]?["message"]?["content"];
            return content is null ? "" : content.GetValue<string>();
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException or NullReferenceException)
        {
            throw new ProviderException(Statuses.Error, "Servisin cevap formatı beklenenden farklı.");
        }
    }

    // Bazi modeller dusunme surecini <think>...</think> icinde cevaba ekler; bunu temizleriz.
    public static string CleanAnswer(string? text) => ThinkBlock.Replace(text ?? "", "").Trim();

    // ------------------------------------------------------------------ hata siniflandirma

    private void RaiseForStatus(int code, string body, string? retryAfter, ProviderConfig p)
    {
        if (code < 400) return;
        var detail = ErrorDetail(body);
        var key = p.ApiKey(_env);
        if (key.Length > 0) detail = detail.Replace(key, "***"); // anahtar asla mesajda gorunmesin
        var lower = body.ToLowerInvariant();

        // Servislerin "kredi bitti" mesajlari farkli kodlarla gelir.
        if (code == 429 && lower.Contains("insufficient_quota"))
            throw new ProviderException(Statuses.PaymentRequired,
                "Hesapta kredi kalmamış (insufficient_quota). Kredi yükleyip tekrar deneyin.", code);
        if (code == 400 && lower.Contains("credit balance is too low"))
            throw new ProviderException(Statuses.PaymentRequired,
                "Kredi bakiyesi yetersiz. Kredi yükleyip tekrar deneyin.", code);
        if (code == 429)
        {
            var extra = retryAfter is { Length: > 0 } ? $" Yaklaşık {retryAfter} sn sonra tekrar deneyin." : "";
            throw new ProviderException(Statuses.RateLimited, "Kullanım limiti doldu (HTTP 429)." + extra, code);
        }
        if (code == 402)
            throw new ProviderException(Statuses.PaymentRequired,
                $"Bu servis için abonelik veya kredi gerekiyor (HTTP 402): {detail} " +
                "Servis panelinden bakiyenizi veya planınızı kontrol edin.", code);
        if (code is 401 or 403)
            throw new ProviderException(Statuses.AuthError, $"API anahtarı geçersiz veya yetkisiz (HTTP {code}). {detail}", code);
        if (code == 404)
            throw new ProviderException(Statuses.Error,
                $"Model veya adres bulunamadı (HTTP 404). providers.json'daki model adını kontrol edin. {detail}", code);
        if (code == 503)
            throw new ProviderException(Statuses.Error, "Servis şu an çok yoğun veya geçici olarak kullanılamıyor (HTTP 503).", code);
        if (code >= 500)
            throw new ProviderException(Statuses.Error, $"Servis geçici olarak hata verdi (HTTP {code}).", code);
        throw new ProviderException(Statuses.Error, $"İstek reddedildi (HTTP {code}). {detail}", code);
    }

    /// <summary>Servisin hata mesajini kisa ve guvenli bicimde cikarir.</summary>
    public static string ErrorDetail(string body)
    {
        string Cut(string? s) => (s ?? "").Length > 200 ? s![..200] : s ?? "";
        try
        {
            var node = JsonNode.Parse(body);
            if (node is JsonArray arr && arr.Count > 0) node = arr[0];
            if (node is not JsonObject obj) return Cut(body);
            if (obj["errors"] is JsonArray errors && errors.Count > 0)           // Cloudflare
                return Cut(errors[0]?["message"]?.ToString() ?? errors[0]?.ToString());
            if (obj["error"] is JsonObject err)                                  // OpenAI, Groq, Gemini, Claude
                return Cut(err["message"]?.ToString() ?? err["code"]?.ToString() ?? err.ToJsonString());
            if (obj["error"] is JsonNode errText) return Cut(errText.ToString());
            return Cut(obj["message"]?.ToString() ?? obj["detail"]?.ToString() ?? obj.ToJsonString()); // Mistral vb.
        }
        catch (JsonException)
        {
            return Cut(body);
        }
    }

    private static ProviderException ConnectionError(ProviderConfig p, Exception ex) =>
        p.Id == "ollama"
            ? new ProviderException(Statuses.ConnectionError, "Ollama çalışmıyor veya kurulu değil.")
            : new ProviderException(Statuses.ConnectionError, "Servise bağlanılamadı. İnternet bağlantınızı kontrol edin.");

    // ------------------------------------------------------------------ baglanti testi

    /// <summary>Soru sormadan baglantiyi test eder (model listesi istenir; kota harcamaz).</summary>
    public async Task<HealthResult> CheckHealthAsync(ProviderConfig p, CancellationToken ct = default)
    {
        var (status, text) = p.ConfigStatus(_env);
        if (!p.IsUsable(_env)) return new HealthResult(p.Id, status, text, null);

        var watch = Stopwatch.StartNew();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var request = new HttpRequestMessage(HttpMethod.Get, p.ResolvedHealthUrl(_env));
        var key = p.ApiKey(_env);
        if (p.Type == "anthropic")
        {
            request.Headers.Add("x-api-key", key);
            request.Headers.Add("anthropic-version", AnthropicVersion);
        }
        else if (key.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        try
        {
            using var response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            RaiseForStatus((int)response.StatusCode, body, null, p);
            status = "ok";
            text = "Bağlantı başarılı";
            var ids = ModelIds(body);
            if (ids.Count > 0 && !ids.Any(id => SameModel(p.Model, id)))
            {
                status = "warning";
                text = p.Id == "ollama"
                    ? $"Ollama çalışıyor ama model indirilmemiş. Komut: ollama pull {p.Model}"
                    : $"Bağlantı var ama '{p.Model}' modeli listede yok.";
            }
        }
        catch (ProviderException ex)
        {
            status = ex.Status;
            text = ex.Message;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            status = Statuses.Timeout;
            text = "Bağlantı testi zaman aşımına uğradı.";
        }
        catch (HttpRequestException ex)
        {
            var err = ConnectionError(p, ex);
            status = err.Status;
            text = err.Message;
        }
        return new HealthResult(p.Id, status, text, watch.ElapsedMilliseconds);
    }

    /// <summary>Model listesindeki adlari cikarir: {"data":[{"id"}]} veya Cloudflare {"result":[{"name"}]}.</summary>
    public static List<string> ModelIds(string body)
    {
        try
        {
            if (JsonNode.Parse(body) is not JsonObject obj) return new();
            JsonArray? items = null;
            var field = "";
            if (obj["data"] is JsonArray data) (items, field) = (data, "id");
            else if (obj["result"] is JsonArray result) (items, field) = (result, "name");
            if (items is null) return new();
            return items.Select(i => i?[field]?.ToString() ?? "").Where(s => s.Length > 0).ToList();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    // Gemini "models/gemini-..." seklinde dondurur
    private static bool SameModel(string wanted, string listed) => listed == wanted || listed.EndsWith("/" + wanted);
}
