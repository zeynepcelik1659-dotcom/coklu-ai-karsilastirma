using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace CokluAI.App.Ui;

/// <summary>Cift tamponlu, ozel cizimli kontrollerin temeli (titremeyi onler).</summary>
internal class PaintedControl : Control
{
    public PaintedControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
    }
}

/// <summary>Yuvarlak koseli, kenarlikli kart. Istege bagli ust renk seridi veya renkli kenar.</summary>
internal class RoundedPanel : Panel
{
    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Bg;
        Fill = Theme.Surface;
        Padding = new Padding(Theme.S(18));
    }

    /// <summary>Kartin ic rengi.</summary>
    [Category("Görünüm")]
    public Color Fill { get; set; }
    private bool ShouldSerializeFill() => Fill != Theme.Surface;
    private void ResetFill() => Fill = Theme.Surface;

    /// <summary>Kenarlik rengi (GradientBorder kapaliyken).</summary>
    [Category("Görünüm")]
    public Color BorderColor { get; set; } = Theme.Border;
    private bool ShouldSerializeBorderColor() => BorderColor != Theme.Border;
    private void ResetBorderColor() => BorderColor = Theme.Border;

    /// <summary>Doluysa kartin ustune bu renkte ince bir serit cizilir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? TopAccent { get; set; }

    /// <summary>true ise kenarlik mor-turkuaz gecisli cizilir (ortak cevap karti).</summary>
    [Category("Görünüm"), DefaultValue(false)]
    public bool GradientBorder { get; set; }

    /// <summary>Kose yuvarlakligi (piksel, %100 ekran olceginde).</summary>
    [Category("Görünüm"), DefaultValue(14)]
    public int Radius { get; set; } = 14;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, Theme.S(Radius));
        using (var fill = new SolidBrush(Fill)) g.FillPath(fill, path);

        if (TopAccent is Color accent)
        {
            var state = g.Save();
            g.SetClip(path);
            using var brush = new LinearGradientBrush(new RectangleF(0, 0, Width, Theme.S(4)), accent,
                Color.FromArgb(40, accent), LinearGradientMode.Horizontal);
            g.FillRectangle(brush, 0, 0, Width, Theme.S(4));
            g.Restore(state);
        }

        if (GradientBorder)
        {
            using var brush = Theme.AccentBrush(r);
            using var pen = new Pen(brush, Theme.S(2));
            g.DrawPath(pen, path);
        }
        else
        {
            using var pen = new Pen(BorderColor);
            g.DrawPath(pen, path);
        }
    }
}

internal enum ButtonKind { Primary, Secondary, Ghost }

/// <summary>Yuvarlak, hover efektli buton. Primary: mor-turkuaz gecisli.</summary>
internal sealed class PillButton : PaintedControl
{
    private bool _hover;
    private bool _busy;
    private ButtonKind _kind;

    /// <summary>Tasarimci (Visual Studio) bu constructor'i kullanir; metin ve tur Ozellikler penceresinden verilir.</summary>
    public PillButton() : this("", ButtonKind.Secondary) { }

