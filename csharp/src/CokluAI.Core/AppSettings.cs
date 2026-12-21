namespace CokluAI.Core;

/// <summary>
/// Uygulamanin dosya yollari ve ayarlari.
/// providers.json ve .env, programin (exe) yaninda aranir. Visual Studio'dan
/// calistirirken (bin klasoru) .env ust klasorlerde de aranir.
/// </summary>
public sealed class AppSettings
{
    public const string DefaultSummaryOrder = "gemini,gpt-oss,llama,mistral,ollama";

    public AppSettings(string providersFile, EnvFile env, string dataDir)
    {
        ProvidersFile = providersFile;
        Env = env;
        DataDir = dataDir;
    }

    public string ProvidersFile { get; }
    public EnvFile Env { get; }
    public string DataDir { get; }
    public string DbPath => Path.Combine(DataDir, "app.db");
    public string LogDir => Path.Combine(Path.GetDirectoryName(DataDir)!, "logs");

    public int MaxQuestionChars =>
        int.TryParse(Env.Get("MAX_QUESTION_CHARS"), out var n) && n > 0 ? n : 4000;

    /// <summary>Ortak cevabi olusturacak sistemler (sirayla denenir).</summary>
    public IReadOnlyList<string> SummaryProviders =>
        (Env.Get("SUMMARY_PROVIDERS") is { Length: > 0 } s ? s : DefaultSummaryOrder)
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public List<ProviderConfig> LoadProviders() => ProviderCatalog.Load(ProvidersFile);

    public static AppSettings Discover(string baseDir)
    {
        var providers = Path.Combine(baseDir, "providers.json");
        var envPath = FindEnv(baseDir) ?? Path.Combine(baseDir, ".env");
        return new AppSettings(providers, new EnvFile(envPath), ChooseDataDir(baseDir));
    }

    private static string? FindEnv(string baseDir)
    {
        var candidate = Path.Combine(baseDir, ".env");
        if (File.Exists(candidate)) return candidate;

        // Gelistirme sirasinda exe "...\bin\Debug\net8.0-windows" altinda calisir.
        if (!baseDir.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) return null;
        var dir = new DirectoryInfo(baseDir).Parent;
        for (var i = 0; i < 6 && dir is not null; i++, dir = dir.Parent)
        {
            candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static string ChooseDataDir(string baseDir)
    {
        var local = Path.Combine(baseDir, "data");
        try
        {
            Directory.CreateDirectory(local);
            var probe = Path.Combine(local, ".yazma-testi");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return local;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Program Files gibi yazilamayan bir klasordeyse kullanicinin klasorune yazilir.
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CokluAI", "data");
        }
    }
}
