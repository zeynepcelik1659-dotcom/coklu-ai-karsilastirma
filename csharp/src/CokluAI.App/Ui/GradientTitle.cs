namespace CokluAI.App.Ui;

/// <summary>Ortalanmis, buyuk ve "birçok yapay zekâ" kismi gecisli renkli baslik.</summary>
internal sealed class GradientTitle : PaintedControl
{
    private const string Highlight = "birçok yapay zekâ";

    public GradientTitle()
    {
        Font = Theme.Font(26, FontStyle.Bold);
    }

    public int MeasureHeight(int width) => Theme.TextHeight(Text, Font, width) + Theme.S(6);

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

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
