using System.Diagnostics;
using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Anahtar ve satin alma penceresi.
/// Ucretli sistemde: resmi odeme sayfasini acar, anahtar sayfasini acar, anahtari kaydedip test eder.
/// Ucretsiz sistemde: anahtar alma sayfasini acar ve anahtari kaydedip test eder.
/// Odeme yalnizca servisin kendi sitesinde yapilir; bu uygulama kart bilgisi almaz.
/// </summary>
internal sealed partial class KeyDialog : Form
{
    private readonly ProviderConfig _provider;
    private readonly EnvFile _env;
    private readonly Func<ProviderConfig, Task<HealthResult>> _test;
    private readonly Dictionary<string, TextBox> _fields = new();
    /// <summary>Bu sistem icin kullanilan anahtar alanlari (etiket + kutu), yukaridan asagiya.</summary>
    private readonly List<(Label Label, RoundedPanel Host)> _slots = new();
    private bool _hasLinks;

    public KeyDialog(ProviderConfig provider, EnvFile env, Func<ProviderConfig, Task<HealthResult>> test)
    {
        InitializeComponent();
        Theme.ScaleDesignerLayout(this);
        _provider = provider;
        _env = env;
        _test = test;
        ApplyProvider();
        LayoutDialog();
        Icon = Theme.CreateAppIcon();
        Theme.DarkTitleBar(this);
    }

    /// <summary>Anahtar kaydedildi ve baglanti testi basarili oldu mu?</summary>
    public bool Connected { get; private set; }

    /// <summary>Tasarimcidaki iskeleti secilen yapay zekaya gore doldurur (yazilar, dugmeler, anahtar alanlari).</summary>
    private void ApplyProvider()
    {
        var p = _provider;
        Text = p.Paid ? $"{p.Name} — Satın alma ve API anahtarı" : $"{p.Name} — API anahtarı";
        avatar.Letter = Theme.Initial(p.Name);
        avatar.Color = Theme.Hex(p.Color);
        lblTitle.Text = p.Paid ? $"{p.Name} ücretli bir servistir" : $"{p.Name} için API anahtarı gerekiyor";
        lblSubtitle.Text = p.Company + " · " + p.Model;
        lblSteps.Text = p.Paid
            ? $"Cevap alabilmek için:\n1.  Satın alma sayfasından kredi yükleyin. {p.PriceNote}\n" +
              "2.  Anahtar sayfasından bir API anahtarı oluşturun.\n3.  Anahtarı aşağıya yapıştırıp \"Kaydet ve test et\" düğmesine basın."
            : "Bu servis ücretsizdir; yalnızca bir API anahtarı gerekir. Anahtar sayfasından anahtarınızı alıp aşağıya yapıştırın.";
        // Not: pencere henuz gosterilmedigi icin kontrollerin Visible ozelligi burada hep false okunur;
        // bu yuzden hangi parcalarin kullanildigi ayri degiskenlerde tutulur.
        var buy = p.Paid && !string.IsNullOrEmpty(p.PurchaseUrl);
        var keys = !string.IsNullOrEmpty(p.KeysUrl);
        btnBuy.Visible = buy;
        btnKeyPage.Visible = keys;
        _hasLinks = buy || keys;
        flpLinks.Visible = _hasLinks;

        // Her gerekli .env degiskeni icin bir alan: tasarimcida iki alan var, gerekirse kodla yenisi eklenir.
        var names = p.RequiredEnv();
        var all = new List<(Label, RoundedPanel)> { (lblField1, pnlField1), (lblField2, pnlField2) };
        while (all.Count < names.Count) all.Add(AddFieldSlot());
        for (var i = 0; i < all.Count; i++)
        {
            var (label, host) = all[i];
            var used = i < names.Count;
            label.Visible = host.Visible = used;
            if (!used) continue;
            _slots.Add((label, host));
            var name = names[i];
            var box = (TextBox)host.Controls[0];
            label.Text = FriendlyName(name);
            box.UseSystemPasswordChar = name.Contains("KEY") || name.Contains("TOKEN");
            box.PlaceholderText = _env.Get(name).Length > 0 ? "(kayıtlı — değiştirmek için yeni değeri yazın)" : "Buraya yapıştırın";
            _fields[name] = box;
        }
    }

    /// <summary>Ikiden fazla anahtar isteyen bir sistem icin ilk alanin kopyasini olusturur.</summary>
    private (Label, RoundedPanel) AddFieldSlot()
    {
        var label = new Label { Font = lblField1.Font, ForeColor = lblField1.ForeColor, AutoSize = false, UseMnemonic = false };
        var host = new RoundedPanel { Fill = pnlField1.Fill, BackColor = pnlField1.BackColor, Radius = pnlField1.Radius };
        host.Controls.Add(new TextBox { BorderStyle = BorderStyle.None, BackColor = txtField1.BackColor, ForeColor = txtField1.ForeColor, Font = txtField1.Font });
        Controls.Add(label);
        Controls.Add(host);
        return (label, host);
    }

