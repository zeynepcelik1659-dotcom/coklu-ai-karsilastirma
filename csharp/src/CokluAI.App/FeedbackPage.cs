using CokluAI.App.Ui;
using CokluAI.Core;

namespace CokluAI.App;

/// <summary>
/// Geri bildirimler ve sistemlerin degerlendirme sonuclari.
/// Kontroller FeedbackPage.Designer.cs dosyasindadir (Visual Studio tasarimcisi ile acilabilir).
/// </summary>
internal sealed partial class FeedbackPage : UserControl
{
    private MainForm _main = null!;

    public FeedbackPage()
    {
        InitializeComponent();
    }

    /// <summary>Ana pencere servisleri hazirlayinca cagirir (tasarim gorunumunde cagrilmaz).</summary>
    public void Initialize(MainForm main)
    {
        _main = main;
        GridStyle.ApplyScale(dgvStats);
        GridStyle.ApplyScale(dgvList);
    }

    public void Reload()
    {
        var stats = _main.Db.GetStats();
        var total = stats.Providers.Sum(p => p.Total);
        var success = stats.Providers.Sum(p => p.Success);
        kpiQueries.Value = stats.QueryCount.ToString();
        kpiSuccess.Value = total > 0 ? $"%{Math.Round(100.0 * success / total)}" : "—";
        kpiRating.Value = stats.SummaryAvgRating is double avg ? $"{avg:0.0} ★" : "—";
        kpiRating.Label = $"Ortak cevap puanı ({stats.SummaryRatingCount} oy)";
        kpiFeedback.Value = stats.FeedbackCount.ToString();
        foreach (var k in new[] { kpiQueries, kpiSuccess, kpiRating, kpiFeedback }) k.Invalidate();

        dgvStats.Rows.Clear();
        foreach (var p in stats.Providers)
        {
            var rate = p.Total > 0 ? (int)Math.Round(100.0 * p.Success / p.Total) : 0;
            var i = dgvStats.Rows.Add(p.ProviderName, $"%{rate}  ({p.Success}/{p.Total})", Theme.Seconds(p.AvgMs) is { Length: > 0 } s ? s : "—",
                p.Likes, p.Dislikes, p.Wrong, p.Missing);
            dgvStats.Rows[i].Tag = p;
            dgvStats.Rows[i].Cells[colName.Index].Style.ForeColor = _main.ColorOf(p.ProviderId);
        }

        dgvList.Rows.Clear();
        foreach (var f in _main.Db.ListFeedback())
        {
            var target = f.Target switch { "response" => "Cevap: " + (f.ProviderName ?? "?"), "summary" => "Ortak cevap", _ => "Genel değerlendirme" };
            var parts = new List<string>();
            if (f.Vote == 1) parts.Add("Beğendi");
            if (f.Vote == -1) parts.Add("Beğenmedi");
            if (f.Rating is int r) parts.Add(new string('★', r));
            if (f.IsWrong) parts.Add("Hatalı");
            if (f.IsMissing) parts.Add("Eksik");
            dgvList.Rows.Add(f.CreatedAt, target, string.Join(", ", parts), f.Comment ?? "", f.Question);
        }
        Relayout();
    }

    /// <summary>"Basari orani" sutununda sistemin renginde bir cubuk ve yaninda oran yazisi cizer.</summary>
    private void dgvStats_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != colRate.Index || dgvStats.Rows[e.RowIndex].Tag is not ProviderStat p) return;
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

    /// <summary>Basliklar, dort ozet kutusu, sistem tablosu ve geri bildirim listesi alt alta dizilir.</summary>
    private void Relayout()
    {
        if (Width <= 0 || lblTitle is null) return; // lblTitle null ise InitializeComponent henuz calismadi
        var w = Math.Min(Width - Theme.S(56), Theme.S(1180));
        var x = (Width - w) / 2;
        var gap = Theme.S(16);
        lblTitle.SetBounds(x, Theme.S(28), w, Theme.S(44));
        lblLead.SetBounds(x, Theme.S(74), w, Theme.S(24));
        var y = Theme.S(114);
        var tiles = new[] { kpiQueries, kpiSuccess, kpiRating, kpiFeedback };
        var tileW = (w - gap * 3) / 4;
        for (var i = 0; i < tiles.Length; i++) tiles[i].SetBounds(x + i * (tileW + gap), y, tileW, Theme.S(92));
        y += Theme.S(92) + gap;

        var rowsH = Theme.S(40) + Math.Max(1, dgvStats.Rows.Count) * Theme.S(44) + Theme.S(4);
        lblStatsTitle.SetBounds(Theme.S(18), Theme.S(16), w - Theme.S(36), Theme.S(26));
        dgvStats.SetBounds(Theme.S(18), Theme.S(50), w - Theme.S(36), rowsH);
        pnlStats.SetBounds(x, y, w, rowsH + Theme.S(68));
        y = pnlStats.Bottom + gap;

        var listH = Math.Max(Theme.S(220), Height - y - Theme.S(100));
        lblListTitle.SetBounds(Theme.S(18), Theme.S(16), w - Theme.S(36), Theme.S(26));
        dgvList.SetBounds(Theme.S(18), Theme.S(50), w - Theme.S(36), listH);
        pnlList.SetBounds(x, y, w, listH + Theme.S(68));
    }
}
