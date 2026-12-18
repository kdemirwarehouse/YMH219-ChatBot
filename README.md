[![CI](https://github.com/kdemirwarehouse/YMH219-ChatBot/actions/workflows/ci.yml/badge.svg)](https://github.com/kdemirwarehouse/YMH219-ChatBot/actions/workflows/ci.yml)

# YMH219 Chatbot

Yerel Ollama'ya (`http://localhost:11434/api/chat`, varsayılan model `llama3.2:3b`) bağlanan, konuşma geçmişini tutarak bağlamı koruyan C# (.NET 10, Windows Forms) sohbet botu.

- `src/Chatbot.Core`: sohbet mantığı (UI'dan bağımsız)
- `src/Chatbot.WinForms`: Windows Forms arayüzü
- `tests/Chatbot.Tests`: xUnit testleri (`Kategori=Verify` ve `Kategori=E2E`)

## Test

```
dotnet test --filter "Kategori!=E2E"   # sahte HTTP ile, Ollama gerekmez
dotnet test --filter "Kategori=E2E"    # gerçek Ollama gerekir (yoksa atlanır; OLLAMA_ZORUNLU=1 ise hata verir)
```
