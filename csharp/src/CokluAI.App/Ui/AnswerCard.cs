using CokluAI.Core;

namespace CokluAI.App.Ui;

/// <summary>Cevap beklenirken kartta gosterilen parlayan cubuklar.</summary>
internal sealed class Skeleton : PaintedControl
{
    private float _phase;

    public Skeleton(Color color)
    {
        Accent = color;
        BackColor = Theme.Surface;
        Height = Theme.S(64);
    }

    public Color Accent { get; }

    public void Tick()
    {
        _phase = (_phase + 0.03f) % 1f;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        float[] widths = { 1f, 0.9f, 0.75f, 0.55f };
        var h = Theme.S(10);
        for (var i = 0; i < widths.Length; i++)
        {
            var r = new RectangleF(0, i * (h + Theme.S(7)), Width * widths[i], h);
            using var path = Theme.Rounded(r, h / 2f);
            var t = (float)((Math.Sin((_phase + i * 0.12f) * Math.PI * 2) + 1) / 2);
            using var b = new SolidBrush(Theme.Blend(Theme.Surface3, Accent, 0.08f + 0.22f * t));
            g.FillPath(b, path);
        }
    }
}

/// <summary>
/// Bir yapay zekanin cevap karti: renkli ust serit, harf, ad, model, durum etiketi,
/// bicimli cevap ve geri bildirim dugmeleri. Ucretli sistemlerde satin alma dugmeleri.
/// </summary>
internal sealed class AnswerCard : RoundedPanel
{
    private const int MaxBodyHeight = 380;

    private readonly Label _name = Label(Theme.Semi(11), Theme.Text);
    private readonly Label _model = Label(Theme.Mono(8.5f), Theme.Muted);
    private readonly StatusBadge _badge = new() { BackColor = Theme.Surface };
    private readonly MarkdownView _body = new();
    private readonly Label _message = Label(Theme.Font(9.5f), Theme.Err);
    private readonly Skeleton _skeleton;
    private readonly FlowLayoutPanel _buttons = new() { BackColor = Theme.Surface, WrapContents = true, AutoSize = false };
    private readonly RoundedPanel _commentHost = new() { Fill = Theme.Surface2, BackColor = Theme.Surface, Padding = new Padding(Theme.S(10)), Radius = 10, Visible = false };
    private readonly TextBox _comment = new() { BorderStyle = BorderStyle.None, BackColor = Theme.Surface2, ForeColor = Theme.Text, Font = Theme.Font(9.5f), MaxLength = 2000 };
    private readonly PillButton _commentSave = new("Kaydet", ButtonKind.Secondary) { BackColor = Theme.Surface, Visible = false };
    private readonly Avatar _avatar;
    private string? _flag;

    public AnswerCard(string providerId, string name, string model, Color color)
    {
        ProviderId = providerId;
        Accent = color;
        TopAccent = color;
        Fill = Theme.Surface;
        _avatar = new Avatar(name, color, Theme.S(40)) { BackColor = Theme.Surface };
        _skeleton = new Skeleton(color);
        _name.Text = name;
        _model.Text = model;
        _model.AutoEllipsis = true;
        _body.Visible = false;
        _message.Visible = false;
        _commentHost.Controls.Add(_comment);
        _commentSave.Click += (_, _) => SaveFlag();
        Controls.AddRange(new Control[] { _avatar, _name, _model, _badge, _skeleton, _body, _message, _buttons, _commentHost, _commentSave });
        SetPending();
    }

    public string ProviderId { get; }
    public Color Accent { get; }
    public ProviderResult? Result { get; private set; }
    public bool IsPending { get; private set; }

    /// <summary>Geri bildirimi kaydeder; hata varsa mesaj, basariliysa null dondurur.</summary>
    public Func<FeedbackInput, string?>? SendFeedback { get; set; }
    public Action<string, bool>? Toast { get; set; }
    public Action<ProviderConfig>? OpenKeyDialog { get; set; }
    public Action<string>? OpenUrl { get; set; }
    public long QueryId { get; set; }

    /// <summary>Kartin yuksekligi degisince sayfanin yeniden dizilmesi icin.</summary>
    public event EventHandler? HeightChanged;

    private static Label Label(Font font, Color color) =>
        new() { Font = font, ForeColor = color, BackColor = Theme.Surface, AutoSize = false, UseMnemonic = false };

