using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CokluAI.Core;

/// <summary>providers.json dosyasindaki bir yapay zeka sistemi.</summary>
public sealed class ProviderConfig
{
    private static readonly Regex Placeholder = new(@"\{([A-Z0-9_]+)\}", RegexOptions.Compiled);

    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("company")] public string Company { get; set; } = "";
    [JsonPropertyName("model")] public string Model { get; set; } = "";
    [JsonPropertyName("base_url")] public string BaseUrl { get; set; } = "";
    [JsonPropertyName("api_key_env")] public string? ApiKeyEnv { get; set; }

    /// <summary>openai_compat (Gemini, Groq, Cloudflare, Ollama, OpenAI, DeepSeek) veya anthropic.</summary>
    [JsonPropertyName("type")] public string Type { get; set; } = "openai_compat";

    [JsonPropertyName("paid")] public bool Paid { get; set; }
    [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
    [JsonPropertyName("timeout")] public int Timeout { get; set; } = 60;
    [JsonPropertyName("color")] public string Color { get; set; } = "#7c8aa5";
    [JsonPropertyName("supports_json")] public bool SupportsJson { get; set; }
    [JsonPropertyName("health_url")] public string? HealthUrl { get; set; }

    /// <summary>Ana model cok yogunsa (503) veya limiti dolduysa (429) denenecek model.</summary>
    [JsonPropertyName("fallback_model")] public string? FallbackModel { get; set; }

    /// <summary>
    /// En fazla cevap uzunlugu (token). Yalnizca varsayilani cok kisa olan servisler icin
    /// yazilir (Cloudflare Workers AI varsayilan olarak ~256 token'da cevabi keser).
    /// OpenAI'nin yeni modelleri bu alani kabul etmedigi icin herkese gonderilmez.
    /// </summary>
    [JsonPropertyName("max_tokens")] public int? MaxTokens { get; set; }

    /// <summary>Ucretli sistemler icin resmi odeme (kredi yukleme) sayfasi.</summary>
    [JsonPropertyName("purchase_url")] public string? PurchaseUrl { get; set; }

    /// <summary>Ucretli sistemler icin API anahtari olusturma sayfasi.</summary>
    [JsonPropertyName("keys_url")] public string? KeysUrl { get; set; }

    [JsonPropertyName("price_note")] public string? PriceNote { get; set; }

    public ProviderConfig WithModel(string model)
    {
        var copy = (ProviderConfig)MemberwiseClone();
        copy.Model = model;
        return copy;
    }

    public ProviderConfig WithTimeout(int seconds)
    {
        var copy = (ProviderConfig)MemberwiseClone();
        copy.Timeout = seconds;
        return copy;
    }

    /// <summary>Calismasi icin .env dosyasinda dolu olmasi gereken degiskenler.</summary>
    public IReadOnlyList<string> RequiredEnv()
    {
        var names = Placeholder.Matches(BaseUrl).Select(m => m.Groups[1].Value).ToList();
        if (!string.IsNullOrEmpty(ApiKeyEnv)) names.Add(ApiKeyEnv);
        return names;
    }

    public IReadOnlyList<string> MissingEnv(EnvFile env) =>
        RequiredEnv().Where(name => string.IsNullOrWhiteSpace(env.Get(name))).ToList();

    public string ApiKey(EnvFile env) => string.IsNullOrEmpty(ApiKeyEnv) ? "" : env.Get(ApiKeyEnv);

    public string ResolvedBaseUrl(EnvFile env) => Fill(BaseUrl, env).TrimEnd('/');

    public string ResolvedHealthUrl(EnvFile env) =>
        HealthUrl is { Length: > 0 } ? Fill(HealthUrl, env) : ResolvedBaseUrl(env) + "/models";

    public bool IsUsable(EnvFile env) => Enabled && MissingEnv(env).Count == 0;

    /// <summary>Ucretli ve anahtari girilmemis: cevap icin once satin alma gerekir.</summary>
    public bool NeedsPurchase(EnvFile env) => Enabled && Paid && !IsUsable(env);

    /// <summary>Yalnizca ayarlara bakar; gercek baglanti testi AiClient.CheckHealthAsync ile yapilir.</summary>
    public (string Status, string Text) ConfigStatus(EnvFile env)
    {
        if (!Enabled) return ("disabled", "providers.json dosyasında kapalı");
        var missing = MissingEnv(env);
        if (missing.Count > 0)
        {
            return Paid
                ? ("missing_key", "Ücretli servis — kullanmak için kredi yükleyip API anahtarı ekleyin")
                : ("missing_key", "Anahtar tanımlı değil (" + string.Join(", ", missing) + ")");
        }
        if (string.IsNullOrEmpty(ApiKeyEnv)) return ("no_key_needed", "Anahtar gerekmez");
        return ("configured", "Anahtar tanımlı");
    }

    private static string Fill(string template, EnvFile env) =>
        Placeholder.Replace(template, m => env.Get(m.Groups[1].Value));
}

/// <summary>providers.json dosyasini okur.</summary>
public static class ProviderCatalog
{
    private sealed class FileModel
    {
        [JsonPropertyName("providers")] public List<ProviderConfig> Providers { get; set; } = new();
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static List<ProviderConfig> Load(string path)
    {
        var json = File.ReadAllText(path);
        var model = JsonSerializer.Deserialize<FileModel>(json, Options)
                    ?? throw new InvalidDataException("providers.json okunamadı.");
        foreach (var p in model.Providers)
        {
            if (string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.BaseUrl) || string.IsNullOrWhiteSpace(p.Model))
                throw new InvalidDataException($"providers.json içindeki bir kayıtta id, model veya base_url eksik: '{p.Name}'");
        }
        return model.Providers;
    }
}
