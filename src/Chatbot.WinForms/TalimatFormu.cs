namespace Chatbot.WinForms;

/// <summary>Sistem talimatını düzenlemek için küçük diyalog penceresi.</summary>
public sealed class TalimatFormu : Form
{
    private readonly TextBox txtTalimat;

    public TalimatFormu(string? mevcut)
    {
        Text = "Sistem talimatı";
        ClientSize = new Size(480, 220);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        var aciklama = new Label
        {
            Text = "Botun rolünü yaz (boş bırakırsan talimat kaldırılır):",
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(6, 8, 0, 0),
        };
        txtTalimat = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = mevcut ?? "",
        };
        var btnTamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Width = 90 };
        var btnIptal = new Button { Text = "İptal", DialogResult = DialogResult.Cancel, Width = 90 };
        var alt = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 40,
            Padding = new Padding(4),
        };
        alt.Controls.Add(btnIptal);
        alt.Controls.Add(btnTamam);

        Controls.Add(txtTalimat);
        Controls.Add(aciklama);
        Controls.Add(alt);
        AcceptButton = btnTamam;
        CancelButton = btnIptal;
    }

    public string Talimat => txtTalimat.Text;
}