    public PillButton(string text, ButtonKind kind = ButtonKind.Secondary, float fontSize = 9.5f)
    {
        _kind = kind;
        Text = text;
        Font = kind == ButtonKind.Primary ? Theme.Semi(fontSize + 1) : Theme.Font(fontSize);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.Selectable, true);
        AutoSize = true;
        FitToText();
    }

    /// <summary>Primary: gecisli dolgu, Secondary: kutulu, Ghost: yalnizca kenarlik.</summary>
    [Category("Görünüm"), DefaultValue(ButtonKind.Secondary)]
    public ButtonKind Kind
    {
        get => _kind;
        set { _kind = value; FitToText(); Invalidate(); }
    }

    /// <summary>Acikken boyut metne gore kendiliginden ayarlanir (Label'daki AutoSize gibi).</summary>
    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DefaultValue(true),
     DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override bool AutoSize
    {
        get => base.AutoSize;
        set => base.AutoSize = value;
    }

    /// <summary>Basili (secili) durum: ornegin "Begendim" isaretlendikten sonra.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Pressed { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Busy
    {
        get => _busy;
        set { _busy = value; Invalidate(); }
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = TextRenderer.MeasureText(Text.Length > 0 ? Text : " ", Font);
        var padX = Kind == ButtonKind.Primary ? Theme.S(26) : Theme.S(14);
        return new Size(size.Width + padX * 2, size.Height + (Kind == ButtonKind.Primary ? Theme.S(18) : Theme.S(10)));
    }

    public void FitToText()
    {
        if (AutoSize) Size = GetPreferredSize(Size.Empty);
    }

    /// <summary>
    /// AutoSize acikken boyut her zaman metne gore hesaplanan boyuttur: tasarimcida elle buyutulemez,
    /// ekran olceklenirken (%125 vb.) iki kez buyumez.
    /// </summary>
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (AutoSize)
        {
            var preferred = GetPreferredSize(Size.Empty);
            width = preferred.Width;
            height = preferred.Height;
        }
        base.SetBoundsCore(x, y, width, height, specified);
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); FitToText(); Invalidate(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); FitToText(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
        base.OnKeyDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (!Enabled || _busy) return;
        base.OnClick(e);
    }

    public void PerformClick() => OnClick(EventArgs.Empty);

    // Ekran okuyucular ve otomasyon araclari bu kontrolu "dugme" olarak gorsun.
    protected override AccessibleObject CreateAccessibilityInstance() =>
        new ClickableAccessible(this, AccessibleRole.PushButton, () => PerformClick());

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, r.Height / 2);
        var textColor = Theme.Text;

        switch (Kind)
        {
            case ButtonKind.Primary:
                using (var brush = Theme.AccentBrush(r)) g.FillPath(brush, path);
                if (_hover && Enabled) using (var glow = new SolidBrush(Color.FromArgb(35, Color.White))) g.FillPath(glow, path);
                textColor = Color.White;
                break;
            case ButtonKind.Secondary:
                using (var fill = new SolidBrush(_hover || Pressed ? Theme.Surface3 : Theme.Surface2)) g.FillPath(fill, path);
                using (var pen = new Pen(Pressed ? Theme.Accent2 : Theme.Border)) g.DrawPath(pen, path);
                if (Pressed) textColor = Theme.Accent2;
                break;
            default:
                if (_hover || Pressed) using (var fill = new SolidBrush(Theme.Surface2)) g.FillPath(fill, path);
                using (var pen = new Pen(Pressed ? Theme.Accent2 : Theme.Border)) g.DrawPath(pen, path);
                textColor = Pressed ? Theme.Accent2 : (_hover ? Theme.Text : Theme.Muted);
                break;
        }

        if (!Enabled) textColor = Color.FromArgb(120, textColor);
        var text = _busy ? "• • •" : Text;
        TextRenderer.DrawText(g, text, Font, ClientRectangle, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
            using (var pen = new Pen(Color.FromArgb(120, Theme.Accent2))) g.DrawPath(pen, path);
    }
}

/// <summary>Ozel cizimli kontrollerin erisilebilirlik bilgisi (ad, rol ve "tikla" eylemi).</summary>
internal sealed class ClickableAccessible : Control.ControlAccessibleObject
{
    private readonly AccessibleRole _role;
    private readonly Action _click;
    private readonly Func<bool>? _isChecked;

    public ClickableAccessible(Control owner, AccessibleRole role, Action click, Func<bool>? isChecked = null) : base(owner)
    {
        _role = role;
        _click = click;
        _isChecked = isChecked;
    }

    public override AccessibleRole Role => _role;
    public override string? Name => Owner?.AccessibleName ?? Owner?.Text;
    public override string DefaultAction => "Bas";

    public override AccessibleStates State
    {
        get
        {
            var state = base.State;
            if (_isChecked?.Invoke() == true) state |= AccessibleStates.Checked;
            return state;
        }
    }

    // Islem siraya birakilir; boylece tiklama bir pencere acsa bile otomasyon cagrisi hemen doner.
    public override void DoDefaultAction()
    {
        if (Owner is { IsHandleCreated: true } owner) owner.BeginInvoke(_click);
        else _click();
    }
}

