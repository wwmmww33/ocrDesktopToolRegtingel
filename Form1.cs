using System.Text;
using System.Text.RegularExpressions;
using OCRSnip.UI;

namespace OCRSnip;

public partial class Form1 : Form
{
    private const int HotkeyId = 0x4F43;
    private const string HotkeyLabel = "Ctrl+Shift+O";

    private static readonly string[] LanguageCodes = { "ara+eng", "ara", "eng" };
    private static readonly Regex ArabicChars = new(@"[؀-ۿݐ-ݿﭐ-﷿ﹰ-﻿]", RegexOptions.Compiled);
    private static readonly Regex Words = new(@"\S+", RegexOptions.Compiled);

    private readonly OcrService _ocr = new(Path.Combine(AppContext.BaseDirectory, "tessdata"));
    private readonly AppSettings _settings = AppSettings.Load();
    private bool _busy;
    private bool _hotkeyRegistered;

    public Form1()
    {
        InitializeComponent();
        Icon = Theme.CreateAppIcon();

        segLanguage.Items = new[] { "عربي + إنجليزي", "عربي", "إنجليزي" };
        segLanguage.SelectedIndex = Math.Clamp(_settings.LanguageIndex, 0, LanguageCodes.Length - 1);
        segLanguage.SelectedIndexChanged += (_, _) =>
        {
            _settings.LanguageIndex = segLanguage.SelectedIndex;
            _settings.Save();
            WarmupCurrentLanguage();
        };

        btnCapture.Click += async (_, _) => await CaptureAsync();
        emptyState.Click += async (_, _) => await CaptureAsync();
        btnCopy.Click += (_, _) => CopyResult();
        btnSave.Click += (_, _) => SaveResult();
        btnClear.Click += (_, _) => ClearResult();
        btnTheme.Click += (_, _) => ToggleTheme();
        txtResult.TextChanged += (_, _) => UpdateTextState();

        toolTip.SetToolTip(btnCapture, $"التقاط منطقة من الشاشة ({HotkeyLabel})");
        toolTip.SetToolTip(btnCopy, "نسخ النص (Ctrl+Shift+C)");
        toolTip.SetToolTip(btnSave, "حفظ كملف نصي (Ctrl+S)");
        toolTip.SetToolTip(btnClear, "مسح النص");

        Theme.Set(_settings.Theme switch
        {
            "dark" => true,
            "light" => false,
            _ => Theme.SystemPrefersDark(),
        });
        ApplyTheme();
        UpdateTextState();
        WarmupCurrentLanguage();
    }

