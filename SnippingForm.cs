using System.Drawing.Drawing2D;

namespace OCRSnip;

public class SnippingForm : Form
{
    private bool _dragging;
    private Point _startPoint;
    private Rectangle _selection;

    public Rectangle SelectedRectangle => _selection;

    public SnippingForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen.Bounds;
        BackColor = Color.Black;
        Opacity = 0.2;
        TopMost = true;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _startPoint = e.Location;
            _selection = Rectangle.Empty;
        }
        else if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            int x = Math.Min(e.X, _startPoint.X);
            int y = Math.Min(e.Y, _startPoint.Y);
            int w = Math.Abs(e.X - _startPoint.X);
            int h = Math.Abs(e.Y - _startPoint.Y);
            _selection = new Rectangle(x, y, w, h);
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            if (_selection.Width > 0 && _selection.Height > 0)
            {
                DialogResult = DialogResult.OK;
            }
            Close();
        }
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_selection.Width > 0 && _selection.Height > 0)
        {
            using var pen = new Pen(Color.White, 2);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawRectangle(pen, _selection);
        }
    }

    public static Rectangle? Snip()
    {
        using var snip = new SnippingForm();
        var result = snip.ShowDialog();
        if (result == DialogResult.OK)
        {
            // تحويل إحداثيات النموذج (كامل الشاشة) لإحداثيات الشاشة المطلقة
            var screenOrigin = snip.Bounds.Location; // غالبًا (0,0)
            var rect = snip.SelectedRectangle;
            rect.Offset(screenOrigin);
            return rect;
        }
        return null;
    }
}