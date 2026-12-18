using Chatbot.Core;

namespace Chatbot.WinForms;

/// <summary>
/// İnce arayüz katmanı: kullanıcı girdisini alır, ChatServisi'ne iletir, sonucu gösterir.
/// Sohbet mantığı (geçmiş, HTTP, hata türleri) burada değil, Chatbot.Core'dadır.
/// </summary>
public partial class AnaForm : Form
{
    private readonly ChatServisi servis;
    private readonly ModelListesiServisi modelListesi;
    private readonly AyarDeposu ayarDeposu;
    private readonly CancellationTokenSource kapanisIptali = new();
    private bool mesgul;
    private CancellationTokenSource? istekIptali; // o anki isteği 'Durdur' ile iptal etmek için

    public AnaForm(ChatServisi servis, ModelListesiServisi modelListesi, AyarDeposu ayarDeposu)
    {
        this.servis = servis;
        this.modelListesi = modelListesi;
        this.ayarDeposu = ayarDeposu;
        InitializeComponent();
        txtMesaj.Select();
        Shown += async (_, _) => await ModelleriYukleAsync();
    }

    // Yüklü modelleri Ollama'dan alır. Alınamazsa varsayılan modelle devam eder, çökmez.
    private async Task ModelleriYukleAsync()
    {
        IReadOnlyList<string> modeller;
        try
        {
            modeller = await modelListesi.ModelleriGetirAsync(kapanisIptali.Token);
            if (modeller.Count == 0)
                throw new ChatServisiHatasi("Ollama'da yüklü model bulunamadı.");
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            modeller = new[] { servis.Model };
            DurumYaz($"{ex.Message} Varsayılan model ({servis.Model}) kullanılıyor.");
        }

        cmbModel.SelectedIndexChanged -= cmbModel_SelectedIndexChanged;
        cmbModel.Items.Clear();
        foreach (var ad in modeller) cmbModel.Items.Add(ad);
        var secili = cmbModel.Items.IndexOf(servis.Model);
        cmbModel.SelectedIndex = secili >= 0 ? secili : 0;
        cmbModel.SelectedIndexChanged += cmbModel_SelectedIndexChanged;
        servis.Model = (string)cmbModel.SelectedItem!;
    }

