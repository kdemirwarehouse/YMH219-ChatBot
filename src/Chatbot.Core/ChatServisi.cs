using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Chatbot.Core;

/// <summary>
/// Ollama ile konuşan, sohbet geçmişini kendi içinde tutan servis. UI'dan bağımsızdır.
/// </summary>
public sealed class ChatServisi
{
    public const string VarsayilanModel = "llama3.2:3b";
    /// <summary>Modele her istekte gönderilen en fazla konuşma mesajı sayısı (sistem talimatı hariç).</summary>
    public const int VarsayilanEnFazlaMesaj = 40;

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

    public ChatServisi(HttpClient http, string model = VarsayilanModel, Uri? adres = null, TimeSpan? zamanAsimi = null, double? sicaklik = null, string? sistemTalimati = null, int enFazlaMesaj = VarsayilanEnFazlaMesaj)
    {
        this.http = http ?? throw new ArgumentNullException(nameof(http));
        this.model = model;
        this.adres = adres ?? VarsayilanAdres;
        this.zamanAsimi = zamanAsimi ?? TimeSpan.FromSeconds(120);
        this.sicaklik = sicaklik;
        SistemTalimati = sistemTalimati;
        EnFazlaMesaj = enFazlaMesaj;
    }

    /// <summary>Kullanılan model. Konuşma sürerken değiştirilebilir; geçmiş korunur.</summary>
    public string Model
    {
        get => model;
        set => model = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Model adı boş olamaz.", nameof(value))
            : value;
    }

    private int enFazlaMesaj;

    /// <summary>
    /// Modele her istekte gönderilecek en fazla konuşma mesajı sayısı (sistem talimatı bunun dışındadır).
    /// Sohbet uzadıkça istek büyümesin, cevaplar yavaşlamasın ve modelin bağlam sınırı aşılmasın diye
    /// yalnızca en son mesajlar gönderilir. Tam geçmiş (<see cref="Gecmis"/>) silinmez.
    /// </summary>
    public int EnFazlaMesaj
    {
        get => enFazlaMesaj;
        set => enFazlaMesaj = value >= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "En az 1 mesaj gönderilmelidir.");
    }

    // Sistem talimatı + son N konuşma mesajı. Pencere yarım bir tur ile başlamasın diye baştaki
    // "assistant" mesajı (sorusu pencerenin dışında kalmış cevap) atılır.
    private Mesaj[] IstekMesajlari()
    {
        var sistem = gecmis.Count > 0 && gecmis[0].Rol == Roller.Sistem ? gecmis[0] : null;
        var konusma = gecmis.Where(m => m.Rol != Roller.Sistem).ToList();

        var baslangic = Math.Max(0, konusma.Count - enFazlaMesaj);
        while (baslangic < konusma.Count - 1 && konusma[baslangic].Rol == Roller.Asistan)
            baslangic++;

        var sonuc = new List<Mesaj>();
        if (sistem is not null) sonuc.Add(sistem);
        sonuc.AddRange(konusma.Skip(baslangic));
        return [.. sonuc];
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

    /// <summary>Mesajı gönderir, cevabın tamamı hazır olunca döndürür.</summary>
    public Task<string> MesajGonderAsync(string metin, CancellationToken ct = default) =>
        GonderAsync(metin, null, ct);

    /// <summary>
    /// Mesajı gönderir ve cevabı parça parça (akış / stream) alır. Her parça geldikçe
    /// <paramref name="ilerleme"/> çağrılır; cevabın tamamı da sonunda döndürülür.
    /// Zaman aşımı, parçalar arasındaki sessizlik süresidir (her parçada sıfırlanır).
    /// </summary>
    public Task<string> MesajGonderAkisliAsync(string metin, IProgress<string> ilerleme, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ilerleme);
        return GonderAsync(metin, ilerleme, ct);
    }

    private async Task<string> GonderAsync(string metin, IProgress<string>? ilerleme, CancellationToken ct)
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
            var istek = new ChatIstegi { Model = model, Mesajlar = IstekMesajlari(), Stream = ilerleme is not null };
            if (sicaklik is double s)
                istek.Secenekler = new ChatSecenekleri { Sicaklik = s };

            using var mesaj = new HttpRequestMessage(HttpMethod.Post, adres) { Content = JsonContent.Create(istek) };
            // Akışta başlıklar gelir gelmez dönmeli; gövdeyi parça parça okuyacağız.
            using var cevap = await http.SendAsync(mesaj, HttpCompletionOption.ResponseHeadersRead, zamanAsimiKaynagi.Token)
                .ConfigureAwait(false);

            if (!cevap.IsSuccessStatusCode)
            {
                var govde = await cevap.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
                if (govde.Length > 200) govde = govde[..200];
                throw new ChatServisiHatasi(
                    $"Ollama hata döndürdü: {(int)cevap.StatusCode} {cevap.StatusCode}. Model yüklü mü? Ayrıntı: {govde}");
            }

            string icerik;
            if (ilerleme is null)
            {
                var sonuc = await cevap.Content.ReadFromJsonAsync<ChatCevabi>(zamanAsimiKaynagi.Token).ConfigureAwait(false);
                icerik = sonuc?.Mesaj?.Icerik
                    ?? throw new ChatServisiHatasi("Ollama'dan gelen cevap okunamadı (beklenen alan yok).");
            }
            else
            {
                icerik = await AkisiOkuAsync(cevap, ilerleme, zamanAsimiKaynagi).ConfigureAwait(false);
            }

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
                case IOException:
                    throw new ChatServisiHatasi("Bağlantı, cevap gelirken koptu.", ex);
                case JsonException:
                    throw new ChatServisiHatasi("Ollama'dan gelen cevap okunamadı (bozuk JSON).", ex);
                default:
                    throw;
            }
        }
    }

    // Akış: her satır bir JSON parçasıdır (NDJSON). Son parçada done=true gelir.
    private async Task<string> AkisiOkuAsync(
        HttpResponseMessage cevap, IProgress<string> ilerleme, CancellationTokenSource zamanAsimiKaynagi)
    {
        var token = zamanAsimiKaynagi.Token;
        var tamami = new StringBuilder();

        await using var akis = await cevap.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var okuyucu = new StreamReader(akis, Encoding.UTF8);

        while (await okuyucu.ReadLineAsync(token).ConfigureAwait(false) is { } satir)
        {
            if (string.IsNullOrWhiteSpace(satir))
                continue;

            var parca = JsonSerializer.Deserialize<ChatCevabi>(satir);
            if (parca?.Hata is { } hata)
                throw new ChatServisiHatasi($"Ollama hata döndürdü: {hata}");

            var yazi = parca?.Mesaj?.Icerik;
            if (!string.IsNullOrEmpty(yazi))
            {
                tamami.Append(yazi);
                ilerleme.Report(yazi);
            }

            if (parca?.Bitti == true)
                return tamami.ToString();

            // Parça geldi, yani servis canlı: sessizlik sayacını baştan başlat.
            zamanAsimiKaynagi.CancelAfter(zamanAsimi);
        }

        throw new ChatServisiHatasi("Ollama cevabı yarıda kesildi (bitiş işareti gelmedi).");
    }
}