# Çoklu AI Karşılaştırma

Bir soruyu birkaç yapay zekâya aynı anda soran, her cevabı ayrı kutuda gösteren,
ardından cevapları karşılaştırıp tek bir ortak cevap oluşturan web uygulaması.
Uygulama bilgisayarınızda çalışır ve tarayıcıda açılır.

Ayrıntılı kurulum ve kullanım anlatımı Word dokümanında yer alacaktır (`docs/`).

## Gereksinimler

- Python 3.11 veya daha yeni (https://www.python.org/downloads/)
  Kurulumda **"Add python.exe to PATH"** kutusunu işaretleyin.
- İnternet bağlantısı (paket kurulumu ve bulut yapay zekâ servisleri için)
- Proje klasörü kısa bir yolda olmalı (ör. `C:\Projeler\coklu-ai`).
  Çok uzun yollarda Windows'un 260 karakter sınırı yüzünden kurulum başarısız olabilir.

Ayrı bir web sunucusu (Apache vb.) veya veritabanı sunucusu **gerekmez**.

## Kurulum (Windows)

1. `kurulum.bat` dosyasına çift tıklayın.
2. Oluşan `.env` dosyasını Not Defteri ile açıp API anahtarlarınızı yazın.
3. `baslat.bat` dosyasına çift tıklayın. Tarayıcı otomatik açılır: http://127.0.0.1:8000

macOS / Linux: `./kurulum.sh`, ardından `./baslat.sh`

## API anahtarları

Anahtarlar yalnızca `.env` dosyasında durur ve **GitHub'a yüklenmez**.
Anahtarı girilmeyen sistem uygulamada "Anahtar yok" olarak görünür, diğerleri çalışmaya devam eder.

| Sistem | Nereden alınır | Ücret |
|---|---|---|
| Google Gemini | https://aistudio.google.com/apikey | Ücretsiz |
| OpenAI gpt-oss + Alibaba Qwen (Groq) | https://console.groq.com/keys | Ücretsiz |
| Meta Llama (Cloudflare Workers AI) | https://dash.cloudflare.com | Ücretsiz |
| Mistral | https://console.mistral.ai/api-keys | Ücretsiz (Experiment planı) |
| Yerel model (Ollama) | https://ollama.com/download | Anahtar gerekmez |
| ChatGPT | https://platform.openai.com/api-keys | Ücretli (isteğe bağlı) |
| Claude | https://console.anthropic.com | Ücretli (isteğe bağlı) |

## Klasör yapısı

```
app/            Sunucu kodu (FastAPI)
  config.py     .env ve providers.json okuma
  db.py         SQLite veritabanı (data/app.db otomatik oluşur)
  main.py       Web sunucusu ve API uçları
static/         Arayüz (HTML, CSS, JavaScript)
providers.json  Yapay zekâ sistemleri listesi (yeni sistem buraya eklenir)
.env.example    Anahtar şablonu (.env dosyasına kopyalanır)
kurulum.bat     Windows kurulumu
baslat.bat      Windows'ta başlatma
run.py          Başlatma betiği
```
