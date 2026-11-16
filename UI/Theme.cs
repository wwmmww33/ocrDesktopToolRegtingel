using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace OCRSnip.UI;

public sealed record Palette(
    bool IsDark,
    Color Bg,
    Color Surface,
    Color Elevated,
    Color Track,
    Color Hover,
    Color Pressed,
    Color Border,
    Color Text,
    Color Muted,
    Color Accent,
    Color AccentHover,
    Color AccentPressed,
    Color OnAccent,
    Color Success,
    Color Warning,
    Color Danger);

public static class Theme
{
    public static readonly Palette Light = new(false,
        Bg: Hex("#F3F5F9"), Surface: Hex("#FFFFFF"), Elevated: Hex("#FFFFFF"), Track: Hex("#E8ECF2"),
        Hover: Hex("#E4E8EF"), Pressed: Hex("#D8DDE6"), Border: Hex("#DCE1E9"), Text: Hex("#161A22"),
        Muted: Hex("#667085"), Accent: Hex("#3B6CF6"), AccentHover: Hex("#2F5DE0"), AccentPressed: Hex("#2550C7"),
        OnAccent: Color.White, Success: Hex("#16A34A"), Warning: Hex("#D97706"), Danger: Hex("#DC2626"));

    public static readonly Palette Dark = new(true,
        Bg: Hex("#0E1015"), Surface: Hex("#171A21"), Elevated: Hex("#2C3240"), Track: Hex("#1C2029"),
        Hover: Hex("#252A35"), Pressed: Hex("#2E3442"), Border: Hex("#2A2F3A"), Text: Hex("#E9ECF2"),
        Muted: Hex("#8B94A7"), Accent: Hex("#5B83FF"), AccentHover: Hex("#7096FF"), AccentPressed: Hex("#4A72EE"),
        OnAccent: Color.White, Success: Hex("#34D399"), Warning: Hex("#FBBF24"), Danger: Hex("#F87171"));

    public static Palette Current { get; private set; } = Light;

    public static readonly string UiFamily = "Segoe UI";
    public static readonly string SemiboldFamily = FontExists("Segoe UI Semibold") ? "Segoe UI Semibold" : "Segoe UI";
    public static readonly string IconFamily = FontExists("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

    // Icon glyphs (Segoe Fluent Icons / MDL2 Assets)
    public const string GlyphCapture = "";
    public const string GlyphCopy = "";
    public const string GlyphSave = "";
    public const string GlyphClear = "";
    public const string GlyphMoon = "";
    public const string GlyphSun = "";
    public const string GlyphText = "";

    public static void Set(bool dark) => Current = dark ? Dark : Light;

    public static bool SystemPrefersDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return false;
        }
    }

    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t),
        (int)(a.B + (b.B - a.B) * t));

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f)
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

    /// <summary>The brand tile: rounded square with an accent gradient.</summary>
    public static void FillBrandTile(Graphics g, RectangleF rect, float radius, Palette p)
    {
        using var path = RoundRect(rect, radius);
        using var brush = new LinearGradientBrush(rect, p.Accent, Hex("#8B5CF6"), 45f);
        g.FillPath(brush, path);
    }

    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            FillBrandTile(g, new RectangleF(2, 2, 60, 60), 16, Light);
            using var font = new Font(IconFamily, 30, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(GlyphText, font, Brushes.White, new RectangleF(0, 2, 64, 64), sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    private static Color Hex(string html) => ColorTranslator.FromHtml(html);

    private static bool FontExists(string name)
    {
        try
        {
            using var fonts = new InstalledFontCollection();
            return fonts.Families.Any(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }
}
