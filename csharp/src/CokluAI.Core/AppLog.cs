using System.Text;

namespace CokluAI.Core;

/// <summary>Basarisiz istekleri ve hatalari logs/app.log dosyasina yazar (API anahtarlari yazilmaz).</summary>
public sealed class AppLog
{
    private const long MaxBytes = 1_000_000;
    private readonly object _lock = new();
    private readonly string _path;

    public AppLog(string logDir)
    {
        _path = Path.Combine(logDir, "app.log");
    }

    public void Warn(string message) => Write("WARNING", message);

    public void Error(string message) => Write("ERROR", message);

    private void Write(string level, string message)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var info = new FileInfo(_path);
                if (info.Exists && info.Length > MaxBytes) File.Move(_path, _path + ".1", overwrite: true);
                File.AppendAllText(_path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {level} | {message}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch (IOException)
        {
            // Log yazilamamasi uygulamayi durdurmamali.
        }
    }
}
