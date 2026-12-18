using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class SohbetKayitTestleri
{
    private static SahteHandler Handler() => new((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("Merhaba, Türkçe: şğüöç")));

    [Fact]
    public async Task Kaydet_yukle_sonrasi_gecmis_ayni_kalir()
    {
        var servis = new ChatServisi(new HttpClient(Handler()), sistemTalimati: "Rol");
        await servis.MesajGonderAsync("Selam ğüşiöç");
        var yol = Path.Combine(Path.GetTempPath(), $"sohbet-{Guid.NewGuid():N}.json");
        try
        {
            await SohbetDosyasi.KaydetAsync(yol, servis.Gecmis);

            var yeni = new ChatServisi(new HttpClient(Handler()));
            yeni.GecmisiYukle(await SohbetDosyasi.YukleAsync(yol));

            Assert.Equal(servis.Gecmis.Select(m => (m.Rol, m.Icerik)), yeni.Gecmis.Select(m => (m.Rol, m.Icerik)));
            Assert.Equal("Rol", yeni.SistemTalimati);
        }
        finally { File.Delete(yol); }
    }

    [Fact]
    public async Task Yuklenen_gecmisle_sohbet_devam_eder()
    {
        var handler = Handler();
        var servis = new ChatServisi(new HttpClient(handler));
        servis.GecmisiYukle(new[] { new Mesaj("user", "Adım Cabir"), new Mesaj("assistant", "Tamam") });

        await servis.MesajGonderAsync("Adım ne?");

        using var doc = System.Text.Json.JsonDocument.Parse(handler.Govdeler[0]);
        Assert.Equal("Adım Cabir", doc.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
        Assert.Equal(4, servis.Gecmis.Count);
    }

    [Theory]
    [InlineData("{bozuk")]
    [InlineData("")]
    [InlineData("[1,2,3]")]
    [InlineData("{\"surum\":1}")]
    [InlineData("{\"mesajlar\":[null]}")]
    public void Bozuk_dosya_icerigi_ChatServisiHatasi_olur(string json)
    {
        Assert.Throws<ChatServisiHatasi>(() => SohbetDosyasi.Cozumle(json));
    }

    [Fact]
    public async Task Olmayan_dosya_ChatServisiHatasi_olur()
    {
        var yol = Path.Combine(Path.GetTempPath(), $"yok-{Guid.NewGuid():N}.json");
        await Assert.ThrowsAsync<ChatServisiHatasi>(() => SohbetDosyasi.YukleAsync(yol));
    }

    [Fact]
    public void Gecersiz_mesajlar_yuklenmez_ve_mevcut_gecmis_bozulmaz()
    {
        var servis = new ChatServisi(new HttpClient(Handler()), sistemTalimati: "Rol");

        Assert.Throws<ChatServisiHatasi>(() => servis.GecmisiYukle(new[] { new Mesaj("alien", "x") }));
        Assert.Throws<ChatServisiHatasi>(() => servis.GecmisiYukle(new[] { new Mesaj("user", "x"), new Mesaj("system", "y") }));
        Assert.Throws<ChatServisiHatasi>(() => servis.GecmisiYukle(new[] { new Mesaj("user", " ") }));

        Assert.Equal("Rol", servis.SistemTalimati);
        Assert.Single(servis.Gecmis);
    }
}
