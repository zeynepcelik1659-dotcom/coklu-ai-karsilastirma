using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>Koyu temali tablo gorunumu.</summary>
internal static class GridStyle
{
    public static DataGridView Create()
    {
        var grid = new DataGridView
        {
            BackgroundColor = Theme.Surface,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Theme.Border,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = Theme.S(40),
        };
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface2, ForeColor = Theme.Muted, Font = Theme.Semi(9),
            SelectionBackColor = Theme.Surface2, SelectionForeColor = Theme.Muted,
            Padding = new Padding(Theme.S(8), 0, Theme.S(8), 0),
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface, ForeColor = Theme.Text, Font = Theme.Font(9.5f),
            SelectionBackColor = Theme.Blend(Theme.Surface, Theme.Accent1, 0.25f), SelectionForeColor = Theme.Text,
            Padding = new Padding(Theme.S(8), Theme.S(8), Theme.S(8), Theme.S(8)),
            WrapMode = DataGridViewTriState.True,
        };
        Theme.DarkScrollbars(grid);
        return grid;
    }
}

/// <summary>Gecmis sorgular: cift tiklaninca sorgu sayfasinda yeniden acilir.</summary>
internal sealed class HistoryPage : UserControl
{
    private readonly MainForm _main;
    private readonly Label _title = new() { Text = "Geçmiş sorgular", Font = Theme.Font(22, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false };
    private readonly Label _lead = new() { Text = "Önceki bir sorguya çift tıklayarak bütün sonuçlarını yeniden görüntüleyin.", Font = Theme.Font(10.5f), ForeColor = Theme.Muted, AutoSize = false };
    private readonly RoundedPanel _panel = new();
    private readonly DataGridView _grid = GridStyle.Create();
    private readonly PillButton _open = new("Seçili sorguyu aç", ButtonKind.Secondary);
    private readonly PillButton _refresh = new("Yenile", ButtonKind.Ghost);

    public HistoryPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        _grid.Columns.Add("date", "Tarih");
        _grid.Columns.Add("question", "Soru");
        _grid.Columns.Add("answers", "Cevap");
        _grid.Columns.Add("summary", "Ortak cevap");
        _grid.Columns["date"]!.FillWeight = 22;
        _grid.Columns["question"]!.FillWeight = 58;
        _grid.Columns["answers"]!.FillWeight = 12;
        _grid.Columns["summary"]!.FillWeight = 18;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OpenSelected(); };
        _open.Click += (_, _) => OpenSelected();
        _refresh.Click += (_, _) => Reload();
        _panel.Controls.Add(_grid);
        Controls.AddRange(new Control[] { _title, _lead, _panel, _open, _refresh });
        foreach (var b in new[] { _open, _refresh }) b.BackColor = Theme.Bg;
    }

    public void Reload()
    {
        _grid.Rows.Clear();
        foreach (var h in _main.Db.ListHistory())
        {
            var summary = h.SummaryStatus switch { "success" => "✓ Var", "error" => "Hata", null => "—", _ => "Yok" };
            var row = _grid.Rows.Add(h.CreatedAt, h.Question, $"{h.Success} / {h.Total}", summary);
            _grid.Rows[row].Tag = h.Id;
            _grid.Rows[row].Cells["summary"].Style.ForeColor = h.SummaryStatus == "success" ? Theme.Ok : Theme.Warn;
        }
    }

    private void OpenSelected()
    {
        if (_grid.CurrentRow?.Tag is long id) _main.OpenQuery(id);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        var w = Math.Min(Width - Theme.S(56), Theme.S(1180));
        var x = (Width - w) / 2;
        _title.SetBounds(x, Theme.S(28), w, Theme.S(44));
        _lead.SetBounds(x, Theme.S(74), w, Theme.S(24));
        _refresh.Location = new Point(x + w - _refresh.Width, Theme.S(110));
        _open.Location = new Point(_refresh.Left - _open.Width - Theme.S(10), Theme.S(110));
        var top = Theme.S(110) + _open.Height + Theme.S(14);
        _panel.SetBounds(x, top, w, Math.Max(Theme.S(200), Height - top - Theme.S(28)));
        _grid.SetBounds(Theme.S(14), Theme.S(14), _panel.Width - Theme.S(28), _panel.Height - Theme.S(28));
    }
}

