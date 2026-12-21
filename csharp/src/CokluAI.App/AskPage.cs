using System.Diagnostics;
using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Sorgu sayfasi: soru kutusu, yapay zeka sistemleri, cevap kartlari, karsilastirma, ortak cevap
/// ve genel degerlendirme. Kontroller AskPage.Designer.cs dosyasindadir (Visual Studio tasarimcisi ile acilabilir);
/// calisirken RelayoutPage bolumleri pencere genisligine gore yeniden yerlestirir.
/// </summary>
internal sealed partial class AskPage : UserControl
{
    private MainForm _main = null!;
    private readonly Stopwatch _watch = new();
    private readonly List<AnswerCard> _cards = new();

    private bool _resultsVisible;
    private bool _running;
    private bool _layoutPending;
    private long _queryId;
    private int _done;
    private int _ok;

    public AskPage()
    {
        InitializeComponent();
    }

    /// <summary>Ana pencere servisleri hazirlayinca cagirir (tasarim gorunumunde cagrilmaz).</summary>
    public void Initialize(MainForm main)
    {
        _main = main;
        ctlComparison.ColorOf = main.ColorOf;
        ctlSummary.ColorOf = main.ColorOf;
        ctlSummary.SendFeedback = main.SendFeedback;
        ctlSummary.Toast = main.ShowToast;
        Theme.DarkScrollbars(txtQuestion);
        UpdateCounter();
        tmrTick.Start();
    }

    // ------------------------------------------------------------------ olaylar (tasarimcida baglanir)

    private void txtQuestion_TextChanged(object? sender, EventArgs e) => UpdateCounter();

