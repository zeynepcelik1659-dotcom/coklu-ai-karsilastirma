using System.Text;

namespace CokluAI.Core;

/// <summary>
/// .env dosyasini okur ve yazar. API anahtarlari yalnizca bu dosyada durur;
/// arayuzde, log dosyasinda ve Git'te yer almaz.
/// </summary>
public sealed class EnvFile
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public EnvFile(string? filePath)
    {
        FilePath = filePath;
        Reload();
    }

    /// <summary>Dosyanin yolu. Dosya henuz yoksa ilk Set cagrisinda olusturulur.</summary>
    public string? FilePath { get; }

    public void Reload()
    {
        _values.Clear();
        if (FilePath is null || !File.Exists(FilePath)) return;
        foreach (var (key, value) in Parse(File.ReadAllLines(FilePath, Encoding.UTF8)))
            _values[key] = value;
    }

    /// <summary>Degiskenin degeri: once .env dosyasi, yoksa ortam degiskeni, yoksa bos.</summary>
    public string Get(string name)
    {
        if (_values.TryGetValue(name, out var value) && value.Length > 0) return value;
        return (Environment.GetEnvironmentVariable(name) ?? "").Trim();
    }

    /// <summary>Bir degiskeni dosyaya yazar; diger satirlar ve yorumlar korunur.</summary>
    public void Set(string name, string value)
    {
        if (FilePath is null) throw new InvalidOperationException(".env dosyasinin yolu belirlenmemis.");
        value = value.Trim();
        var lines = File.Exists(FilePath) ? File.ReadAllLines(FilePath, Encoding.UTF8).ToList() : new List<string>();
        var index = lines.FindIndex(line => KeyOf(line) == name);
        if (index >= 0) lines[index] = $"{name}={value}";
        else lines.Add($"{name}={value}");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
        File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
        Reload();
    }

    public static IEnumerable<(string Key, string Value)> Parse(IEnumerable<string> lines)
    {
        foreach (var raw in lines)
        {
            var key = KeyOf(raw);
            if (key is null) continue;
            var value = raw[(raw.IndexOf('=') + 1)..].Trim();
            if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
                value = value[1..^1];
            yield return (key, value);
        }
    }

    private static string? KeyOf(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#')) return null;
        var eq = trimmed.IndexOf('=');
        if (eq <= 0) return null;
        var key = trimmed[..eq].Trim();
        if (key.StartsWith("export ", StringComparison.Ordinal)) key = key[7..].Trim();
        return key;
    }
}
