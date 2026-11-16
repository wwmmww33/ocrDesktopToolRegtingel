using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Tesseract;
using ImageFormat = System.Drawing.Imaging.ImageFormat;

namespace OCRSnip;

/// <summary>
/// Wraps Tesseract: keeps one engine per language (loading traineddata is slow),
/// and preprocesses screen captures (upscale, grayscale, invert dark backgrounds).
/// </summary>
public sealed class OcrService : IDisposable
{
    private const long MaxPixels = 24_000_000;
    private static readonly Regex ExtraBlankLines = new(@"\n{3,}", RegexOptions.Compiled);

    // Invisible bidi controls (LRM/RLM, embeddings/overrides, isolates) that Tesseract
    // wraps around Latin words in Arabic text; they break search/paste in other apps.
    private static readonly Regex BidiMarks = new("[‎‏؜‪-‮⁦-⁩]", RegexOptions.Compiled);

    private readonly string _dataPath;
    private readonly Dictionary<string, TesseractEngine> _engines = new();
    private readonly object _gate = new();
    private bool _disposed;

    public OcrService(string dataPath) => _dataPath = dataPath;

    /// <summary>Loads the engine for a language ahead of time so the first capture is fast.</summary>
    public void Warmup(string language)
    {
        lock (_gate)
        {
            if (!_disposed) GetEngine(language);
        }
    }

    public string Recognize(Bitmap image, string language)
    {
        byte[] png;
        using (var prepared = Preprocess(image))
        using (var ms = new MemoryStream())
        {
            prepared.Save(ms, ImageFormat.Png);
            png = ms.ToArray();
        }

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var engine = GetEngine(language);
            using var pix = Pix.LoadFromMemory(png);
            using var page = engine.Process(pix);
            return Clean(page.GetText());
        }
    }

    private TesseractEngine GetEngine(string language)
    {
        if (_engines.TryGetValue(language, out var engine)) return engine;
        engine = new TesseractEngine(_dataPath, language, EngineMode.Default);
        _engines[language] = engine;
        return engine;
    }

    internal static Bitmap Preprocess(Bitmap source)
    {
        Color border = AverageBorderColor(source);
        bool darkBackground = Luminance(border.R, border.G, border.B) < 110;

        // Screen text is small; Tesseract works best on larger glyphs.
        int scale = 3;
        while (scale > 1 && (long)source.Width * source.Height * scale * scale > MaxPixels) scale--;
        int pad = 10 * scale;

        var result = new Bitmap(source.Width * scale + pad * 2, source.Height * scale + pad * 2, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(result))
        {
            g.Clear(border);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            using var attrs = new ImageAttributes();
            attrs.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(source, new Rectangle(pad, pad, source.Width * scale, source.Height * scale),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attrs);
        }

        ToGrayscale(result, invert: darkBackground);
        return result;
    }

    internal static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        text = BidiMarks.Replace(text, "");
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(l => l.TrimEnd());
        return ExtraBlankLines.Replace(string.Join('\n', lines), "\n\n").Trim();
    }

    private static int Luminance(int r, int g, int b) => (r * 299 + g * 587 + b * 114) / 1000;

    private static Color AverageBorderColor(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            var buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            long r = 0, g = 0, b = 0, n = 0;
            void Add(int x, int y)
            {
                int i = y * stride + x * 3;
                b += buf[i]; g += buf[i + 1]; r += buf[i + 2]; n++;
            }
            for (int x = 0; x < w; x++) { Add(x, 0); Add(x, h - 1); }
            for (int y = 1; y < h - 1; y++) { Add(0, y); Add(w - 1, y); }
            return n == 0 ? Color.White : Color.FromArgb((int)(r / n), (int)(g / n), (int)(b / n));
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static void ToGrayscale(Bitmap bmp, bool invert)
    {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            var buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int i = row + x * 3;
                    int l = Luminance(buf[i + 2], buf[i + 1], buf[i]);
                    if (invert) l = 255 - l;
                    buf[i] = buf[i + 1] = buf[i + 2] = (byte)l;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var engine in _engines.Values) engine.Dispose();
            _engines.Clear();
        }
    }
}
