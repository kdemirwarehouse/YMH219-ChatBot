using System.Text.Json.Serialization;

namespace Chatbot.Core;

/// <summary>Ollama'nın anladığı rol adları.</summary>
public static class Roller
{
    public const string Kullanici = "user";
    public const string Asistan = "assistant";
    public const string Sistem = "system";
}

/// <summary>Sohbetteki tek bir mesaj. JSON alan adları Ollama'ya uygundur ("role", "content").</summary>
public sealed class Mesaj
{
    // JSON'dan okurken (deserialization) System.Text.Json'ın kullandığı boş yapıcı.
    public Mesaj() { Rol = ""; Icerik = ""; }

    public Mesaj(string rol, string icerik)
    {
        Rol = rol;
        Icerik = icerik;
    }

    [JsonPropertyName("role")]
    public string Rol { get; set; }

    [JsonPropertyName("content")]
    public string Icerik { get; set; }
}