    private void cmbModel_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cmbModel.SelectedItem is string ad)
        {
            servis.Model = ad;
            DurumYaz($"Model: {ad}");
            _ = AyarlariKaydetAsync();
        }
    }

    private void btnTalimat_Click(object? sender, EventArgs e)
    {
        using var diyalog = new TalimatFormu(servis.SistemTalimati);
        if (diyalog.ShowDialog(this) == DialogResult.OK)
        {
            servis.SistemTalimati = diyalog.Talimat;
            DurumYaz(servis.SistemTalimati is null ? "Sistem talimatı kaldırıldı." : "Sistem talimatı güncellendi.");
            _ = AyarlariKaydetAsync();
        }
    }

    private const string DosyaFiltresi = "Sohbet dosyası (*.json)|*.json|Tüm dosyalar (*.*)|*.*";

    private async void btnKaydet_Click(object? sender, EventArgs e)
    {
        using var diyalog = new SaveFileDialog
        {
            Filter = DosyaFiltresi,
            FileName = $"sohbet-{DateTime.Now:yyyyMMdd-HHmm}.json",
            DefaultExt = "json",
        };
        if (diyalog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            await SohbetDosyasi.KaydetAsync(diyalog.FileName, servis.Gecmis, servis.Model);
            DurumYaz($"Sohbet kaydedildi: {Path.GetFileName(diyalog.FileName)}");
        }
        catch (Exception ex)
        {
            HataGoster(ex is ChatServisiHatasi ? ex.Message : $"Kaydedilemedi: {ex.Message}");
        }
    }

    private async void btnYukle_Click(object? sender, EventArgs e)
    {
        using var diyalog = new OpenFileDialog { Filter = DosyaFiltresi, CheckFileExists = true };
        if (diyalog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            // Önce dosyayı oku ve doğrula; hata olursa mevcut sohbet olduğu gibi kalır.
            var kayit = await SohbetDosyasi.YukleKayitAsync(diyalog.FileName);
            servis.GecmisiYukle(kayit.Mesajlar);
            SohbetiYenidenCiz();

            // Sohbet hangi modelle kaydedildiyse, yüklüyse ona geri dönülür.
            var modelNotu = "";
            if (kayit.Model is not null)
            {
                var sira = cmbModel.Items.IndexOf(kayit.Model);
                if (sira >= 0) cmbModel.SelectedIndex = sira;
                else modelNotu = $" (kaydedildiği model '{kayit.Model}' yüklü değil, {servis.Model} ile devam ediliyor)";
            }
            DurumYaz($"Sohbet yüklendi: {Path.GetFileName(diyalog.FileName)}{modelNotu}");
        }
        catch (Exception ex)
        {
            HataGoster(ex is ChatServisiHatasi ? ex.Message : $"Yüklenemedi: {ex.Message}");
        }
    }

    // Geçmişteki mesajları (sistem talimatı hariç) ekrana yeniden yazar.
    private void SohbetiYenidenCiz()
    {
        rtbSohbet.Clear();
        foreach (var m in servis.Gecmis)
        {
            if (m.Rol == Roller.Kullanici) MesajEkle("Sen", m.Icerik, Color.RoyalBlue);
            else if (m.Rol == Roller.Asistan) MesajEkle("Bot", m.Icerik, Color.SeaGreen);
        }
    }

    private void btnTemizle_Click(object? sender, EventArgs e) => SohbetiTemizle();

    // Servis geçmişi temizler (sistem talimatını korur); form sadece görünümü boşaltır.
    private void SohbetiTemizle()
    {
        servis.GecmisiTemizle();
        rtbSohbet.Clear();
        DurumYaz(servis.SistemTalimati is null
            ? "Geçmiş temizlendi."
            : "Geçmiş temizlendi (sistem talimatı korundu).");
        txtMesaj.Focus();
    }

    // Seçili model ve talimat bir sonraki açılışta hatırlansın. Başarısızlık sohbeti engellemez.
    private async Task AyarlariKaydetAsync()
    {
        try
        {
            await ayarDeposu.KaydetAsync(new KullaniciAyarlari
            {
                Model = servis.Model,
                SistemTalimati = servis.SistemTalimati ?? "", // boş metin: talimat bilerek kaldırıldı
            });
        }
        catch (ChatServisiHatasi ex)
        {
            if (!IsDisposed) DurumYaz(ex.Message);
        }
    }

    private void DurumYaz(string metin) => lblDurum.Text = metin;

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

        // "/temizle" bir komuttur: modele gönderilmez, geçmişi temizler.
        if (metin.Equals("/temizle", StringComparison.OrdinalIgnoreCase))
        {
            txtMesaj.Clear();
            SohbetiTemizle();
            return;
        }
        MesgulYap(true);
        MesajEkle("Sen", metin, Color.RoyalBlue);
        txtMesaj.Clear();

        // Form kapanınca da, Durdur'a basılınca da bu istek iptal edilir.
        using var iptal = CancellationTokenSource.CreateLinkedTokenSource(kapanisIptali.Token);
        istekIptali = iptal;
        try
        {
            // Progress<T>, Report'u arayüz iş parçacığına (UI thread) taşır; parçalar geldikçe
            // doğrudan sohbet alanına yazabiliriz.
            BotCevabiBaslat();
            var ilerleme = new Progress<string>(BotCevabinaEkle);

            // await'e gelince bu metot durur ve kontrol arayüz iş parçacığına döner; pencere çizilmeye
            // ve tepki vermeye devam eder. Cevap parça parça gelir, bitince metot kaldığı yerden sürer.
            await servis.MesajGonderAkisliAsync(metin, ilerleme, iptal.Token);
            BotCevabiBitir();
        }
        catch (ChatServisiHatasi ex)
        {
            BotCevabiBitir();
            HataGoster(ex.Message);
            txtMesaj.Text = metin; // servis mesajı geçmişten geri aldı; kullanıcı tekrar deneyebilsin
        }
        catch (OperationCanceledException)
        {
            // Durdur'a basıldı (ya da form kapanıyor). Servis bu mesajı geçmişten geri aldı.
            if (!IsDisposed)
            {
                BotCevabiBitir();
                HataGoster("Durduruldu. Bu mesaj geçmişe eklenmedi.");
                txtMesaj.Text = metin;
            }
        }
        catch (Exception ex)
        {
            BotCevabiBitir();
            HataGoster($"Beklenmeyen bir hata oluştu: {ex.Message}");
            txtMesaj.Text = metin;
        }
        finally
        {
            istekIptali = null;
            if (!IsDisposed)
                MesgulYap(false);
        }
    }

    private void btnDurdur_Click(object? sender, EventArgs e) => istekIptali?.Cancel();

    private void MesgulYap(bool deger)
    {
        mesgul = deger;
        btnGonder.Enabled = !deger;
        btnGonder.Visible = !deger; // istek sürerken aynı yerde 'Durdur' görünür
        btnDurdur.Visible = deger;
        txtMesaj.Enabled = !deger;
        cmbModel.Enabled = !deger;
        btnTalimat.Enabled = !deger;
        btnTemizle.Enabled = !deger;
        btnKaydet.Enabled = !deger;
        btnYukle.Enabled = !deger;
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

    private bool botSatiriAcik;

    // "Bot: " önekini yazar; cevap parçaları bunun hemen arkasına eklenir.
    private void BotCevabiBaslat()
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionFont = new Font(rtbSohbet.Font, FontStyle.Bold);
        rtbSohbet.SelectionColor = Color.SeaGreen;
        rtbSohbet.AppendText("Bot: ");
        rtbSohbet.SelectionFont = rtbSohbet.Font;
        rtbSohbet.SelectionColor = rtbSohbet.ForeColor;
        botSatiriAcik = true;
    }

    private void BotCevabinaEkle(string parca)
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionColor = rtbSohbet.ForeColor;
        rtbSohbet.AppendText(parca);
        rtbSohbet.ScrollToCaret();
    }

    private void BotCevabiBitir()
    {
        if (!botSatiriAcik)
            return;
        botSatiriAcik = false;
        rtbSohbet.AppendText(Environment.NewLine + Environment.NewLine);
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