/// <summary>Renkli, yuvarlak koseli kare icinde sistem harfi.</summary>
internal sealed class Avatar : PaintedControl
{
    private string _letter = "?";
    private Color _color = Theme.Accent1;

    public Avatar() : this("?", Theme.Accent1, Theme.S(44)) { }

    public Avatar(string name, Color color, int size)
    {
        Letter = Theme.Initial(name);
        Color = color;
        Size = new Size(size, size);
    }

    [Category("Görünüm"), DefaultValue("?")]
    public string Letter
    {
        get => _letter;
        set { _letter = value; Invalidate(); }
    }

    [Category("Görünüm")]
    public Color Color
    {
        get => _color;
        set { _color = value; Invalidate(); }
    }

    public static void Draw(Graphics g, Rectangle r, string letter, Color color)
    {
        using var path = Theme.Rounded(r, r.Width * 0.3f);
        using var brush = new LinearGradientBrush(r, color, Theme.Blend(color, Color.Black, 0.45f), LinearGradientMode.ForwardDiagonal);
        g.FillPath(brush, path);
        var font = Theme.Semi(r.Height * 0.36f / Theme.Scale);
        TextRenderer.DrawText(g, letter, font, r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.HighQuality(e.Graphics);
        e.Graphics.Clear(BackColor);
        Draw(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), Letter, Color);
    }
}