    /// <summary>Gorunen kontrolleri yukaridan asagiya dizer ve pencere yuksekligini icerige gore ayarlar.</summary>
    private void LayoutDialog()
    {
        var p = Theme.S(24);
        var width = Theme.S(560);
        var inner = width - 2 * p;
        var y = p;

        avatar.SetBounds(p, y, Theme.S(44), Theme.S(44));
        var textX = avatar.Right + Theme.S(14);
        lblTitle.SetBounds(textX, y, width - textX - p, Theme.S(26));
        lblSubtitle.SetBounds(textX, y + Theme.S(26), width - textX - p, Theme.S(20));
        y = avatar.Bottom + Theme.S(18);

        var stepsH = Theme.TextHeight(lblSteps.Text, lblSteps.Font, inner);
        lblSteps.SetBounds(p, y, inner, stepsH);
        y += stepsH + Theme.S(14);

        if (_hasLinks)
        {
            flpLinks.SetBounds(p, y, inner, Theme.S(44));
            y += Theme.S(54);
        }

        foreach (var (label, host) in _slots)
        {
            label.SetBounds(p, y, inner, Theme.S(22));
            y += Theme.S(24);
            host.SetBounds(p, y, inner, Theme.S(42));
            host.Controls[0].SetBounds(Theme.S(12), Theme.S(11), inner - Theme.S(24), Theme.S(22));
            y += Theme.S(52);
        }

        var securityH = Theme.TextHeight(lblSecurity.Text, lblSecurity.Font, inner);
        lblSecurity.SetBounds(p, y, inner, securityH);
        y += securityH + Theme.S(12);

        lblResult.SetBounds(p, y, inner, Theme.S(40));
        y += Theme.S(46);

        PlaceButtons(y);
        ClientSize = new Size(width, y + btnClose.Height + p);
    }

    /// <summary>Kapat sag alta, "Kaydet ve test et" onun soluna (metin degisince yeniden cagrilir).</summary>
    private void PlaceButtons(int y)
    {
        var p = Theme.S(24);
        btnClose.Location = new Point(Theme.S(560) - p - btnClose.Width, y);
        btnSave.Location = new Point(btnClose.Left - btnSave.Width - Theme.S(10), y);
    }

    private void btnBuy_Click(object? sender, EventArgs e)
    {
        if (_provider.PurchaseUrl is { Length: > 0 } url) OpenUrl(url);
    }

    private void btnKeyPage_Click(object? sender, EventArgs e)
    {
        if (_provider.KeysUrl is { Length: > 0 } url) OpenUrl(url);
    }

    private async void btnSave_Click(object? sender, EventArgs e) => await SaveAndTestAsync();

    private void btnClose_Click(object? sender, EventArgs e) => Close();

    private static string FriendlyName(string envName) => envName switch
    {
        "CLOUDFLARE_ACCOUNT_ID" => "Cloudflare Account ID",
        "CLOUDFLARE_API_TOKEN" => "Cloudflare API Token",
        "OPENAI_API_KEY" => "OpenAI API anahtarı",
        "ANTHROPIC_API_KEY" => "Anthropic (Claude) API anahtarı",
        "DEEPSEEK_API_KEY" => "DeepSeek API anahtarı",
        "GEMINI_API_KEY" => "Google Gemini API anahtarı",
        "GROQ_API_KEY" => "Groq API anahtarı",
        _ => envName.Replace('_', ' '),
    };

    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception)
        {
            MessageBox.Show($"Tarayıcı açılamadı. Adres: {url}", "Bağlantı açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task SaveAndTestAsync()
    {
        var changed = 0;
        foreach (var (name, box) in _fields)
        {
            var value = box.Text.Trim();
            if (value.Length == 0) continue;
            try
            {
                _env.Set(name, value);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                // Program, yazma izni olmayan bir klasorde (or. Program Files) olabilir.
                ShowResult("Anahtar kaydedilemedi: programın klasörüne yazma izni yok. CokluAI klasörünü " +
                           "Masaüstü veya Belgeler gibi bir yere taşıyıp tekrar deneyin.", Theme.Err);
                return;
            }
            box.Text = "";
            box.PlaceholderText = "(kayıtlı — değiştirmek için yeni değeri yazın)";
            changed++;
        }
        if (changed == 0 && _provider.MissingEnv(_env).Count > 0)
        {
            ShowResult("Önce anahtarı yapıştırın.", Theme.Warn);
            return;
        }

        btnSave.Busy = true;
        ShowResult("Bağlantı test ediliyor…", Theme.Accent2);
        try
        {
            var health = await _test(_provider);
            Connected = health.Status == "ok";
            ShowResult(Connected
                ? "Bağlantı başarılı. Bu yapay zekâ artık sorgulara katılabilir."
                : $"Anahtar kaydedildi ancak bağlantı testi başarısız: {health.Text}", Connected ? Theme.Ok : Theme.Err);
            if (Connected)
            {
                btnSave.Text = "Kaydedildi";
                PlaceButtons(btnClose.Top); // dugme yeni metne gore boyutlandi
            }
        }
        finally
        {
            btnSave.Busy = false;
        }
    }

    private void ShowResult(string text, Color color)
    {
        lblResult.Text = text;
        lblResult.ForeColor = color;
    }
}
