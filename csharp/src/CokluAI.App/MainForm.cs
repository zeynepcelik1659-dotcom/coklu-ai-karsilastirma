using System.Text.Json;
using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Ana pencere: servisleri olusturur, ust menuyu ve sayfalari tasir,
/// yapay zeka sistemlerinin durumunu (anahtar, baglanti, sorguya dahil mi) yonetir.
/// Kontroller MainForm.Designer.cs dosyasindadir (Visual Studio tasarimcisi ile acilabilir).
/// </summary>
internal sealed partial class MainForm : Form
{
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly CancellationTokenSource _closing = new();
    private readonly Dictionary<string, HealthResult> _health = new();
    private readonly Dictionary<string, ProviderChip> _chips = new();
    private readonly HashSet<string> _sessionOff = new();
    private HashSet<string> _turnedOff = new();
    private List<ProviderConfig> _providers = new();

    private readonly PillButton[] _nav;

    public MainForm()
    {
        // Ekran olcegi (%100, %125, %150...) tasarimci kontrolleri olusturmadan once belirlenir.
        Theme.Scale = DeviceDpi / 96f;
        InitializeComponent();
        Theme.ScaleDesignerLayout(this);
        Icon = Theme.CreateAppIcon();
        MinimumSize = new Size(Theme.S(900), Theme.S(640));
        Size = new Size(Theme.S(1320), Theme.S(900));
        _nav = new[] { btnNavSorgu, btnNavGecmis, btnNavGeriBildirim };
        Disposed += (_, _) =>
        {
            _http.Dispose();
            _closing.Dispose();
        };

        // servisler
        Settings = AppSettings.Discover(AppContext.BaseDirectory);
        Log = new AppLog(Settings.LogDir);
        Db = new Database(Settings.DbPath);
        Client = new AiClient(_http, Settings.Env);
        var comparer = new Comparer(Client, Settings, Log);
        Orchestrator = new Orchestrator(Client, comparer, Db, Settings, Log);
        LoadUiState();

        // sayfalar servislere baglanir
        pageAsk.Initialize(this);
        pageHistory.Initialize(this);
        pageFeedback.Initialize(this);
        Theme.DarkTitleBar(this);
        Theme.DarkScrollbars(pageAsk);
        Theme.DarkScrollbars(pageFeedback);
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

    private void btnNavSorgu_Click(object? sender, EventArgs e) => SelectPage(0);

    private void btnNavGecmis_Click(object? sender, EventArgs e) => SelectPage(1);

    private void btnNavGeriBildirim_Click(object? sender, EventArgs e) => SelectPage(2);

    private void pnlHeader_Resize(object? sender, EventArgs e) => LayoutHeader();

    private void SelectPage(int index)
    {
        pageAsk.Visible = index == 0;
        pageHistory.Visible = index == 1;
        pageFeedback.Visible = index == 2;
        for (var i = 0; i < _nav.Length; i++)
        {
            _nav[i].Kind = i == index ? ButtonKind.Primary : ButtonKind.Ghost;
            _nav[i].Font = i == index ? Theme.Semi(10) : Theme.Font(10);
            _nav[i].FitToText();
            _nav[i].Invalidate();
        }
        LayoutHeader();
        if (index == 1) pageHistory.Reload();
        if (index == 2) pageFeedback.Reload();
    }

    /// <summary>Logo solda, menu dugmeleri sagda; hepsi seridin dikey ortasinda.</summary>
    private void LayoutHeader()
    {
        if (_nav is null) return; // InitializeComponent sirasinda
        logo.Location = new Point(Theme.S(24 - AppLogo.InsetPx), (pnlHeader.Height - logo.Height) / 2);
        var x = pnlHeader.Width - Theme.S(24);
        for (var i = _nav.Length - 1; i >= 0; i--)
        {
            x -= _nav[i].Width;
            _nav[i].Location = new Point(x, (pnlHeader.Height - _nav[i].Height) / 2);
            x -= Theme.S(8);
        }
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
        pageAsk.SetChips(_chips.Values);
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
        pageAsk.SetProviderSummary(summary, ActiveProviders().Count);
    }

    public async Task RunHealthCheckAsync()
    {
        pageAsk.SetHealthBusy(true);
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
            if (!IsDisposed) pageAsk.SetHealthBusy(false);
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
        pageAsk.ShowQuery(detail);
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
        lblToast.Text = message;
        lblToast.BackColor = isError ? Theme.Blend(Theme.Surface2, Theme.Err, 0.25f) : Theme.Surface3;
        lblToast.ForeColor = isError ? Theme.Err : Theme.Text;
        var size = TextRenderer.MeasureText(message, lblToast.Font);
        lblToast.Size = new Size(size.Width + Theme.S(40), Theme.S(42));
        lblToast.Location = new Point((ClientSize.Width - lblToast.Width) / 2, ClientSize.Height - lblToast.Height - Theme.S(28));
        lblToast.Visible = true;
        lblToast.BringToFront();
        tmrToast.Stop();
        tmrToast.Start();
    }

    private void tmrToast_Tick(object? sender, EventArgs e)
    {
        lblToast.Visible = false;
        tmrToast.Stop();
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
}
