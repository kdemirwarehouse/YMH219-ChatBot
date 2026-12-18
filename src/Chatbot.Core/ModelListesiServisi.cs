using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chatbot.Core;

/// <summary>
/// Ollama'da yüklü modellerin listesini (GET /api/tags) getirir. Sohbet mantığından ayrı
/// tutuldu: tek sorumluluğu model listesidir.
/// </summary>
public sealed class ModelListesiServisi
{
    public static readonly Uri VarsayilanAdres = new("http://localhost:11434/api/tags");

    private readonly HttpClient http;
    private readonly Uri adres;
    private readonly TimeSpan zamanAsimi;

    public ModelListesiServisi(HttpClient http, Uri? adres = null, TimeSpan? zamanAsimi = null)
    {
        this.http = http ?? throw new ArgumentNullException(nameof(http));
        this.adres = adres ?? VarsayilanAdres;
        this.zamanAsimi = zamanAsimi ?? TimeSpan.FromSeconds(5);
    }

    /// <summary>Yüklü model adları. Alınamazsa ChatServisiHatasi fırlatır (çağıran varsayılana düşer).</summary>
    public async Task<IReadOnlyList<string>> ModelleriGetirAsync(CancellationToken ct = default)
    {
        using var zamanAsimiKaynagi = CancellationTokenSource.CreateLinkedTokenSource(ct);
        zamanAsimiKaynagi.CancelAfter(zamanAsimi);

        try
        {
            using var cevap = await http.GetAsync(adres, zamanAsimiKaynagi.Token).ConfigureAwait(false);
            if (!cevap.IsSuccessStatusCode)
                throw new ChatServisiHatasi($"Model listesi alınamadı: {(int)cevap.StatusCode} {cevap.StatusCode}.");

            var sonuc = await cevap.Content.ReadFromJsonAsync<EtiketCevabi>(zamanAsimiKaynagi.Token).ConfigureAwait(false);
            if (sonuc?.Modeller is null)
                throw new ChatServisiHatasi("Model listesi okunamadı (beklenen alan yok).");

            return sonuc.Modeller
                .Select(m => m.Ad)
                .Where(ad => !string.IsNullOrWhiteSpace(ad))
                .Select(ad => ad!)
                .ToList();
        }
        catch (ChatServisiHatasi)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            throw new ChatServisiHatasi("Model listesi zamanında alınamadı (zaman aşımı).", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ChatServisiHatasi("Ollama'ya bağlanılamadı; model listesi alınamadı.", ex);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiHatasi("Model listesi okunamadı (bozuk JSON).", ex);
        }
    }

    private sealed class EtiketCevabi
    {
        [JsonPropertyName("models")]
        public List<EtiketModel>? Modeller { get; set; }
    }

    private sealed class EtiketModel
    {
        [JsonPropertyName("name")]
        public string? Ad { get; set; }
    }
}
