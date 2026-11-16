using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace OCRSnip.UI;

internal static class Dpi
{
    public static float F(Control c) => c.DeviceDpi / 96f;
}

public enum ButtonVariant { Primary, Secondary, Ghost }

public enum StatusKind { Info, Busy, Success, Warning, Error }

/// <summary>Rounded button with an optional icon glyph (drawn to the right of the text, RTL style).</summary>
public class ModernButton : Control
{
    private bool _hover, _pressed;
    private string _glyph = "";
    private ButtonVariant _variant = ButtonVariant.Secondary;
    private Font? _iconFont;

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph { get => _glyph; set { _glyph = value ?? ""; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ButtonVariant Variant { get => _variant; set { _variant = value; Invalidate(); } }

    private Font IconFont => _iconFont ??= new Font(Theme.IconFamily, Font.SizeInPoints * 1.1f, GraphicsUnit.Point);

    protected override void OnFontChanged(EventArgs e)
    {
        _iconFont?.Dispose();
        _iconFont = null;
        base.OnFontChanged(e);
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); _hover = _pressed = false; Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _pressed = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _pressed = false;
        Invalidate();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        var parentBg = Parent?.BackColor ?? p.Bg;
        g.Clear(parentBg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);

        Color fill, fore;
        Color? border = null;
        switch (_variant)
        {
            case ButtonVariant.Primary:
                fill = !Enabled ? Theme.Blend(p.Accent, parentBg, 0.45f)
                     : _pressed ? p.AccentPressed : _hover ? p.AccentHover : p.Accent;
                fore = Enabled ? p.OnAccent : Theme.Blend(p.OnAccent, parentBg, 0.25f);
                break;
            case ButtonVariant.Secondary:
                fill = _pressed ? p.Pressed : _hover ? p.Hover : p.Track;
                border = p.Border;
                fore = Enabled ? p.Text : p.Muted;
                break;
            default:
                fill = _pressed ? p.Pressed : _hover ? p.Hover : Color.Empty;
                fore = Enabled ? p.Text : Theme.Blend(p.Muted, parentBg, 0.45f);
                break;
        }

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var path = Theme.RoundRect(rect, 10 * s))
        {
            if (!fill.IsEmpty)
            {
                using var brush = new SolidBrush(fill);
                g.FillPath(brush, path);
            }
            if (border is Color bc)
            {
                using var pen = new Pen(bc, 1f);
                g.DrawPath(pen, path);
            }
        }

        if (Focused && ShowFocusCues)
        {
            var fr = RectangleF.Inflate(rect, -2.5f * s, -2.5f * s);
            using var path = Theme.RoundRect(fr, 8 * s);
            using var pen = new Pen(_variant == ButtonVariant.Primary ? p.OnAccent : p.Accent, 1.5f * s);
            g.DrawPath(pen, path);
        }

        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                      TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
        Size ts = string.IsNullOrEmpty(Text) ? Size.Empty
            : TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags | TextFormatFlags.RightToLeft);
        Size gs = _glyph.Length == 0 ? Size.Empty : TextRenderer.MeasureText(g, _glyph, IconFont, Size.Empty, flags);
        int gap = ts.Width > 0 && gs.Width > 0 ? (int)(8 * s) : 0;
        int x = (Width - (ts.Width + gap + gs.Width)) / 2;

        if (gs.Width > 0)
            TextRenderer.DrawText(g, _glyph, IconFont, new Rectangle(x + ts.Width + gap, 0, gs.Width, Height), fore, flags);
        if (ts.Width > 0)
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, ts.Width, Height), fore, flags | TextFormatFlags.RightToLeft);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _iconFont?.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Pill-style segmented selector. Item 0 is on the right (RTL).</summary>
public class SegmentedControl : Control
{
    private string[] _items = Array.Empty<string>();
    private int _selected = -1;
    private int _hover = -1;
    private Font? _boldFont;

