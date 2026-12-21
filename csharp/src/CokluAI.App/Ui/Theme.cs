using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CokluAI.App.Ui;

/// <summary>Uygulamanin renkleri, yazi tipleri ve cizim yardimcilari (koyu tema).</summary>
internal static class Theme
{
    /// <summary>Ekran olcegi (100% = 1, 150% = 1.5). Piksel degerleri S() ile olceklenir.</summary>
    public static float Scale { get; set; } = 1f;

    public static int S(int px) => (int)Math.Round(px * Scale);

    public static readonly Color Bg = Hex("#0E1016");
    public static readonly Color Surface = Hex("#161A23");
    public static readonly Color Surface2 = Hex("#1E2330");
    public static readonly Color Surface3 = Hex("#2A3142");
    public static readonly Color Border = Hex("#2B3142");
    public static readonly Color Text = Hex("#E8EAF2");
    public static readonly Color Muted = Hex("#98A1B6");
    public static readonly Color Accent1 = Hex("#8B5CF6");
    public static readonly Color Accent2 = Hex("#22D3EE");
    public static readonly Color Ok = Hex("#34D399");
    public static readonly Color Warn = Hex("#FBBF24");
    public static readonly Color Err = Hex("#F87171");

    private static readonly Dictionary<(string, float, FontStyle), Font> FontCache = new();

    public static Color Hex(string hex)
    {
        try { return ColorTranslator.FromHtml(hex); }
        catch (Exception) { return Color.SlateGray; }
    }

    public static Font Font(float size, FontStyle style = FontStyle.Regular, string family = "Segoe UI")
    {
        var key = (family, size, style);
        if (!FontCache.TryGetValue(key, out var font))
        {
            font = new Font(family, size, style, GraphicsUnit.Point);
            FontCache[key] = font;
        }
        return font;
    }

    public static Font Semi(float size) => Font(size, FontStyle.Regular, "Segoe UI Semibold");
    public static Font Bold(float size) => Font(size, FontStyle.Bold);
    public static Font Mono(float size) => Font(size, FontStyle.Regular, "Consolas");

    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static void HighQuality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 1)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static LinearGradientBrush AccentBrush(RectangleF r) =>
        new(r.Width < 1 ? new RectangleF(r.X, r.Y, 1, 1) : r, Accent1, Accent2, LinearGradientMode.ForwardDiagonal);

    /// <summary>Sistem adindan kisa harf: "Google Gemini" -> G, "Yerel Model (Ollama)" -> O.</summary>
    public static string Initial(string name)
    {
        var open = name.IndexOf('(');
        var close = name.IndexOf(')');
        var word = open >= 0 && close > open
            ? name[(open + 1)..close]
            : name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "?";
        return word.Length > 0 ? char.ToUpper(word[0]).ToString() : "?";
    }

    public static string Seconds(long? ms) =>
        ms is null ? "" : (ms.Value / 1000.0).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " sn";

    /// <summary>Metni verilen genislige sigacak sekilde satir kirarak cizmek icin gereken yukseklik.</summary>
    public static int TextHeight(string text, Font font, int width) =>
        TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;

    public static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color,
        TextFormatFlags extra = TextFormatFlags.Default) =>
        TextRenderer.DrawText(g, text, font, bounds, color,
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | extra);

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>
    /// Tasarimcida (InitializeComponent) yazilan konum, boyut ve bosluk degerleri %100 ekran olcegine gore yazilir.
    /// Ekran olcegi farkliysa (or. %125) alt kontrollerin hepsini bir kerede buyutur. Yazi tipleri punto
    /// cinsinden oldugu icin zaten dogru boyutta cizilir; bu yuzden yalnizca konum ve boyutlar olceklenir.
    /// </summary>
    public static void ScaleDesignerLayout(Control root)
    {
        if (Math.Abs(Scale - 1f) < 0.01f) return;
        var factor = new SizeF(Scale, Scale);
        foreach (Control child in root.Controls) child.Scale(factor);
    }

    /// <summary>Visual Studio tasarim gorunumunde, calisirken dolacak bos alanlari kesik cizgili kutuyla gosterir.</summary>
    public static void PaintDesignPlaceholder(Graphics g, Rectangle bounds, string text)
    {
        HighQuality(g);
        var r = new Rectangle(bounds.X + 1, bounds.Y + 1, bounds.Width - 3, bounds.Height - 3);
        using (var path = Rounded(r, S(14)))
        using (var pen = new Pen(Border, 1.5f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            g.DrawPath(pen, path);
        TextRenderer.DrawText(g, text, Font(10), r, Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    /// <summary>Kaydirma cubuklarini koyu temaya uydurur (Windows 10/11).</summary>
    public static void DarkScrollbars(Control control)
    {
        void Apply(object? sender, EventArgs e)
        {
            try { SetWindowTheme(control.Handle, "DarkMode_Explorer", null); }
            catch (Exception) { /* eski Windows surumlerinde yoksay */ }
        }
        if (control.IsHandleCreated) Apply(null, EventArgs.Empty);
        control.HandleCreated += Apply;
    }

    /// <summary>Pencere basligini koyu yapar (Windows 10 20H1+ / 11).</summary>
    public static void DarkTitleBar(Form form)
    {
        void Apply(object? sender, EventArgs e)
        {
            try
            {
                var on = 1;
                DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int));
            }
            catch (Exception) { /* desteklenmiyorsa yoksay */ }
        }
        if (form.IsHandleCreated) Apply(null, EventArgs.Empty);
        form.HandleCreated += Apply;
    }

    /// <summary>Uygulama simgesi: ust uste binen uc halka (birden fazla yapay zeka).</summary>
    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bmp))
        {
            HighQuality(g);
            g.Clear(Color.Transparent);
            using var brush = new LinearGradientBrush(new Rectangle(0, 0, 64, 64), Accent1, Accent2, LinearGradientMode.ForwardDiagonal);
            using var pen = new Pen(brush, 6);
            g.DrawEllipse(pen, 6, 8, 30, 30);
            g.DrawEllipse(pen, 28, 8, 30, 30);
            g.DrawEllipse(pen, 17, 27, 30, 30);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
