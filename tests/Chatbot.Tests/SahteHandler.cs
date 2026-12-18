using System.Net;
using System.Text;

namespace Chatbot.Tests;

/// <summary>
/// Gerçek ağa çıkmadan HttpClient'ı kandıran sahte handler. Gönderilen istek gövdelerini
/// kaydeder, cevabı testin verdiği fonksiyondan üretir.
/// </summary>
internal sealed class SahteHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> cevapUretici;

    public SahteHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> cevapUretici)
        => this.cevapUretici = cevapUretici;

    public List<string> Govdeler { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.Content is not null)
            Govdeler.Add(await request.Content.ReadAsStringAsync(ct));
        return await cevapUretici(request, ct);
    }

    public static HttpResponseMessage Json(string json, HttpStatusCode kod = HttpStatusCode.OK) =>
        new(kod) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>Akış (NDJSON) cevabı: her parça ayrı satır, sonda done=true.</summary>
    public static HttpResponseMessage AkisCevabi(IEnumerable<string> parcalar, TimeSpan? bekleme = null, Exception? sonundaHata = null, bool bitisIsareti = true)
    {
        var satirlar = parcalar
            .Select(p => $$"""{"model":"llama3.2:3b","message":{"role":"assistant","content":{{System.Text.Json.JsonSerializer.Serialize(p)}}},"done":false}""")
            .ToList();
        if (bitisIsareti)
            satirlar.Add("""{"model":"llama3.2:3b","message":{"role":"assistant","content":""},"done":true}""");
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new SatirAkisi(satirlar, bekleme, sonundaHata))
        };
    }

    public static HttpResponseMessage AsistanCevabi(string metin) =>
        Json($$"""{"model":"llama3.2:3b","message":{"role":"assistant","content":"{{metin}}"},"done":true}""");
}
