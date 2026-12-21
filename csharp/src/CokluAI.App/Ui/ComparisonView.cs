using CokluAI.Core;

namespace CokluAI.App.Ui;

/// <summary>"Hangi sistem hangi noktada hemfikir?" tablosu: satirlar ortak noktalar, sutunlar sistemler.</summary>
internal sealed class AgreementMatrix : PaintedControl
{
    private List<CommonPoint> _points = new();
    private List<(string Name, Color Color)> _columns = new();

    public AgreementMatrix()
    {
        BackColor = Theme.Surface;
        Font = Theme.Font(9.5f);
    }

    public void SetData(List<CommonPoint> points, List<(string Name, Color Color)> columns)
    {
        _points = points;
        _columns = columns;
        Height = MeasureHeight(Width);
        Invalidate();
    }

    private int ColWidth => Theme.S(52);
    private int HeaderHeight => Theme.S(44);
    private int TextWidth(int width) => Math.Max(Theme.S(120), width - ColWidth * _columns.Count - Theme.S(12));
    private int RowHeight(CommonPoint p, int width) => Math.Max(Theme.S(42), Theme.TextHeight(p.Madde, Font, TextWidth(width)) + Theme.S(18));

    public int MeasureHeight(int width) => HeaderHeight + _points.Sum(p => RowHeight(p, width)) + 1;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var textW = TextWidth(Width);
        var x0 = Width - ColWidth * _columns.Count;

        TextRenderer.DrawText(g, "Ortak nokta", Theme.Semi(9), new Rectangle(0, 0, textW, HeaderHeight), Theme.Muted,
            TextFormatFlags.VerticalCenter);
        for (var c = 0; c < _columns.Count; c++)
        {
            var size = Theme.S(28);
            var r = new Rectangle(x0 + c * ColWidth + (ColWidth - size) / 2, (HeaderHeight - size) / 2, size, size);
            Avatar.Draw(g, r, Theme.Initial(_columns[c].Name), _columns[c].Color);
        }

        using var line = new Pen(Theme.Border);
        var y = HeaderHeight;
        g.DrawLine(line, 0, y, Width, y);
        foreach (var point in _points)
        {
            var h = RowHeight(point, Width);
            Theme.DrawText(g, point.Madde, Font, new Rectangle(0, y + Theme.S(9), textW, h - Theme.S(9)), Theme.Text);
            for (var c = 0; c < _columns.Count; c++)
            {
                var cx = x0 + c * ColWidth + ColWidth / 2;
                var cy = y + h / 2;
                if (point.Destekleyenler.Contains(_columns[c].Name))
                {
                    var d = Theme.S(24);
                    var circle = new Rectangle(cx - d / 2, cy - d / 2, d, d);
                    using (var glow = new SolidBrush(Color.FromArgb(45, _columns[c].Color))) g.FillEllipse(glow, Rectangle.Inflate(circle, Theme.S(4), Theme.S(4)));
                    using (var b = new SolidBrush(_columns[c].Color)) g.FillEllipse(b, circle);
                    TextRenderer.DrawText(g, "✓", Theme.Bold(9), circle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    var d = Theme.S(8);
                    using var pen = new Pen(Theme.Surface3, Theme.S(2));
                    g.DrawEllipse(pen, cx - d / 2, cy - d / 2, d, d);
                }
            }
            y += h;
            g.DrawLine(line, 0, y, Width, y);
        }
    }
}

/// <summary>Karsilastirma bolumu: tutarlilik halkasi, sayilar, hemfikirlik tablosu ve listeler.</summary>
internal sealed class ComparisonView : Panel
{
    private readonly List<Control> _blocks = new();
    private Gauge? _gauge;

    /// <summary>Tasarimci (Visual Studio) bu constructor'i kullanir; renkler calisirken ColorOf ile verilir.</summary>
    /// <summary>true ise kontrol Visual Studio tasarimcisinda olusturuldu.</summary>
    private readonly bool _designTime = System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime;

    public ComparisonView() : this(_ => Theme.Hex("#7c8aa5")) { }

