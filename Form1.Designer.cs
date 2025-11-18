namespace OCRSnip;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    private Button btnSelectArea;
    private ComboBox cmbLanguage;
    private TextBox txtResult;
    private Label lblLanguage;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        btnSelectArea = new Button();
        cmbLanguage = new ComboBox();
        txtResult = new TextBox();
        lblLanguage = new Label();
        SuspendLayout();
        btnSelectArea.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        btnSelectArea.Location = new System.Drawing.Point(20, 20);
        btnSelectArea.Name = "btnSelectArea";
        btnSelectArea.Size = new System.Drawing.Size(180, 35);
        btnSelectArea.TabIndex = 0;
        btnSelectArea.Text = "تحديد منطقة الشاشة";
        btnSelectArea.UseVisualStyleBackColor = true;
        btnSelectArea.Click += btnSelectArea_Click;
        lblLanguage.AutoSize = true;
        lblLanguage.Location = new System.Drawing.Point(220, 28);
        lblLanguage.Name = "lblLanguage";
        lblLanguage.Size = new System.Drawing.Size(76, 15);
        lblLanguage.Text = "اللغة:";
        cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbLanguage.Location = new System.Drawing.Point(300, 24);
        cmbLanguage.Name = "cmbLanguage";
        cmbLanguage.Size = new System.Drawing.Size(220, 23);
        cmbLanguage.TabIndex = 1;
        txtResult.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        txtResult.Location = new System.Drawing.Point(20, 70);
        txtResult.Multiline = true;
        txtResult.ScrollBars = ScrollBars.Vertical;
        txtResult.Name = "txtResult";
        txtResult.Size = new System.Drawing.Size(740, 360);
        txtResult.TabIndex = 2;
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        ClientSize = new System.Drawing.Size(800, 450);
        Controls.Add(btnSelectArea);
        Controls.Add(lblLanguage);
        Controls.Add(cmbLanguage);
        Controls.Add(txtResult);
        Name = "Form1";
        Text = "OCR Snip";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion
}
