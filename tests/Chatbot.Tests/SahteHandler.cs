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

    public static HttpResponseMessage AsistanCevabi(string metin) =>
        Json($$"""{"model":"llama3.2:3b","message":{"role":"assistant","content":"{{metin}}"},"done":true}""");
}
