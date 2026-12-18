[![CI](https://github.com/kdemirwarehouse/YMH219-ChatBot/actions/workflows/ci.yml/badge.svg)](https://github.com/kdemirwarehouse/YMH219-ChatBot/actions/workflows/ci.yml)

# YMH219 Chatbot

Bilgisayarda yerel çalışan bir yapay zekâ modeline (Ollama) bağlanan, konuşma geçmişini tutarak önceki mesajları hatırlayan bir sohbet botu. C# (.NET 10) ve Windows Forms ile yazıldı. Hiçbir bulut servisi, hesap veya API anahtarı gerekmez.

**Öğrenci:** Abdulkadir Demir, 240541007

## İçindekiler
- [Teknolojiler](#teknolojiler)
- [Model tercihi](#model-tercihi)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Temel özellikler](#temel-özellikler)
- [Proje yapısı](#proje-yapısı)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Sonuçlar](#sonuçlar)
- [Bilinen sınırlamalar](#bilinen-sınırlamalar)

## Teknolojiler

| Teknoloji | Ne için kullanıldı |
|---|---|
| C# / .NET 10 | Ana dil ve çalışma ortamı |
| Windows Forms | Masaüstü arayüz |
| `HttpClient` | Ollama'ya HTTP POST/GET istekleri (.NET ile birlikte gelir) |
| `System.Text.Json` | İsteği JSON'a çevirme, cevabı okuma, sohbeti dosyaya kaydetme (.NET ile birlikte gelir) |
| `async` / `await` | Arayüzü dondurmadan ağ isteği beklemek |
| xUnit | Test çerçevesi |
| GitHub Actions | Otomatik derleme ve test (CI) |

**NuGet paketleri:** Uygulama kodu (`Chatbot.Core`, `Chatbot.WinForms`) ek bir NuGet paketi kullanmaz; HTTP ve JSON işleri .NET'in kendi kütüphaneleriyle yapılır. Yalnızca test projesinde şunlar vardır:

- `xunit` 2.9.3
- `xunit.runner.visualstudio` 3.1.4
- `Microsoft.NET.Test.Sdk` 17.14.1
- `coverlet.collector` 6.0.4

## Model tercihi

**Yerel Ollama, varsayılan model `llama3.2:3b`.** Neden:

- **Ücretsiz ve anahtarsız:** Bulut API'si gibi hesap, kredi kartı veya gizli anahtar gerekmez.
- **Gizlilik:** Yazılanlar bilgisayardan dışarı çıkmaz.
- **Çevrimdışı çalışır:** Model bir kez indirildikten sonra internet gerekmez.
- **Küçük ve hızlı:** ~2 GB'lık 3 milyar parametreli model, ekran kartı olmayan bir bilgisayarda bile makul sürede cevap verir.
- **Test edilebilir:** Aynı servis CI ortamında (GitHub Actions) da kurulup gerçek modelle denenebilir.

Arayüzdeki **Model** listesinden Ollama'da yüklü başka modeller de seçilebilir.

## Kurulum ve çalıştırma

**Gereksinimler:** Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download), [Ollama](https://ollama.com/download).

1. **Ollama'yı kur:** https://ollama.com/download adresinden Windows kurulumunu indirip çalıştır. Kurulumdan sonra Ollama arka planda çalışır (sistem tepsisinde simgesi görünür).
2. **Modeli indir:**
   ```
   ollama pull llama3.2:3b
   ```
3. **Ollama'nın çalıştığını kontrol et:** Tarayıcıda `http://localhost:11434` adresi "Ollama is running" yazmalı. Çalışmıyorsa `ollama serve` komutunu ayrı bir terminalde başlat.
4. **Projeyi indir ve çalıştır:**
   ```
   git clone https://github.com/kdemirwarehouse/YMH219-ChatBot.git
   cd YMH219-ChatBot
   dotnet run --project src/Chatbot.WinForms
   ```
   Visual Studio ile de açılabilir: `YMH219-Chatbot.slnx` dosyasını aç, başlangıç projesi olarak `Chatbot.WinForms`'u seç, **F5**.
5. **Testleri çalıştır:**
   ```
   dotnet test --filter "Kategori!=E2E"   # Verify: sahte HTTP ile, Ollama gerekmez
   dotnet test --filter "Kategori=E2E"    # E2E: gerçek Ollama gerekir
   ```
   Ollama kapalıyken E2E testleri atlanır (skip). `OLLAMA_ZORUNLU=1` ortam değişkeni varsa (CI'da olduğu gibi) atlanmaz, başarısız olur.

## Temel özellikler

- **Bağlamı koruyan sohbet:** Her mesajda önceki konuşmanın tamamı modele gönderilir; bot "az önce ne dedim" sorusuna cevap verebilir.
- **Cevap canlı akar (streaming):** Cevap, model ürettikçe parça parça ekrana yazılır; tamamının bitmesi beklenmez. Ollama'nın `stream: true` kipi (satır satır JSON) kullanılır.
- **Durdur düğmesi:** İstek sürerken `Gönder` yerine `Durdur` görünür; uzun bir cevap istediğin an kesilebilir (yazdığın metin kutuya geri gelir, mesaj geçmişe eklenmez).
- **Arayüz donmaz:** Gönderim `async/await` ile yapılır. İstek sürerken kutu ve düğmeler pasif olur, "Bot yazıyor..." görünür.
- **Enter gönderir, Shift+Enter alt satıra geçer.** Boş mesaj gönderilmez.
- **Anlaşılır hata mesajları:** Ollama kapalıysa, zaman aşımı olursa, HTTP hatası veya bozuk cevap gelirse Türkçe bir uyarı gösterilir; uygulama çökmez. Hata olunca gönderilemeyen mesaj geçmişte yarım kalmaz ve kutuya geri konur.
- **Kayan bağlam penceresi:** Sohbet uzadıkça istek ve cevap süresi büyümesin diye modele son 40 mesaj gönderilir (`ChatServisi.EnFazlaMesaj`). Tam geçmiş saklanır; kaydet/yükle ve ekran etkilenmez. Pencere hiçbir zaman yarım bir turla (soruyu olmayan bir cevapla) başlamaz.
- **Sistem talimatı:** Botun rolü belirlenir (varsayılan: Nesne Tabanlı Programlama dersi asistanı). Arayüzden değiştirilebilir, geçmiş temizlenince korunur.
- **Model seçimi:** Yüklü modeller `GET /api/tags` ile listelenir. Liste alınamazsa varsayılan model kullanılır.
- **Geçmişi temizle:** Düğme veya `/temizle` komutu.
- **Ayarlar hatırlanır:** Seçili model ve sistem talimatı `%AppData%\YMH219Chatbot\ayarlar.json` dosyasında saklanır; uygulama yeniden açılınca aynı ayarlarla başlar. Dosya yoksa ya da bozuksa varsayılan ayarlar kullanılır, uygulama engellenmez.
- **Kaydet / Yükle:** Sohbet JSON dosyasına (kaydedildiği modelin adıyla birlikte) kaydedilir ve geri yüklenir; yüklemede o model yüklüyse seçilir. Bozuk dosya anlaşılır bir hatayla reddedilir, mevcut sohbet bozulmaz.
- **Otomatik test ve CI:** Sahte `HttpMessageHandler` ile Verify testleri, gerçek Ollama ile E2E testleri; her PR'da GitHub Actions çalıştırır.

## Proje yapısı

```
src/Chatbot.Core/       Sohbet mantığı (arayüzden bağımsız)
  ChatServisi.cs          Geçmiş, istek gönderme, hata yönetimi
  ModelListesiServisi.cs  Yüklü modelleri listeleme
  SohbetDosyasi.cs        JSON'a kaydet / yükle
  AyarDeposu.cs           Model ve talimat tercihlerini saklar
  Mesaj.cs                Tek bir mesaj (role, content)
  ChatServisiHatasi.cs    Tek tip özel istisna
src/Chatbot.WinForms/   Arayüz (ince katman, mantık içermez)
tests/Chatbot.Tests/    xUnit testleri (Verify + E2E)
.github/workflows/      CI (Verify ve E2E işleri)
```

## Ekran görüntüleri

### Bağlam korunuyor
Bot, ilk mesajda verilen ismi ikinci soruda hatırlıyor (her istekte önceki konuşma da gönderiliyor).

![Bağlamın korunduğu sohbet](docs/ekran-goruntuleri/01-baglam-korunuyor.png)

### Hata mesajı
Ollama kapalıyken anlaşılır bir uyarı gösterilir, uygulama çökmez; yazılan mesaj kutuya geri konur.

![Ollama kapalıyken hata mesajı](docs/ekran-goruntuleri/02-hata-mesaji.png)

### Canlı akış ve Durdur
İstek sürerken cevap parça parça yazılır, "Bot yazıyor..." görünür ve `Gönder` yerine `Durdur` çıkar.

![Akan cevap ve Durdur düğmesi](docs/ekran-goruntuleri/04-akis-ve-durdur.png)

### Sistem talimatı
"Sistem talimatı..." ile botun rolü değiştirildi (burada: korsan gibi konuş). Üstteki listeden model de seçilebilir.

![Sistem talimatı ile değişen bot davranışı](docs/ekran-goruntuleri/03-sistem-talimati.png)

## Sonuçlar

Aşağıdaki sayılar gerçek koşulardan alındı (bu depodaki test ve CI çıktıları ile geliştirme bilgisayarında yapılan ölçümler).

### Testler
| Küme | Sayı | Sonuç | Süre |
|---|---|---|---|
| Verify (sahte HTTP, Ollama gerekmez) | 64 | 64 geçti | ~1 sn |
| E2E (gerçek Ollama, `llama3.2:3b`) | 3 | 3 geçti | ~7 sn (CI), ~8-15 sn (yerel) |

- Verify testleri şunları kapsar: bağlamın isteğe doğru gönderilmesi, sistem mesajının sırası ve temizlemede korunması, hata türlerinin (bağlantı, zaman aşımı, HTTP kodu, bozuk JSON) tek tip hataya çevrilmesi ve geçmişin bozulmaması, akışın parça parça okunması ve iptali, kayan bağlam penceresi, kaydet-yükle sonrası geçmişin aynı kalması, ayar dosyasının eksik/bozuk olması.
- E2E testleri: tek mesaja cevap, akışın birden çok parçada gelmesi, ikinci cevapta ismin hatırlanması (bağlam).
- Her PR'da GitHub Actions'ta `Verify` (Windows, tüm solution derlenir) ve `E2E` (Ubuntu, Ollama kurulur, model önbellekten gelir) işleri çalışır. E2E CI'da Ollama yoksa atlanmaz, **başarısız olur** (`OLLAMA_ZORUNLU=1`).

### Kod kapsamı (`Chatbot.Core`, Verify testleriyle)
| Satır | Dal |
|---|---|
| %96,7 | %88,1 |

Kapsam her CI koşusunda `Verify` işinin özet sayfasına yazılır.

### Hız (`llama3.2:3b`, tek soru, `temperature=0`, 6 çalıştırma)
| Ortam | Cevap süresi (72 token) | İlk token'a kadar | Üretim hızı |
|---|---|---|---|
| Geliştirme bilgisayarı (Intel i7-13620H, NVIDIA RTX 4060 Laptop GPU), sıcak | ~0,9 sn | ~45 ms | ~86 token/sn |
| Aynı bilgisayar, ilk istek (ön ısınma olmadan) | ~1,3 sn | ~340 ms | ~82 token/sn |
| GitHub Actions (CPU-only Linux), 3 E2E testi birlikte | 7 sn toplam | - | - |

Çıkarım: model ekran kartı olmadan da (CI makinesinde) kullanılabilir sürede cevap veriyor; ekran kartıyla cevap neredeyse anında başlıyor. Akışlı gösterim sayesinde cevabın tamamı beklenmeden ilk kelimeler görünür.

### Sürekli teslim
- Her özellik ayrı dalda, ayrı commit'lerle, PR üzerinden birleştirildi; her PR'da iki zorunlu kontrol (`Verify`, `E2E`) yeşil.
- Derleme: 0 uyarı, 0 hata (`TreatWarningsAsErrors`, analizörler açık).
## Bilinen sınırlamalar

- **Çok eski mesajlar unutulur:** Modele her istekte yalnızca son 40 konuşma mesajı (ve sistem talimatı) gönderilir; sohbet uzasa da istek büyümez. Bunun bedeli, bu pencerenin dışına çıkan eski mesajların bot tarafından hatırlanmamasıdır (ekranda ve kayıt dosyasında yine durur). Eski mesajlar özetlenmez.
- **Tek sohbet:** Aynı anda tek bir konuşma tutulur; birden fazla sohbet sekmesi yok.
- **Küçük model:** `llama3.2:3b` Türkçede ara sıra hata yapabilir veya bağlamı kaçırabilir. Cevaplar her seferinde aynı olmaz.
- **Zaman aşımı:** Akışta 120 saniye boyunca hiç parça gelmezse istek hata ile bitirilir (parçalar arasındaki sessizlik süresi ölçülür).
- **Yalnızca Windows:** Arayüz Windows Forms olduğu için Linux/macOS'ta çalışmaz (çekirdek ve testler çalışır).
