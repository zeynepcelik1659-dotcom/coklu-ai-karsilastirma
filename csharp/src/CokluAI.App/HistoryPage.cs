using CokluAI.App.Ui;

namespace CokluAI.App;

/// <summary>
/// Gecmis sorgular: cift tiklaninca sorgu sayfasinda yeniden acilir.
/// Kontroller HistoryPage.Designer.cs dosyasindadir (Visual Studio tasarimcisi ile acilabilir).
/// </summary>
internal sealed partial class HistoryPage : UserControl
{
    private MainForm _main = null!;

    public HistoryPage()
    {
        InitializeComponent();
    }

    /// <summary>Ana pencere servisleri hazirlayinca cagirir (tasarim gorunumunde cagrilmaz).</summary>
    public void Initialize(MainForm main)
    {
        _main = main;
        GridStyle.ApplyScale(dgvHistory);
    }

    public void Reload()
    {
        dgvHistory.Rows.Clear();
        foreach (var h in _main.Db.ListHistory())
        {
            var summary = h.SummaryStatus switch { "success" => "✓ Var", "error" => "Hata", null => "—", _ => "Yok" };
            var row = dgvHistory.Rows.Add(h.CreatedAt, h.Question, $"{h.Success} / {h.Total}", summary);
            dgvHistory.Rows[row].Tag = h.Id;
            dgvHistory.Rows[row].Cells[colSummary.Index].Style.ForeColor = h.SummaryStatus == "success" ? Theme.Ok : Theme.Warn;
        }
    }

    private void OpenSelected()
    {
        if (dgvHistory.CurrentRow?.Tag is long id) _main.OpenQuery(id);
    }

    private void dgvHistory_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) OpenSelected();
    }

    private void btnOpen_Click(object? sender, EventArgs e) => OpenSelected();

    private void btnRefresh_Click(object? sender, EventArgs e) => Reload();

    /// <summary>Icerik ortada, en fazla 1180 piksel genisliginde; tablo kalan yuksekligi doldurur.</summary>
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (lblTitle is null) return; // InitializeComponent henuz calismadi
        var w = Math.Min(Width - Theme.S(56), Theme.S(1180));
        var x = (Width - w) / 2;
        lblTitle.SetBounds(x, Theme.S(28), w, Theme.S(44));
        lblLead.SetBounds(x, Theme.S(74), w, Theme.S(24));
        btnRefresh.Location = new Point(x + w - btnRefresh.Width, Theme.S(110));
        btnOpen.Location = new Point(btnRefresh.Left - btnOpen.Width - Theme.S(10), Theme.S(110));
        var top = Theme.S(110) + btnOpen.Height + Theme.S(14);
        pnlGrid.SetBounds(x, top, w, Math.Max(Theme.S(200), Height - top - Theme.S(28)));
        dgvHistory.SetBounds(Theme.S(14), Theme.S(14), pnlGrid.Width - Theme.S(28), pnlGrid.Height - Theme.S(28));
    }
}
