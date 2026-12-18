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
        MinimumSize = new Size(360, 320);
        Name = "AnaForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 Chatbot";
        FormClosing += AnaForm_FormClosing;
        ResumeLayout(false);
    }

    #endregion

    private RichTextBox rtbSohbet = null!;
    private Label lblDurum = null!;
    private TextBox txtMesaj = null!;
    private Button btnGonder = null!;
}
