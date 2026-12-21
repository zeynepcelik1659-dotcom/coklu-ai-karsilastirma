using CokluAI.Core;

namespace CokluAI.App.Ui;

/// <summary>Ortak cevap karti: gecisli kenarlik, uyari, cevap, kaynaklar ve yildizla puanlama.</summary>
internal sealed class SummaryView : Panel
{
    private readonly RoundedPanel _card = new() { BackColor = Theme.Bg, GradientBorder = true, Radius = 16 };
    private readonly Label _title = Lbl("Ortak Cevap", Theme.Semi(14), Theme.Text);
    private readonly Label _spark = Lbl("✦", Theme.Bold(15), Color.White);
    private readonly PillButton _copy = new("Kopyala", ButtonKind.Ghost, 8.5f) { BackColor = Theme.Surface };
    private readonly Label _warning = Lbl("", Theme.Font(9.5f), Theme.Warn);
    private readonly MarkdownView _answer = new(10.5f);
    private readonly ChipStrip _sources = new() { BackColor = Theme.Surface, Caption = "Yararlanılan cevaplar:" };
    private readonly Label _meta = Lbl("", Theme.Font(9), Theme.Muted);
    private readonly Label _rateTitle = Lbl("Ortak cevabı puanlayın", Theme.Semi(10.5f), Theme.Text);
    private readonly StarRating _stars = new() { BackColor = Theme.Surface };
    private readonly RoundedPanel _commentHost = new() { Fill = Theme.Surface2, BackColor = Theme.Surface, Radius = 10 };
    private readonly TextBox _comment = new() { BorderStyle = BorderStyle.None, BackColor = Theme.Surface2, ForeColor = Theme.Text, Font = Theme.Font(9.5f), MaxLength = 2000, PlaceholderText = "Ortak cevap hakkındaki yorumunuz (isteğe bağlı)" };
    private readonly PillButton _save = new("Puanı kaydet", ButtonKind.Secondary) { BackColor = Theme.Surface };
    private readonly RoundedPanel _notice = new() { BackColor = Theme.Bg };
    private readonly Label _noticeText = Lbl("", Theme.Font(10), Theme.Warn);
    private string _finalAnswer = "";

    /// <summary>Tasarimci (Visual Studio) bu constructor'i kullanir; renkler calisirken ColorOf ile verilir.</summary>
    /// <summary>true ise kontrol Visual Studio tasarimcisinda olusturuldu.</summary>
    private readonly bool _designTime = System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime;

    public SummaryView() : this(_ => Theme.Hex("#7c8aa5")) { }