    public ComparisonView(Func<string, Color> colorOf)
    {
        ColorOf = colorOf;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
    }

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
        if (_designTime) Theme.PaintDesignPlaceholder(e.Graphics, ClientRectangle, "Karşılaştırma bölümü — sorgu bitince burada oluşur");
    }

    public void ShowLoading(string text) => ShowNotice(text, Theme.Accent2);

    public void ShowNotice(string text, Color color)
    {
        Reset();
        var panel = new RoundedPanel { BackColor = Theme.Bg };
        panel.Controls.Add(new Label
        {
            Text = text, ForeColor = color, BackColor = Theme.Surface, Font = Theme.Font(10),
            AutoSize = false, UseMnemonic = false, Name = "text",
        });
        Add(panel);
        Relayout();
    }

    public void ShowSummary(SummaryResult summary)
    {
        if (summary.Status != "success" || summary.Comparison is null)
        {
            ShowNotice(summary.Error ?? "Karşılaştırma yapılamadı.", summary.Status == "skipped" ? Theme.Warn : Theme.Err);
            return;
        }
        Reset();
        var c = summary.Comparison;

        // 1) tutarlilik halkasi
        var gaugePanel = new RoundedPanel { BackColor = Theme.Bg, Name = "gauge" };
        _gauge = new Gauge { BackColor = Theme.Surface, Score = c.Tutarlilik.Puan };
        gaugePanel.Controls.Add(_gauge);
        gaugePanel.Controls.Add(new Label { Text = "Tutarlılık puanı", Font = Theme.Semi(10.5f), ForeColor = Theme.Text, BackColor = Theme.Surface, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Name = "title" });
        gaugePanel.Controls.Add(new Label { Text = c.Tutarlilik.Aciklama, Font = Theme.Font(9), ForeColor = Theme.Muted, BackColor = Theme.Surface, AutoSize = false, TextAlign = ContentAlignment.TopCenter, UseMnemonic = false, Name = "desc" });
        Add(gaugePanel);

        // 2) sayilar
        Add(new KpiTile(c.OrtakNoktalar.Count.ToString(), "Ortak nokta", Theme.Ok));
        Add(new KpiTile(c.FarkliGorusler.Count.ToString(), "Farklı görüş", Theme.Accent2));
        Add(new KpiTile(c.Celiskiler.Count.ToString(), "Çelişki", Theme.Err));
        Add(new KpiTile(c.EksikBilgiler.Count.ToString(), "Eksik bilgi", Theme.Warn));

        // 3) hemfikirlik tablosu
        if (c.OrtakNoktalar.Count > 0 && summary.UsedProviders.Count > 0)
        {
            var matrixPanel = new RoundedPanel { BackColor = Theme.Bg, Name = "matrix" };
            matrixPanel.Controls.Add(new Label { Text = "Hangi sistem hangi noktada hemfikir?", Font = Theme.Semi(11), ForeColor = Theme.Text, BackColor = Theme.Surface, AutoSize = false, Name = "title" });
            var matrix = new AgreementMatrix();
            matrix.SetData(c.OrtakNoktalar, summary.UsedProviders.Select(n => (n, ColorOf(n))).ToList());
            matrixPanel.Controls.Add(matrix);
            Add(matrixPanel);
        }

        // 4) farkli gorusler, celiskiler, eksik bilgiler
        Add(ListPanel("Farklı görüşler", "Belirgin bir görüş farkı bulunmadı.", c.FarkliGorusler.Count == 0, box =>
        {
            foreach (var v in c.FarkliGorusler)
            {
                Write(box, v.Konu + "\n", Theme.Semi(10), Theme.Text);
                foreach (var g in v.Gorusler)
                {
                    Write(box, "  ● ", Theme.Bold(9.5f), ColorOf(g.Sistem));
                    if (g.Sistem.Length > 0) Write(box, g.Sistem + ": ", Theme.Semi(9.5f), ColorOf(g.Sistem));
                    Write(box, g.Gorus + "\n", Theme.Font(9.5f), Theme.Muted);
                }
                Write(box, "\n", Theme.Font(5), Theme.Text);
            }
        }));
        Add(ListPanel("Çelişkiler", "Cevaplar arasında çelişki bulunmadı.", c.Celiskiler.Count == 0, box =>
        {
            foreach (var x in c.Celiskiler)
            {
                Write(box, "▌ ", Theme.Bold(10), Theme.Err);
                Write(box, (x.Konu.Length > 0 ? x.Konu : "Çelişki") + "\n", Theme.Semi(10), Theme.Text);
                Write(box, x.Aciklama + "\n", Theme.Font(9.5f), Theme.Muted);
                if (x.Sistemler.Count > 0) Write(box, string.Join(", ", x.Sistemler) + "\n", Theme.Font(8.5f), Theme.Accent2);
                Write(box, "\n", Theme.Font(5), Theme.Text);
            }
        }));
        Add(ListPanel("Eksik bilgiler", "Belirgin bir eksik bulunmadı.", c.EksikBilgiler.Count == 0, box =>
        {
            foreach (var x in c.EksikBilgiler)
            {
                Write(box, "  ● ", Theme.Bold(9.5f), ColorOf(x.Sistem));
                if (x.Sistem.Length > 0) Write(box, x.Sistem + ": ", Theme.Semi(9.5f), ColorOf(x.Sistem));
                Write(box, x.Eksik + "\n", Theme.Font(9.5f), Theme.Muted);
            }
        }));
        Relayout();
    }

    /// <summary>Halka animasyonu icin sayfanin zamanlayicisindan cagrilir.</summary>
    public void Tick() => _gauge?.Animate();

    private RoundedPanel ListPanel(string title, string empty, bool isEmpty, Action<RichTextBox> fill)
    {
        var panel = new RoundedPanel { BackColor = Theme.Bg, Name = "list" };
        panel.Controls.Add(new Label { Text = title, Font = Theme.Semi(11), ForeColor = Theme.Text, BackColor = Theme.Surface, AutoSize = false, Name = "title" });
        var box = new MarkdownView(9.5f) { Name = "box" };
        if (isEmpty) Write(box, empty, Theme.Font(9.5f), Theme.Muted);
        else fill(box);
        panel.Controls.Add(box);
        return panel;
    }

    private static void Write(RichTextBox box, string text, Font font, Color color)
    {
        box.SelectionStart = box.TextLength;
        box.SelectionLength = 0;
        box.SelectionFont = font;
        box.SelectionColor = color;
        box.SelectedText = text;
    }

    private void Reset()
    {
        _gauge = null;
        foreach (var c in _blocks) c.Dispose();
        _blocks.Clear();
        Controls.Clear();
    }

    private void Add(Control c)
    {
        _blocks.Add(c);
        Controls.Add(c);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Relayout();
    }

    public void Relayout()
    {
        if (Width <= 0 || _blocks.Count == 0) return;
        var gap = Theme.S(16);
        var p = Theme.S(18);
        var y = 0;

        var notice = _blocks.FirstOrDefault(b => b.Controls["text"] is not null && b.Name != "gauge");
        if (_blocks.Count == 1 && notice is not null)
        {
            var label = notice.Controls["text"]!;
            var h = Theme.TextHeight(label.Text, label.Font, Width - 2 * p);
            label.SetBounds(p, p, Width - 2 * p, h);
            notice.SetBounds(0, 0, Width, h + 2 * p);
            SetHeight(notice.Height);
            return;
        }

        // ust satir: halka + 2x2 sayi kutucugu
        var gaugePanel = _blocks.First(b => b.Name == "gauge");
        var tiles = _blocks.OfType<KpiTile>().ToList();
        var gaugeW = Math.Min(Theme.S(320), Width / 2 - gap / 2);
        var tileW = (Width - gaugeW - gap * 2) / 2;
        var gs = Theme.S(124);
        var desc = gaugePanel.Controls["desc"]!;
        var descH = Theme.TextHeight(desc.Text, desc.Font, gaugeW - 2 * p) + Theme.S(4);
        var needed = Theme.S(14) + gs + Theme.S(34) + descH + Theme.S(14);
        var tileH = Math.Max(Theme.S(96), (needed - gap + 1) / 2);
        var rowH = tileH * 2 + gap;
        gaugePanel.SetBounds(0, y, gaugeW, rowH);
        var gauge = gaugePanel.Controls.OfType<Gauge>().First();
        gauge.SetBounds((gaugeW - gs) / 2, Theme.S(14), gs, gs);
        gaugePanel.Controls["title"]!.SetBounds(p, gauge.Bottom + Theme.S(6), gaugeW - 2 * p, Theme.S(24));
        desc.SetBounds(p, gauge.Bottom + Theme.S(32), gaugeW - 2 * p, descH);
        for (var i = 0; i < tiles.Count; i++)
            tiles[i].SetBounds(gaugeW + gap + (i % 2) * (tileW + gap), y + (i / 2) * (tileH + gap), tileW, tileH);
        y += rowH + gap;

        // hemfikirlik tablosu
        if (_blocks.FirstOrDefault(b => b.Name == "matrix") is { } matrixPanel)
        {
            var matrix = matrixPanel.Controls.OfType<AgreementMatrix>().First();
            matrixPanel.Controls["title"]!.SetBounds(p, p, Width - 2 * p, Theme.S(26));
            matrix.Width = Width - 2 * p;
            var mh = matrix.MeasureHeight(matrix.Width);
            matrix.SetBounds(p, p + Theme.S(34), Width - 2 * p, mh);
            matrixPanel.SetBounds(0, y, Width, mh + p * 2 + Theme.S(34));
            y = matrixPanel.Bottom + gap;
        }

        // listeler: genis ekranda yan yana, dar ekranda alt alta
        var lists = _blocks.Where(b => b.Name == "list").ToList();
        var sideBySide = Width >= Theme.S(860);
        var listW = sideBySide ? (Width - gap * (lists.Count - 1)) / lists.Count : Width;
        var heights = new List<int>();
        foreach (var panel in lists)
        {
            var box = (MarkdownView)panel.Controls["box"]!;
            panel.Controls["title"]!.SetBounds(p, p, listW - 2 * p, Theme.S(26));
            box.Width = listW - 2 * p;
            heights.Add(box.ContentHeight() + p * 2 + Theme.S(34));
        }
        var rowHeight = sideBySide && heights.Count > 0 ? heights.Max() : 0;
        for (var i = 0; i < lists.Count; i++)
        {
            var box = (MarkdownView)lists[i].Controls["box"]!;
            var h = sideBySide ? rowHeight : heights[i];
            var x = sideBySide ? i * (listW + gap) : 0;
            lists[i].SetBounds(x, y, listW, h);
            box.SetBounds(p, p + Theme.S(34), listW - 2 * p, h - p * 2 - Theme.S(34));
            if (!sideBySide) y += h + gap;
        }
        if (sideBySide) y += rowHeight;
        SetHeight(y);
    }

    private void SetHeight(int h)
    {
        if (Height == h) return;
        Height = h;
        HeightChanged?.Invoke(this, EventArgs.Empty);
    }
}
