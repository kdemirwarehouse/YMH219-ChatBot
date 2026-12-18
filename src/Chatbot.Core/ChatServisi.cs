using System.Net.Http.Json;
using System.Text.Json;

namespace Chatbot.Core;

/// <summary>
/// Ollama ile konuşan, sohbet geçmişini kendi içinde tutan servis. UI'dan bağımsızdır.
/// </summary>
public sealed class ChatServisi
{
    public const string VarsayilanModel = "llama3.2:3b";
    public const string VarsayilanSistemTalimati =
        "Nesne Tabanlı Programlama dersi için yardımsever bir ders asistanısın, Türkçe cevap ver.";
    public static readonly Uri VarsayilanAdres = new("http://localhost:11434/api/chat");

    private readonly HttpClient http;
    private string model;
    private readonly Uri adres;
    private readonly TimeSpan zamanAsimi;
    private readonly double? sicaklik;

    // Geçmiş dışarıya kapalı: sadece bu sınıf ekler/siler (kapsülleme).
    private readonly List<Mesaj> gecmis = new();

    public ChatServisi(HttpClient http, string model = VarsayilanModel, Uri? adres = null, TimeSpan? zamanAsimi = null, double? sicaklik = null, string? sistemTalimati = null)
    {
        this.http = http ?? throw new ArgumentNullException(nameof(http));
        this.model = model;
        this.adres = adres ?? VarsayilanAdres;
        this.zamanAsimi = zamanAsimi ?? TimeSpan.FromSeconds(120);
        this.sicaklik = sicaklik;
        SistemTalimati = sistemTalimati;
    }

    /// <summary>Kullanılan model. Konuşma sürerken değiştirilebilir; geçmiş korunur.</summary>
    public string Model
    {
        get => model;
        set => model = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Model adı boş olamaz.", nameof(value))
            : value;
    }

    /// <summary>Geçmişin salt-okunur görünümü.</summary>
    public IReadOnlyList<Mesaj> Gecmis => gecmis.AsReadOnly();

    /// <summary>
    /// Botun rolünü belirleyen sistem talimatı. Geçmişin en başında "system" rolüyle tutulur
    /// (tek doğru kaynak: ayrı bir alan yok). null/boş verilirse talimat kaldırılır.
    /// </summary>
    public string? SistemTalimati
    {
        get => gecmis.Count > 0 && gecmis[0].Rol == Roller.Sistem ? gecmis[0].Icerik : null;
        set
        {
            var varMi = gecmis.Count > 0 && gecmis[0].Rol == Roller.Sistem;
            if (string.IsNullOrWhiteSpace(value))
            {
                if (varMi) gecmis.RemoveAt(0);
            }
            else if (varMi)
                gecmis[0] = new Mesaj(Roller.Sistem, value.Trim());
            else
                gecmis.Insert(0, new Mesaj(Roller.Sistem, value.Trim()));
        }
    }

    /// <summary>
    /// Geçmişi verilen mesajlarla değiştirir (dosyadan yükleme). Önce doğrular; geçersizse
    /// mevcut geçmişe dokunmaz. Sistem mesajı varsa yalnızca en başta olabilir.
    /// </summary>
    public void GecmisiYukle(IEnumerable<Mesaj> mesajlar)
    {
        ArgumentNullException.ThrowIfNull(mesajlar);
        var yeni = new List<Mesaj>();
        foreach (var m in mesajlar)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Icerik))
                throw new ChatServisiHatasi("Sohbet geçmişi yüklenemedi: boş içerikli mesaj var.");
            if (m.Rol is not (Roller.Kullanici or Roller.Asistan or Roller.Sistem))
                throw new ChatServisiHatasi($"Sohbet geçmişi yüklenemedi: bilinmeyen rol '{m.Rol}'.");
            if (m.Rol == Roller.Sistem && yeni.Count > 0)
                throw new ChatServisiHatasi("Sohbet geçmişi yüklenemedi: sistem mesajı en başta olmalı.");
            yeni.Add(new Mesaj(m.Rol, m.Icerik)); // kopya: dışarıdaki nesneyle bağ kalmasın
        }

        gecmis.Clear();
        gecmis.AddRange(yeni);
    }

    /// <summary>Konuşmayı siler, sistem talimatını korur.</summary>
    public void GecmisiTemizle() => gecmis.RemoveAll(m => m.Rol != Roller.Sistem);

    public async Task<string> MesajGonderAsync(string metin, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new ArgumentException("Mesaj boş olamaz.", nameof(metin));

        var kullaniciMesaji = new Mesaj(Roller.Kullanici, metin);
        gecmis.Add(kullaniciMesaji);

        // Zaman aşımını kullanıcının iptalinden ayırt edebilmek için ayrı bir kaynak kullanıyoruz.
        using var zamanAsimiKaynagi = CancellationTokenSource.CreateLinkedTokenSource(ct);
        zamanAsimiKaynagi.CancelAfter(zamanAsimi);

        try
        {
            var istek = new ChatIstegi { Model = model, Mesajlar = gecmis.ToArray(), Stream = false };
            if (sicaklik is double s)
                istek.Secenekler = new ChatSecenekleri { Sicaklik = s };

            using var cevap = await http.PostAsJsonAsync(adres, istek, zamanAsimiKaynagi.Token).ConfigureAwait(false);

            if (!cevap.IsSuccessStatusCode)
            {
                var govde = await cevap.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
                if (govde.Length > 200) govde = govde[..200];
                throw new ChatServisiHatasi(
                    $"Ollama hata döndürdü: {(int)cevap.StatusCode} {cevap.StatusCode}. Model yüklü mü? Ayrıntı: {govde}");
            }

            var sonuc = await cevap.Content.ReadFromJsonAsync<ChatCevabi>(zamanAsimiKaynagi.Token).ConfigureAwait(false);
            var icerik = sonuc?.Mesaj?.Icerik;
            if (icerik is null)
                throw new ChatServisiHatasi("Ollama'dan gelen cevap okunamadı (beklenen alan yok).");

            gecmis.Add(new Mesaj(Roller.Asistan, icerik));
            return icerik;
        }
        catch (Exception ex)
        {
            // Hata olursa kullanıcı mesajı geçmişte yarım kalmasın.
            gecmis.Remove(kullaniciMesaji);

            switch (ex)
            {
                case ChatServisiHatasi:
                    throw;
                case OperationCanceledException when ct.IsCancellationRequested:
                    throw; // kullanıcı kendisi iptal etti
                case OperationCanceledException:
                    throw new ChatServisiHatasi("Ollama zamanında cevap vermedi (zaman aşımı).", ex);
                case HttpRequestException:
                    throw new ChatServisiHatasi(
                        "Ollama'ya bağlanılamadı. Servisin çalıştığından emin olun (ollama serve).", ex);
                case JsonException:
                    throw new ChatServisiHatasi("Ollama'dan gelen cevap okunamadı (bozuk JSON).", ex);
                default:
                    throw;
            }
        }
    }
}
