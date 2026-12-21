using System.Drawing.Drawing2D;
using System.Text.Json;
using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Ana pencere: servisleri olusturur, ust menuyu ve sayfalari tasir,
/// yapay zeka sistemlerinin durumunu (anahtar, baglanti, sorguya dahil mi) yonetir.
/// </summary>
internal sealed class MainForm : Form
{
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly CancellationTokenSource _closing = new();
    private readonly Dictionary<string, HealthResult> _health = new();
    private readonly Dictionary<string, ProviderChip> _chips = new();
    private readonly HashSet<string> _sessionOff = new();
    private HashSet<string> _turnedOff = new();
    private List<ProviderConfig> _providers = new();

    private readonly Panel _header = new() { Dock = DockStyle.Top };
    private readonly Panel _host = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    private readonly PillButton[] _nav;
    private readonly Label _toast = new() { AutoSize = false, Visible = false, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
    private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = 2600 };
    private readonly AskPage _ask;
    private readonly HistoryPage _history;
    private readonly FeedbackPage _feedback;

    public MainForm()
    {
        Theme.Scale = DeviceDpi / 96f;
        AutoScaleMode = AutoScaleMode.None;
        Text = "Çoklu AI Karşılaştırma";
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Font(10);
        Icon = Theme.CreateAppIcon();
        MinimumSize = new Size(Theme.S(900), Theme.S(640));
        Size = new Size(Theme.S(1320), Theme.S(900));
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        // servisler
        Settings = AppSettings.Discover(AppContext.BaseDirectory);
        Log = new AppLog(Settings.LogDir);
        Db = new Database(Settings.DbPath);
        Client = new AiClient(_http, Settings.Env);
        var comparer = new Comparer(Client, Settings, Log);
        Orchestrator = new Orchestrator(Client, comparer, Db, Settings, Log);
        LoadUiState();

        // ust menu
        _header.Height = Theme.S(72);
        _header.Paint += PaintHeader;
        _nav = new[]
        {
            NavButton("Sorgu", 0), NavButton("Geçmiş", 1), NavButton("Geri Bildirimler", 2),
        };
        _header.Controls.AddRange(_nav);
        _header.Resize += (_, _) => LayoutHeader();

        _ask = new AskPage(this) { Dock = DockStyle.Fill };
        _history = new HistoryPage(this) { Dock = DockStyle.Fill, Visible = false };
        _feedback = new FeedbackPage(this) { Dock = DockStyle.Fill, Visible = false };
        _host.Controls.AddRange(new Control[] { _ask, _history, _feedback });
        Theme.DarkTitleBar(this);
        Theme.DarkScrollbars(_ask);
        Theme.DarkScrollbars(_feedback);

        _toast.Font = Theme.Semi(10);
        _toastTimer.Tick += (_, _) => { _toast.Visible = false; _toastTimer.Stop(); };
        Controls.Add(_toast);
        Controls.Add(_host);
        Controls.Add(_header);
        SelectPage(0);
    }

