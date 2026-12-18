using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public sealed class AyarDeposuTestleri : IDisposable
{
    private readonly string klasor = Path.Combine(Path.GetTempPath(), $"ayar-{Guid.NewGuid():N}");

    private string Yol => Path.Combine(klasor, "alt", "ayarlar.json");

    public void Dispose()
    {
        if (Directory.Exists(klasor))
            Directory.Delete(klasor, recursive: true);
    }

    [Fact]
    public async Task Kaydet_yukle_ayni_ayarlari_dondurur_ve_klasoru_olusturur()
    {
        var depo = new AyarDeposu(Yol);

        await depo.KaydetAsync(new KullaniciAyarlari { Model = "qwen2.5:7b", SistemTalimati = "Şğüöç talimat" });
        var okunan = await depo.YukleAsync();

        Assert.Equal("qwen2.5:7b", okunan.Model);
        Assert.Equal("Şğüöç talimat", okunan.SistemTalimati);
    }

    [Fact]
    public async Task Dosya_yoksa_varsayilan_ayarlar_gelir()
    {
        var okunan = await new AyarDeposu(Yol).YukleAsync();

        Assert.Null(okunan.Model);
        Assert.Null(okunan.SistemTalimati);
    }

    [Theory]
    [InlineData("{bozuk")]
    [InlineData("")]
    [InlineData("[1,2]")]
    public async Task Bozuk_dosya_hata_firlatmaz_varsayilan_doner(string icerik)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Yol)!);
        await File.WriteAllTextAsync(Yol, icerik);

        var okunan = await new AyarDeposu(Yol).YukleAsync();

        Assert.Null(okunan.Model);
    }

    [Fact]
    public async Task Bos_talimat_ile_hic_ayarlanmamis_talimat_birbirinden_ayirt_edilir()
    {
        var depo = new AyarDeposu(Yol);

        await depo.KaydetAsync(new KullaniciAyarlari { SistemTalimati = "" });
        var okunan = await depo.YukleAsync();

        Assert.Equal("", okunan.SistemTalimati); // bilerek kaldırıldı (null değil)
    }

    [Fact]
    public async Task Yazma_hatasi_ChatServisiHatasi_olur()
    {
        Directory.CreateDirectory(klasor);
        var dosya = Path.Combine(klasor, "dosya.txt");
        await File.WriteAllTextAsync(dosya, "x");
        // "klasör" olarak bir dosyanın altını göstermek yazmayı imkansız kılar.
        var depo = new AyarDeposu(Path.Combine(dosya, "ayarlar.json"));

        await Assert.ThrowsAsync<ChatServisiHatasi>(() => depo.KaydetAsync(new KullaniciAyarlari()));
    }

    [Fact]
    public async Task Ust_uste_kaydetmek_eski_dosyanin_ustune_yazar_ve_gecici_dosya_birakmaz()
    {
        var depo = new AyarDeposu(Yol);
        await depo.KaydetAsync(new KullaniciAyarlari { Model = "a" });
        await depo.KaydetAsync(new KullaniciAyarlari { Model = "b" });

        Assert.Equal("b", (await depo.YukleAsync()).Model);
        Assert.False(File.Exists(Yol + ".tmp"));
    }

    [Fact]
    public void Varsayilan_yol_AppData_altindaki_uygulama_klasorudur()
    {
        Assert.EndsWith(Path.Combine("YMH219Chatbot", "ayarlar.json"), AyarDeposu.VarsayilanYol);
    }
}