/// <summary>Geri bildirimler ve sistemlerin degerlendirme sonuclari.</summary>
internal sealed class FeedbackPage : UserControl
{
    private readonly MainForm _main;
    private readonly Label _title = new() { Text = "Geri bildirimler ve değerlendirme", Font = Theme.Font(22, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = false };
    private readonly Label _lead = new() { Text = "Yapay zekâ sistemlerinin başarı oranları ve kullanıcı değerlendirmeleri.", Font = Theme.Font(10.5f), ForeColor = Theme.Muted, AutoSize = false };
    private readonly KpiTile[] _kpis =
    {
        new("—", "Toplam sorgu", Theme.Accent2), new("—", "Genel cevap başarı oranı", Theme.Ok),
        new("—", "Ortak cevap puanı", Theme.Warn), new("—", "Toplam geri bildirim", Theme.Accent1),
    };
    private readonly RoundedPanel _statsPanel = new();
    private readonly Label _statsTitle = new() { Text = "Sistemlerin değerlendirme sonuçları", Font = Theme.Semi(12), ForeColor = Theme.Text, BackColor = Theme.Surface, AutoSize = false };
    private readonly DataGridView _stats = GridStyle.Create();
    private readonly RoundedPanel _listPanel = new();
    private readonly Label _listTitle = new() { Text = "Son geri bildirimler", Font = Theme.Semi(12), ForeColor = Theme.Text, BackColor = Theme.Surface, AutoSize = false };
    private readonly DataGridView _list = GridStyle.Create();
    private List<ProviderStat> _rows = new();

    public FeedbackPage(MainForm main)
    {
        _main = main;
        BackColor = Theme.Bg;
        AutoScroll = true;
        foreach (var (name, header, weight) in new[] { ("name", "Sistem", 22), ("rate", "Başarı oranı", 30), ("avg", "Ort. süre", 12), ("likes", "Beğeni", 9), ("dislikes", "Beğenmeme", 11), ("wrong", "Hatalı", 8), ("missing", "Eksik", 8) })
        {
            _stats.Columns.Add(name, header);
            _stats.Columns[name]!.FillWeight = weight;
        }
        _stats.CellPainting += PaintRateBar;
        foreach (var (name, header, weight) in new[] { ("date", "Tarih", 16), ("target", "Hedef", 16), ("eval", "Değerlendirme", 16), ("comment", "Yorum", 28), ("question", "Soru", 24) })
        {
            _list.Columns.Add(name, header);
            _list.Columns[name]!.FillWeight = weight;
        }
        _statsPanel.Controls.AddRange(new Control[] { _statsTitle, _stats });
        _listPanel.Controls.AddRange(new Control[] { _listTitle, _list });
        Controls.AddRange(new Control[] { _title, _lead, _statsPanel, _listPanel });
        Controls.AddRange(_kpis);
    }

    public void Reload()
    {
        var stats = _main.Db.GetStats();
        _rows = stats.Providers;
        var total = stats.Providers.Sum(p => p.Total);
        var success = stats.Providers.Sum(p => p.Success);
        _kpis[0].Value = stats.QueryCount.ToString();
        _kpis[1].Value = total > 0 ? $"%{Math.Round(100.0 * success / total)}" : "—";
        _kpis[2].Value = stats.SummaryAvgRating is double avg ? $"{avg:0.0} ★" : "—";
        _kpis[2].Label = $"Ortak cevap puanı ({stats.SummaryRatingCount} oy)";
        _kpis[3].Value = stats.FeedbackCount.ToString();
        foreach (var k in _kpis) k.Invalidate();

        _stats.Rows.Clear();
        foreach (var p in stats.Providers)
        {
            var rate = p.Total > 0 ? (int)Math.Round(100.0 * p.Success / p.Total) : 0;
            var i = _stats.Rows.Add(p.ProviderName, $"%{rate}  ({p.Success}/{p.Total})", Theme.Seconds(p.AvgMs) is { Length: > 0 } s ? s : "—",
                p.Likes, p.Dislikes, p.Wrong, p.Missing);
            _stats.Rows[i].Tag = p;
            _stats.Rows[i].Cells["name"].Style.ForeColor = _main.ColorOf(p.ProviderId);
        }

        _list.Rows.Clear();
        foreach (var f in _main.Db.ListFeedback())
        {
            var target = f.Target switch { "response" => "Cevap: " + (f.ProviderName ?? "?"), "summary" => "Ortak cevap", _ => "Genel değerlendirme" };
            var parts = new List<string>();
            if (f.Vote == 1) parts.Add("Beğendi");
            if (f.Vote == -1) parts.Add("Beğenmedi");
            if (f.Rating is int r) parts.Add(new string('★', r));
            if (f.IsWrong) parts.Add("Hatalı");
            if (f.IsMissing) parts.Add("Eksik");
            _list.Rows.Add(f.CreatedAt, target, string.Join(", ", parts), f.Comment ?? "", f.Question);
        }
        Relayout();
    }

    private void PaintRateBar(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != _stats.Columns["rate"]!.Index || _stats.Rows[e.RowIndex].Tag is not ProviderStat p) return;
        e.PaintBackground(e.CellBounds, true);
        var g = e.Graphics!;
        Theme.HighQuality(g);
        var rate = p.Total > 0 ? (float)p.Success / p.Total : 0;
        var bar = new RectangleF(e.CellBounds.X + Theme.S(10), e.CellBounds.Y + e.CellBounds.Height / 2f - Theme.S(4), e.CellBounds.Width * 0.45f, Theme.S(8));
        using (var track = Theme.Rounded(bar, bar.Height / 2))
        using (var tb = new SolidBrush(Theme.Surface3))
            g.FillPath(tb, track);
        if (rate > 0)
        {
            var fill = new RectangleF(bar.X, bar.Y, Math.Max(bar.Height, bar.Width * rate), bar.Height);
            using var path = Theme.Rounded(fill, fill.Height / 2);
            using var fb = new SolidBrush(_main.ColorOf(p.ProviderId));
            g.FillPath(fb, path);
        }
        TextRenderer.DrawText(g, e.Value?.ToString(), Theme.Font(9), new Rectangle((int)bar.Right + Theme.S(10), e.CellBounds.Y, e.CellBounds.Width, e.CellBounds.Height),
            Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        e.Handled = true;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Relayout();
    }

    private void Relayout()
    {
        if (Width <= 0) return;
        var w = Math.Min(Width - Theme.S(56), Theme.S(1180));
        var x = (Width - w) / 2;
        var gap = Theme.S(16);
        _title.SetBounds(x, Theme.S(28), w, Theme.S(44));
        _lead.SetBounds(x, Theme.S(74), w, Theme.S(24));
        var y = Theme.S(114);
        var tileW = (w - gap * 3) / 4;
        for (var i = 0; i < _kpis.Length; i++) _kpis[i].SetBounds(x + i * (tileW + gap), y, tileW, Theme.S(92));
        y += Theme.S(92) + gap;

        var rowsH = Theme.S(40) + Math.Max(1, _stats.Rows.Count) * Theme.S(44) + Theme.S(4);
        _statsTitle.SetBounds(Theme.S(18), Theme.S(16), w - Theme.S(36), Theme.S(26));
        _stats.SetBounds(Theme.S(18), Theme.S(50), w - Theme.S(36), rowsH);
        _statsPanel.SetBounds(x, y, w, rowsH + Theme.S(68));
        y = _statsPanel.Bottom + gap;

        var listH = Math.Max(Theme.S(220), Height - y - Theme.S(100));
        _listTitle.SetBounds(Theme.S(18), Theme.S(16), w - Theme.S(36), Theme.S(26));
        _list.SetBounds(Theme.S(18), Theme.S(50), w - Theme.S(36), listH);
        _listPanel.SetBounds(x, y, w, listH + Theme.S(68));
    }
}
