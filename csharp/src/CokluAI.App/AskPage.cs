using System.Diagnostics;
using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Sorgu sayfasi: soru kutusu, yapay zeka sistemleri, cevap kartlari, karsilastirma, ortak cevap
/// ve genel degerlendirme. Butun bolumler kodla yerlestirilir (genislige gore uyarlanir).
/// </summary>
internal sealed class AskPage : UserControl
{
    private static readonly string[] Examples =
    {
        "Yapay zekâ eğitimde nasıl kullanılabilir?",
        "Bugün Düzce'de hava kaç derece?",
        "Kuantum bilgisayar nedir? Basitçe anlat.",
        "Güneş enerjisinin avantajları ve dezavantajları nelerdir?",
    };

    private readonly MainForm _main;
    private readonly Panel _content = new() { Dock = DockStyle.Top, BackColor = Theme.Bg };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 60 };
    private readonly Stopwatch _watch = new();

    // ust bolum
    private readonly Label _eyebrow = Lbl("YAPAY ZEKÂ KARŞILAŞTIRMA PLATFORMU", Theme.Semi(8.5f), Theme.Accent2, Theme.Bg);
    private readonly GradientTitle _title = new("Bir soru, birçok yapay zekâ, tek bir ortak cevap.");
    private readonly Label _lead = Lbl("Sorunuz aktif bütün yapay zekâlara aynı anda gider. Her biri bağımsız cevap verir, merkezi sistem cevapları karşılaştırıp tek bir ortak cevap oluşturur.",
        Theme.Font(11), Theme.Muted, Theme.Bg);

    // soru kutusu
    private readonly RoundedPanel _composer = new() { GradientBorder = true, Radius = 16 };
    private readonly TextBox _question = new()
    {
        Multiline = true, BorderStyle = BorderStyle.None, BackColor = Theme.Surface, ForeColor = Theme.Text,
        Font = Theme.Font(12), ScrollBars = ScrollBars.Vertical, PlaceholderText = "Sorunuzu yazın…",
    };
    private readonly FlowLayoutPanel _examples = new() { BackColor = Theme.Surface, WrapContents = true };
    private readonly Label _counter = Lbl("0 / 4.000", Theme.Font(9), Theme.Muted, Theme.Surface);
    private readonly Label _activeCount = Lbl("", Theme.Font(9), Theme.Muted, Theme.Surface);
    private readonly PillButton _send = new("Gönder", ButtonKind.Primary) { BackColor = Theme.Surface };
    private readonly Label _privacy = Lbl("Ücretsiz servisler gönderilen soruları modellerini geliştirmek için kullanabilir. Kişisel bilgi yazmayın.  ·  Ctrl + Enter ile gönderebilirsiniz.",
        Theme.Font(8.5f), Theme.Muted, Theme.Surface);

    // sistemler
    private readonly RoundedPanel _providersPanel = new();
    private readonly Label _providersTitle = Lbl("Yapay zekâ sistemleri", Theme.Semi(12.5f), Theme.Text, Theme.Surface);
    private readonly Label _providersSummary = Lbl("Yükleniyor…", Theme.Font(9), Theme.Muted, Theme.Surface);
    private readonly PillButton _healthButton = new("Bağlantıları test et", ButtonKind.Ghost) { BackColor = Theme.Surface };
    private readonly FlowLayoutPanel _chips = new() { BackColor = Theme.Surface, WrapContents = true };
    private readonly Label _legend = Lbl("●  Yeşil: bağlı    ●  Sarı: uyarı    ●  Kırmızı: hata    ●  Gri: anahtar yok    —   Bir sisteme tıklayarak bu sorguya ekleyin veya çıkarın. Ücretli sistemlerde tıklayınca satın alma ve anahtar penceresi açılır.",
        Theme.Font(8.5f), Theme.Muted, Theme.Surface);

    private readonly RoundedPanel _errorPanel = new() { BorderColor = Theme.Err, Visible = false };
    private readonly Label _error = Lbl("", Theme.Font(10), Theme.Err, Theme.Surface);

    // sonuclar
    private readonly RoundedPanel _echo = new();
    private readonly Label _echoTag = Lbl("SORU", Theme.Semi(8.5f), Theme.Accent2, Theme.Surface);
    private readonly Label _echoQuestion = Lbl("", Theme.Semi(12), Theme.Text, Theme.Surface);
    private readonly Label _echoMeta = Lbl("", Theme.Font(9), Theme.Muted, Theme.Surface);
    private readonly Label _progressText = Lbl("", Theme.Semi(10), Theme.Text, Theme.Bg);
    private readonly Label _progressTime = Lbl("", Theme.Font(9), Theme.Muted, Theme.Bg);
    private readonly SegmentedProgress _progress = new();
    private readonly SectionTitle _t1 = new("1", "Yapay zekâ cevapları");
    private readonly SectionTitle _t2 = new("2", "Karşılaştırma");
    private readonly SectionTitle _t3 = new("3", "Ortak cevap");
    private readonly List<AnswerCard> _cards = new();
    private readonly ComparisonView _comparison;
    private readonly SummaryView _summary;
    private readonly RoundedPanel _general = new();
    private readonly Label _generalTitle = Lbl("Genel değerlendirme", Theme.Semi(12), Theme.Text, Theme.Surface);
    private readonly Label _generalHint = Lbl("Bu sorgunun sonuçları hakkında genel görüşünüzü yazın.", Theme.Font(9), Theme.Muted, Theme.Surface);
    private readonly RoundedPanel _generalHost = new() { Fill = Theme.Surface2, BackColor = Theme.Surface, Radius = 10 };
    private readonly TextBox _generalBox = new() { Multiline = true, BorderStyle = BorderStyle.None, BackColor = Theme.Surface2, ForeColor = Theme.Text, Font = Theme.Font(10), MaxLength = 2000, PlaceholderText = "Görüşünüz…" };
    private readonly PillButton _generalSave = new("Kaydet", ButtonKind.Secondary) { BackColor = Theme.Surface };

    private bool _resultsVisible;
    private bool _running;
    private bool _layoutPending;
    private long _queryId;
    private int _done;
    private int _ok;

    public AskPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        AutoScroll = true;
        DoubleBuffered = true;
        _comparison = new ComparisonView(main.ColorOf);
        _summary = new SummaryView(main.ColorOf) { SendFeedback = main.SendFeedback, Toast = main.ShowToast };
        Theme.DarkScrollbars(_question);
        _comparison.HeightChanged += (_, _) => RequestLayout();
        _summary.HeightChanged += (_, _) => RequestLayout();

        _composer.Controls.AddRange(new Control[] { _question, _examples, _counter, _activeCount, _send, _privacy });
        foreach (var example in Examples)
        {
            var chip = new PillButton(example, ButtonKind.Ghost, 8.5f) { BackColor = Theme.Surface, Margin = new Padding(0, 0, Theme.S(8), Theme.S(8)) };
            chip.Click += (_, _) => { _question.Text = example; _question.Focus(); _question.SelectionStart = _question.TextLength; };
            _examples.Controls.Add(chip);
        }
        _providersPanel.Controls.AddRange(new Control[] { _providersTitle, _providersSummary, _healthButton, _chips, _legend });
        _errorPanel.Controls.Add(_error);
        _echo.Controls.AddRange(new Control[] { _echoTag, _echoQuestion, _echoMeta });
        _generalHost.Controls.Add(_generalBox);
        _general.Controls.AddRange(new Control[] { _generalTitle, _generalHint, _generalHost, _generalSave });

        _content.Controls.AddRange(new Control[]
        {
            _eyebrow, _title, _lead, _composer, _providersPanel, _errorPanel,
            _echo, _progressText, _progressTime, _progress, _t1, _t2, _comparison, _t3, _summary, _general,
        });
        Controls.Add(_content);
        SetResultsVisible(false);

        _question.TextChanged += (_, _) => UpdateCounter();
        _question.KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendAsync();
            }
        };
        _send.Click += async (_, _) => await SendAsync();
        _healthButton.Click += async (_, _) => await _main.RunHealthCheckAsync();
        _generalSave.Click += (_, _) => SaveGeneral();
        _timer.Tick += (_, _) => OnTick();
        _content.SizeChanged += (_, _) => RelayoutPage();
        _timer.Start();
        UpdateCounter();
    }

    private static Label Lbl(string text, Font font, Color color, Color back) =>
        new() { Text = text, Font = font, ForeColor = color, BackColor = back, AutoSize = false, UseMnemonic = false };

    // ------------------------------------------------------------------ sistemler

    public void SetChips(IEnumerable<ProviderChip> chips)
    {
        _chips.Controls.Clear();
        foreach (var chip in chips)
        {
            chip.BackColor = Theme.Surface;
            chip.Margin = new Padding(0, 0, Theme.S(10), Theme.S(10));
            _chips.Controls.Add(chip);
        }
        RelayoutPage();
    }

    public void SetProviderSummary(string summary, int activeCount)
    {
        _providersSummary.Text = summary;
        _activeCount.Text = activeCount > 0 ? $"{activeCount} yapay zekâ cevap verecek" : "Aktif sistem yok";
    }

    public void SetHealthBusy(bool busy) => _healthButton.Busy = busy;

    // ------------------------------------------------------------------ soru gonderme

    private void UpdateCounter()
    {
        var max = _main.Settings.MaxQuestionChars;
        var n = _question.TextLength;
        _counter.Text = $"{n:N0} / {max:N0}".Replace(',', '.');
        _counter.ForeColor = n > max ? Theme.Err : Theme.Muted;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _errorPanel.Visible = message.Length > 0;
        RelayoutPage();
    }

    private async Task SendAsync()
    {
        if (_running) return;
        var question = _question.Text.Trim();
        var error = Orchestrator.ValidateQuestion(question, _main.Settings.MaxQuestionChars);
        if (error is not null) { ShowError(error); return; }
        var providers = _main.ActiveProviders();
        if (providers.Count == 0)
        {
            ShowError("Bu sorguda kullanılacak yapay zekâ sistemi yok. .env dosyasına API anahtarı ekleyin veya kapattığınız sistemleri yukarıdan yeniden açın.");
            return;
        }

        ShowError("");
        _running = true;
        _send.Busy = true;
        PrepareResults(question, providers, "Az önce soruldu");
        _watch.Restart();
        try
        {
            await _main.Orchestrator.RunQueryAsync(question, providers, OnQueryEvent, _main.ClosingToken);
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
        catch (OperationCanceledException)
        {
            // pencere kapatiliyor
        }
        catch (Exception ex)
        {
            ShowError("Sorgu tamamlanamadı: " + ex.Message);
            _main.Log.Error("Sorgu hatasi | " + ex);
        }
        finally
        {
            _watch.Stop();
            _running = false;
            _send.Busy = false;
        }
    }

    private void OnQueryEvent(QueryEvent e)
    {
        if (InvokeRequired) { BeginInvoke(() => OnQueryEvent(e)); return; }
        switch (e.Type)
        {
            case QueryEventType.Start:
                SetQueryId(e.QueryId);
                break;
            case QueryEventType.Response:
                ShowResponse(e.Response!);
                break;
            case QueryEventType.SummaryStart:
                const string waiting = "Bütün cevaplar geldi. Merkezi sistem cevapları karşılaştırıyor…";
                _comparison.ShowLoading(waiting);
                _summary.ShowNotice(waiting, Theme.Accent2);
                break;
            case QueryEventType.Summary:
                _comparison.ShowSummary(e.Summary!);
                _summary.ShowSummary(e.Summary!);
                break;
            case QueryEventType.Done:
                _main.ShowToast("Sorgu tamamlandı", false);
                break;
        }
        RequestLayout();
    }

    private void SetQueryId(long id)
    {
        _queryId = id;
        _summary.QueryId = id;
        foreach (var card in _cards) card.QueryId = id;
    }

    private void PrepareResults(string question, IReadOnlyList<ProviderConfig> providers, string meta) =>
        PrepareResults(question, providers.Select(p => (p.Id, p.Name, p.Model, Theme.Hex(p.Color))).ToList(), meta);

    private void PrepareResults(string question, List<(string Id, string Name, string Model, Color Color)> items, string meta)
    {
        foreach (var card in _cards)
        {
            _content.Controls.Remove(card);
            card.Dispose();
        }
        _cards.Clear();
        foreach (var (id, name, model, color) in items)
        {
            var card = new AnswerCard(id, name, model, color)
            {
                SendFeedback = _main.SendFeedback, Toast = _main.ShowToast,
                OpenKeyDialog = p => _main.OpenKeyDialog(p), OpenUrl = KeyDialog.OpenUrl,
            };
            card.HeightChanged += (_, _) => RequestLayout();
            _cards.Add(card);
            _content.Controls.Add(card);
        }
        _done = _ok = 0;
        _echoQuestion.Text = question;
        _echoMeta.Text = $"{meta}  ·  {items.Count} yapay zekâya gönderildi";
        _progress.Reset(items.Select(i => (i.Id, i.Color)));
        _progressText.Text = $"0 / {items.Count} yapay zekâ cevap verdi";
        _progressTime.Text = "";
        _comparison.ShowLoading("Cevaplar toplanıyor. Hepsi gelince karşılaştırma başlayacak.");
        _summary.ShowNotice("Cevaplar toplanıyor. Hepsi gelince ortak cevap oluşturulacak.", Theme.Accent2);
        _generalBox.Text = "";
        SetResultsVisible(true);
        RelayoutPage();
        // Yerlesim tamamlandiktan sonra sonuc bolumunun basina kaydir.
        BeginInvoke(() => AutoScrollPosition = new Point(0, Math.Max(0, _echo.Top - Theme.S(16))));
    }

    private void ShowResponse(ProviderResult r)
    {
        var card = _cards.FirstOrDefault(c => c.ProviderId == r.ProviderId);
        if (card is null) return;
        if (string.IsNullOrEmpty(r.Color) || r.Color == "#7c8aa5") r.Color = _main.ProviderById(r.ProviderId)?.Color ?? r.Color;
        card.QueryId = _queryId;
        card.SetResult(r, _main.ProviderById(r.ProviderId), allowFeedback: true);
        _done++;
        if (r.IsSuccess) _ok++;
        _progress.Mark(r.ProviderId, r.IsSuccess);
        _progressText.Text = _done < _cards.Count
            ? $"{_done} / {_cards.Count} yapay zekâ cevap verdi"
            : $"Bütün cevaplar geldi  ·  {_ok} başarılı, {_cards.Count - _ok} başarısız";
    }

    /// <summary>Gecmisten bir sorguyu bu sayfada yeniden gosterir.</summary>
    public void ShowQuery(QueryDetail detail)
    {
        ShowError("");
        var items = detail.Responses.Select(r =>
            (r.ProviderId, r.ProviderName, r.Model, _main.ColorOf(r.ProviderId))).ToList();
        PrepareResults(detail.Question, items, "Geçmiş sorgu  ·  " + detail.CreatedAt);
        SetQueryId(detail.Id);
        foreach (var r in detail.Responses) ShowResponse(r);
        if (detail.Summary is { } s)
        {
            _comparison.ShowSummary(s);
            _summary.ShowSummary(s);
        }
        else
        {
            _comparison.ShowNotice("Bu sorgu için karşılaştırma kaydı bulunmuyor.", Theme.Muted);
            _summary.ShowNotice("Bu sorgu için ortak cevap kaydı bulunmuyor.", Theme.Muted);
        }
        _progressTime.Text = "";
        RequestLayout();
    }

    private void SaveGeneral()
    {
        var comment = _generalBox.Text.Trim();
        if (comment.Length == 0) { _main.ShowToast("Lütfen bir değerlendirme yazın", true); return; }
        if (_queryId == 0) { _main.ShowToast("Önce bir sorgu yapın", true); return; }
        var error = _main.SendFeedback(new FeedbackInput { QueryId = _queryId, Target = "general", Comment = comment });
        if (error is not null) { _main.ShowToast(error, true); return; }
        _generalBox.Text = "";
        _main.ShowToast("Genel değerlendirmeniz kaydedildi", false);
    }

    private void OnTick()
    {
        if (_running)
        {
            var ms = _watch.ElapsedMilliseconds;
            _progressTime.Text = Theme.Seconds(ms);
            foreach (var card in _cards) card.Tick(ms);
        }
        _progress.Tick();
        _comparison.Tick();
    }

    // ------------------------------------------------------------------ yerlesim

    private void SetResultsVisible(bool visible)
    {
        _resultsVisible = visible;
        foreach (var c in new Control[] { _echo, _progressText, _progressTime, _progress, _t1, _t2, _comparison, _t3, _summary, _general })
            c.Visible = visible;
    }

    private void RequestLayout()
    {
        if (_layoutPending || !IsHandleCreated) return;
        _layoutPending = true;
        BeginInvoke(() => { _layoutPending = false; RelayoutPage(); });
    }

    public void RelayoutPage()
    {
        var total = _content.Width;
        if (total <= 0) return;
        var w = Math.Min(total - Theme.S(56), Theme.S(1180));
        var x = (total - w) / 2;
        var p = Theme.S(20);
        var gap = Theme.S(18);
        var y = Theme.S(28);

        _eyebrow.TextAlign = ContentAlignment.MiddleCenter;
        _eyebrow.SetBounds(x, y, w, Theme.S(22));
        y += Theme.S(30);
        _title.SetBounds(x, y, w, _title.MeasureHeight(w));
        y = _title.Bottom + Theme.S(8);
        var leadW = Math.Min(w, Theme.S(760));
        var leadH = Theme.TextHeight(_lead.Text, _lead.Font, leadW);
        _lead.TextAlign = ContentAlignment.TopCenter;
        _lead.SetBounds(x + (w - leadW) / 2, y, leadW, leadH + Theme.S(4));
        y = _lead.Bottom + Theme.S(24);

        // soru kutusu
        var inner = w - 2 * p;
        _question.SetBounds(p, p, inner, Theme.S(92));
        var exSize = _examples.GetPreferredSize(new Size(inner, 0));
        _examples.SetBounds(p, _question.Bottom + Theme.S(12), inner, exSize.Height);
        var footY = _examples.Bottom + Theme.S(8);
        _send.Location = new Point(w - p - _send.Width, footY);
        _counter.SetBounds(p, footY + (_send.Height - Theme.S(20)) / 2, Theme.S(110), Theme.S(20));
        _activeCount.SetBounds(_counter.Right + Theme.S(8), _counter.Top, Theme.S(260), Theme.S(20));
        var privacyH = Theme.TextHeight(_privacy.Text, _privacy.Font, inner);
        _privacy.SetBounds(p, _send.Bottom + Theme.S(12), inner, privacyH);
        _composer.SetBounds(x, y, w, _privacy.Bottom + p);
        y = _composer.Bottom + gap;

        // sistemler
        _healthButton.Location = new Point(w - p - _healthButton.Width, p);
        _providersTitle.SetBounds(p, p - Theme.S(2), inner - _healthButton.Width, Theme.S(26));
        _providersSummary.SetBounds(p, p + Theme.S(26), inner - _healthButton.Width, Theme.S(20));
        var chipsSize = _chips.GetPreferredSize(new Size(inner, 0));
        _chips.SetBounds(p, p + Theme.S(58), inner, chipsSize.Height);
        var legendH = Theme.TextHeight(_legend.Text, _legend.Font, inner);
        _legend.SetBounds(p, _chips.Bottom + Theme.S(4), inner, legendH);
        _providersPanel.SetBounds(x, y, w, _legend.Bottom + p);
        y = _providersPanel.Bottom + gap;

        if (_errorPanel.Visible)
        {
            var eh = Theme.TextHeight(_error.Text, _error.Font, inner);
            _error.SetBounds(p, Theme.S(14), inner, eh);
            _errorPanel.SetBounds(x, y, w, eh + Theme.S(28));
            y = _errorPanel.Bottom + gap;
        }

        if (_resultsVisible)
        {
            var qh = Theme.TextHeight(_echoQuestion.Text, _echoQuestion.Font, inner);
            _echoTag.SetBounds(p, p, inner, Theme.S(18));
            _echoQuestion.SetBounds(p, p + Theme.S(22), inner, qh);
            _echoMeta.SetBounds(p, _echoQuestion.Bottom + Theme.S(6), inner, Theme.S(20));
            _echo.SetBounds(x, y, w, _echoMeta.Bottom + p - Theme.S(4));
            y = _echo.Bottom + gap;

            _progressText.SetBounds(x, y, w - Theme.S(100), Theme.S(22));
            _progressTime.TextAlign = ContentAlignment.MiddleRight;
            _progressTime.SetBounds(x + w - Theme.S(100), y, Theme.S(100), Theme.S(22));
            _progress.SetBounds(x, y + Theme.S(28), w, Theme.S(10));
            y = _progress.Bottom + Theme.S(26);

            _t1.SetBounds(x, y, w, Theme.S(40));
            y = _t1.Bottom + Theme.S(12);

            // cevap kartlari: genis ekranda iki sutun; her kart en kisa sutuna yerlesir
            var cols = w >= Theme.S(760) ? 2 : 1;
            var cardW = (w - gap * (cols - 1)) / cols;
            var colY = Enumerable.Repeat(y, cols).ToArray();
            foreach (var card in _cards)
            {
                var col = Array.IndexOf(colY, colY.Min());
                card.Width = cardW;
                card.Location = new Point(x + col * (cardW + gap), colY[col]);
                colY[col] += card.Height + gap;
            }
            y = colY.Max() + Theme.S(10);

            _t2.SetBounds(x, y, w, Theme.S(40));
            y = _t2.Bottom + Theme.S(12);
            _comparison.Width = w;
            _comparison.Location = new Point(x, y);
            y = _comparison.Bottom + Theme.S(26);

            _t3.SetBounds(x, y, w, Theme.S(40));
            y = _t3.Bottom + Theme.S(12);
            _summary.Width = w;
            _summary.Location = new Point(x, y);
            y = _summary.Bottom + Theme.S(26);

            _generalTitle.SetBounds(p, p, inner, Theme.S(26));
            _generalHint.SetBounds(p, p + Theme.S(28), inner, Theme.S(20));
            _generalHost.SetBounds(p, p + Theme.S(56), inner, Theme.S(80));
            _generalBox.SetBounds(Theme.S(12), Theme.S(10), inner - Theme.S(24), Theme.S(60));
            _generalSave.Location = new Point(w - p - _generalSave.Width, _generalHost.Bottom + Theme.S(10));
            _general.SetBounds(x, y, w, _generalSave.Bottom + p);
            y = _general.Bottom + gap;
        }

        _content.Height = y + Theme.S(40);
    }

    // Sayfa, odaklanan kontrolu gostermek icin kendiliginden kaydirmasin
    // (cevaplar gelirken kullanicinin okudugu yer kaymasin).
    protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Ortalanmis, buyuk ve "birçok yapay zekâ" kismi gecisli renkli baslik.</summary>
internal sealed class GradientTitle : PaintedControl
{
    private const string Highlight = "birçok yapay zekâ";

    public GradientTitle(string text)
    {
        Text = text;
        Font = Theme.Font(26, FontStyle.Bold);
    }

    public int MeasureHeight(int width) => Theme.TextHeight(Text, Font, width) + Theme.S(6);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        // Metni kelimelere bolup ortalanmis satirlara dizer; vurgulu kelimeler gecisli boyanir.
        var words = Text.Split(' ');
        var hiStart = Text.IndexOf(Highlight, StringComparison.Ordinal);
        var lines = new List<List<(string Word, bool Hi)>> { new() };
        var spaceW = TextRenderer.MeasureText(g, " ", Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        var pos = 0;
        var lineW = 0;
        foreach (var word in words)
        {
            var hi = hiStart >= 0 && pos >= hiStart && pos < hiStart + Highlight.Length;
            var ww = TextRenderer.MeasureText(g, word, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (lineW > 0 && lineW + spaceW + ww > Width) { lines.Add(new()); lineW = 0; }
            lines[^1].Add((word, hi));
            lineW += (lineW > 0 ? spaceW : 0) + ww;
            pos += word.Length + 1;
        }
        var lineH = Font.Height;
        var y = 0;
        foreach (var line in lines)
        {
            var widths = line.Select(t => TextRenderer.MeasureText(g, t.Word, Font, Size.Empty, TextFormatFlags.NoPadding).Width).ToList();
            var total = widths.Sum() + spaceW * (line.Count - 1);
            var x = (Width - total) / 2;
            for (var i = 0; i < line.Count; i++)
            {
                var rect = new Rectangle(x, y, widths[i] + 2, lineH);
                if (line[i].Hi)
                {
                    using var path = new System.Drawing.Drawing2D.GraphicsPath();
                    path.AddString(line[i].Word, Font.FontFamily, (int)Font.Style, g.DpiY * Font.SizeInPoints / 72f, new Point(x, y), StringFormat.GenericTypographic);
                    using var brush = Theme.AccentBrush(new RectangleF(x, y, widths[i], lineH));
                    g.FillPath(brush, path);
                }
                else
                {
                    TextRenderer.DrawText(g, line[i].Word, Font, rect, Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
                x += widths[i] + spaceW;
            }
            y += lineH;
        }
    }
}