    public AppSettings Settings { get; }
    public AppLog Log { get; }
    public Database Db { get; }
    public AiClient Client { get; }
    public Orchestrator Orchestrator { get; }
    public CancellationToken ClosingToken => _closing.Token;

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ReloadProviders();
        await RunHealthCheckAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _closing.Cancel();
        base.OnFormClosing(e);
    }

    // ------------------------------------------------------------------ ust menu

    private PillButton NavButton(string text, int index)
    {
        var b = new PillButton(text, ButtonKind.Ghost, 10) { BackColor = Theme.Bg };
        b.Click += (_, _) => SelectPage(index);
        return b;
    }

    private void SelectPage(int index)
    {
        _ask.Visible = index == 0;
        _history.Visible = index == 1;
        _feedback.Visible = index == 2;
        for (var i = 0; i < _nav.Length; i++)
        {
            _nav[i].Kind = i == index ? ButtonKind.Primary : ButtonKind.Ghost;
            _nav[i].Font = i == index ? Theme.Semi(10) : Theme.Font(10);
            _nav[i].FitToText();
            _nav[i].Invalidate();
        }
        LayoutHeader();
        if (index == 1) _history.Reload();
        if (index == 2) _feedback.Reload();
    }

    private void LayoutHeader()
    {
        var x = _header.Width - Theme.S(24);
        for (var i = _nav.Length - 1; i >= 0; i--)
        {
            x -= _nav[i].Width;
            _nav[i].Location = new Point(x, (_header.Height - _nav[i].Height) / 2);
            x -= Theme.S(8);
        }
    }

    private void PaintHeader(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        using (var bg = new LinearGradientBrush(_header.ClientRectangle, Theme.Hex("#171328"), Theme.Bg, LinearGradientMode.Horizontal))
            g.FillRectangle(bg, _header.ClientRectangle);
        using (var line = new Pen(Theme.Border)) g.DrawLine(line, 0, _header.Height - 1, _header.Width, _header.Height - 1);

        var s = Theme.S(34);
        var top = (_header.Height - s) / 2;
        using var brush = new LinearGradientBrush(new Rectangle(Theme.S(24), top, s, s), Theme.Accent1, Theme.Accent2, LinearGradientMode.ForwardDiagonal);
        using var pen = new Pen(brush, Theme.S(3));
        var r = s * 0.48f;
        g.DrawEllipse(pen, Theme.S(24), top, r, r);
        g.DrawEllipse(pen, Theme.S(24) + s - r, top, r, r);
        g.DrawEllipse(pen, Theme.S(24) + (s - r) / 2, top + s - r, r, r);

        var font = Theme.Font(15, FontStyle.Bold);
        var textX = Theme.S(24) + s + Theme.S(12);
        var w1 = TextRenderer.MeasureText(g, "Çoklu", font, Size.Empty, TextFormatFlags.NoPadding).Width;
        TextRenderer.DrawText(g, "Çoklu", font, new Point(textX, (_header.Height - font.Height) / 2), Theme.Text, TextFormatFlags.NoPadding);
        using var path = new GraphicsPath();
        path.AddString("AI", font.FontFamily, (int)font.Style, g.DpiY * font.SizeInPoints / 72f,
            new Point(textX + w1 + Theme.S(1), (_header.Height - font.Height) / 2), StringFormat.GenericTypographic);
        using var accent = Theme.AccentBrush(new RectangleF(textX + w1, 0, Theme.S(40), _header.Height));
        g.FillPath(accent, path);
    }

    // ------------------------------------------------------------------ yapay zeka sistemleri

    public ProviderConfig? ProviderById(string id) => _providers.FirstOrDefault(p => p.Id == id);

    /// <summary>Sistem kimligi veya adindan rengi bulur.</summary>
    public Color ColorOf(string idOrName)
    {
        var p = _providers.FirstOrDefault(x => x.Id == idOrName || x.Name == idOrName);
        return p is null ? Theme.Hex("#7c8aa5") : Theme.Hex(p.Color);
    }

    private bool IsActive(ProviderConfig p) =>
        p.IsUsable(Settings.Env) && !_turnedOff.Contains(p.Id) && !_sessionOff.Contains(p.Id);

    public List<ProviderConfig> ActiveProviders() => _providers.Where(IsActive).ToList();

    private void ReloadProviders()
    {
        try
        {
            _providers = Settings.LoadProviders();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException)
        {
            MessageBox.Show(this, "providers.json dosyası okunamadı:\n" + ex.Message + "\n\nDosyanın programla aynı klasörde olduğundan emin olun.",
                "Ayar dosyası hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        _chips.Clear();
        foreach (var p in _providers)
        {
            var chip = new ProviderChip(p);
            chip.Click += (_, _) => OnChipClicked(chip);
            _chips[p.Id] = chip;
        }
        RefreshChips();
        _ask.SetChips(_chips.Values);
    }

    private void RefreshChips()
    {
        foreach (var p in _providers)
        {
            if (!_chips.TryGetValue(p.Id, out var chip)) continue;
            var usable = p.IsUsable(Settings.Env);
            chip.Usable = usable;
            chip.Active = IsActive(p);
            var health = _health.GetValueOrDefault(p.Id);
            chip.Dot = health is null
                ? (usable ? "checking" : "muted")
                : health.Status switch
                {
                    "ok" => "ok",
                    "warning" or Statuses.RateLimited or Statuses.PaymentRequired => "warning",
                    "missing_key" or "disabled" => "muted",
                    _ => "error",
                };
            chip.Subtitle = !usable ? p.ConfigStatus(Settings.Env).Text
                : health is not null && health.Status != "ok" ? health.Text
                : p.Model;
            chip.AccessibleName = $"{p.Name} — {(chip.Active ? "sorguda" : "sorguda değil")} — {chip.Subtitle}";
            chip.Invalidate();
        }
        var usableCount = _providers.Count(p => p.IsUsable(Settings.Env));
        var connected = _health.Values.Count(h => h.Status == "ok");
        var summary = $"{_providers.Count} sistem tanımlı  ·  {usableCount} tanesinin ayarı tamam" +
                      (_health.Count > 0 ? $"  ·  {connected} tanesi bağlı" : "");
        _ask.SetProviderSummary(summary, ActiveProviders().Count);
    }

    public async Task RunHealthCheckAsync()
    {
        _ask.SetHealthBusy(true);
        _health.Clear();
        RefreshChips();
        try
        {
            var results = await Task.WhenAll(_providers.Select(p => Client.CheckHealthAsync(p, ClosingToken)));
            foreach (var h in results)
            {
                _health[h.Id] = h;
                // Baglanamayan sistemler bu oturumda varsayilan olarak sorgudan cikarilir.
                if (h.Status is Statuses.AuthError or Statuses.ConnectionError) _sessionOff.Add(h.Id);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (!IsDisposed) _ask.SetHealthBusy(false);
        }
        RefreshChips();
    }

    private async Task<HealthResult> TestProviderAsync(ProviderConfig p)
    {
        Settings.Env.Reload();
        var h = await Client.CheckHealthAsync(p, ClosingToken);
        _health[p.Id] = h;
        if (h.Status == "ok")
        {
            _sessionOff.Remove(p.Id);
            _turnedOff.Remove(p.Id);
            SaveUiState();
        }
        RefreshChips();
        return h;
    }

    private void OnChipClicked(ProviderChip chip)
    {
        var p = chip.Provider;
        if (!p.IsUsable(Settings.Env))
        {
            OpenKeyDialog(p);
            return;
        }
        if (p.Id == "ollama" && _health.GetValueOrDefault(p.Id)?.Status == Statuses.ConnectionError && !IsActive(p))
        {
            var answer = MessageBox.Show(this,
                "Yerel model için bilgisayarda Ollama kurulu ve çalışır olmalıdır.\n\nOllama indirme sayfası açılsın mı?\n(Kurduktan sonra komut satırında: ollama pull " + p.Model + ")",
                "Ollama çalışmıyor", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (answer == DialogResult.Yes) KeyDialog.OpenUrl("https://ollama.com/download");
            return;
        }
        if (IsActive(p))
        {
            _turnedOff.Add(p.Id);
        }
        else
        {
            _turnedOff.Remove(p.Id);
            _sessionOff.Remove(p.Id);
        }
        SaveUiState();
        RefreshChips();
    }

    /// <summary>Anahtar / satin alma penceresini acar; kapaninca sistem durumlari yenilenir.</summary>
    public void OpenKeyDialog(ProviderConfig p)
    {
        using var dialog = new KeyDialog(p, Settings.Env, TestProviderAsync);
        dialog.ShowDialog(this);
        Settings.Env.Reload();
        RefreshChips();
    }

    // ------------------------------------------------------------------ gecmis ve geri bildirim

    public void OpenQuery(long id)
    {
        var detail = Db.GetQuery(id);
        if (detail is null) { ShowToast("Sorgu bulunamadı", true); return; }
        SelectPage(0);
        _ask.ShowQuery(detail);
    }

    /// <summary>Geri bildirimi kaydeder; hata varsa kullaniciya gosterilecek mesaj, yoksa null.</summary>
    public string? SendFeedback(FeedbackInput feedback)
    {
        try
        {
            Db.AddFeedback(feedback);
            return null;
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }

    public void ShowToast(string message, bool isError)
    {
        _toast.Text = message;
        _toast.BackColor = isError ? Theme.Blend(Theme.Surface2, Theme.Err, 0.25f) : Theme.Surface3;
        _toast.ForeColor = isError ? Theme.Err : Theme.Text;
        var size = TextRenderer.MeasureText(message, _toast.Font);
        _toast.Size = new Size(size.Width + Theme.S(40), Theme.S(42));
        _toast.Location = new Point((ClientSize.Width - _toast.Width) / 2, ClientSize.Height - _toast.Height - Theme.S(28));
        _toast.Visible = true;
        _toast.BringToFront();
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    // ------------------------------------------------------------------ arayuz tercihleri

    private string UiStatePath => Path.Combine(Settings.DataDir, "arayuz.json");

    private void LoadUiState()
    {
        try
        {
            if (File.Exists(UiStatePath))
                _turnedOff = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(UiStatePath)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _turnedOff = new();
        }
    }

    private void SaveUiState()
    {
        try
        {
            File.WriteAllText(UiStatePath, JsonSerializer.Serialize(_turnedOff));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // tercih kaydedilemezse yalnizca bu oturumda gecerli olur
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _http.Dispose();
            _closing.Dispose();
            _toastTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
