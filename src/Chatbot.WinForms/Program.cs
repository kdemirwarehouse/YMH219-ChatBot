using Chatbot.Core;

namespace Chatbot.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Son çare yakalama: arayüz iş parçacığında yakalanmamış bir hata olursa
        // uygulama çökmesin, kullanıcıya mesaj gösterilsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        // Tek bir HttpClient uygulama boyunca yeniden kullanılır.
        using var http = new HttpClient();
        // Son kullanılan model ve talimat hatırlanır. Ayar dosyası yoksa ya da bozuksa varsayılanlar kullanılır.
        var ayarDeposu = new AyarDeposu(AyarDeposu.VarsayilanYol);
        var ayarlar = ayarDeposu.YukleAsync().GetAwaiter().GetResult();

        var servis = new ChatServisi(
            http,
            model: string.IsNullOrWhiteSpace(ayarlar.Model) ? ChatServisi.VarsayilanModel : ayarlar.Model,
            sistemTalimati: ayarlar.SistemTalimati ?? ChatServisi.VarsayilanSistemTalimati);
        var modelListesi = new ModelListesiServisi(http);

        Application.Run(new AnaForm(servis, modelListesi, ayarDeposu));
    }
}
