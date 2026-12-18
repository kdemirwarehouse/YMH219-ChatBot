using System.Text.Json.Serialization;

namespace Chatbot.Core;

/// <summary>Ollama /api/chat istek gövdesi.</summary>
internal sealed class ChatIstegi
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = "";

    [JsonPropertyName("messages")]
    public IReadOnlyList<Mesaj> Mesajlar { get; set; } = [];

    // false: cevap parça parça değil, tek JSON olarak gelsin.
    [JsonPropertyName("stream")]
    public bool Stream { get; set; }

    // null ise gönderilmez ve Ollama'nın varsayılanı kullanılır.
    [JsonPropertyName("options")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ChatSecenekleri? Secenekler { get; set; }
}

/// <summary>
/// Ollama /api/chat cevap gövdesi. stream=false ise tek nesne, stream=true ise her satırda
/// bir parça (NDJSON) gelir; son parçada done=true olur.
/// </summary>
internal sealed class ChatCevabi
{
    [JsonPropertyName("message")]
    public Mesaj? Mesaj { get; set; }

    [JsonPropertyName("done")]
    public bool Bitti { get; set; }

    [JsonPropertyName("error")]
    public string? Hata { get; set; }
}

/// <summary>Ollama üretim ayarları. Sıcaklık 0 ise cevaplar tekrarlanabilir olur (testler için).</summary>
internal sealed class ChatSecenekleri
{
    [JsonPropertyName("temperature")]
    public double Sicaklik { get; set; }

    [JsonPropertyName("seed")]
    public int Tohum { get; set; } = 42;
}
