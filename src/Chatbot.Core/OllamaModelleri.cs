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
}

/// <summary>Ollama /api/chat cevap gövdesi (stream=false).</summary>
internal sealed class ChatCevabi
{
    [JsonPropertyName("message")]
    public Mesaj? Mesaj { get; set; }
}
