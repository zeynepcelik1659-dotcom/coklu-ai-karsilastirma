using CokluAI.Core;
using static CokluAI.Tests.TestContext;

namespace CokluAI.Tests;

public class OrchestratorTests
{
    private static async Task<List<QueryEvent>> Run(TestContext t, string question, params string[] ids)
    {
        var events = new List<QueryEvent>();
        await t.Orchestrator.RunQueryAsync(question, ids.Select(t.P).ToList(), e => { lock (events) events.Add(e); });
        return events;
    }

    [Fact]
    public async Task Butun_sistemler_cevap_verdiginde()
    {
        using var t = new TestContext((req, body, _) => Task.FromResult(
            req.RequestUri!.Host == "a.test" && IsSummaryRequest(body) ? Chat(ValidSummary) : Chat("cevap " + req.RequestUri.Host)));
        var events = await Run(t, "Soru?", "a", "b", "c");

        Assert.Equal(QueryEventType.Start, events[0].Type);
        Assert.Equal(QueryEventType.Done, events[^1].Type);
        var responses = events.Where(e => e.Type == QueryEventType.Response).Select(e => e.Response!).ToList();
        Assert.Equal(3, responses.Count);
        Assert.All(responses, r => Assert.Equal(Statuses.Success, r.Status));
        var summary = events.Single(e => e.Type == QueryEventType.Summary).Summary!;
        Assert.Equal("success", summary.Status);
        Assert.Empty(summary.MissingProviders);

        var detail = t.Db.GetQuery(events[0].QueryId)!;
        Assert.Equal(3, detail.Responses.Count);
        Assert.Equal("success", detail.Summary!.Status);
        Assert.Equal(82, detail.Summary.Comparison!.Tutarlilik.Puan);
    }

    [Fact]
    public async Task Bir_sistem_kota_bir_sistem_zaman_asimi_digerleri_devam_eder()
    {
        using var t = new TestContext(async (req, _, ct) =>
        {
            switch (req.RequestUri!.Host)
            {
                case "b.test": return Json(429, "{}");
                case "c.test": await Task.Delay(TimeSpan.FromSeconds(10), ct); return Chat("gec");
                default: return Chat("A cevabi");
            }
        });
        var events = await Run(t, "Soru?", "a", "b", "c");

        var statuses = events.Where(e => e.Type == QueryEventType.Response).ToDictionary(e => e.Response!.ProviderId, e => e.Response!.Status);
        Assert.Equal(Statuses.Success, statuses["a"]);
        Assert.Equal(Statuses.RateLimited, statuses["b"]);
        Assert.Equal(Statuses.Timeout, statuses["c"]);
        Assert.Equal("skipped", events.Single(e => e.Type == QueryEventType.Summary).Summary!.Status); // tek basarili cevap

        var history = t.Db.ListHistory();
        Assert.Equal(3, history[0].Total);   // basarisiz istekler de kaydedildi
        Assert.Equal(1, history[0].Success);
    }

    [Fact]
    public async Task Eksik_verilerle_ortak_cevap_uyarisi()
    {
        using var t = new TestContext((req, body, _) => Task.FromResult(req.RequestUri!.Host switch
        {
            "c.test" => Json(503, "{}"),
            "a.test" when IsSummaryRequest(body) => Chat(ValidSummary),
            _ => Chat("cevap"),
        }));
        var events = await Run(t, "Soru?", "a", "b", "c");
        var summary = events.Single(e => e.Type == QueryEventType.Summary).Summary!;
        Assert.Equal("success", summary.Status);
        Assert.Equal(new[] { "Sistem C" }, summary.MissingProviders);
    }

    [Fact]
    public async Task Soruda_hata_veren_sistem_ortak_cevapta_sona_birakilir()
    {
        // Ayardaki sira a, b. "a" soruya cevap veremiyor; ortak cevap beklemeden "b"den istenmeli.
        using var t = new TestContext((req, body, _) => Task.FromResult(req.RequestUri!.Host switch
        {
            "a.test" => Json(503, "{}"),
            "b.test" when IsSummaryRequest(body) => Chat(ValidSummary),
            _ => Chat("cevap"),
        }));
        var events = await Run(t, "Soru?", "a", "b", "c");
        var summary = events.Single(e => e.Type == QueryEventType.Summary).Summary!;
        Assert.Equal("success", summary.Status);
        Assert.StartsWith("Sistem B", summary.Model);
        Assert.DoesNotContain(t.Handler.Calls, c => c.Request.RequestUri!.Host == "a.test" && IsSummaryRequest(c.Body));
    }

    [Fact]
    public async Task Bos_cevap_algilanir()
    {
        using var t = new TestContext((_, _, _) => Task.FromResult(Chat("   ")));
        var events = await Run(t, "Soru?", "a");
        Assert.Equal(Statuses.Empty, events.Single(e => e.Type == QueryEventType.Response).Response!.Status);
    }

    [Fact]
    public async Task Ucretli_anahtarsiz_sisteme_istek_gonderilmez_satin_alma_istenir()
    {
        using var t = new TestContext((_, _, _) => Task.FromResult(Chat("A cevabi")));
        var events = await Run(t, "Soru?", "a", "p");
        var paid = events.Single(e => e.Type == QueryEventType.Response && e.Response!.ProviderId == "p").Response!;
        Assert.Equal(Statuses.PurchaseRequired, paid.Status);
        Assert.Contains("ücretli", paid.Error);
        Assert.Equal(0, t.Handler.CallsTo("p.test"));
    }

    [Fact]
    public async Task Bos_ve_cok_uzun_soru_reddedilir()
    {
        using var t = new TestContext();
        Assert.Contains("boş", Orchestrator.ValidateQuestion("   ", 4000));
        Assert.Contains("en fazla", Orchestrator.ValidateQuestion(new string('a', 4001), 4000));
        Assert.Null(Orchestrator.ValidateQuestion("Merhaba", 4000));
        await Assert.ThrowsAsync<ArgumentException>(() => Run(t, "", "a"));
        Assert.Empty(t.Handler.Calls);
    }

    [Fact]
    public async Task Kullanilabilir_sistem_yoksa_hata()
    {
        using var t = new TestContext();
        await Assert.ThrowsAsync<ArgumentException>(() => Run(t, "Merhaba"));
    }
}