    public void SetPending()
    {
        IsPending = true;
        _badge.Set("Bekleniyor · 0,0 sn", Theme.Accent2);
        _skeleton.Visible = true;
        _body.Visible = _message.Visible = false;
        _buttons.Controls.Clear();
    }

    public void Tick(long elapsedMs)
    {
        if (!IsPending) return;
        _badge.Set("Bekleniyor · " + Theme.Seconds(elapsedMs), Theme.Accent2);
        _skeleton.Tick();
    }

    public void SetResult(ProviderResult r, ProviderConfig? config, bool allowFeedback)
    {
        Result = r;
        IsPending = false;
        _skeleton.Visible = false;
        _model.Text = r.FallbackUsed ? $"{r.Model} (yedek model)" : r.Model;
        _buttons.Controls.Clear();

        var (label, color) = StatusLabel(r.Status);
        _badge.Set(r.DurationMs is > 0 ? $"{label} · {Theme.Seconds(r.DurationMs)}" : label, color);

        if (r.IsSuccess)
        {
            _body.Visible = true;
            _message.Visible = false;
            _body.SetMarkdown(r.Answer);
            if (allowFeedback && r.ResponseId > 0) AddFeedbackButtons(r);
        }
        else
        {
            _body.Visible = false;
            _message.Visible = true;
            _message.Text = r.Error ?? "Bilinmeyen hata";
            _message.ForeColor = r.Status is Statuses.PurchaseRequired or Statuses.PaymentRequired or Statuses.RateLimited ? Theme.Warn : Theme.Err;
            AddRecoveryButtons(r, config);
        }
        Relayout();
    }

    private static (string, Color) StatusLabel(string status) => status switch
    {
        Statuses.Success => ("✓ Başarılı", Theme.Ok),
        Statuses.Timeout => ("Zaman aşımı", Theme.Err),
        Statuses.RateLimited => ("Kota doldu", Theme.Warn),
        Statuses.PaymentRequired => ("Kredi gerekli", Theme.Warn),
        Statuses.PurchaseRequired => ("Satın alma gerekli", Theme.Warn),
        Statuses.AuthError => ("Anahtar hatası", Theme.Err),
        Statuses.ConnectionError => ("Bağlantı yok", Theme.Err),
        Statuses.Empty => ("Boş cevap", Theme.Warn),
        Statuses.NotConfigured => ("Yapılandırılmamış", Theme.Err),
        _ => ("Hata", Theme.Err),
    };

    private PillButton SmallButton(string text, Action onClick)
    {
        var b = new PillButton(text, ButtonKind.Ghost, 8.5f) { BackColor = Theme.Surface, Margin = new Padding(0, 0, Theme.S(6), Theme.S(6)) };
        b.Click += (_, _) => onClick();
        _buttons.Controls.Add(b);
        return b;
    }

    private void AddFeedbackButtons(ProviderResult r)
    {
        PillButton? like = null, dislike = null, wrong = null, missing = null;
        void Vote(int value, PillButton button)
        {
            var error = SendFeedback?.Invoke(new FeedbackInput { QueryId = QueryId, Target = "response", ResponseId = r.ResponseId, Vote = value });
            if (error is not null) { Toast?.Invoke(error, true); return; }
            button.Pressed = true;
            like!.Enabled = dislike!.Enabled = false;
            Toast?.Invoke("Geri bildiriminiz kaydedildi", false);
        }
        like = SmallButton("Beğen", () => Vote(1, like!));
        dislike = SmallButton("Beğenme", () => Vote(-1, dislike!));
        wrong = SmallButton("Hatalı", () => OpenFlag("wrong", "Cevabın neresi hatalı? (isteğe bağlı)"));
        missing = SmallButton("Eksik", () => OpenFlag("missing", "Hangi bilgi eksik? (isteğe bağlı)"));
        SmallButton("Kopyala", () =>
        {
            try { Clipboard.SetText(r.Answer ?? ""); Toast?.Invoke("Panoya kopyalandı", false); }
            catch (Exception) { Toast?.Invoke("Kopyalanamadı", true); }
        });
        _wrongButton = wrong;
        _missingButton = missing;
    }

    private PillButton? _wrongButton;
    private PillButton? _missingButton;

    private void OpenFlag(string flag, string placeholder)
    {
        _flag = flag;
        _comment.PlaceholderText = placeholder;
        _commentHost.Visible = _commentSave.Visible = true;
        Relayout();
        _comment.Focus();
    }

