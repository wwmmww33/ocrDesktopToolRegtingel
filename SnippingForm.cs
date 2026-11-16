using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using OCRSnip.UI;

namespace OCRSnip;

/// <summary>
/// Full-screen selection overlay. Freezes a screenshot of all monitors, dims it,
/// and shows the selected area at full brightness with its size.
/// </summary>
public sealed class SnippingForm : Form
{
    private const int WM_DPICHANGED = 0x02E0;
    private const int MinSize = 4;
    private const string HintText = "اسحب لتحديد المنطقة  •  Esc أو الزر الأيمن للإلغاء";

    private readonly Bitmap _screen;
    private readonly Bitmap _dimmed;
    private readonly Rectangle _bounds;
    private readonly Color _accent;
    private readonly Font _font;
    private readonly Rectangle _hintRect;
    private Point _start;
    private Rectangle _sel;
    private bool _dragging;

    private SnippingForm(Bitmap screen, Rectangle bounds, Color accent)
    {
        _screen = screen;
        _bounds = bounds;
        _accent = accent;

        _dimmed = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(_dimmed))
        {
            var full = new Rectangle(0, 0, screen.Width, screen.Height);
            g.DrawImage(screen, full, full, GraphicsUnit.Pixel);
            using var shade = new SolidBrush(Color.FromArgb(150, 6, 8, 14));
            g.FillRectangle(shade, full);
        }

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        Bounds = bounds;

        _font = new Font(Theme.UiFamily, 10f);
        _hintRect = ComputeHintRect();
    }

    /// <summary>Lets the user select a screen region. Returns the captured image, or null if cancelled.</summary>
    public static Bitmap? Snip(Color accent)
    {
        Rectangle vs = SystemInformation.VirtualScreen;
        using var screen = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(screen))
            g.CopyFromScreen(vs.Location, Point.Empty, vs.Size, CopyPixelOperation.SourceCopy);

        using var form = new SnippingForm(screen, vs, accent);
        if (form.ShowDialog() != DialogResult.OK) return null;
        return screen.Clone(form._sel, PixelFormat.Format32bppArgb);
    }

    private bool HasSelection => _sel.Width > 0 && _sel.Height > 0;

    private Rectangle ComputeHintRect()
    {
        var screen = Screen.FromPoint(Cursor.Position).Bounds;
        screen.Offset(-_bounds.X, -_bounds.Y);
        var size = TextRenderer.MeasureText(HintText, _font);
        int w = size.Width + 36, h = size.Height + 18;
        return new Rectangle(screen.X + (screen.Width - w) / 2, screen.Y + 28, w, h);
    }

    private string BadgeText => $"{_sel.Width} × {_sel.Height}";

    private Rectangle BadgeRect()
    {
        var size = TextRenderer.MeasureText(BadgeText, _font);
        int w = size.Width + 20, h = size.Height + 10;
        int x = _sel.X;
        int y = _sel.Bottom + 10;
        if (y + h > ClientSize.Height) y = _sel.Y - h - 10;
        if (y < 0) y = _sel.Y + 10;
        if (x + w > ClientSize.Width) x = ClientSize.Width - w;
        return new Rectangle(x, y, w, h);
    }

    private Rectangle DecorBounds()
    {
        if (!HasSelection) return Rectangle.Empty;
        var r = Rectangle.Inflate(_sel, 8, 8);
        return Rectangle.Union(r, Rectangle.Inflate(BadgeRect(), 2, 2));
    }

    private void SetSelection(Rectangle next)
    {
        var old = DecorBounds();
        _sel = next;
        var now = DecorBounds();
        if (old.IsEmpty) Invalidate(now);
        else if (now.IsEmpty) Invalidate(old);
        else Invalidate(Rectangle.Union(old, now));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = _bounds; // re-assert in case Windows adjusted it for DPI
        Activate();
    }

    protected override void WndProc(ref Message m)
    {
        // Keep the overlay pixel-exact across monitors with different scaling.
        if (m.Msg == WM_DPICHANGED)
        {
            m.Result = IntPtr.Zero;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        _start = e.Location;
        SetSelection(Rectangle.Empty);
        Invalidate(Rectangle.Inflate(_hintRect, 2, 2));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging) return;
        var r = Rectangle.FromLTRB(
            Math.Min(_start.X, e.X), Math.Min(_start.Y, e.Y),
            Math.Max(_start.X, e.X), Math.Max(_start.Y, e.Y));
        SetSelection(Rectangle.Intersect(r, ClientRectangle));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging || e.Button != MouseButtons.Left) return;
        _dragging = false;
        if (_sel.Width >= MinSize && _sel.Height >= MinSize)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            // A click without a real drag: reset and let the user try again.
            SetSelection(Rectangle.Empty);
            Invalidate(Rectangle.Inflate(_hintRect, 2, 2));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var clip = e.ClipRectangle;
        g.DrawImage(_dimmed, clip, clip, GraphicsUnit.Pixel);

        if (HasSelection)
        {
            g.DrawImage(_screen, _sel, _sel, GraphicsUnit.Pixel);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var pen = new Pen(_accent, 2f))
                g.DrawRectangle(pen, _sel.X - 1, _sel.Y - 1, _sel.Width + 1, _sel.Height + 1);

            using (var fill = new SolidBrush(Color.White))
            using (var ring = new Pen(_accent, 2f))
            {
                foreach (var pt in new[] { new Point(_sel.Left, _sel.Top), new Point(_sel.Right, _sel.Top),
                                           new Point(_sel.Left, _sel.Bottom), new Point(_sel.Right, _sel.Bottom) })
                {
                    var c = new Rectangle(pt.X - 5, pt.Y - 5, 10, 10);
                    g.FillEllipse(fill, c);
                    g.DrawEllipse(ring, c);
                }
            }

            DrawPill(g, BadgeRect(), BadgeText, rtl: false);
        }
        else if (!_dragging)
        {
            DrawPill(g, _hintRect, HintText, rtl: true);
        }
    }

    private void DrawPill(Graphics g, Rectangle rect, string text, bool rtl)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundRect(rect, rect.Height / 2f);
        using var bg = new SolidBrush(Color.FromArgb(235, 22, 24, 30));
        using var border = new Pen(Color.FromArgb(60, 255, 255, 255), 1f);
        g.FillPath(bg, path);
        g.DrawPath(border, path);
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (rtl) flags |= TextFormatFlags.RightToLeft;
        TextRenderer.DrawText(g, text, _font, rect, Color.White, flags);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _dimmed.Dispose();
            _font.Dispose();
        }
        base.Dispose(disposing);
    }
}
