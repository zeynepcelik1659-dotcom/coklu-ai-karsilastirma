using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace CokluAI.App.Ui;

/// <summary>
/// Yapay zeka cevaplarini bicimli gosteren salt okunur metin kutusu.
/// Basit Markdown desteklenir: basliklar, kalin/italik, listeler, kod, tablolar.
/// Metin HTML olarak degil duz metin olarak eklendigi icin cevaptaki kodlar asla calismaz.
/// </summary>
internal sealed class MarkdownView : RichTextBox
{
    private const int WmMouseWheel = 0x020A;
    private static readonly Regex Inline = new(@"(\*\*[^*]+\*\*|__[^_]+__|`[^`]+`|(?<![*\w])\*[^*\n]+\*(?!\*))", RegexOptions.Compiled);
    private static readonly Regex Heading = new(@"^(#{1,6})\s+(.*)$", RegexOptions.Compiled);
    private static readonly Regex Bullet = new(@"^\s*[-*+]\s+(.*)$", RegexOptions.Compiled);
    private static readonly Regex Ordered = new(@"^\s*(\d+)[.)]\s+(.*)$", RegexOptions.Compiled);
    private static readonly Regex TableSep = new(@"^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$", RegexOptions.Compiled);

    public MarkdownView(float fontSize = 10f)
    {
        BaseSize = fontSize;
        ReadOnly = true;
        BorderStyle = BorderStyle.None;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Font = Theme.Font(fontSize);
        ScrollBars = RichTextBoxScrollBars.None;
        DetectUrls = false;
        ShortcutsEnabled = true;
        Cursor = Cursors.IBeam;
        TabStop = false;
        Theme.DarkScrollbars(this);
    }

    public float BaseSize { get; }

    public void SetMarkdown(string? markdown)
    {
        Clear();
        var lines = (markdown ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var inCode = false;
        var blank = 0;
        var first = true;

        void NewLine()
        {
            if (!first) Append("\n", Theme.Font(BaseSize), Theme.Text);
            first = false;
        }

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.TrimStart().StartsWith("```"))
            {
                inCode = !inCode;
                continue;
            }
            if (inCode)
            {
                NewLine();
                Append("  " + line, Theme.Mono(BaseSize - 0.5f), Theme.Accent2);
                continue;
            }
            if (line.Trim().Length == 0)
            {
                if (++blank == 1 && !first) NewLine();
                continue;
            }
            blank = 0;

            if (Heading.Match(line) is { Success: true } h)
            {
                NewLine();
                var size = h.Groups[1].Length <= 2 ? BaseSize + 2.5f : BaseSize + 1f;
                AppendInline(h.Groups[2].Value, Theme.Font(size, FontStyle.Bold), Theme.Text);
            }
            else if (TableSep.IsMatch(line))
            {
                // tablo ayirici satiri gosterilmez
            }
            else if (line.TrimStart().StartsWith('|'))
            {
                NewLine();
                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim());
                AppendInline("  " + string.Join("   │   ", cells), Theme.Font(BaseSize - 0.5f), Theme.Text);
            }
            else if (Bullet.Match(line) is { Success: true } b)
            {
                NewLine();
                var indent = line.Length - line.TrimStart().Length >= 2 ? "      " : "  ";
                Append(indent + "•  ", Theme.Bold(BaseSize), Theme.Accent2);
                AppendInline(b.Groups[1].Value, Theme.Font(BaseSize), Theme.Text);
            }
            else if (Ordered.Match(line) is { Success: true } o)
            {
                NewLine();
                Append("  " + o.Groups[1].Value + ".  ", Theme.Bold(BaseSize), Theme.Accent2);
                AppendInline(o.Groups[2].Value, Theme.Font(BaseSize), Theme.Text);
            }
            else if (Regex.IsMatch(line, @"^\s*(-{3,}|\*{3,}|_{3,})\s*$"))
            {
                NewLine();
                Append("────────────", Theme.Font(BaseSize), Theme.Surface3);
            }
            else
            {
                NewLine();
                AppendInline(line.Trim().TrimStart('>').Trim(), Theme.Font(BaseSize), Theme.Text);
            }
        }
        SelectionStart = 0;
        SelectionLength = 0;
    }

    private void AppendInline(string text, Font baseFont, Color color)
    {
        var last = 0;
        foreach (Match m in Inline.Matches(text))
        {
            if (m.Index > last) Append(text[last..m.Index], baseFont, color);
            var token = m.Value;
            if (token.StartsWith("**") || token.StartsWith("__"))
                Append(token[2..^2], Theme.Font(baseFont.SizeInPoints, baseFont.Style | FontStyle.Bold, baseFont.FontFamily.Name), color);
            else if (token.StartsWith('`'))
                Append(token[1..^1], Theme.Mono(BaseSize - 0.5f), Theme.Accent2);
            else
                Append(token[1..^1], Theme.Font(baseFont.SizeInPoints, baseFont.Style | FontStyle.Italic, baseFont.FontFamily.Name), color);
            last = m.Index + m.Length;
        }
        if (last < text.Length) Append(text[last..], baseFont, color);
    }

    private void Append(string text, Font font, Color color)
    {
        SelectionStart = TextLength;
        SelectionLength = 0;
        SelectionFont = font;
        SelectionColor = color;
        SelectedText = text;
    }

    /// <summary>Iceriğin tamaminin gorunmesi icin gereken yukseklik.</summary>
    public int ContentHeight()
    {
        if (TextLength == 0) return Theme.S(20);
        var pos = GetPositionFromCharIndex(TextLength - 1);
        return pos.Y + Font.Height + Theme.S(12);
    }

    // Metin kutusunun uzerindeyken fare tekerlegi sayfayi kaydirsin.
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmMouseWheel && ScrollBars == RichTextBoxScrollBars.None)
        {
            Control? parent = Parent;
            while (parent is not null && !(parent is ScrollableControl s && s.AutoScroll)) parent = parent.Parent;
            if (parent is not null)
            {
                SendMessage(parent.Handle, m.Msg, m.WParam, m.LParam);
                return;
            }
        }
        base.WndProc(ref m);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