    private void SaveFlag()
    {
        if (Result is null || _flag is null) return;
        var error = SendFeedback?.Invoke(new FeedbackInput
        {
            QueryId = QueryId, Target = "response", ResponseId = Result.ResponseId,
            IsWrong = _flag == "wrong", IsMissing = _flag == "missing", Comment = _comment.Text,
        });
        if (error is not null) { Toast?.Invoke(error, true); return; }
        (_flag == "wrong" ? _wrongButton : _missingButton)!.Pressed = true;
        _comment.Text = "";
        _commentHost.Visible = _commentSave.Visible = false;
        _flag = null;
        Toast?.Invoke("Geri bildiriminiz kaydedildi", false);
        Relayout();
    }

    private void AddRecoveryButtons(ProviderResult r, ProviderConfig? config)
    {
        if (config is null) return;
        if (r.Status == Statuses.PurchaseRequired)
        {
            if (config.PurchaseUrl is { Length: > 0 } buy) SmallButton("Satın alma sayfasını aç", () => OpenUrl?.Invoke(buy));
            SmallButton("Anahtar ekle", () => OpenKeyDialog?.Invoke(config));
        }
        else if (r.Status == Statuses.PaymentRequired && config.PurchaseUrl is { Length: > 0 } topUp)
        {
            SmallButton("Kredi yükle", () => OpenUrl?.Invoke(topUp));
        }
        else if (r.Status == Statuses.AuthError)
        {
            SmallButton("Anahtarı güncelle", () => OpenKeyDialog?.Invoke(config));
        }
    }

    /// <summary>Icerigi verilen genislige gore yerlestirir ve kartin yuksekligini ayarlar.</summary>
    public void Relayout()
    {
        if (Width <= 0) return;
        var p = Theme.S(18);
        var inner = Width - 2 * p;
        var top = p + Theme.S(4);

        _avatar.Location = new Point(p, top);
        _badge.Location = new Point(Width - p - _badge.Width, top + Theme.S(8));
        var textX = _avatar.Right + Theme.S(12);
        var textW = Math.Max(Theme.S(60), _badge.Left - textX - Theme.S(8));
        _name.SetBounds(textX, top - Theme.S(1), textW, Theme.S(22));
        _model.SetBounds(textX, top + Theme.S(21), textW, Theme.S(18));
        var y = _avatar.Bottom + Theme.S(14);

        if (_skeleton.Visible)
        {
            _skeleton.SetBounds(p, y, inner, Theme.S(64));
            y = _skeleton.Bottom + Theme.S(10);
        }
        if (_body.Visible)
        {
            _body.Width = inner;
            var needed = _body.ContentHeight();
            var max = Theme.S(MaxBodyHeight);
            _body.ScrollBars = needed > max ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.None;
            _body.SetBounds(p, y, inner, Math.Min(needed, max));
            y = _body.Bottom + Theme.S(10);
        }
        if (_message.Visible)
        {
            var h = Theme.TextHeight(_message.Text, _message.Font, inner);
            _message.SetBounds(p, y, inner, h);
            y = _message.Bottom + Theme.S(12);
        }
        if (_buttons.Controls.Count > 0)
        {
            var size = _buttons.GetPreferredSize(new Size(inner, 0));
            _buttons.SetBounds(p, y, inner, size.Height);
            y = _buttons.Bottom + Theme.S(4);
        }
        else
        {
            _buttons.SetBounds(p, y, inner, 0);
        }
        if (_commentHost.Visible)
        {
            var saveW = _commentSave.Width;
            _commentHost.SetBounds(p, y, inner - saveW - Theme.S(8), Theme.S(40));
            _comment.SetBounds(Theme.S(10), Theme.S(11), _commentHost.Width - Theme.S(20), Theme.S(20));
            _commentSave.Location = new Point(Width - p - saveW, y + (Theme.S(40) - _commentSave.Height) / 2);
            y = _commentHost.Bottom + Theme.S(8);
        }

        var newHeight = y + p - Theme.S(6);
        if (Height != newHeight)
        {
            Height = newHeight;
            HeightChanged?.Invoke(this, EventArgs.Empty);
        }
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_lastWidth != Width)
        {
            _lastWidth = Width;
            Relayout();
        }
    }

    private int _lastWidth;
}