    private async void txtQuestion_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await SendAsync();
        }
    }

    /// <summary>Ornek soru dugmeleri: dugmenin metni soru kutusuna yazilir.</summary>
    private void btnExample_Click(object? sender, EventArgs e)
    {
        if (sender is not Control button) return;
        txtQuestion.Text = button.Text;
        txtQuestion.Focus();
        txtQuestion.SelectionStart = txtQuestion.TextLength;
    }

    private async void btnSend_Click(object? sender, EventArgs e) => await SendAsync();

    private async void btnHealth_Click(object? sender, EventArgs e) => await _main.RunHealthCheckAsync();

    private void btnGeneralSave_Click(object? sender, EventArgs e) => SaveGeneral();

    private void ctlResults_HeightChanged(object? sender, EventArgs e) => RequestLayout();

    private void pnlContent_SizeChanged(object? sender, EventArgs e) => RelayoutPage();

    private void tmrTick_Tick(object? sender, EventArgs e) => OnTick();

    // ------------------------------------------------------------------ sistemler

    public void SetChips(IEnumerable<ProviderChip> chips)
    {
        flpChips.Controls.Clear();
        foreach (var chip in chips)
        {
            chip.BackColor = Theme.Surface;
            chip.Margin = new Padding(0, 0, Theme.S(10), Theme.S(10));
            flpChips.Controls.Add(chip);
        }
        RelayoutPage();
    }

    public void SetProviderSummary(string summary, int activeCount)
    {
        lblProvidersSummary.Text = summary;
        lblActiveCount.Text = activeCount > 0 ? $"{activeCount} yapay zekâ cevap verecek" : "Aktif sistem yok";
    }

    public void SetHealthBusy(bool busy) => btnHealth.Busy = busy;

    // ------------------------------------------------------------------ soru gonderme

    private void UpdateCounter()
    {
        if (_main is null) return; // tasarim gorunumunde servis yok
        var max = _main.Settings.MaxQuestionChars;
        var n = txtQuestion.TextLength;
        lblCounter.Text = $"{n:N0} / {max:N0}".Replace(',', '.');
        lblCounter.ForeColor = n > max ? Theme.Err : Theme.Muted;
    }

    private void ShowError(string message)
    {
        lblError.Text = message;
        pnlError.Visible = message.Length > 0;
        RelayoutPage();
    }

    private async Task SendAsync()
    {
        if (_running) return;
        var question = txtQuestion.Text.Trim();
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
        btnSend.Busy = true;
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
            btnSend.Busy = false;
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
                ctlComparison.ShowLoading(waiting);
                ctlSummary.ShowNotice(waiting, Theme.Accent2);
                break;
            case QueryEventType.Summary:
                ctlComparison.ShowSummary(e.Summary!);
                ctlSummary.ShowSummary(e.Summary!);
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
        ctlSummary.QueryId = id;
        foreach (var card in _cards) card.QueryId = id;
    }

    private void PrepareResults(string question, IReadOnlyList<ProviderConfig> providers, string meta) =>
        PrepareResults(question, providers.Select(p => (p.Id, p.Name, p.Model, Theme.Hex(p.Color))).ToList(), meta);

    private void PrepareResults(string question, List<(string Id, string Name, string Model, Color Color)> items, string meta)
    {
        foreach (var card in _cards)
        {
            pnlContent.Controls.Remove(card);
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
            pnlContent.Controls.Add(card);
        }
        _done = _ok = 0;
        lblEchoQuestion.Text = question;
        lblEchoMeta.Text = $"{meta}  ·  {items.Count} yapay zekâya gönderildi";
        prgAnswers.Reset(items.Select(i => (i.Id, i.Color)));
        lblProgressText.Text = $"0 / {items.Count} yapay zekâ cevap verdi";
        lblProgressTime.Text = "";
        ctlComparison.ShowLoading("Cevaplar toplanıyor. Hepsi gelince karşılaştırma başlayacak.");
        ctlSummary.ShowNotice("Cevaplar toplanıyor. Hepsi gelince ortak cevap oluşturulacak.", Theme.Accent2);
        txtGeneral.Text = "";
        SetResultsVisible(true);
        RelayoutPage();
        // Yerlesim tamamlandiktan sonra sonuc bolumunun basina kaydir.
        BeginInvoke(() => AutoScrollPosition = new Point(0, Math.Max(0, pnlEcho.Top - Theme.S(16))));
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
        prgAnswers.Mark(r.ProviderId, r.IsSuccess);
        lblProgressText.Text = _done < _cards.Count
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
            ctlComparison.ShowSummary(s);
            ctlSummary.ShowSummary(s);
        }
        else
        {
            ctlComparison.ShowNotice("Bu sorgu için karşılaştırma kaydı bulunmuyor.", Theme.Muted);
            ctlSummary.ShowNotice("Bu sorgu için ortak cevap kaydı bulunmuyor.", Theme.Muted);
        }
        lblProgressTime.Text = "";
        RequestLayout();
    }

    private void SaveGeneral()
    {
        var comment = txtGeneral.Text.Trim();
        if (comment.Length == 0) { _main.ShowToast("Lütfen bir değerlendirme yazın", true); return; }
        if (_queryId == 0) { _main.ShowToast("Önce bir sorgu yapın", true); return; }
        var error = _main.SendFeedback(new FeedbackInput { QueryId = _queryId, Target = "general", Comment = comment });
        if (error is not null) { _main.ShowToast(error, true); return; }
        txtGeneral.Text = "";
        _main.ShowToast("Genel değerlendirmeniz kaydedildi", false);
    }

    private void OnTick()
    {
        if (_running)
        {
            var ms = _watch.ElapsedMilliseconds;
            lblProgressTime.Text = Theme.Seconds(ms);
            foreach (var card in _cards) card.Tick(ms);
        }
        prgAnswers.Tick();
        ctlComparison.Tick();
    }

    // ------------------------------------------------------------------ yerlesim

    private void SetResultsVisible(bool visible)
    {
        _resultsVisible = visible;
        foreach (var c in new Control[] { pnlEcho, lblProgressText, lblProgressTime, prgAnswers, secAnswers, secComparison, ctlComparison, secSummary, ctlSummary, pnlGeneral })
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
        var total = pnlContent.Width;
        if (total <= 0) return;
        var w = Math.Min(total - Theme.S(56), Theme.S(1180));
        var x = (total - w) / 2;
        var p = Theme.S(20);
        var gap = Theme.S(18);
        var y = Theme.S(28);

        lblEyebrow.SetBounds(x, y, w, Theme.S(22));
        y += Theme.S(30);
        ttlHero.SetBounds(x, y, w, ttlHero.MeasureHeight(w));
        y = ttlHero.Bottom + Theme.S(8);
        var leadW = Math.Min(w, Theme.S(760));
        var leadH = Theme.TextHeight(lblLead.Text, lblLead.Font, leadW);
        lblLead.SetBounds(x + (w - leadW) / 2, y, leadW, leadH + Theme.S(4));
        y = lblLead.Bottom + Theme.S(24);

        // soru kutusu
        var inner = w - 2 * p;
        txtQuestion.SetBounds(p, p, inner, Theme.S(92));
        var exSize = flpExamples.GetPreferredSize(new Size(inner, 0));
        flpExamples.SetBounds(p, txtQuestion.Bottom + Theme.S(12), inner, exSize.Height);
        var footY = flpExamples.Bottom + Theme.S(8);
        btnSend.Location = new Point(w - p - btnSend.Width, footY);
        lblCounter.SetBounds(p, footY + (btnSend.Height - Theme.S(20)) / 2, Theme.S(110), Theme.S(20));
        lblActiveCount.SetBounds(lblCounter.Right + Theme.S(8), lblCounter.Top, Theme.S(260), Theme.S(20));
        var privacyH = Theme.TextHeight(lblPrivacy.Text, lblPrivacy.Font, inner);
        lblPrivacy.SetBounds(p, btnSend.Bottom + Theme.S(12), inner, privacyH);
        pnlComposer.SetBounds(x, y, w, lblPrivacy.Bottom + p);
        y = pnlComposer.Bottom + gap;

        // sistemler
        btnHealth.Location = new Point(w - p - btnHealth.Width, p);
        lblProvidersTitle.SetBounds(p, p - Theme.S(2), inner - btnHealth.Width, Theme.S(26));
        lblProvidersSummary.SetBounds(p, p + Theme.S(26), inner - btnHealth.Width, Theme.S(20));
        var chipsSize = flpChips.GetPreferredSize(new Size(inner, 0));
        flpChips.SetBounds(p, p + Theme.S(58), inner, chipsSize.Height);
        var legendH = Theme.TextHeight(lblLegend.Text, lblLegend.Font, inner);
        lblLegend.SetBounds(p, flpChips.Bottom + Theme.S(4), inner, legendH);
        pnlProviders.SetBounds(x, y, w, lblLegend.Bottom + p);
        y = pnlProviders.Bottom + gap;

        if (pnlError.Visible)
        {
            var eh = Theme.TextHeight(lblError.Text, lblError.Font, inner);
            lblError.SetBounds(p, Theme.S(14), inner, eh);
            pnlError.SetBounds(x, y, w, eh + Theme.S(28));
            y = pnlError.Bottom + gap;
        }

        if (_resultsVisible)
        {
            var qh = Theme.TextHeight(lblEchoQuestion.Text, lblEchoQuestion.Font, inner);
            lblEchoTag.SetBounds(p, p, inner, Theme.S(18));
            lblEchoQuestion.SetBounds(p, p + Theme.S(22), inner, qh);
            lblEchoMeta.SetBounds(p, lblEchoQuestion.Bottom + Theme.S(6), inner, Theme.S(20));
            pnlEcho.SetBounds(x, y, w, lblEchoMeta.Bottom + p - Theme.S(4));
            y = pnlEcho.Bottom + gap;

            lblProgressText.SetBounds(x, y, w - Theme.S(100), Theme.S(22));
            lblProgressTime.SetBounds(x + w - Theme.S(100), y, Theme.S(100), Theme.S(22));
            prgAnswers.SetBounds(x, y + Theme.S(28), w, Theme.S(10));
            y = prgAnswers.Bottom + Theme.S(26);

            secAnswers.SetBounds(x, y, w, Theme.S(40));
            y = secAnswers.Bottom + Theme.S(12);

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

            secComparison.SetBounds(x, y, w, Theme.S(40));
            y = secComparison.Bottom + Theme.S(12);
            ctlComparison.Width = w;
            ctlComparison.Location = new Point(x, y);
            y = ctlComparison.Bottom + Theme.S(26);

            secSummary.SetBounds(x, y, w, Theme.S(40));
            y = secSummary.Bottom + Theme.S(12);
            ctlSummary.Width = w;
            ctlSummary.Location = new Point(x, y);
            y = ctlSummary.Bottom + Theme.S(26);

            lblGeneralTitle.SetBounds(p, p, inner, Theme.S(26));
            lblGeneralHint.SetBounds(p, p + Theme.S(28), inner, Theme.S(20));
            pnlGeneralHost.SetBounds(p, p + Theme.S(56), inner, Theme.S(80));
            txtGeneral.SetBounds(Theme.S(12), Theme.S(10), inner - Theme.S(24), Theme.S(60));
            btnGeneralSave.Location = new Point(w - p - btnGeneralSave.Width, pnlGeneralHost.Bottom + Theme.S(10));
            pnlGeneral.SetBounds(x, y, w, btnGeneralSave.Bottom + p);
            y = pnlGeneral.Bottom + gap;
        }

        pnlContent.Height = y + Theme.S(40);
    }

    // Sayfa, odaklanan kontrolu gostermek icin kendiliginden kaydirmasin
    // (cevaplar gelirken kullanicinin okudugu yer kaymasin).
    protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;
}
