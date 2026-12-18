using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chatbot.Core;

/// <summary>Uygulama kapanıp açılınca hatırlanan kullanıcı tercihleri.</summary>
public sealed class KullaniciAyarlari
{
    /// <summary>Son seçilen model. null ise hiç seçilmemiş (varsayılan kullanılır).</summary>
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    /// <summary>
    /// null: hiç değiştirilmemiş (varsayılan talimat kullanılır).
    /// Boş metin: kullanıcı talimatı bilerek kaldırmış.
    /// </summary>
    [JsonPropertyName("sistemTalimati")]
    public string? SistemTalimati { get; set; }
}

/// <summary>
/// Ayarları bir JSON dosyasında saklar. Ayar dosyası uygulamayı asla engellememeli:
/// eksik ya da bozuk dosya varsayılan ayarlar demektir, okuma hatası fırlatmaz.
/// </summary>
public sealed class AyarDeposu
{
    private static readonly JsonSerializerOptions Secenekler = new() { WriteIndented = true };

    private readonly string yol;

    public AyarDeposu(string yol)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(yol);
        this.yol = yol;
    }

    /// <summary>%AppData%\YMH219Chatbot\ayarlar.json</summary>
    public static string VarsayilanYol =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219Chatbot", "ayarlar.json");

    public async Task<KullaniciAyarlari> YukleAsync(CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(yol))
                return new KullaniciAyarlari();

            var json = await File.ReadAllTextAsync(yol, ct).ConfigureAwait(false);
            return JsonSerializer.Deserialize<KullaniciAyarlari>(json) ?? new KullaniciAyarlari();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new KullaniciAyarlari();
        }
    }

    /// <summary>Ayarları yazar; yazılamazsa ChatServisiHatasi (çağıran kullanıcıya haber verebilsin).</summary>
    public async Task KaydetAsync(KullaniciAyarlari ayarlar, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        try
        {
            var klasor = Path.GetDirectoryName(yol);
            if (!string.IsNullOrEmpty(klasor))
                Directory.CreateDirectory(klasor);

            // Önce geçici dosyaya yaz, sonra yerine taşı: yarım yazılmış ayar dosyası oluşmasın.
            var gecici = yol + ".tmp";
            await File.WriteAllTextAsync(gecici, JsonSerializer.Serialize(ayarlar, Secenekler), ct).ConfigureAwait(false);
            File.Move(gecici, yol, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ChatServisiHatasi($"Ayarlar kaydedilemedi: {ex.Message}", ex);
        }
    }
}
