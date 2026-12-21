using System.ComponentModel;
using CokluAI.Core;

namespace CokluAI.App.Ui;

/// <summary>
/// Sistem listesindeki bir yapay zeka: renkli harf, ad, model/durum, baglanti noktasi.
/// Tiklaninca sorguya eklenir/cikarilir; anahtari olmayan sistemde anahtar/satin alma penceresi acilir.
/// </summary>
internal sealed class ProviderChip : PaintedControl
{
    private bool _hover;

    public ProviderChip(ProviderConfig provider)
    {
        Provider = provider;
        Size = new Size(Theme.S(262), Theme.S(60));
        Cursor = Cursors.Hand;
        Color = Theme.Hex(provider.Color);
    }

    public ProviderConfig Provider { get; }
    public Color Color { get; }

    /// <summary>Bu sorguda kullanilacak mi?</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Active { get; set; }

    /// <summary>Anahtari tanimli (veya gerekmiyor) mu?</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Usable { get; set; }

    /// <summary>ok, warning, error, muted, checking</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Dot { get; set; } = "checking";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get; set; } = "";

    protected override AccessibleObject CreateAccessibilityInstance() =>
        new ClickableAccessible(this, AccessibleRole.CheckButton, () => OnClick(EventArgs.Empty), () => Active);

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(BackColor);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Rounded(r, Theme.S(14));

        var fill = Active ? Theme.Blend(Theme.Surface, Color, 0.14f) : Theme.Surface;
        if (_hover) fill = Theme.Blend(fill, Color.White, 0.04f);
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        using (var pen = new Pen(Active ? Color.FromArgb(170, Color) : Theme.Border)) g.DrawPath(pen, path);

        var alpha = Active || !Usable ? 255 : 150;
        var avatar = new Rectangle(Theme.S(12), (Height - Theme.S(36)) / 2, Theme.S(36), Theme.S(36));
        Avatar.Draw(g, avatar, Theme.Initial(Provider.Name), Usable ? Color : Theme.Blend(Color, Theme.Surface, 0.55f));

        var textX = avatar.Right + Theme.S(10);
        var badgeWidth = Provider.Paid ? Theme.S(64) : 0;
        var textW = Width - textX - Theme.S(26) - badgeWidth;
        TextRenderer.DrawText(g, Provider.Name, Theme.Semi(9.5f), new Rectangle(textX, Theme.S(10), textW, Theme.S(20)),
            Color.FromArgb(alpha, Theme.Text), TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, Subtitle, Theme.Font(8), new Rectangle(textX, Theme.S(31), textW, Theme.S(18)),
            Theme.Muted, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        if (Provider.Paid)
        {
            var label = Usable ? "Ücretli" : "Satın al";
            var badge = new RectangleF(Width - Theme.S(26) - badgeWidth + Theme.S(4), (Height - Theme.S(20)) / 2f, badgeWidth - Theme.S(8), Theme.S(20));
            using var bp = Theme.Rounded(badge, badge.Height / 2);
            using (var bb = new SolidBrush(Color.FromArgb(Usable ? 20 : 45, Theme.Warn))) g.FillPath(bb, bp);
            using (var pen = new Pen(Color.FromArgb(140, Theme.Warn))) g.DrawPath(pen, bp);
            TextRenderer.DrawText(g, label, Theme.Semi(7.5f), Rectangle.Round(badge), Theme.Warn,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        var dotColor = Dot switch
        {
            "ok" => Theme.Ok,
            "warning" => Theme.Warn,
            "error" => Theme.Err,
            "checking" => Theme.Accent2,
            _ => Theme.Surface3,
        };
        var d = Theme.S(10);
        var dot = new Rectangle(Width - Theme.S(20), (Height - d) / 2, d, d);
        if (Dot == "ok") using (var glow = new SolidBrush(Color.FromArgb(60, dotColor))) g.FillEllipse(glow, Rectangle.Inflate(dot, Theme.S(3), Theme.S(3)));
        using (var db = new SolidBrush(dotColor)) g.FillEllipse(db, dot);
    }
}
