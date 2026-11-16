#nullable disable
using OCRSnip.UI;

namespace OCRSnip;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;

    private HeaderBar header;
    private ModernButton btnTheme;
    private Panel toolbar;
    private FlowLayoutPanel flowActions;
    private FlowLayoutPanel flowTools;
    private ModernButton btnCapture;
    private SegmentedControl segLanguage;
    private ModernButton btnCopy;
    private ModernButton btnSave;
    private ModernButton btnClear;
    private Panel body;
    private CardPanel card;
    private CardHeader cardHeader;
    private ProgressLine progress;
    private Panel contentHost;
    private PlainRichTextBox txtResult;
    private EmptyState emptyState;
    private StatusBar statusBar;
    private ToolTip toolTip;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Layout

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        toolTip = new ToolTip(components);
        header = new HeaderBar();
        btnTheme = new ModernButton();
        toolbar = new Panel();
        flowActions = new FlowLayoutPanel();
        flowTools = new FlowLayoutPanel();
        btnCapture = new ModernButton();
        segLanguage = new SegmentedControl();
        btnCopy = new ModernButton();
        btnSave = new ModernButton();
        btnClear = new ModernButton();
        body = new Panel();
        card = new CardPanel();
        cardHeader = new CardHeader();
        progress = new ProgressLine();
        contentHost = new Panel();
        txtResult = new PlainRichTextBox();
        emptyState = new EmptyState();
        statusBar = new StatusBar();
        SuspendLayout();

        // header
        header.Dock = DockStyle.Top;
        header.Height = 78;
        header.Padding = new Padding(22, 0, 22, 0);
        header.Title = "OCR Snip";
        header.Subtitle = "استخراج النص من أي مكان على الشاشة";
        btnTheme.Variant = ButtonVariant.Ghost;
        btnTheme.Size = new Size(40, 40);
        btnTheme.Glyph = Theme.GlyphMoon;
        header.Controls.Add(btnTheme);
        header.LeftAccessory = btnTheme;

        // toolbar: primary action + language on the right, text tools on the left
        toolbar.Dock = DockStyle.Top;
        toolbar.Height = 58;
        toolbar.Padding = new Padding(22, 4, 22, 10);

        flowActions.Dock = DockStyle.Right;
        flowActions.AutoSize = true;
        flowActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flowActions.FlowDirection = FlowDirection.RightToLeft;
        flowActions.WrapContents = false;
        flowActions.Margin = Padding.Empty;
        flowActions.Padding = Padding.Empty;

        btnCapture.Variant = ButtonVariant.Primary;
        btnCapture.Text = "التقاط منطقة";
        btnCapture.Glyph = Theme.GlyphCapture;
        btnCapture.Font = new Font(Theme.SemiboldFamily, 10.5F);
        btnCapture.Size = new Size(172, 44);
        btnCapture.Margin = Padding.Empty;

        segLanguage.Size = new Size(300, 44);
        segLanguage.Margin = new Padding(0, 0, 12, 0);

        flowActions.Controls.Add(btnCapture);
        flowActions.Controls.Add(segLanguage);

        flowTools.Dock = DockStyle.Left;
        flowTools.AutoSize = true;
        flowTools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flowTools.FlowDirection = FlowDirection.LeftToRight;
        flowTools.WrapContents = false;
        flowTools.Margin = Padding.Empty;
        flowTools.Padding = Padding.Empty;

        foreach (var (button, text, glyph) in new[]
                 {
                     (btnClear, "مسح", Theme.GlyphClear),
                     (btnSave, "حفظ", Theme.GlyphSave),
                     (btnCopy, "نسخ", Theme.GlyphCopy),
                 })
        {
            button.Variant = ButtonVariant.Ghost;
            button.Text = text;
            button.Glyph = glyph;
            button.Size = new Size(84, 44);
            button.Margin = new Padding(0, 0, 4, 0);
            flowTools.Controls.Add(button);
        }

        toolbar.Controls.Add(flowTools);
        toolbar.Controls.Add(flowActions);

        // result card
        body.Dock = DockStyle.Fill;
        body.Padding = new Padding(22, 0, 22, 16);

        card.Dock = DockStyle.Fill;
        card.Padding = new Padding(14, 4, 14, 14);

        cardHeader.Dock = DockStyle.Top;
        cardHeader.Height = 46;
        cardHeader.Title = "النص المستخرج";

        progress.Dock = DockStyle.Top;
        progress.Height = 3;

        contentHost.Dock = DockStyle.Fill;
        contentHost.Padding = new Padding(6, 12, 6, 0);

        txtResult.Dock = DockStyle.Fill;
        txtResult.BorderStyle = BorderStyle.None;
        txtResult.Font = new Font(Theme.UiFamily, 12F);
        txtResult.RightToLeft = RightToLeft.Yes;
        txtResult.DetectUrls = false;
        txtResult.ScrollBars = RichTextBoxScrollBars.Vertical;
        txtResult.Visible = false;

        emptyState.Dock = DockStyle.Fill;
        emptyState.Title = "ابدأ بالتقاط جزء من الشاشة";
        emptyState.Hint = "اضغط «التقاط منطقة» أو Ctrl+Shift+O من أي مكان، ثم اسحب لتحديد النص. سيُنسخ الناتج تلقائياً إلى الحافظة.";

        contentHost.Controls.Add(txtResult);
        contentHost.Controls.Add(emptyState);
        card.Controls.Add(contentHost);
        card.Controls.Add(progress);
        card.Controls.Add(cardHeader);
        body.Controls.Add(card);

        // status bar
        statusBar.Dock = DockStyle.Bottom;
        statusBar.Height = 34;
        statusBar.Padding = new Padding(22, 0, 22, 0);
        statusBar.Footer = "///ARAJHI@2025";

        // form (docking runs from the last-added control backwards)
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(920, 600);
        MinimumSize = new Size(860, 520);
        Font = new Font(Theme.UiFamily, 10F);
        Controls.Add(body);
        Controls.Add(toolbar);
        Controls.Add(header);
        Controls.Add(statusBar);
        KeyPreview = true;
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "OCR Snip";
        ResumeLayout(false);
    }

    #endregion
}
