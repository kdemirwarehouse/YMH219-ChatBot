using System.Net;
using Chatbot.Core;

namespace Chatbot.Tests;

[Trait("Kategori", "Verify")]
public class ModelSecimiTestleri
{
    [Fact]
    public async Task Model_listesi_okunur()
    {
        var handler = new SahteHandler((istek, _) =>
        {
            Assert.Equal(HttpMethod.Get, istek.Method);
            Assert.EndsWith("/api/tags", istek.RequestUri!.AbsolutePath);
            return Task.FromResult(SahteHandler.Json("""{"models":[{"name":"llama3.2:3b"},{"name":"qwen2.5:7b"}]}"""));
        });

        var liste = await new ModelListesiServisi(new HttpClient(handler)).ModelleriGetirAsync();

        Assert.Equal(new[] { "llama3.2:3b", "qwen2.5:7b" }, liste);
    }

    [Fact]
    public async Task Servis_kapaliyken_ChatServisiHatasi_atar()
    {
        var handler = new SahteHandler((_, _) => throw new HttpRequestException("reddedildi"));
        var servis = new ModelListesiServisi(new HttpClient(handler));

        await Assert.ThrowsAsync<ChatServisiHatasi>(() => servis.ModelleriGetirAsync());
    }

    [Fact]
    public async Task Http_hata_kodu_ve_bozuk_json_ChatServisiHatasi_olur()
    {
        var hata = new SahteHandler((_, _) => Task.FromResult(SahteHandler.Json("{}", HttpStatusCode.InternalServerError)));
        await Assert.ThrowsAsync<ChatServisiHatasi>(() =>
            new ModelListesiServisi(new HttpClient(hata)).ModelleriGetirAsync());

        var bozuk = new SahteHandler((_, _) => Task.FromResult(SahteHandler.Json("{bozuk")));
        await Assert.ThrowsAsync<ChatServisiHatasi>(() =>
            new ModelListesiServisi(new HttpClient(bozuk)).ModelleriGetirAsync());

        var alansiz = new SahteHandler((_, _) => Task.FromResult(SahteHandler.Json("{}")));
        await Assert.ThrowsAsync<ChatServisiHatasi>(() =>
            new ModelListesiServisi(new HttpClient(alansiz)).ModelleriGetirAsync());
    }

    [Fact]
    public async Task Secilen_model_sonraki_istekte_gider_ve_gecmis_korunur()
    {
        var handler = new SahteHandler((_, _) => Task.FromResult(SahteHandler.AsistanCevabi("Tamam")));
        var servis = new ChatServisi(new HttpClient(handler));
        await servis.MesajGonderAsync("bir");

        servis.Model = "qwen2.5:7b";
        await servis.MesajGonderAsync("iki");

        Assert.Contains("\"model\":\"llama3.2:3b\"", handler.Govdeler[0]);
        Assert.Contains("\"model\":\"qwen2.5:7b\"", handler.Govdeler[1]);
        Assert.Equal(4, servis.Gecmis.Count);
    }

    [Fact]
    public void Bos_model_adi_reddedilir()
    {
        var servis = new ChatServisi(new HttpClient(new SahteHandler((_, _) => Task.FromResult(SahteHandler.Json("{}")))));
        Assert.Throws<ArgumentException>(() => servis.Model = " ");
        Assert.Equal(ChatServisi.VarsayilanModel, servis.Model);
    }
}
