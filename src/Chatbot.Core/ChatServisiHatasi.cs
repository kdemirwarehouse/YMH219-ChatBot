namespace Chatbot.Core;

/// <summary>
/// ChatServisi'nin fırlattığı tek istisna türü. Mesaj, kullanıcıya gösterilebilecek
/// anlaşılır Türkçe bir metindir; asıl teknik hata InnerException'dadır.
/// </summary>
public sealed class ChatServisiHatasi : Exception
{
    public ChatServisiHatasi(string mesaj) : base(mesaj) { }

    public ChatServisiHatasi(string mesaj, Exception? icHata) : base(mesaj, icHata) { }
}
