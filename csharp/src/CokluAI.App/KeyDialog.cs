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
internal sealed class KeyDialog : Form
{
    private readonly ProviderConfig _provider;
    private readonly EnvFile _env;
    private readonly Func<ProviderConfig, Task<HealthResult>> _test;
    private readonly Dictionary<string, TextBox> _fields = new();
    private readonly Label _result;
    private readonly PillButton _saveButton;

    public KeyDialog(ProviderConfig provider, EnvFile env, Func<ProviderConfig, Task<HealthResult>> test)
    {
        _provider = provider;
        _env = env;
        _test = test;

        Text = provider.Paid ? $"{provider.Name} — Satın alma ve API anahtarı" : $"{provider.Name} — API anahtarı";
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        Font = Theme.Font(10);

        var p = Theme.S(24);
        var width = Theme.S(560);
        var y = p;

        var color = Theme.Hex(provider.Color);
        var avatar = new Avatar(provider.Name, color, Theme.S(44)) { Location = new Point(p, y) };
        Controls.Add(avatar);
        Controls.Add(new Label
        {
            Text = provider.Paid ? $"{provider.Name} ücretli bir servistir" : $"{provider.Name} için API anahtarı gerekiyor",
            Font = Theme.Semi(13), ForeColor = Theme.Text, AutoSize = false, UseMnemonic = false,
            Bounds = new Rectangle(avatar.Right + Theme.S(14), y, width - avatar.Right - Theme.S(14) - p, Theme.S(26)),
        });
        Controls.Add(new Label
        {
            Text = provider.Company + " · " + provider.Model, Font = Theme.Font(9), ForeColor = Theme.Muted, AutoSize = false,
            Bounds = new Rectangle(avatar.Right + Theme.S(14), y + Theme.S(26), width - avatar.Right - Theme.S(14) - p, Theme.S(20)),
        });
        y = avatar.Bottom + Theme.S(18);

        var steps = provider.Paid
            ? $"Cevap alabilmek için:\n1.  Satın alma sayfasından kredi yükleyin. {provider.PriceNote}\n" +
              "2.  Anahtar sayfasından bir API anahtarı oluşturun.\n3.  Anahtarı aşağıya yapıştırıp \"Kaydet ve test et\" düğmesine basın."
            : "Bu servis ücretsizdir; yalnızca bir API anahtarı gerekir. Anahtar sayfasından anahtarınızı alıp aşağıya yapıştırın.";
        y = AddText(steps, Theme.Font(10), Theme.Text, p, y, width - 2 * p) + Theme.S(14);

        var linkRow = new FlowLayoutPanel { Location = new Point(p, y), Size = new Size(width - 2 * p, Theme.S(44)), BackColor = Theme.Bg, WrapContents = false };
        if (provider.Paid && provider.PurchaseUrl is { Length: > 0 } purchase)
        {
            var buy = new PillButton("Satın alma sayfasını aç", ButtonKind.Primary, 9.5f) { Margin = new Padding(0, 0, Theme.S(10), 0) };
            buy.Click += (_, _) => OpenUrl(purchase);
            linkRow.Controls.Add(buy);
        }
        if (provider.KeysUrl is { Length: > 0 } keys)
        {
            var keyPage = new PillButton("Anahtar sayfasını aç", ButtonKind.Secondary) { Margin = new Padding(0, Theme.S(4), 0, 0) };
            keyPage.Click += (_, _) => OpenUrl(keys);
            linkRow.Controls.Add(keyPage);
        }
        if (linkRow.Controls.Count > 0)
        {
            Controls.Add(linkRow);
            y += Theme.S(54);
        }

        foreach (var name in provider.RequiredEnv())
        {
            var secret = name.Contains("KEY") || name.Contains("TOKEN");
            var existing = env.Get(name).Length > 0;
            Controls.Add(new Label
            {
                Text = FriendlyName(name), Font = Theme.Semi(9.5f), ForeColor = Theme.Muted, AutoSize = false,
                Bounds = new Rectangle(p, y, width - 2 * p, Theme.S(22)),
            });
            y += Theme.S(24);
            var host = new RoundedPanel { Fill = Theme.Surface2, BackColor = Theme.Bg, Radius = 10, Bounds = new Rectangle(p, y, width - 2 * p, Theme.S(42)) };
            var box = new TextBox
            {
                BorderStyle = BorderStyle.None, BackColor = Theme.Surface2, ForeColor = Theme.Text, Font = Theme.Font(10.5f),
                UseSystemPasswordChar = secret,
                PlaceholderText = existing ? "(kayıtlı — değiştirmek için yeni değeri yazın)" : "Buraya yapıştırın",
                Bounds = new Rectangle(Theme.S(12), Theme.S(11), width - 2 * p - Theme.S(24), Theme.S(22)),
            };
            host.Controls.Add(box);
            Controls.Add(host);
            _fields[name] = box;
            y += Theme.S(52);
        }

        y = AddText("Güvenlik: Ödeme yalnızca servisin kendi sitesinde yapılır; bu uygulama kart bilgisi almaz. " +
                    "Anahtar yalnızca bu bilgisayardaki .env dosyasına yazılır, ekranda ve log dosyasında görünmez.",
                    Theme.Font(8.5f), Theme.Muted, p, y, width - 2 * p) + Theme.S(12);

        _result = new Label { Font = Theme.Font(9.5f), AutoSize = false, UseMnemonic = false, Bounds = new Rectangle(p, y, width - 2 * p, Theme.S(40)) };
        Controls.Add(_result);
        y += Theme.S(46);

        var close = new PillButton("Kapat", ButtonKind.Ghost) { BackColor = Theme.Bg };
        close.Location = new Point(width - p - close.Width, y);
        close.Click += (_, _) => Close();
        _saveButton = new PillButton("Kaydet ve test et", ButtonKind.Secondary) { BackColor = Theme.Bg };
        _saveButton.Location = new Point(close.Left - _saveButton.Width - Theme.S(10), y);
        _saveButton.Click += async (_, _) => await SaveAndTestAsync();
        Controls.Add(close);
        Controls.Add(_saveButton);
        y += close.Height + p;

        ClientSize = new Size(width, y);
        Icon = Theme.CreateAppIcon();
        Theme.DarkTitleBar(this);
    }

    /// <summary>Anahtar kaydedildi ve baglanti testi basarili oldu mu?</summary>
    public bool Connected { get; private set; }

    private int AddText(string text, Font font, Color color, int x, int y, int width)
    {
        var h = Theme.TextHeight(text, font, width);
        Controls.Add(new Label { Text = text, Font = font, ForeColor = color, AutoSize = false, UseMnemonic = false, Bounds = new Rectangle(x, y, width, h) });
        return y + h;
    }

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

        _saveButton.Busy = true;
        ShowResult("Bağlantı test ediliyor…", Theme.Accent2);
        try
        {
            var health = await _test(_provider);
            Connected = health.Status == "ok";
            ShowResult(Connected
                ? "Bağlantı başarılı. Bu yapay zekâ artık sorgulara katılabilir."
                : $"Anahtar kaydedildi ancak bağlantı testi başarısız: {health.Text}", Connected ? Theme.Ok : Theme.Err);
            if (Connected) _saveButton.Text = "Kaydedildi";
        }
        finally
        {
            _saveButton.Busy = false;
        }
    }

    private void ShowResult(string text, Color color)
    {
        _result.Text = text;
        _result.ForeColor = color;
    }
}
