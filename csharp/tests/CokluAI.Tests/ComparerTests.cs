using CokluAI.Core;
using static CokluAI.Tests.TestContext;

namespace CokluAI.Tests;

public class ComparerTests
{
    private static ProviderResult Result(string id, string name, string status = Statuses.Success) => new()
    {
        ProviderId = id, ProviderName = name, Model = "m", Status = status,
        Answer = status == Statuses.Success ? "cevap" : null, Error = status == Statuses.Success ? null : "x",
    };

    [Fact]
    public void Json_kod_blogu_icinden_cikarilir()
    {
        var text = "Iste sonuc:\n```json\n" + ValidSummary + "\n```";
        Assert.Equal("Birlesik cevap metni", Comparer.ExtractJson(text)!["ortak_cevap"]!.GetValue<string>());
        Assert.Null(Comparer.ExtractJson("json degil"));
    }

    [Fact]
    public void Normalize_sistem_adlarini_eslestirir_ve_puani_sinirlar()
    {
        var json = Comparer.ExtractJson(ValidSummary.Replace("\"puan\": 82", "\"puan\": 150"));
        var data = Comparer.Normalize(json, new[] { "Sistem A", "Sistem B" })!;
        Assert.Equal(new[] { "Sistem A", "Sistem B" }, data.OrtakNoktalar[0].Destekleyenler);
        Assert.Equal(100, data.Tutarlilik.Puan);
        Assert.Null(Comparer.Normalize(Comparer.ExtractJson("""{"ortak_cevap": ""}"""), Array.Empty<string>()));
    }

    [Fact]
    public async Task Tek_basarili_cevapta_karsilastirma_atlanir()
    {
        using var t = new TestContext();
        var s = await t.Comparer.SummarizeAsync("Soru?", new[] { Result("a", "Sistem A"), Result("b", "Sistem B", Statuses.Timeout) });
        Assert.Equal("skipped", s.Status);
        Assert.Contains("en az 2", s.Error);
        Assert.Equal(new[] { "Sistem B" }, s.MissingProviders);
    }

    [Fact]
    public async Task Hic_cevap_yoksa_karsilastirma_atlanir()
    {
        using var t = new TestContext();
        var s = await t.Comparer.SummarizeAsync("Soru?", new[] { Result("a", "Sistem A", Statuses.Error), Result("b", "Sistem B", Statuses.Error) });
        Assert.Equal("skipped", s.Status);
    }

    [Fact]
    public async Task Gecersiz_json_gelirse_ayni_sistem_bir_kez_daha_denenir()
    {
        var calls = 0;
        using var t = new TestContext((_, _, _) => Task.FromResult(++calls == 1 ? Chat("yarim kalmis { json") : Chat(ValidSummary)));
        var s = await t.Comparer.SummarizeAsync("Soru?", new[] { Result("a", "Sistem A"), Result("b", "Sistem B") });
        Assert.Equal("success", s.Status);
        Assert.StartsWith("Sistem A", s.Model);
        Assert.Equal(2, t.Handler.CallsTo("a.test"));
    }

    [Fact]
    public async Task Ilk_ozetleyici_bozuk_json_verirse_sonraki_denenir()
    {
        using var t = new TestContext((req, _, _) =>
            Task.FromResult(req.RequestUri!.Host == "a.test" ? Chat("bu json degil") : Chat(ValidSummary)));
        var s = await t.Comparer.SummarizeAsync("Soru?",
            new[] { Result("a", "Sistem A"), Result("b", "Sistem B"), Result("c", "Sistem C", Statuses.RateLimited) });
        Assert.Equal("success", s.Status);
        Assert.StartsWith("Sistem B", s.Model);
        Assert.Equal("Birlesik cevap metni", s.FinalAnswer);
        Assert.Equal(new[] { "Sistem A", "Sistem B" }, s.UsedProviders);
        Assert.Equal(new[] { "Sistem C" }, s.MissingProviders);
    }

    [Fact]
    public async Task Ortak_cevap_olusturulamazsa_hata_doner()
    {
        using var t = new TestContext((req, _, _) =>
            Task.FromResult(req.RequestUri!.Host == "a.test" ? Json(429, "{}") : Json(500, "{}")));
        var s = await t.Comparer.SummarizeAsync("Soru?", new[] { Result("a", "Sistem A"), Result("b", "Sistem B") });
        Assert.Equal("error", s.Status);
        Assert.Contains("Ortak cevap oluşturulamadı", s.Error);
        Assert.Null(s.FinalAnswer);
    }
}
