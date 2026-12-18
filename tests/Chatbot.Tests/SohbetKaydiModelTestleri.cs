using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class SohbetKaydiModelTestleri
{
    private static readonly Mesaj[] Ornek = [new("user", "Selam"), new("assistant", "Merhaba")];

    [Fact]
    public async Task Model_adi_kaydedilir_ve_geri_okunur()
    {
        var yol = Path.Combine(Path.GetTempPath(), $"sohbet-{Guid.NewGuid():N}.json");
        try
        {
            await SohbetDosyasi.KaydetAsync(yol, Ornek, "qwen2.5:7b");

            var kayit = await SohbetDosyasi.YukleKayitAsync(yol);

            Assert.Equal("qwen2.5:7b", kayit.Model);
            Assert.Equal(Ornek.Select(m => m.Icerik), kayit.Mesajlar.Select(m => m.Icerik));
        }
        finally { File.Delete(yol); }
    }

    [Fact]
    public void Eski_surum_1_dosyalari_modelsiz_okunur()
    {
        const string eski = """{"surum":1,"mesajlar":[{"role":"user","content":"Selam"}]}""";

        var kayit = SohbetDosyasi.CozumleKayit(eski);

        Assert.Null(kayit.Model);
        Assert.Single(kayit.Mesajlar);
    }

    [Fact]
    public void Model_verilmezse_dosyaya_model_alani_yazilmaz()
    {
        var json = SohbetDosyasi.Serilestir(Ornek);

        Assert.DoesNotContain("\"model\"", json);
        Assert.Contains("\"surum\": 2", json);
    }

    [Fact]
    public void Bos_model_adi_null_sayilir()
    {
        var kayit = SohbetDosyasi.CozumleKayit("""{"surum":2,"model":"  ","mesajlar":[]}""");

        Assert.Null(kayit.Model);
    }

    [Fact]
    public async Task YukleAsync_eski_kullanim_hala_calisir()
    {
        var yol = Path.Combine(Path.GetTempPath(), $"sohbet-{Guid.NewGuid():N}.json");
        try
        {
            await SohbetDosyasi.KaydetAsync(yol, Ornek, "llama3.2:3b");

            var mesajlar = await SohbetDosyasi.YukleAsync(yol);

            Assert.Equal(2, mesajlar.Count);
        }
        finally { File.Delete(yol); }
    }
}