    private string CurrentLanguage => LanguageCodes[Math.Clamp(segLanguage.SelectedIndex, 0, LanguageCodes.Length - 1)];

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        statusBar.SetStatus(_hotkeyRegistered
            ? $"جاهز — اضغط {HotkeyLabel} للالتقاط من أي مكان"
            : $"جاهز (تعذّر تسجيل الاختصار {HotkeyLabel}؛ قد يكون مستخدماً من برنامج آخر)",
            _hotkeyRegistered ? StatusKind.Info : StatusKind.Warning);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _hotkeyRegistered = NativeMethods.RegisterHotKey(Handle, HotkeyId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT, (uint)Keys.O);
        NativeMethods.ApplyTitleBar(Handle, Theme.Current);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_hotkeyRegistered) NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        _hotkeyRegistered = false;
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY && (int)m.WParam == HotkeyId)
        {
            _ = CaptureAsync();
            return;
        }
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.S:
                SaveResult();
                return true;
            case Keys.Control | Keys.Shift | Keys.C:
                CopyResult();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _ocr.Dispose();
        base.OnFormClosed(e);
    }

    // ---------------------------------------------------------------- capture + OCR

    private async Task CaptureAsync()
    {
        if (_busy) return;
        _busy = true;

        Bitmap? shot;
        var restoreState = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
        try
        {
            Opacity = 0; // vanish instantly (no fade animation in the screenshot)
            Hide();
            await Task.Delay(200);
            shot = SnippingForm.Snip(Theme.Current.Accent);
        }
        catch (Exception ex)
        {
            shot = null;
            statusBar.SetStatus("تعذّر التقاط الشاشة: " + ex.Message, StatusKind.Error);
        }
        finally
        {
            Show();
            WindowState = restoreState;
            Opacity = 1;
            Activate();
        }

        if (shot is null)
        {
            _busy = false;
            statusBar.SetStatus("تم إلغاء التحديد", StatusKind.Info);
            return;
        }

        SetBusy(true);
        try
        {
            string lang = CurrentLanguage;
            string text = await Task.Run(() => _ocr.Recognize(shot, lang));
            ShowResult(text);
            if (text.Length == 0)
                statusBar.SetStatus("لم يُعثر على نص في المنطقة المحددة", StatusKind.Warning);
            else if (TrySetClipboard(text))
                statusBar.SetStatus("تم استخراج النص ونسخه إلى الحافظة", StatusKind.Success);
            else
                statusBar.SetStatus("تم استخراج النص، لكن تعذّر نسخه إلى الحافظة", StatusKind.Warning);
        }
        catch (Exception ex)
        {
            statusBar.SetStatus("خطأ في التعرف على النص: " + ex.Message, StatusKind.Error);
        }
        finally
        {
            shot.Dispose();
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        btnCapture.Enabled = !busy;
        segLanguage.Enabled = !busy;
        progress.Running = busy;
        if (busy) statusBar.SetStatus("جارٍ التعرف على النص…", StatusKind.Busy);
    }

    private void WarmupCurrentLanguage()
    {
        string lang = CurrentLanguage;
        Task.Run(() =>
        {
            try { _ocr.Warmup(lang); }
            catch { /* reported on the real OCR attempt */ }
        });
    }

    // ---------------------------------------------------------------- result actions

    private void ShowResult(string text)
    {
        // RightToLeft must be set before Text: changing it recreates the control handle.
        txtResult.RightToLeft = IsMostlyArabic(text) ? RightToLeft.Yes : RightToLeft.No;
        txtResult.Text = text;
        txtResult.SelectAll();
        txtResult.SelectionColor = Theme.Current.Text;
        txtResult.Select(0, 0);
        ShowEditor(true);
    }

    private static bool IsMostlyArabic(string text)
    {
        if (text.Length == 0) return true;
        int arabic = ArabicChars.Matches(text).Count;
        int latin = text.Count(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
        return arabic > 0 && arabic >= latin;
    }

    private void ShowEditor(bool show)
    {
        txtResult.Visible = show;
        emptyState.Visible = !show;
    }

    private void UpdateTextState()
    {
        string text = txtResult.Text;
        bool has = text.Length > 0;
        cardHeader.Meta = has ? $"{Words.Matches(text).Count} كلمة · {text.Count(c => !char.IsWhiteSpace(c))} حرف" : "";
        btnCopy.Enabled = has;
        btnSave.Enabled = has;
        btnClear.Enabled = has;
    }

    private static bool TrySetClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text.Replace("\n", "\r\n"));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void CopyResult()
    {
        if (txtResult.TextLength == 0) return;
        if (TrySetClipboard(txtResult.Text))
            statusBar.SetStatus("تم نسخ النص إلى الحافظة", StatusKind.Success);
        else
            statusBar.SetStatus("تعذّر الوصول إلى الحافظة، حاول مرة أخرى", StatusKind.Error);
    }

    private void SaveResult()
    {
        if (txtResult.TextLength == 0) return;
        using var dialog = new SaveFileDialog
        {
            Title = "حفظ النص",
            Filter = "ملف نصي (*.txt)|*.txt|كل الملفات (*.*)|*.*",
            FileName = $"OCR-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dialog.FileName, txtResult.Text.Replace("\n", Environment.NewLine), new UTF8Encoding(true));
            statusBar.SetStatus("تم الحفظ: " + Path.GetFileName(dialog.FileName), StatusKind.Success);
        }
        catch (Exception ex)
        {
            statusBar.SetStatus("تعذّر الحفظ: " + ex.Message, StatusKind.Error);
        }
    }

    private void ClearResult()
    {
        txtResult.Clear();
        ShowEditor(false);
        statusBar.SetStatus("تم مسح النص", StatusKind.Info);
    }

    // ---------------------------------------------------------------- theme

    private void ToggleTheme()
    {
        Theme.Set(!Theme.Current.IsDark);
        _settings.Theme = Theme.Current.IsDark ? "dark" : "light";
        _settings.Save();
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        var p = Theme.Current;
        SuspendLayout();
        BackColor = p.Bg;
        foreach (var c in new Control[] { header, toolbar, flowActions, flowTools, body, statusBar })
            c.BackColor = p.Bg;
        foreach (var c in new Control[] { cardHeader, progress, contentHost, emptyState })
            c.BackColor = p.Surface;

        txtResult.BackColor = p.Surface;
        txtResult.ForeColor = p.Text;
        int start = txtResult.SelectionStart, length = txtResult.SelectionLength;
        txtResult.SelectAll();
        txtResult.SelectionColor = p.Text;
        txtResult.Select(start, length);

        btnTheme.Glyph = p.IsDark ? Theme.GlyphSun : Theme.GlyphMoon;
        toolTip.SetToolTip(btnTheme, p.IsDark ? "الوضع الفاتح" : "الوضع الداكن");

        if (IsHandleCreated) NativeMethods.ApplyTitleBar(Handle, p);
        ResumeLayout(true);
        Invalidate(true);
    }
}
