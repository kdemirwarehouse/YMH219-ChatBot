using Chatbot.Core;

namespace Chatbot.Tests;

/// <summary>
/// Gerçek Ollama'ya karşı çalışan uçtan uca test. Ollama yoksa: yerelde atlanır (skip),
/// OLLAMA_ZORUNLU=1 ise (CI) başarısız olur; böylece CI'da test sessizce atlanıp yeşil görünmez.
/// </summary>
[Trait("Kategori", "E2E")]
public class OllamaE2ETestleri
{
    [OllamaFact]
    public async Task Tek_mesaja_bos_olmayan_cevap_gelir()
    {
        if (OllamaFactAttribute.Zorunlu())
            Assert.True(OllamaFactAttribute.OllamaAyakta(),
                "OLLAMA_ZORUNLU=1 ama Ollama'ya http://localhost:11434 adresinden ulaşılamadı.");

        using var http = new HttpClient();
        var servis = new ChatServisi(http, zamanAsimi: TimeSpan.FromMinutes(5));

        var cevap = await servis.MesajGonderAsync("Merhaba, tek kelimeyle cevap ver.");

        Assert.False(string.IsNullOrWhiteSpace(cevap));
        Assert.Equal(2, servis.Gecmis.Count);
    }

    [OllamaFact]
    public async Task Akisli_cevap_birden_cok_parcada_gelir_ve_tam_cevaba_esittir()
    {
        if (OllamaFactAttribute.Zorunlu())
            Assert.True(OllamaFactAttribute.OllamaAyakta(),
                "OLLAMA_ZORUNLU=1 ama Ollama'ya http://localhost:11434 adresinden ulaşılamadı.");

        using var http = new HttpClient();
        var servis = new ChatServisi(http, zamanAsimi: TimeSpan.FromMinutes(5), sicaklik: 0);
        var ilerleme = new ListeIlerleme();

        var cevap = await servis.MesajGonderAkisliAsync("1'den 10'a kadar say.", ilerleme);

        Assert.True(ilerleme.Parcalar.Count > 1, "Cevap tek parçada geldi; akış çalışmıyor.");
        Assert.Equal(cevap, string.Concat(ilerleme.Parcalar));
        Assert.Equal(2, servis.Gecmis.Count);
    }

    [OllamaFact]
    public async Task Baglam_korunur_ikinci_cevapta_isim_gecer()
    {
        if (OllamaFactAttribute.Zorunlu())
            Assert.True(OllamaFactAttribute.OllamaAyakta(),
                "OLLAMA_ZORUNLU=1 ama Ollama'ya http://localhost:11434 adresinden ulaşılamadı.");

        using var http = new HttpClient();
        var servis = new ChatServisi(http, zamanAsimi: TimeSpan.FromMinutes(5), sicaklik: 0);

        await servis.MesajGonderAsync("Benim adım Cabir, sadece 'tamam' de");
        var cevap = await servis.MesajGonderAsync("Benim adım ne?");

        Assert.Contains("Cabir", cevap, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(4, servis.Gecmis.Count);
    }
}

/// <summary>
/// Ollama erişilemiyorsa testi atlar. OLLAMA_ZORUNLU=1 ise atlamaz: test çalışır ve
/// içindeki kontrol yüzünden başarısız olur.
/// </summary>
public sealed class OllamaFactAttribute : FactAttribute
{
    public OllamaFactAttribute()
    {
        if (!Zorunlu() && !OllamaAyakta())
            Skip = "Ollama çalışmıyor (yerelde atlandı).";
    }

    public static bool Zorunlu() => Environment.GetEnvironmentVariable("OLLAMA_ZORUNLU") == "1";

    public static bool OllamaAyakta()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            return http.GetAsync("http://localhost:11434/api/tags").GetAwaiter().GetResult().IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
