using System.Text.Json;
using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class SistemTalimatiTestleri
{
    private static SahteHandler Handler() => new((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("Tamam")));

    [Fact]
    public async Task Sistem_mesaji_istekte_en_basta_gider()
    {
        var handler = Handler();
        var servis = new ChatServisi(new HttpClient(handler), sistemTalimati: "Pirat gibi konuş.");

        await servis.MesajGonderAsync("Selam");

        using var doc = JsonDocument.Parse(handler.Govdeler[0]);
        var mesajlar = doc.RootElement.GetProperty("messages");
        Assert.Equal(2, mesajlar.GetArrayLength());
        Assert.Equal("system", mesajlar[0].GetProperty("role").GetString());
        Assert.Equal("Pirat gibi konuş.", mesajlar[0].GetProperty("content").GetString());
        Assert.Equal("user", mesajlar[1].GetProperty("role").GetString());
    }

    [Fact]
    public async Task Sistem_mesaji_birden_fazla_turda_hep_basta_kalir()
    {
        var handler = Handler();
        var servis = new ChatServisi(new HttpClient(handler), sistemTalimati: "Rol");

        await servis.MesajGonderAsync("bir");
        await servis.MesajGonderAsync("iki");

        Assert.Equal(new[] { "system", "user", "assistant", "user", "assistant" },
            servis.Gecmis.Select(m => m.Rol));
    }

    [Fact]
    public async Task GecmisiTemizle_sistem_mesajini_korur()
    {
        var servis = new ChatServisi(new HttpClient(Handler()), sistemTalimati: "Rol");
        await servis.MesajGonderAsync("Selam");

        servis.GecmisiTemizle();

        var tek = Assert.Single(servis.Gecmis);
        Assert.Equal("system", tek.Rol);
        Assert.Equal("Rol", servis.SistemTalimati);
    }

    [Fact]
    public async Task Talimat_sonradan_degistirilince_ayni_yerde_guncellenir()
    {
        var servis = new ChatServisi(new HttpClient(Handler()), sistemTalimati: "Eski");
        await servis.MesajGonderAsync("Selam");

        servis.SistemTalimati = "Yeni";

        Assert.Equal(3, servis.Gecmis.Count); // yeni mesaj eklenmedi, eskisi değişti
        Assert.Equal("Yeni", servis.Gecmis[0].Icerik);
    }

    [Fact]
    public async Task Talimat_sonradan_eklenirse_basa_girer_ve_bos_verilirse_kalkar()
    {
        var servis = new ChatServisi(new HttpClient(Handler()));
        await servis.MesajGonderAsync("Selam");
        Assert.Null(servis.SistemTalimati);

        servis.SistemTalimati = "Rol";
        Assert.Equal("system", servis.Gecmis[0].Rol);
        Assert.Equal(3, servis.Gecmis.Count);

        servis.SistemTalimati = "  ";
        Assert.Null(servis.SistemTalimati);
        Assert.Equal(2, servis.Gecmis.Count);
    }

    [Fact]
    public async Task Hata_olursa_sistem_mesaji_yerinde_kalir()
    {
        var handler = new SahteHandler((_, _) => throw new HttpRequestException("kapalı"));
        var servis = new ChatServisi(new HttpClient(handler), sistemTalimati: "Rol");

        await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.MesajGonderAsync("Selam"));

        var tek = Assert.Single(servis.Gecmis);
        Assert.Equal("system", tek.Rol);
    }
}
