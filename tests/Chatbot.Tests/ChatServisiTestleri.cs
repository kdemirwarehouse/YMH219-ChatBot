using System.Net;
using System.Text.Json;
using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class ChatServisiTestleri
{
    private static ChatServisi ServisYap(SahteHandler handler, TimeSpan? zamanAsimi = null) =>
        new(new HttpClient(handler), zamanAsimi: zamanAsimi);

    [Fact]
    public async Task Cevap_dogru_okunur_ve_gecmise_eklenir()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("Merhaba!")));
        var servis = ServisYap(handler);

        var cevap = await servis.MesajGonderAsync("Selam");

        Assert.Equal("Merhaba!", cevap);
        Assert.Collection(servis.Gecmis,
            m => { Assert.Equal("user", m.Rol); Assert.Equal("Selam", m.Icerik); },
            m => { Assert.Equal("assistant", m.Rol); Assert.Equal("Merhaba!", m.Icerik); });
    }

    [Fact]
    public async Task Ikinci_mesajda_onceki_mesajlar_da_gonderilir()
    {
        var sayac = 0;
        var handler = new SahteHandler((_, _) =>
            Task.FromResult(SahteHandler.AsistanCevabi(++sayac == 1 ? "Birinci" : "Ikinci")));
        var servis = ServisYap(handler);

        await servis.MesajGonderAsync("Adım Kadir.");
        await servis.MesajGonderAsync("Adım neydi?");

        using var doc = JsonDocument.Parse(handler.Govdeler[1]);
        var mesajlar = doc.RootElement.GetProperty("messages");
        Assert.Equal(3, mesajlar.GetArrayLength());
        Assert.Equal("user", mesajlar[0].GetProperty("role").GetString());
        Assert.Equal("Adım Kadir.", mesajlar[0].GetProperty("content").GetString());
        Assert.Equal("assistant", mesajlar[1].GetProperty("role").GetString());
        Assert.Equal("Birinci", mesajlar[1].GetProperty("content").GetString());
        Assert.Equal("Adım neydi?", mesajlar[2].GetProperty("content").GetString());
        Assert.False(doc.RootElement.GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task Sicaklik_verilirse_istege_options_olarak_eklenir_verilmezse_eklenmez()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("x")));
        await new ChatServisi(new HttpClient(handler), sicaklik: 0).MesajGonderAsync("a");
        await new ChatServisi(new HttpClient(handler)).MesajGonderAsync("b");

        using var sicakli = JsonDocument.Parse(handler.Govdeler[0]);
        using var varsayilan = JsonDocument.Parse(handler.Govdeler[1]);
        Assert.Equal(0, sicakli.RootElement.GetProperty("options").GetProperty("temperature").GetDouble());
        Assert.False(varsayilan.RootElement.TryGetProperty("options", out _));
    }

    [Fact]
    public async Task Servis_kapaliyken_ChatServisiHatasi_atar_ve_gecmis_bozulmaz()
    {
        var acik = true;
        var handler = new SahteHandler((_, _) => acik
            ? Task.FromResult(SahteHandler.AsistanCevabi("Tamam"))
            : throw new HttpRequestException("Connection refused"));
        var servis = ServisYap(handler);
        await servis.MesajGonderAsync("Birinci");
        acik = false;

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.MesajGonderAsync("Ikinci"));

        Assert.Contains("bağlanılamadı", hata.Message);
        Assert.Equal(2, servis.Gecmis.Count); // yarım kalan "Ikinci" geçmişte yok
        Assert.DoesNotContain(servis.Gecmis, m => m.Icerik == "Ikinci");
    }

    [Fact]
    public async Task Http_hata_kodu_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) =>
            Task.FromResult(SahteHandler.Json("""{"error":"model not found"}""", HttpStatusCode.NotFound)));
        var servis = ServisYap(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.MesajGonderAsync("Selam"));

        Assert.Contains("404", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Bozuk_json_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.Json("{bozuk")));
        var servis = ServisYap(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.MesajGonderAsync("Selam"));

        Assert.Contains("bozuk JSON", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Zaman_asimi_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return SahteHandler.AsistanCevabi("hiç gelmez");
        });
        var servis = ServisYap(handler, TimeSpan.FromMilliseconds(100));

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.MesajGonderAsync("Selam"));

        Assert.Contains("zaman aşımı", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task GecmisiTemizle_gecmisi_bosaltir()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("Merhaba")));
        var servis = ServisYap(handler);
        await servis.MesajGonderAsync("Selam");
        Assert.NotEmpty(servis.Gecmis);

        servis.GecmisiTemizle();

        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Bos_mesaj_ArgumentException_atar()
    {
        var servis = ServisYap(new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("x"))));
        await Assert.ThrowsAsync<ArgumentException>(() => servis.MesajGonderAsync("  "));
    }
}
