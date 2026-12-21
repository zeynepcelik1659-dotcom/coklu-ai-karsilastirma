using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using CokluAI.Core;

namespace CokluAI.Tests;

/// <summary>
/// Testlerde yapay zeka servisleri taklit edilir; gercek internete istek gitmez.
/// Bu taklit cevaplar YALNIZCA testlerde kullanilir, uygulamada asla gosterilmez.
/// </summary>
public sealed class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, string, CancellationToken, Task<HttpResponseMessage>> _responder;

    public FakeHandler(Func<HttpRequestMessage, string, CancellationToken, Task<HttpResponseMessage>> responder) =>
        _responder = responder;

    public List<(HttpRequestMessage Request, string Body)> Calls { get; } = new();

    public int CallsTo(string host) => Calls.Count(c => c.Request.RequestUri!.Host == host);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        lock (Calls) Calls.Add((request, body));
        return await _responder(request, body, ct);
    }
}

public sealed class TestContext : IDisposable
{
    public const string ProvidersJson = """
        {
          "providers": [
            {"id": "a", "name": "Sistem A", "company": "Test", "model": "model-a", "base_url": "https://a.test/v1", "api_key_env": "TEST_KEY_A", "supports_json": true},
            {"id": "b", "name": "Sistem B", "company": "Test", "model": "model-b", "base_url": "https://b.test/v1", "api_key_env": "TEST_KEY_B", "max_tokens": 2048},
            {"id": "c", "name": "Sistem C", "company": "Test", "model": "model-c", "base_url": "https://c.test/v1", "api_key_env": "TEST_KEY_C", "timeout": 1},
            {"id": "d", "name": "Sistem D", "company": "Test", "model": "model-d", "base_url": "https://d.test/v1", "api_key_env": "TEST_KEY_D_YOK"},
            {"id": "claude-test", "name": "Claude Test", "company": "Test", "model": "claude-x", "type": "anthropic", "base_url": "https://anthropic.test/v1", "api_key_env": "TEST_KEY_E"},
            {"id": "f", "name": "Sistem F", "company": "Test", "model": "model-f", "fallback_model": "model-f-lite", "base_url": "https://f.test/v1", "api_key_env": "TEST_KEY_A"},
            {"id": "p", "name": "Ucretli P", "company": "Test", "model": "model-p", "base_url": "https://p.test/v1", "api_key_env": "TEST_KEY_P_YOK", "paid": true,
             "purchase_url": "https://p.test/billing", "keys_url": "https://p.test/keys"}
          ]
        }
        """;

    public TestContext(Func<HttpRequestMessage, string, CancellationToken, Task<HttpResponseMessage>>? responder = null)
    {
        Dir = Path.Combine(Path.GetTempPath(), "cokluai-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
        var providersPath = Path.Combine(Dir, "providers.json");
        File.WriteAllText(providersPath, ProvidersJson);
        var envPath = Path.Combine(Dir, ".env");
        File.WriteAllText(envPath, string.Join("\n",
            "TEST_KEY_A=gizli-a", "TEST_KEY_B=gizli-b", "TEST_KEY_C=gizli-c", "TEST_KEY_E=gizli-e",
            "SUMMARY_PROVIDERS=a,b", "MAX_QUESTION_CHARS=4000"));

        Settings = new AppSettings(providersPath, new EnvFile(envPath), Path.Combine(Dir, "data"));
        Handler = new FakeHandler(responder ?? ((_, _, _) => Task.FromResult(Chat("varsayilan cevap"))));
        Client = new AiClient(new HttpClient(Handler) { Timeout = Timeout.InfiniteTimeSpan }, Settings.Env) { RetryDelay = TimeSpan.Zero };
        Db = new Database(Settings.DbPath);
        Log = new AppLog(Settings.LogDir);
        Comparer = new Comparer(Client, Settings, Log);
        Orchestrator = new Orchestrator(Client, Comparer, Db, Settings, Log);
    }

    public string Dir { get; }
    public AppSettings Settings { get; }
    public FakeHandler Handler { get; }
    public AiClient Client { get; }
    public Database Db { get; }
    public AppLog Log { get; }
    public Comparer Comparer { get; }
    public Orchestrator Orchestrator { get; }

    public ProviderConfig P(string id) => Settings.LoadProviders().First(p => p.Id == id);

    public static HttpResponseMessage Chat(string text) =>
        Json(200, new JsonObject
        {
            ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = text } }),
        }.ToJsonString());

    public static HttpResponseMessage Json(int status, string json) =>
        new((HttpStatusCode)status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public static bool IsSummaryRequest(string body) => body.Contains("GÖREVLER") || body.Contains("G\\u00D6REVLER");

    public const string ValidSummary = """
        {
          "ortak_noktalar": [{"madde": "Ortak bilgi", "destekleyenler": ["Sistem A", "sistem b"]}],
          "farkli_gorusler": [],
          "celiskiler": [{"konu": "Sayi", "aciklama": "A 5 diyor, B 6 diyor", "sistemler": ["Sistem A", "Sistem B"]}],
          "eksik_bilgiler": [],
          "tutarlilik": {"puan": 82, "aciklama": "Buyuk olcude uyumlu"},
          "ortak_cevap": "Birlesik cevap metni"
        }
        """;

    public void Dispose()
    {
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
