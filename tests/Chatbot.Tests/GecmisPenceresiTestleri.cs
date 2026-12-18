using System.Text.Json;
using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class GecmisPenceresiTestleri
{
    private static (ChatServisi servis, SahteHandler handler) Yap(int enFazla, string? talimat = null)
    {
        var sayac = 0;
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi($"cevap{++sayac}")));
        return (new ChatServisi(new HttpClient(handler), sistemTalimati: talimat, enFazlaMesaj: enFazla), handler);
    }

    private static List<(string rol, string icerik)> Gonderilenler(SahteHandler handler, int istek)
    {
        using var doc = JsonDocument.Parse(handler.Govdeler[istek]);
        return doc.RootElement.GetProperty("messages").EnumerateArray()
            .Select(m => (m.GetProperty("role").GetString()!, m.GetProperty("content").GetString()!)).ToList();
    }

    [Fact]
    public async Task Sinirin_altinda_tum_gecmis_gonderilir()
    {
        var (servis, handler) = Yap(enFazla: 10);

        await servis.MesajGonderAsync("bir");
        await servis.MesajGonderAsync("iki");

        Assert.Equal(3, Gonderilenler(handler, 1).Count);
    }

    [Fact]
    public async Task Sinir_asilinca_yalnizca_son_mesajlar_gonderilir_ama_tam_gecmis_saklanir()
    {
        var (servis, handler) = Yap(enFazla: 3);
        for (var i = 1; i <= 4; i++)
            await servis.MesajGonderAsync($"soru{i}");

        // 4. istekte konuşma: soru1 cevap1 soru2 cevap2 soru3 cevap3 soru4 (7 mesaj). Son 3: cevap3, soru4 + (baştaki assistant atılır).
        var son = Gonderilenler(handler, 3);
        Assert.Equal("user", son[0].rol);
        Assert.Equal("soru4", son[^1].icerik);
        Assert.True(son.Count <= 3);
        Assert.Equal(8, servis.Gecmis.Count); // tam geçmiş: 4 soru + 4 cevap
    }

    [Fact]
    public async Task Pencere_hicbir_zaman_assistant_ile_baslamaz()
    {
        var (servis, handler) = Yap(enFazla: 4);
        for (var i = 1; i <= 6; i++)
            await servis.MesajGonderAsync($"soru{i}");

        for (var istek = 0; istek < 6; istek++)
            Assert.Equal("user", Gonderilenler(handler, istek)[0].rol);
    }

    [Fact]
    public async Task Sistem_talimati_pencere_disinda_her_zaman_en_basta_gider()
    {
        var (servis, handler) = Yap(enFazla: 2, talimat: "Rol");
        for (var i = 1; i <= 5; i++)
            await servis.MesajGonderAsync($"soru{i}");

        var son = Gonderilenler(handler, 4);
        Assert.Equal(("system", "Rol"), son[0]);
        Assert.Equal("soru5", son[^1].icerik);
        Assert.True(son.Count <= 3); // talimat + en fazla 2 konuşma mesajı
    }

    [Fact]
    public async Task Sinir_1_ise_yalnizca_yeni_soru_gider()
    {
        var (servis, handler) = Yap(enFazla: 1);
        await servis.MesajGonderAsync("bir");
        await servis.MesajGonderAsync("iki");

        var son = Gonderilenler(handler, 1);
        Assert.Single(son);
        Assert.Equal("iki", son[0].icerik);
    }

    [Fact]
    public async Task Sinir_degistirilebilir()
    {
        var (servis, handler) = Yap(enFazla: 100);
        await servis.MesajGonderAsync("bir");
        await servis.MesajGonderAsync("iki");
        servis.EnFazlaMesaj = 1;
        await servis.MesajGonderAsync("uc");

        Assert.Single(Gonderilenler(handler, 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Gecersiz_sinir_reddedilir(int deger)
    {
        var servis = new ChatServisi(new HttpClient(new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("x")))));
        Assert.Throws<ArgumentOutOfRangeException>(() => servis.EnFazlaMesaj = deger);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ChatServisi(new HttpClient(), enFazlaMesaj: deger));
        Assert.Equal(ChatServisi.VarsayilanEnFazlaMesaj, servis.EnFazlaMesaj);
    }

    [Fact]
    public async Task Pencere_akisli_modda_da_uygulanir()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AkisCevabi(["x"])));
        var servis = new ChatServisi(new HttpClient(handler), enFazlaMesaj: 1);
        await servis.MesajGonderAkisliAsync("bir", new ListeIlerleme());
        await servis.MesajGonderAkisliAsync("iki", new ListeIlerleme());

        Assert.Single(Gonderilenler(handler, 1));
    }
}
