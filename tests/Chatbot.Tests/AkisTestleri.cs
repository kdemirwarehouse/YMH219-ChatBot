using System.Net;
using System.Text.Json;
using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class AkisTestleri
{
    private static ChatServisi Servis(SahteHandler handler, TimeSpan? zamanAsimi = null) =>
        new(new HttpClient(handler), zamanAsimi: zamanAsimi);

    [Fact]
    public async Task Parcalar_sirayla_bildirilir_ve_tam_cevap_doner()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AkisCevabi(["Mer", "haba", " dünya"])));
        var ilerleme = new ListeIlerleme();
        var servis = Servis(handler);

        var cevap = await servis.MesajGonderAkisliAsync("Selam", ilerleme);

        Assert.Equal("Merhaba dünya", cevap);
        Assert.Equal(new[] { "Mer", "haba", " dünya" }, ilerleme.Parcalar);
        Assert.Equal(new[] { "user", "assistant" }, servis.Gecmis.Select(m => m.Rol));
        Assert.Equal("Merhaba dünya", servis.Gecmis[1].Icerik);
    }

    [Fact]
    public async Task Istekte_stream_true_gonderilir_normalde_false()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AkisCevabi(["x"])));
        await Servis(handler).MesajGonderAkisliAsync("a", new ListeIlerleme());
        var duz = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("y")));
        await Servis(duz).MesajGonderAsync("b");

        using var akisli = JsonDocument.Parse(handler.Govdeler[0]);
        using var normal = JsonDocument.Parse(duz.Govdeler[0]);
        Assert.True(akisli.RootElement.GetProperty("stream").GetBoolean());
        Assert.False(normal.RootElement.GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task Akisli_ikinci_mesajda_onceki_baglam_da_gider()
    {
        var sayac = 0;
        var handler = new SahteHandler((_, _) =>
            Task.FromResult(SahteHandler.AkisCevabi([++sayac == 1 ? "Birinci" : "Ikinci"])));
        var servis = Servis(handler);

        await servis.MesajGonderAkisliAsync("bir", new ListeIlerleme());
        await servis.MesajGonderAkisliAsync("iki", new ListeIlerleme());

        using var doc = JsonDocument.Parse(handler.Govdeler[1]);
        Assert.Equal(3, doc.RootElement.GetProperty("messages").GetArrayLength());
    }

    [Fact]
    public async Task Bitis_isareti_gelmezse_ChatServisiHatasi_olur_ve_gecmis_geri_alinir()
    {
        var handler = new SahteHandler((_, _) =>
            Task.FromResult(SahteHandler.AkisCevabi(["yarım"], bitisIsareti: false)));
        var servis = Servis(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("yarıda", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Akis_ortasinda_baglanti_kopmasi_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(
            SahteHandler.AkisCevabi(["a"], sonundaHata: new IOException("koptu"), bitisIsareti: false)));
        var servis = Servis(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("koptu", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Bozuk_satir_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new SatirAkisi(["{bozuk"]))
        }));
        var servis = Servis(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("bozuk JSON", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Akistaki_error_alani_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new SatirAkisi(["""{"error":"model bulunamadı"}"""]))
        }));
        var servis = Servis(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("model bulunamadı", hata.Message);
    }

    [Fact]
    public async Task Http_hata_kodu_akisli_modda_da_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) =>
            Task.FromResult(SahteHandler.Json("""{"error":"yok"}""", HttpStatusCode.NotFound)));
        var servis = Servis(handler);

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("404", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Kullanici_akis_sirasinda_iptal_ederse_gecmis_geri_alinir_ve_istisna_aynen_yukselir()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(
            SahteHandler.AkisCevabi(["a", "b", "c", "d"], bekleme: TimeSpan.FromMilliseconds(50))));
        var servis = Servis(handler);
        using var iptal = new CancellationTokenSource();
        var ilerleme = new IptalEdenIlerleme(iptal, sonra: 2);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => servis.MesajGonderAkisliAsync("Selam", ilerleme, iptal.Token));

        Assert.Empty(servis.Gecmis); // yarım cevap ve kullanıcı mesajı geçmişte kalmaz
        Assert.Equal(2, ilerleme.Parcalar.Count);
    }

    [Fact]
    public async Task Zaman_asimi_parcalar_arasi_sessizliktir_toplam_sure_degil()
    {
        // 6 parça x 80 ms = ~480 ms toplam, ama parçalar arası 80 ms < 250 ms zaman aşımı.
        var handler = new SahteHandler((_, _) => Task.FromResult(
            SahteHandler.AkisCevabi(["1", "2", "3", "4", "5", "6"], bekleme: TimeSpan.FromMilliseconds(80))));
        var servis = Servis(handler, TimeSpan.FromMilliseconds(250));

        var cevap = await servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme());

        Assert.Equal("123456", cevap);
    }

    [Fact]
    public async Task Akis_takilirsa_zaman_asimi_ChatServisiHatasi_olur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(
            SahteHandler.AkisCevabi(["a", "b"], bekleme: TimeSpan.FromSeconds(5))));
        var servis = Servis(handler, TimeSpan.FromMilliseconds(150));

        var hata = await Assert.ThrowsAsync<ChatServisiHatasi>(
            () => servis.MesajGonderAkisliAsync("Selam", new ListeIlerleme()));

        Assert.Contains("zaman aşımı", hata.Message);
        Assert.Empty(servis.Gecmis);
    }

    [Fact]
    public async Task Ilerleme_null_olamaz()
    {
        var servis = Servis(new SahteHandler((_, _) => Task.FromResult(SahteHandler.AkisCevabi(["x"]))));
        await Assert.ThrowsAsync<ArgumentNullException>(() => servis.MesajGonderAkisliAsync("a", null!));
    }

    // N. parçadan sonra kullanıcının "Durdur"a bastığını taklit eder.
    private sealed class IptalEdenIlerleme(CancellationTokenSource iptal, int sonra) : IProgress<string>
    {
        public List<string> Parcalar { get; } = new();

        public void Report(string value)
        {
            Parcalar.Add(value);
            if (Parcalar.Count == sonra)
                iptal.Cancel();
        }
    }
}
