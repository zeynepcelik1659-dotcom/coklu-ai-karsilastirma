using System.Net;
using System.Text.Json.Nodes;
using CokluAI.Core;
using static CokluAI.Tests.TestContext;

namespace CokluAI.Tests;

public class AiClientTests
{
    private static readonly ChatMessage[] Messages = { new("system", "talimat"), new("user", "Merhaba?") };

    private static Task<HttpResponseMessage> Reply(HttpResponseMessage response) => Task.FromResult(response);

    [Fact]
    public async Task Basarili_cevap_ve_dusunme_etiketi_temizlenir()
    {
        using var t = new TestContext((_, _, _) => Reply(Chat("<think>ic dusunce</think>  Merhaba!")));
        var result = await t.Client.AskAsync(t.P("a"), Messages);
        Assert.Equal("Merhaba!", result.Text);
        Assert.Equal("model-a", result.Model);
        Assert.False(result.FallbackUsed);
        Assert.Equal("Bearer gizli-a", t.Handler.Calls[0].Request.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task Kota_doldu_429()
    {
        using var t = new TestContext((_, _, _) =>
        {
            var r = Json(429, """{"error":{"message":"limit"}}""");
            r.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            return Reply(r);
        });
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.Equal(Statuses.RateLimited, ex.Status);
        Assert.Contains("30", ex.Message);
        Assert.Single(t.Handler.Calls); // kota dolunca ayni model hemen tekrar denenmez
    }

    [Fact]
    public async Task OpenAI_insufficient_quota_kredi_gerekli_sayilir()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(429,
            """{"error":{"message":"You exceeded your current quota","type":"insufficient_quota","code":"insufficient_quota"}}""")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.Equal(Statuses.PaymentRequired, ex.Status);
    }

    [Fact]
    public async Task Claude_kredi_yetersiz_mesaji_kredi_gerekli_sayilir()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(400,
            """{"type":"error","error":{"type":"invalid_request_error","message":"Your credit balance is too low to access the Anthropic API. Please go to Plans & Billing to upgrade or purchase credits."}}""")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("claude-test"), Messages));
        Assert.Equal(Statuses.PaymentRequired, ex.Status);
    }

    [Fact]
    public async Task Abonelik_gerekli_402()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(402,
            """{"object":"error","message":"You need a subscription to access this API."}""")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.Equal(Statuses.PaymentRequired, ex.Status);
        Assert.Contains("subscription", ex.Message);
    }

    [Fact]
    public async Task Gecersiz_anahtar_401()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(401, """{"error":{"message":"Invalid API key"}}""")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.Equal(Statuses.AuthError, ex.Status);
    }

    [Fact]
    public async Task Zaman_asimi()
    {
        using var t = new TestContext(async (_, _, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return Chat("gec");
        });
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("c"), Messages)); // c: 1 sn
        Assert.Equal(Statuses.Timeout, ex.Status);
    }

    [Fact]
    public async Task Baglanti_hatasi()
    {
        using var t = new TestContext((_, _, _) => throw new HttpRequestException("yok"));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.Equal(Statuses.ConnectionError, ex.Status);
    }

    [Fact]
    public async Task Anahtar_yoksa_istek_gonderilmez()
    {
        using var t = new TestContext();
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("d"), Messages));
        Assert.Equal(Statuses.NotConfigured, ex.Status);
        Assert.Empty(t.Handler.Calls);
    }

    [Fact]
    public async Task Hata_mesajinda_anahtar_gorunmez()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(400, """{"error":{"message":"bad key gizli-a"}}""")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("a"), Messages));
        Assert.DoesNotContain("gizli-a", ex.Message);
        Assert.Contains("***", ex.Message);
    }

    [Fact]
    public async Task Claude_formati()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(200, """{"content":[{"type":"text","text":"Claude cevabi"}]}""")));
        var result = await t.Client.AskAsync(t.P("claude-test"), Messages);
        Assert.Equal("Claude cevabi", result.Text);
        var (request, body) = t.Handler.Calls[0];
        Assert.Equal("gizli-e", request.Headers.GetValues("x-api-key").Single());
        Assert.EndsWith("/messages", request.RequestUri!.AbsolutePath);
        Assert.Equal("talimat", JsonNode.Parse(body)!["system"]!.GetValue<string>());
    }

    [Fact]
    public async Task Cevap_uzunlugu_siniri_yalnizca_tanimli_sistemlere_gonderilir()
    {
        // Cloudflare gibi varsayilani kisa olan servislerde cevap yarida kesilmesin diye
        // max_tokens gonderilir; tanimlanmayan sistemlere (or. OpenAI) bu alan eklenmez.
        using var t = new TestContext();
        await t.Client.AskAsync(t.P("b"), Messages);
        await t.Client.AskAsync(t.P("a"), Messages);
        Assert.Equal(2048, JsonNode.Parse(t.Handler.Calls[0].Body)!["max_tokens"]!.GetValue<int>());
        Assert.Null(JsonNode.Parse(t.Handler.Calls[1].Body)!["max_tokens"]);
    }

    [Fact]
    public async Task Ana_model_mesgulse_yedek_model_kullanilir()
    {
        using var t = new TestContext((_, body, _) =>
            Reply(JsonNode.Parse(body)!["model"]!.GetValue<string>() == "model-f" ? Json(503, "{}") : Chat("yedek cevap")));
        var result = await t.Client.AskAsync(t.P("f"), Messages);
        Assert.Equal("yedek cevap", result.Text);
        Assert.Equal("model-f-lite", result.Model);
        Assert.True(result.FallbackUsed);
    }

    [Fact]
    public async Task Yedek_model_de_basarisizsa_iki_hata_birlikte_bildirilir()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(503, "{}")));
        var ex = await Assert.ThrowsAsync<ProviderException>(() => t.Client.AskAsync(t.P("f"), Messages));
        Assert.Contains("Yedek model (model-f-lite)", ex.Message);
    }

    [Fact]
    public async Task Sunucu_hatasinda_bir_kez_tekrar_denenir()
    {
        var count = 0;
        using var t = new TestContext((_, _, _) => Reply(++count == 1 ? Json(503, "{}") : Chat("ikinci denemede geldi")));
        var result = await t.Client.AskAsync(t.P("b"), Messages);
        Assert.Equal("ikinci denemede geldi", result.Text);
        Assert.Equal(2, t.Handler.Calls.Count);
    }

    [Fact]
    public async Task Baglanti_testi_model_listesi()
    {
        using var t = new TestContext((req, _, _) => Reply(req.RequestUri!.Host == "a.test"
            ? Json(200, """{"data":[{"id":"model-a"},{"id":"baska"}]}""")
            : Json(200, """{"data":[{"id":"baska"}]}""")));
        Assert.Equal("ok", (await t.Client.CheckHealthAsync(t.P("a"))).Status);
        Assert.Equal("warning", (await t.Client.CheckHealthAsync(t.P("b"))).Status);   // model listede yok
        Assert.Equal("missing_key", (await t.Client.CheckHealthAsync(t.P("d"))).Status); // istek gonderilmez
    }

    [Fact]
    public async Task Baglanti_testi_cloudflare_formati()
    {
        using var t = new TestContext((_, _, _) => Reply(Json(200,
            """{"success":true,"result":[{"name":"baska-model"},{"name":"model-c"}]}""")));
        Assert.Equal("ok", (await t.Client.CheckHealthAsync(t.P("c"))).Status);
    }

    [Fact]
    public void Ucretli_ve_anahtarsiz_sistem_satin_alma_gerektirir()
    {
        using var t = new TestContext();
        var paid = t.P("p");
        Assert.True(paid.NeedsPurchase(t.Settings.Env));
        Assert.False(t.P("d").NeedsPurchase(t.Settings.Env)); // ucretsiz sistem satin alma istemez
        Assert.Contains("Ücretli", paid.ConfigStatus(t.Settings.Env).Text);
    }
}
