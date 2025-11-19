namespace OCRSnip;

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();
        cmbLanguage.Items.AddRange(new object[] {
            "العربية + الإنجليزية",
            "العربية",
            "الإنجليزية"
        });
        cmbLanguage.SelectedIndex = 1;
    }

    private async void btnSelectArea_Click(object? sender, EventArgs e)
    {
        var oldOpacity = Opacity;
        var oldState = WindowState;
        Hide();
        Opacity = 0;
        WindowState = FormWindowState.Minimized;
        Application.DoEvents();
        await Task.Delay(150);
        try
        {
            var rect = SnippingForm.Snip();
            if (rect.HasValue && rect.Value.Width > 0 && rect.Value.Height > 0)
            {
                using var bmp = new Bitmap(rect.Value.Width, rect.Value.Height);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(rect.Value.Location, Point.Empty, rect.Value.Size);
                }
                string text = PerformOcr(bmp);
                txtResult.Text = text;
                try { Clipboard.SetText(text ?? string.Empty); } catch { }
            }
        }
        finally
        {
            Opacity = oldOpacity;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }
    }

    private string PerformOcr(Bitmap bitmap)
    {
        string lang = cmbLanguage.SelectedIndex switch
        {
            1 => "ara",
            2 => "eng",
            _ => "ara+eng"
        };
        string tessPath = Path.Combine(AppContext.BaseDirectory, "tessdata");
        try
        {
            using var engine = new Tesseract.TesseractEngine(tessPath, lang, Tesseract.EngineMode.Default);
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            using var pix = Tesseract.Pix.LoadFromMemory(ms.ToArray());
            using var page = engine.Process(pix);
            return page.GetText();
        }
        catch (Exception ex)
        {
            return $"خطأ في OCR: {ex.Message}";
        }
    }
}