    public SummaryView(Func<string, Color> colorOf)
    {
        ColorOf = colorOf;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        _spark.TextAlign = ContentAlignment.MiddleCenter;
        _spark.Paint += (_, e) => { }; // arka plan OnPaint'te cizilir
        _commentHost.Controls.Add(_comment);
        _card.Controls.AddRange(new Control[] { _spark, _title, _copy, _warning, _answer, _sources, _meta, _rateTitle, _stars, _commentHost, _save });
        _notice.Controls.Add(_noticeText);
        Controls.Add(_card);
        Controls.Add(_notice);
        _card.Visible = _notice.Visible = false;

        _copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(_finalAnswer); Toast?.Invoke("Panoya kopyalandı", false); }
            catch (Exception) { Toast?.Invoke("Kopyalanamadı", true); }
        };
        _save.Click += (_, _) => SaveRating();
        _spark.BackColor = Theme.Accent1;
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public long QueryId { get; set; }
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<FeedbackInput, string?>? SendFeedback { get; set; }
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action<string, bool>? Toast { get; set; }
    /// <summary>Sistem kimligi veya adindan rengini veren fonksiyon (ana pencere verir).</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<string, Color> ColorOf { get; set; }

    public event EventHandler? HeightChanged;

    /// <summary>
    /// Ic parcalar kodla ve zaten ekran olcegine gore (Theme.S) olusturulur; tasarimci olceklemesi
    /// (Theme.ScaleDesignerLayout) bu kontrolun yalnizca kendi konum/boyutunu buyutsun, iclerini ikinci kez degil.
    /// </summary>
    protected override bool ScaleChildren => false;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_designTime) Theme.PaintDesignPlaceholder(e.Graphics, ClientRectangle, "Ortak cevap kartı — sorgu bitince burada oluşur");
    }

    private static Label Lbl(string text, Font font, Color color) =>
        new() { Text = text, Font = font, ForeColor = color, BackColor = Theme.Surface, AutoSize = false, UseMnemonic = false };

    public void ShowNotice(string text, Color color)
    {
        _card.Visible = false;
        _notice.Visible = true;
        _noticeText.Text = text;
        _noticeText.ForeColor = color;
        Relayout();
    }

    public void ShowSummary(SummaryResult s)
    {
        if (s.Status != "success")
        {
            ShowNotice((s.Error ?? "Ortak cevap oluşturulamadı.") + " Yapay zekâların tekil cevapları yukarıda görüntülenmeye devam ediyor.",
                s.Status == "skipped" ? Theme.Warn : Theme.Err);
            return;
        }
        _notice.Visible = false;
        _card.Visible = true;
        _finalAnswer = s.FinalAnswer ?? "";
        _warning.Visible = s.MissingProviders.Count > 0;
        _warning.Text = s.MissingProviders.Count > 0
            ? $"Bu ortak cevap {s.UsedProviders.Count + s.MissingProviders.Count} sistemden {s.UsedProviders.Count} tanesinin cevabıyla oluşturuldu. Cevap vermeyen: {string.Join(", ", s.MissingProviders)}."
            : "";
        _answer.SetMarkdown(_finalAnswer);
        _sources.SetChips(s.UsedProviders.Select(n => (n, ColorOf(n))));
        _meta.Text = $"Oluşturan: {s.Model ?? "—"}" + (s.DurationMs > 0 ? $"   ·   {Theme.Seconds(s.DurationMs)}" : "");
        _stars.Value = 0;
        _comment.Text = "";
        _save.Enabled = true;
        _save.Text = "Puanı kaydet";
        Relayout();
    }

    private void SaveRating()
    {
        if (_stars.Value == 0 && _comment.Text.Trim().Length == 0)
        {
            Toast?.Invoke("Önce bir puan seçin veya yorum yazın", true);
            return;
        }
        var error = SendFeedback?.Invoke(new FeedbackInput
        {
            QueryId = QueryId, Target = "summary", Rating = _stars.Value == 0 ? null : _stars.Value, Comment = _comment.Text,
        });
        if (error is not null) { Toast?.Invoke(error, true); return; }
        _save.Text = "Kaydedildi";
        _save.Enabled = false;
        Relayout(); // dugme yeni metne gore boyutlandi; saga yeniden hizala
        Toast?.Invoke("Ortak cevap değerlendirmeniz kaydedildi", false);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Relayout();
    }

    public void Relayout()
    {
        if (Width <= 0) return;
        var p = Theme.S(22);
        var inner = Width - 2 * p;
        int height;

        if (_notice.Visible)
        {
            var h = Theme.TextHeight(_noticeText.Text, _noticeText.Font, inner);
            _noticeText.SetBounds(p, p, inner, h);
            _notice.SetBounds(0, 0, Width, h + 2 * p);
            height = _notice.Height;
        }
        else if (_card.Visible)
        {
            var y = p;
            _spark.SetBounds(p, y, Theme.S(36), Theme.S(36));
            _copy.Location = new Point(Width - p - _copy.Width, y + (Theme.S(36) - _copy.Height) / 2);
            _title.SetBounds(_spark.Right + Theme.S(12), y, inner - _copy.Width - Theme.S(60), Theme.S(36));
            _title.TextAlign = ContentAlignment.MiddleLeft;
            y += Theme.S(50);

            if (_warning.Visible)
            {
                var h = Theme.TextHeight(_warning.Text, _warning.Font, inner);
                _warning.SetBounds(p, y, inner, h);
                y += h + Theme.S(12);
            }
            _answer.Width = inner;
            var ah = _answer.ContentHeight();
            _answer.SetBounds(p, y, inner, ah);
            y += ah + Theme.S(14);

            _sources.Width = inner;
            var sh = _sources.MeasureHeight(inner);
            _sources.SetBounds(p, y, inner, sh);
            y += sh + Theme.S(8);
            _meta.SetBounds(p, y, inner, Theme.S(22));
            y += Theme.S(34);

            _rateTitle.SetBounds(p, y, inner, Theme.S(24));
            y += Theme.S(28);
            _stars.Location = new Point(p, y);
            var commentX = _stars.Right + Theme.S(14);
            _save.Location = new Point(Width - p - _save.Width, y + (_stars.Height - _save.Height) / 2);
            _commentHost.SetBounds(commentX, y, _save.Left - commentX - Theme.S(10), _stars.Height);
            _comment.SetBounds(Theme.S(10), (_stars.Height - Theme.S(20)) / 2, _commentHost.Width - Theme.S(20), Theme.S(20));
            y += _stars.Height + p;

            _card.SetBounds(0, 0, Width, y);
            height = y;
        }
        else
        {
            height = 0;
        }

        if (Height != height)
        {
            Height = height;
            HeightChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