    public event EventHandler? SelectedIndexChanged;

    public SegmentedControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string[] Items { get => _items; set { _items = value ?? Array.Empty<string>(); Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private Font BoldFont => _boldFont ??= new Font(Theme.SemiboldFamily, Font.SizeInPoints, GraphicsUnit.Point);

    protected override void OnFontChanged(EventArgs e)
    {
        _boldFont?.Dispose();
        _boldFont = null;
        base.OnFontChanged(e);
    }

    private Rectangle SegmentBounds(int i)
    {
        int pad = (int)(4 * Dpi.F(this));
        int n = Math.Max(1, _items.Length);
        float w = (Width - pad * 2) / (float)n;
        int right = Width - pad - (int)Math.Round(i * w);
        int left = Width - pad - (int)Math.Round((i + 1) * w);
        return new Rectangle(left, pad, right - left, Height - pad * 2);
    }

    private int HitTest(Point pt)
    {
        for (int i = 0; i < _items.Length; i++)
            if (SegmentBounds(i).Contains(pt)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != _hover) { _hover = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        int i = HitTest(e.Location);
        if (i >= 0) SelectedIndex = i;
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? p.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);

        var track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var path = Theme.RoundRect(track, 11 * s))
        using (var brush = new SolidBrush(p.Track))
        using (var pen = new Pen(p.Border, 1f))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        for (int i = 0; i < _items.Length; i++)
        {
            var r = SegmentBounds(i);
            bool selected = i == _selected;
            if (selected)
            {
                if (!p.IsDark)
                {
                    using var shadowPath = Theme.RoundRect(new RectangleF(r.X, r.Y + 1, r.Width, r.Height), 8 * s);
                    using var shadow = new SolidBrush(Color.FromArgb(22, 0, 0, 0));
                    g.FillPath(shadow, shadowPath);
                }
                using var path = Theme.RoundRect(r, 8 * s);
                using var brush = new SolidBrush(p.Elevated);
                g.FillPath(brush, path);
            }
            else if (i == _hover && Enabled)
            {
                using var path = Theme.RoundRect(r, 8 * s);
                using var brush = new SolidBrush(Theme.Blend(p.Track, p.Elevated, 0.5f));
                g.FillPath(brush, path);
            }

            Color fore = !Enabled ? p.Muted : selected || i == _hover ? p.Text : p.Muted;
            TextRenderer.DrawText(g, _items[i], selected ? BoldFont : Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _boldFont?.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Panel drawn as a rounded card with a hairline border.</summary>
public class CardPanel : Panel
{
    public CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? p.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);
        using var path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 14 * s);
        using var fill = new SolidBrush(p.Surface);
        using var pen = new Pen(p.Border, 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}

/// <summary>App header: brand tile + title/subtitle on the right, an accessory control on the left.</summary>
public class HeaderBar : Panel
{
    private string _title = "";
    private string _subtitle = "";
    private Font? _titleFont, _subFont, _iconFont;

    public HeaderBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get => _title; set { _title = value ?? ""; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get => _subtitle; set { _subtitle = value ?? ""; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? LeftAccessory { get; set; }

    private Font TitleFont => _titleFont ??= new Font(Theme.SemiboldFamily, Font.SizeInPoints * 1.45f, GraphicsUnit.Point);
    private Font SubFont => _subFont ??= new Font(Theme.UiFamily, Font.SizeInPoints * 0.92f, GraphicsUnit.Point);
    private Font IconFont => _iconFont ??= new Font(Theme.IconFamily, Font.SizeInPoints * 1.5f, GraphicsUnit.Point);

    protected override void OnFontChanged(EventArgs e)
    {
        DisposeFonts();
        base.OnFontChanged(e);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (LeftAccessory != null)
            LeftAccessory.Location = new Point(Padding.Left, (Height - LeftAccessory.Height) / 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);

        int tile = (int)(42 * s);
        var tileRect = new Rectangle(Width - Padding.Right - tile, (Height - tile) / 2, tile, tile);
        Theme.FillBrandTile(g, tileRect, 11 * s, p);
        TextRenderer.DrawText(g, Theme.GlyphText, IconFont, tileRect, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        int textRight = tileRect.Left - (int)(12 * s);
        var th = TextRenderer.MeasureText(g, _title, TitleFont, Size.Empty, TextFormatFlags.NoPadding).Height;
        var sh = TextRenderer.MeasureText(g, _subtitle, SubFont, Size.Empty, TextFormatFlags.NoPadding).Height;
        int gap = (int)(2 * s);
        int y = (Height - (th + gap + sh)) / 2;

        TextRenderer.DrawText(g, _title, TitleFont, new Rectangle(0, y, textRight, th), p.Text,
            TextFormatFlags.Right | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, _subtitle, SubFont, new Rectangle(0, y + th + gap, textRight, sh), p.Muted,
            TextFormatFlags.Right | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft);
    }

    private void DisposeFonts()
    {
        _titleFont?.Dispose(); _subFont?.Dispose(); _iconFont?.Dispose();
        _titleFont = _subFont = _iconFont = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) DisposeFonts();
        base.Dispose(disposing);
    }
}

/// <summary>Card section header: title on the right, meta info on the left, divider below.</summary>
public class CardHeader : Control
{
    private string _title = "";
    private string _meta = "";
    private Font? _titleFont;

    public CardHeader()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get => _title; set { _title = value ?? ""; Invalidate(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Meta { get => _meta; set { _meta = value ?? ""; Invalidate(); } }

    private Font TitleFont => _titleFont ??= new Font(Theme.SemiboldFamily, Font.SizeInPoints * 1.05f, GraphicsUnit.Point);

    protected override void OnFontChanged(EventArgs e)
    {
        _titleFont?.Dispose();
        _titleFont = null;
        base.OnFontChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(BackColor);
        float s = Dpi.F(this);
        int inset = (int)(6 * s);
        var area = new Rectangle(inset, 0, Width - inset * 2, Height - 1);

        TextRenderer.DrawText(g, _title, TitleFont, area, p.Text,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.RightToLeft);
        TextRenderer.DrawText(g, _meta, Font, area, p.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.RightToLeft);

        using var pen = new Pen(p.Border, 1f);
        g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _titleFont?.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Thin indeterminate progress line.</summary>
public class ProgressLine : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private float _phase;
    private bool _running;

    public ProgressLine()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        _timer.Tick += (_, _) =>
        {
            _phase += 0.012f;
            if (_phase > 1f) _phase = 0f;
            Invalidate();
        };
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Running
    {
        get => _running;
        set
        {
            _running = value;
            _timer.Enabled = value;
            if (!value) _phase = 0f;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(BackColor);
        if (!_running) return;

        using (var track = new SolidBrush(Theme.Blend(p.Accent, BackColor, 0.82f)))
            g.FillRectangle(track, 0, 0, Width, Height);

        // ease-in-out sweep
        float t = _phase < 0.5f ? 2 * _phase * _phase : 1 - MathF.Pow(-2 * _phase + 2, 2) / 2;
        float seg = Width * 0.32f;
        float x = Width - t * (Width + seg); // moves right-to-left
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(p.Accent);
        using var path = Theme.RoundRect(new RectangleF(x, 0, seg, Height), Height / 2f);
        g.FillPath(brush, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Bottom status bar: colored dot + message (right), footer (left).</summary>
public class StatusBar : Control
{
    private string _text = "";
    private StatusKind _kind = StatusKind.Info;
    private string _footer = "";

    public StatusBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Footer { get => _footer; set { _footer = value ?? ""; Invalidate(); } }

    public void SetStatus(string text, StatusKind kind)
    {
        _text = text;
        _kind = kind;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);

        using (var pen = new Pen(p.Border, 1f))
            g.DrawLine(pen, 0, 0, Width, 0);

        Color dot = _kind switch
        {
            StatusKind.Busy => p.Accent,
            StatusKind.Success => p.Success,
            StatusKind.Warning => p.Warning,
            StatusKind.Error => p.Danger,
            _ => p.Muted,
        };
        float d = 8 * s;
        float dx = Width - Padding.Right - d;
        float dy = (Height - d) / 2f;
        using (var halo = new SolidBrush(Color.FromArgb(50, dot)))
            g.FillEllipse(halo, dx - 3 * s, dy - 3 * s, d + 6 * s, d + 6 * s);
        using (var brush = new SolidBrush(dot))
            g.FillEllipse(brush, dx, dy, d, d);

        var footerSize = TextRenderer.MeasureText(g, _footer, Font, Size.Empty, TextFormatFlags.NoPadding);
        int footerRight = Padding.Left + footerSize.Width;
        TextRenderer.DrawText(g, _footer, Font, new Rectangle(Padding.Left, 0, footerSize.Width, Height), p.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

        int textRight = (int)(dx - 10 * s);
        int textLeft = footerRight + (int)(16 * s);
        if (textRight > textLeft)
        {
            TextRenderer.DrawText(g, _text, Font, new Rectangle(textLeft, 0, textRight - textLeft, Height), p.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Placeholder shown before any text is captured. Clicking it starts a capture.</summary>
public class EmptyState : Control
{
    private bool _hover;
    private Font? _titleFont, _iconFont;

    public EmptyState()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get; set; } = "";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Hint { get; set; } = "";

    private Font TitleFont => _titleFont ??= new Font(Theme.SemiboldFamily, Font.SizeInPoints * 1.25f, GraphicsUnit.Point);
    private Font IconFont => _iconFont ??= new Font(Theme.IconFamily, Font.SizeInPoints * 2.1f, GraphicsUnit.Point);

    protected override void OnFontChanged(EventArgs e)
    {
        _titleFont?.Dispose(); _iconFont?.Dispose();
        _titleFont = _iconFont = null;
        base.OnFontChanged(e);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = Theme.Current;
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Dpi.F(this);

        int circle = (int)(76 * s);
        int titleH = TextRenderer.MeasureText(g, Title, TitleFont, Size.Empty, TextFormatFlags.NoPadding).Height;
        int hintW = Math.Max(10, Math.Min(Width - (int)(40 * s), (int)(440 * s)));
        int hintH = TextRenderer.MeasureText(g, Hint, Font, new Size(hintW, 0),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft).Height;
        int gap1 = (int)(18 * s), gap2 = (int)(8 * s);
        int total = circle + gap1 + titleH + gap2 + hintH;
        int y = Math.Max(0, (Height - total) / 2);

        var circleRect = new Rectangle((Width - circle) / 2, y, circle, circle);
        using (var brush = new SolidBrush(Theme.Blend(p.Accent, BackColor, _hover ? 0.78f : 0.88f)))
            g.FillEllipse(brush, circleRect);
        TextRenderer.DrawText(g, Theme.GlyphCapture, IconFont, circleRect, p.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        y += circle + gap1;
        TextRenderer.DrawText(g, Title, TitleFont, new Rectangle(0, y, Width, titleH), p.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft);

        y += titleH + gap2;
        TextRenderer.DrawText(g, Hint, Font, new Rectangle((Width - hintW) / 2, y, hintW, hintH), p.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.RightToLeft);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _titleFont?.Dispose(); _iconFont?.Dispose(); }
        base.Dispose(disposing);
    }
}

/// <summary>RichTextBox that always pastes plain text.</summary>
public class PlainRichTextBox : RichTextBox
{
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.V) || keyData == (Keys.Shift | Keys.Insert))
        {
            try
            {
                if (Clipboard.ContainsText()) SelectedText = Clipboard.GetText();
            }
            catch { /* clipboard busy */ }
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
