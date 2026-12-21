using System.Drawing.Drawing2D;

namespace CokluAI.App.Ui;

/// <summary>Ust menu seridi: soldan saga mor-lacivert gecisli arka plan ve alt cizgi.</summary>
internal sealed class GradientHeader : Panel
{
    public GradientHeader()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 0 || Height <= 0) return;
        var g = e.Graphics;
        Theme.HighQuality(g);
        using (var bg = new LinearGradientBrush(ClientRectangle, Theme.Hex("#171328"), Theme.Bg, LinearGradientMode.Horizontal))
            g.FillRectangle(bg, ClientRectangle);
        using (var line = new Pen(Theme.Border)) g.DrawLine(line, 0, Height - 1, Width, Height - 1);
    }
}

/// <summary>Uygulama logosu: ust uste binen uc halka ve "ÇokluAI" yazisi ("AI" gecisli renkli).</summary>
internal sealed class AppLogo : PaintedControl
{
    /// <summary>Halkalarin kalin kenari kirpilmasin diye cizim soldan bu kadar (%100 olcekte piksel) iceriden baslar.</summary>
    public const int InsetPx = 4;

    public AppLogo()
    {
        BackColor = Color.Transparent; // ustundeki gecisli serit gorunsun
        Size = new Size(Theme.S(184), Theme.S(40));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);

        var x = Theme.S(InsetPx);
        var s = Theme.S(34);
        var top = (Height - s) / 2;
        using (var brush = new LinearGradientBrush(new Rectangle(x, top, s, s), Theme.Accent1, Theme.Accent2, LinearGradientMode.ForwardDiagonal))
        using (var pen = new Pen(brush, Theme.S(3)))
        {
            var r = s * 0.48f;
            g.DrawEllipse(pen, x, top, r, r);
            g.DrawEllipse(pen, x + s - r, top, r, r);
            g.DrawEllipse(pen, x + (s - r) / 2, top + s - r, r, r);
        }

        var font = Theme.Font(15, FontStyle.Bold);
        var textX = x + s + Theme.S(12);
        var textY = (Height - font.Height) / 2;
        var w1 = TextRenderer.MeasureText(g, "Çoklu", font, Size.Empty, TextFormatFlags.NoPadding).Width;
        TextRenderer.DrawText(g, "Çoklu", font, new Point(textX, textY), Theme.Text, TextFormatFlags.NoPadding);
        using var path = new GraphicsPath();
        path.AddString("AI", font.FontFamily, (int)font.Style, g.DpiY * font.SizeInPoints / 72f,
            new Point(textX + w1 + Theme.S(1), textY), StringFormat.GenericTypographic);
        // Gecis, ust seridin tam yuksekligine gore hesaplanir (logo seridin ortasinda durur).
        var stripH = Parent?.Height ?? Height;
        using var accent = Theme.AccentBrush(new RectangleF(textX + w1, -Top, Theme.S(40), stripH));
        g.FillPath(accent, path);
    }
}
