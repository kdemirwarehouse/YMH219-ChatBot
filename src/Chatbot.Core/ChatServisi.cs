using System.Net.Http.Json;
using System.Text.Json;

namespace Chatbot.Core;

/// <summary>
/// Ollama ile konuşan, sohbet geçmişini kendi içinde tutan servis. UI'dan bağımsızdır.
/// </summary>
public sealed class ChatServisi
{
    public const string VarsayilanModel = "llama3.2:3b";
    public static readonly Uri VarsayilanAdres = new("http://localhost:11434/api/chat");

    private readonly HttpClient http;
    private readonly string model;
    private readonly Uri adres;
    private readonly TimeSpan zamanAsimi;
    private readonly double? sicaklik;

    // Geçmiş dışarıya kapalı: sadece bu sınıf ekler/siler (kapsülleme).
    private readonly List<Mesaj> gecmis = new();

    public ChatServisi(HttpClient http, string model = VarsayilanModel, Uri? adres = null, TimeSpan? zamanAsimi = null, double? sicaklik = null)
    {
        this.http = http ?? throw new ArgumentNullException(nameof(http));
        this.model = model;
        this.adres = adres ?? VarsayilanAdres;
        this.zamanAsimi = zamanAsimi ?? TimeSpan.FromSeconds(120);
        this.sicaklik = sicaklik;
    }

    /// <summary>Geçmişin salt-okunur görünümü.</summary>
    public IReadOnlyList<Mesaj> Gecmis => gecmis.AsReadOnly();

    public void GecmisiTemizle() => gecmis.Clear();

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
