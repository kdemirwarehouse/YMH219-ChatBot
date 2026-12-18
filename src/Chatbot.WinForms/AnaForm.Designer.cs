#nullable enable
namespace Chatbot.WinForms;

partial class AnaForm
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        rtbSohbet = new RichTextBox();
        lblDurum = new Label();
        txtMesaj = new TextBox();
        btnGonder = new Button();
        btnDurdur = new Button();
        pnlUst = new FlowLayoutPanel();
        lblModel = new Label();
        cmbModel = new ComboBox();
        btnTalimat = new Button();
        btnTemizle = new Button();
        btnKaydet = new Button();
        btnYukle = new Button();
        pnlUst.SuspendLayout();
        SuspendLayout();
        //
        // rtbSohbet
        //
        rtbSohbet.BackColor = SystemColors.Window;
        rtbSohbet.Dock = DockStyle.Fill;
        rtbSohbet.Font = new Font("Segoe UI", 10.5F);
        rtbSohbet.Name = "rtbSohbet";
        rtbSohbet.ReadOnly = true;
        rtbSohbet.TabStop = false;
        //
        // lblDurum
        //
        lblDurum.Dock = DockStyle.Bottom;
        lblDurum.Height = 24;
        lblDurum.ForeColor = Color.DimGray;
        lblDurum.Name = "lblDurum";
        lblDurum.Padding = new Padding(6, 4, 0, 0);
        lblDurum.Text = "";
        //
        // txtMesaj
        //
        txtMesaj.Dock = DockStyle.Bottom;
        txtMesaj.Font = new Font("Segoe UI", 10.5F);
        txtMesaj.Height = 70;
        txtMesaj.Multiline = true;
        txtMesaj.Name = "txtMesaj";
        txtMesaj.ScrollBars = ScrollBars.Vertical;
        txtMesaj.KeyDown += txtMesaj_KeyDown;
        //
        // btnGonder
        //
        btnGonder.Dock = DockStyle.Bottom;
        btnGonder.Height = 34;
        btnGonder.Name = "btnGonder";
        btnGonder.Text = "Gönder";
        btnGonder.UseVisualStyleBackColor = true;
        btnGonder.Click += btnGonder_Click;
        //
        // btnDurdur
        //
        btnDurdur.Dock = DockStyle.Bottom;
        btnDurdur.Height = 34;
        btnDurdur.Name = "btnDurdur";
        btnDurdur.Text = "Durdur";
        btnDurdur.UseVisualStyleBackColor = true;
        btnDurdur.Visible = false;
        btnDurdur.Click += btnDurdur_Click;
        //
        // pnlUst
        //
        pnlUst.AutoSize = true;
        pnlUst.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pnlUst.Dock = DockStyle.Top;
        pnlUst.Name = "pnlUst";
        pnlUst.Padding = new Padding(4);
        pnlUst.WrapContents = true;
        pnlUst.Controls.Add(lblModel);
        pnlUst.Controls.Add(cmbModel);
        pnlUst.Controls.Add(btnTalimat);
        pnlUst.Controls.Add(btnTemizle);
        pnlUst.Controls.Add(btnKaydet);
        pnlUst.Controls.Add(btnYukle);
        //
        // lblModel
        //
        lblModel.AutoSize = true;
        lblModel.Margin = new Padding(3, 8, 3, 0);
        lblModel.Name = "lblModel";
        lblModel.Text = "Model:";
        //
        // cmbModel
        //
        cmbModel.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbModel.Name = "cmbModel";
        cmbModel.Width = 200;
        cmbModel.SelectedIndexChanged += cmbModel_SelectedIndexChanged;
        //
        // btnTalimat
        //
        btnTalimat.AutoSize = true;
        btnTalimat.Name = "btnTalimat";
        btnTalimat.Text = "Sistem talimatı...";
        btnTalimat.UseVisualStyleBackColor = true;
        btnTalimat.Click += btnTalimat_Click;
        //
        // btnTemizle
        //
        btnTemizle.AutoSize = true;
        btnTemizle.Name = "btnTemizle";
        btnTemizle.Text = "Geçmişi temizle";
        btnTemizle.UseVisualStyleBackColor = true;
        btnTemizle.Click += btnTemizle_Click;
        //
        // btnKaydet
        //
        btnKaydet.AutoSize = true;
        btnKaydet.Name = "btnKaydet";
        btnKaydet.Text = "Kaydet...";
        btnKaydet.UseVisualStyleBackColor = true;
        btnKaydet.Click += btnKaydet_Click;
        //
        // btnYukle
        //
        btnYukle.AutoSize = true;
        btnYukle.Name = "btnYukle";
        btnYukle.Text = "Yükle...";
        btnYukle.UseVisualStyleBackColor = true;
        btnYukle.Click += btnYukle_Click;
        //
        // AnaForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(640, 520);
        // Dock sırası: sondan eklenen en dışta durur. Fill en önce eklenir.
        Controls.Add(rtbSohbet);
        Controls.Add(lblDurum);
        Controls.Add(txtMesaj);
        Controls.Add(btnGonder);
        Controls.Add(btnDurdur);
        Controls.Add(pnlUst);
        MinimumSize = new Size(360, 320);
        Name = "AnaForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 Chatbot";
        FormClosing += AnaForm_FormClosing;
        pnlUst.ResumeLayout(false);
        pnlUst.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private RichTextBox rtbSohbet = null!;
    private Label lblDurum = null!;
    private TextBox txtMesaj = null!;
    private Button btnGonder = null!;
    private Button btnDurdur = null!;
    private FlowLayoutPanel pnlUst = null!;
    private Label lblModel = null!;
    private ComboBox cmbModel = null!;
    private Button btnTalimat = null!;
    private Button btnTemizle = null!;
    private Button btnKaydet = null!;
    private Button btnYukle = null!;
}
