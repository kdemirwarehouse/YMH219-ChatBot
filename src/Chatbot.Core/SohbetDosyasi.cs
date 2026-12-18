using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chatbot.Core;

/// <summary>
/// Sohbeti JSON dosyasına kaydeder / dosyadan okur. Dosya işi ChatServisi'nden ayrıdır;
/// bozuk dosya ve erişim hataları ChatServisiHatasi olarak bildirilir.
/// </summary>
public static class SohbetDosyasi
{
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true };

    private sealed class Kayit
    {
        [JsonPropertyName("surum")]
        public int Surum { get; set; } = 1;

        [JsonPropertyName("mesajlar")]
        public List<Mesaj>? Mesajlar { get; set; }
    }

    public static string Serilestir(IEnumerable<Mesaj> mesajlar) =>
        JsonSerializer.Serialize(new Kayit { Mesajlar = mesajlar.ToList() }, Secenekler);

    public static List<Mesaj> Cozumle(string json)
    {
        Kayit? kayit;
        try
        {
            kayit = JsonSerializer.Deserialize<Kayit>(json);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiHatasi("Sohbet dosyası okunamadı: dosya bozuk veya geçerli bir sohbet dosyası değil.", ex);
        }

        if (kayit?.Mesajlar is null)
            throw new ChatServisiHatasi("Sohbet dosyası okunamadı: \"mesajlar\" alanı bulunamadı.");
        if (kayit.Mesajlar.Any(m => m is null))
            throw new ChatServisiHatasi("Sohbet dosyası okunamadı: boş bir mesaj kaydı var.");

        return kayit.Mesajlar;
    }

    public static async Task KaydetAsync(string yol, IEnumerable<Mesaj> mesajlar, CancellationToken ct = default)
    {
        try
        {
            await File.WriteAllTextAsync(yol, Serilestir(mesajlar), ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ChatServisiHatasi($"Sohbet dosyaya kaydedilemedi: {ex.Message}", ex);
        }
    }

    public static async Task<List<Mesaj>> YukleAsync(string yol, CancellationToken ct = default)
    {
        string json;
        try
        {
            json = await File.ReadAllTextAsync(yol, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ChatServisiHatasi($"Sohbet dosyası açılamadı: {ex.Message}", ex);
        }

        return Cozumle(json);
    }
}
