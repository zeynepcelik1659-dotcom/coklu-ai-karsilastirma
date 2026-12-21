using CokluAI.Core;

namespace CokluAI.Tests;

public class StorageAndConfigTests
{
    [Fact]
    public void Geri_bildirim_dogrulama_ve_istatistik()
    {
        using var t = new TestContext();
        var queryId = t.Db.CreateQuery("Soru?");
        var responseId = t.Db.SaveResponse(queryId, new ProviderResult
        {
            ProviderId = "a", ProviderName = "Sistem A", Model = "m", Status = Statuses.Success, Answer = "cevap", DurationMs = 1200,
        });

        Assert.Throws<ArgumentException>(() => t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "general" }));
        Assert.Throws<ArgumentException>(() => t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "response", ResponseId = 9999, Vote = 1 }));
        Assert.Throws<ArgumentException>(() => t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "summary", Rating = 9 }));

        t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "response", ResponseId = responseId, Vote = 1 });
        t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "response", ResponseId = responseId, IsMissing = true, Comment = "Ornek eksik" });
        t.Db.AddFeedback(new FeedbackInput { QueryId = queryId, Target = "summary", Rating = 4 });

        var stats = t.Db.GetStats();
        var a = stats.Providers.Single(p => p.ProviderId == "a");
        Assert.Equal(1, a.Likes);
        Assert.Equal(1, a.Missing);
        Assert.Equal(1200, a.AvgMs);
        Assert.Equal(4, stats.SummaryAvgRating);
        Assert.Equal(3, t.Db.ListFeedback().Count);
    }

    [Fact]
    public void Env_dosyasi_yazilirken_diger_satirlar_korunur()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cokluai-env-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, ".env");
            File.WriteAllText(path, "# yorum\nGEMINI_API_KEY=\"tirnakli\"\nOPENAI_API_KEY=\n");
            var env = new EnvFile(path);
            Assert.Equal("tirnakli", env.Get("GEMINI_API_KEY"));

            env.Set("OPENAI_API_KEY", "  yeni-anahtar  ");
            env.Set("DEEPSEEK_API_KEY", "ds-anahtar");

            var lines = File.ReadAllLines(path);
            Assert.Equal("# yorum", lines[0]);
            Assert.Contains("OPENAI_API_KEY=yeni-anahtar", lines);
            Assert.Contains("DEEPSEEK_API_KEY=ds-anahtar", lines);
            Assert.Equal("yeni-anahtar", new EnvFile(path).Get("OPENAI_API_KEY"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Gercek_providers_json_gecerli_ve_ucretlilerin_satin_alma_bilgisi_tam()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CokluAI.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);

        var providers = ProviderCatalog.Load(Path.Combine(dir!.FullName, "src", "CokluAI.App", "providers.json"));
        Assert.True(providers.Count(p => !p.Paid) >= 5, "En az 5 ücretsiz sistem olmalı");
        Assert.Equal(providers.Count, providers.Select(p => p.Id).Distinct().Count());
        foreach (var paid in providers.Where(p => p.Paid))
        {
            Assert.StartsWith("https://", paid.PurchaseUrl);
            Assert.StartsWith("https://", paid.KeysUrl);
            Assert.False(string.IsNullOrWhiteSpace(paid.PriceNote));
            Assert.False(string.IsNullOrWhiteSpace(paid.ApiKeyEnv));
        }
        Assert.Contains(providers, p => p.Id == "chatgpt" && p.Paid);
        Assert.Contains(providers, p => p.Id == "claude" && p.Paid && p.Type == "anthropic");
        Assert.Contains(providers, p => p.Id == "deepseek" && p.Paid);
    }
}
