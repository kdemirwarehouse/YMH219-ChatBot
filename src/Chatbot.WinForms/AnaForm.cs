using Chatbot.Core;

namespace Chatbot.WinForms;

/// <summary>
/// İnce arayüz katmanı: kullanıcı girdisini alır, ChatServisi'ne iletir, sonucu gösterir.
/// Sohbet mantığı (geçmiş, HTTP, hata türleri) burada değil, Chatbot.Core'dadır.
/// </summary>
public partial class AnaForm : Form
{
    private readonly ChatServisi servis;
    private readonly CancellationTokenSource kapanisIptali = new();
    private bool mesgul;

    public AnaForm(ChatServisi servis)
    {
        this.servis = servis;
        InitializeComponent();
        txtMesaj.Select();
    }

    // Enter gönderir, Shift+Enter alt satıra geçer.
    private void txtMesaj_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true; // satır sonu karakteri kutuya yazılmasın
            btnGonder.PerformClick();
        }
    }

    private async void btnGonder_Click(object? sender, EventArgs e)
    {
        // async void yalnızca olay yöneticilerinde kullanılır; içeride yakalanmayan hata
        // uygulamayı çökertir, bu yüzden her şey try/catch içinde.
        var metin = txtMesaj.Text.Trim();
        if (metin.Length == 0 || mesgul)
            return;

        MesgulYap(true);
        MesajEkle("Sen", metin, Color.RoyalBlue);
        txtMesaj.Clear();

        try
        {
            // await'e gelince bu metot durur ve kontrol arayüz iş parçacığına (UI thread) döner;
            // pencere çizilmeye ve tepki vermeye devam eder. Cevap gelince metot kaldığı yerden sürer.
            var cevap = await servis.MesajGonderAsync(metin, kapanisIptali.Token);
            MesajEkle("Bot", cevap, Color.SeaGreen);
        }
        catch (ChatServisiHatasi ex)
        {
            HataGoster(ex.Message);
            txtMesaj.Text = metin; // servis mesajı geçmişten geri aldı; kullanıcı tekrar deneyebilsin
        }
        catch (OperationCanceledException)
        {
            // form kapanırken iptal edildi; yapılacak bir şey yok
        }
        catch (Exception ex)
        {
            HataGoster($"Beklenmeyen bir hata oluştu: {ex.Message}");
            txtMesaj.Text = metin;
        }
        finally
        {
            if (!IsDisposed)
                MesgulYap(false);
        }
    }

    private void MesgulYap(bool deger)
    {
        mesgul = deger;
        btnGonder.Enabled = !deger;
        txtMesaj.Enabled = !deger;
        lblDurum.Text = deger ? "Bot yazıyor..." : "";
        if (!deger)
            txtMesaj.Focus(); // Enabled=false odağı almıştı; geri ver
    }

    private void MesajEkle(string kim, string metin, Color renk)
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionFont = new Font(rtbSohbet.Font, FontStyle.Bold);
        rtbSohbet.SelectionColor = renk;
        rtbSohbet.AppendText($"{kim}: ");
        rtbSohbet.SelectionFont = rtbSohbet.Font;
        rtbSohbet.SelectionColor = rtbSohbet.ForeColor;
        rtbSohbet.AppendText(metin + Environment.NewLine + Environment.NewLine);
        rtbSohbet.ScrollToCaret();
    }

    private void HataGoster(string mesaj)
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionColor = Color.Firebrick;
        rtbSohbet.AppendText($"⚠ {mesaj}{Environment.NewLine}{Environment.NewLine}");
        rtbSohbet.SelectionColor = rtbSohbet.ForeColor;
        rtbSohbet.ScrollToCaret();
    }

    private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e) => kapanisIptali.Cancel();
}
