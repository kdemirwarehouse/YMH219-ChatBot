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
        var servis = new ChatServisi(http, sistemTalimati: ChatServisi.VarsayilanSistemTalimati);
        var modelListesi = new ModelListesiServisi(http);

        Application.Run(new AnaForm(servis, modelListesi));
    }
}