/// <summary>Kucuk renkli durum etiketi: "Basarili · 1,4 sn", "Kota doldu" vb.</summary>
internal sealed class StatusBadge : PaintedControl
{
    public StatusBadge()
    {
        Font = Theme.Semi(8.5f);
        Height = Theme.S(24);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Accent { get; set; } = Theme.Accent2;

    public void Set(string text, Color accent)
    {
        Text = text;
        Accent = accent;
        Width = TextRenderer.MeasureText(text, Font).Width + Theme.S(22);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, r.Height / 2);
        using (var fill = new SolidBrush(Color.FromArgb(28, Accent))) g.FillPath(fill, path);
        using (var pen = new Pen(Color.FromArgb(110, Accent))) g.DrawPath(pen, path);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Bolum basligi: numarali gecisli rozet + baslik.</summary>
internal sealed class SectionTitle : PaintedControl
{
    private string _number = "1";

    public SectionTitle() : this("1", "Bölüm") { }

    public SectionTitle(string number, string title)
    {
        Number = number;
        Text = title;
        Font = Theme.Semi(15);
        Height = Theme.S(40);
    }

    /// <summary>Basligin solundaki rozetteki numara.</summary>
    [Category("Görünüm"), DefaultValue("1")]
    public string Number
    {
        get => _number;
        set { _number = value; Invalidate(); }
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var badge = new Rectangle(0, Theme.S(6), Theme.S(30), Theme.S(30));
        using (var path = Theme.Rounded(badge, Theme.S(9)))
        using (var brush = Theme.AccentBrush(badge))
            g.FillPath(brush, path);
        TextRenderer.DrawText(g, Number, Theme.Semi(10), badge, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(badge.Right + Theme.S(12), 0, Width, Height), Theme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Kac sistemin cevap verdigini gosteren parcali ilerleme cubugu.</summary>
internal sealed class SegmentedProgress : PaintedControl
{
    private readonly List<(string Id, Color Color, string State)> _segments = new();
    private float _phase;

    public SegmentedProgress()
    {
        Height = Theme.S(10);
    }

    public void Reset(IEnumerable<(string Id, Color Color)> items)
    {
        _segments.Clear();
        _segments.AddRange(items.Select(i => (i.Id, i.Color, "pending")));
        Invalidate();
    }

    public void Mark(string id, bool success)
    {
        var i = _segments.FindIndex(s => s.Id == id);
        if (i >= 0) _segments[i] = (_segments[i].Id, _segments[i].Color, success ? "done" : "failed");
        Invalidate();
    }

    public void Tick()
    {
        _phase = (_phase + 0.04f) % 1f;
        if (_segments.Any(s => s.State == "pending")) Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        if (_segments.Count == 0) return;
        var gap = Theme.S(5);
        var w = (Width - gap * (_segments.Count - 1)) / (float)_segments.Count;
        for (var i = 0; i < _segments.Count; i++)
        {
            var (_, color, state) = _segments[i];
            var r = new RectangleF(i * (w + gap), 0, w, Height - 1);
            using var path = Theme.Rounded(r, r.Height / 2);
            if (state == "done")
            {
                using var b = new SolidBrush(color);
                g.FillPath(b, path);
            }
            else if (state == "failed")
            {
                using var b = new HatchBrush(HatchStyle.WideUpwardDiagonal, Theme.Err, Color.FromArgb(90, Theme.Err));
                g.FillPath(b, path);
            }
            else
            {
                using (var b = new SolidBrush(Theme.Surface3)) g.FillPath(b, path);
                var state2 = g.Save();
                g.SetClip(path);
                var x = r.X - w + _phase * 2 * w;
                using var shine = new LinearGradientBrush(new RectangleF(x, 0, w, r.Height + 1),
                    Color.FromArgb(0, color), Color.FromArgb(160, color), LinearGradientMode.Horizontal)
                { WrapMode = WrapMode.TileFlipX };
                g.FillRectangle(shine, x, 0, w, r.Height);
                g.Restore(state2);
            }
        }
    }
}

/// <summary>0-100 arasi tutarlilik puanini halka seklinde gosterir.</summary>
internal sealed class Gauge : PaintedControl
{
    private float _shown;

    public Gauge()
    {
        Size = new Size(Theme.S(150), Theme.S(150));
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? Score { get; set; }

    /// <summary>Halkanin dolma animasyonu icin cagrilir.</summary>
    public void Animate()
    {
        var target = Score ?? 0;
        if (Math.Abs(_shown - target) < 0.5f) { _shown = target; return; }
        _shown += (target - _shown) * 0.18f;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var thickness = Theme.S(12);
        var r = new RectangleF(thickness, thickness, Width - thickness * 2 - 1, Height - thickness * 2 - 1);
        using (var track = new Pen(Theme.Surface3, thickness)) g.DrawArc(track, r, 0, 360);

        var color = Score is null ? Theme.Muted : Score >= 70 ? Theme.Ok : Score >= 40 ? Theme.Warn : Theme.Err;
        if (_shown > 0)
        {
            using var pen = new Pen(color, thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, r, -90, 360 * _shown / 100f);
        }

        var value = Score is null ? "—" : ((int)Math.Round(_shown)).ToString();
        var big = Theme.Bold(24);
        var bigSize = TextRenderer.MeasureText(value, big);
        var top = (Height - bigSize.Height - Theme.S(16)) / 2;
        TextRenderer.DrawText(g, value, big, new Rectangle(0, top, Width, bigSize.Height), Theme.Text, TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, "/ 100", Theme.Font(8.5f), new Rectangle(0, top + bigSize.Height - Theme.S(4), Width, Theme.S(18)),
            Theme.Muted, TextFormatFlags.HorizontalCenter);
    }
}

/// <summary>Buyuk sayi + aciklama kutucugu (ortak nokta sayisi vb.).</summary>
internal sealed class KpiTile : PaintedControl
{
    public KpiTile() : this("—", "Açıklama", Theme.Accent2) { }

    public KpiTile(string value, string label, Color accent)
    {
        Value = value;
        Label = label;
        Accent = accent;
        Size = new Size(Theme.S(150), Theme.S(84));
    }

    [Category("Görünüm")]
    public string Value { get; set; }

    [Category("Görünüm")]
    public string Label { get; set; }

    [Category("Görünüm")]
    public Color Accent { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, Theme.S(12));
        using (var fill = new SolidBrush(Theme.Surface)) g.FillPath(fill, path);
        using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
        if (Height >= Theme.S(130))
        {
            // yuksek kutucuk (karsilastirma bolumu): buyuk sayi ve altinda aciklamasi ortada
            var mid = Height / 2;
            const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, Value, Theme.Bold(36), new Rectangle(0, mid - Theme.S(52), Width, Theme.S(68)), Accent, center | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Label, Theme.Font(10.5f), new Rectangle(0, mid + Theme.S(20), Width, Theme.S(26)), Theme.Muted, center);
            return;
        }
        TextRenderer.DrawText(g, Value, Theme.Bold(20), new Rectangle(Theme.S(16), Theme.S(10), Width - Theme.S(20), Theme.S(40)),
            Accent, TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, Label, Theme.Font(9), new Rectangle(Theme.S(16), Theme.S(50), Width - Theme.S(20), Theme.S(24)),
            Theme.Muted, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>1-5 yildiz puanlama.</summary>
internal sealed class StarRating : PaintedControl
{
    private int _hover;

    public StarRating()
    {
        Size = new Size(Theme.S(5 * 34), Theme.S(34));
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value { get; set; }

    private int StarAt(int x) => Math.Clamp(x / Theme.S(34) + 1, 1, 5);

    protected override void OnMouseMove(MouseEventArgs e) { _hover = StarAt(e.X); Invalidate(); base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = 0; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { Value = StarAt(e.X); Invalidate(); base.OnMouseClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var shown = _hover > 0 ? _hover : Value;
        for (var i = 0; i < 5; i++)
        {
            var r = new Rectangle(i * Theme.S(34), 0, Theme.S(34), Height);
            TextRenderer.DrawText(g, "★", Theme.Font(18), r, i < shown ? Theme.Warn : Theme.Blend(Theme.Surface, Theme.Muted, 0.45f),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

/// <summary>Renkli nokta + ad iceren kucuk etiketler; satira sigmazsa alt satira gecer.</summary>
internal sealed class ChipStrip : PaintedControl
{
    private readonly List<(string Name, Color Color)> _chips = new();

    public ChipStrip()
    {
        Font = Theme.Font(8.5f);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Caption { get; set; } = "";

    public void SetChips(IEnumerable<(string Name, Color Color)> chips)
    {
        _chips.Clear();
        _chips.AddRange(chips);
        Height = MeasureHeight(Width);
        Invalidate();
    }

    private IEnumerable<(Rectangle Rect, string Text, Color Color)> ComputeLayout(int width)
    {
        var x = 0;
        var y = 0;
        var h = Theme.S(26);
        var gap = Theme.S(6);
        if (Caption.Length > 0)
        {
            var w = TextRenderer.MeasureText(Caption, Font).Width + Theme.S(4);
            yield return (new Rectangle(0, 0, w, h), Caption, Color.Empty);
            x = w + gap;
        }
        foreach (var (name, color) in _chips)
        {
            var w = TextRenderer.MeasureText(name, Font).Width + Theme.S(30);
            if (x > 0 && x + w > width) { x = 0; y += h + gap; }
            yield return (new Rectangle(x, y, w, h), name, color);
            x += w + gap;
        }
    }

    public int MeasureHeight(int width)
    {
        var items = ComputeLayout(Math.Max(width, Theme.S(100))).ToList();
        return items.Count == 0 ? 0 : items.Max(i => i.Rect.Bottom) + 1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        foreach (var (rect, text, color) in ComputeLayout(Width))
        {
            if (color == Color.Empty)
            {
                TextRenderer.DrawText(g, text, Font, rect, Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                continue;
            }
            var rf = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1, rect.Height - 1);
            using var path = Theme.Rounded(rf, rf.Height / 2);
            using (var fill = new SolidBrush(Color.FromArgb(30, color))) g.FillPath(fill, path);
            using (var pen = new Pen(Color.FromArgb(120, color))) g.DrawPath(pen, path);
            var dot = new Rectangle(rect.X + Theme.S(9), rect.Y + rect.Height / 2 - Theme.S(4), Theme.S(8), Theme.S(8));
            using (var b = new SolidBrush(color)) g.FillEllipse(b, dot);
            TextRenderer.DrawText(g, text, Font, new Rectangle(dot.Right + Theme.S(6), rect.Y, rect.Width, rect.Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
