# Çoklu AI Karşılaştırma

Bir soruyu birkaç yapay zekâya aynı anda soran, her cevabı ayrı kartta gösteren,
ardından cevapları karşılaştırıp tek bir ortak cevap oluşturan web uygulaması.
Uygulama bilgisayarınızda çalışır ve tarayıcıda açılır.

Ayrıntılı kurulum ve kullanım anlatımı Word dokümanındadır: `docs/` klasörü.

## Nasıl çalışır?

1. Kullanıcı soruyu yazar ve **Gönder**'e basar.
2. Soru, aktif bütün yapay zekâlara **aynı anda ve birbirinden bağımsız** gönderilir.
3. Her cevap geldiği anda kendi kartında görünür (yavaş olan diğerlerini bekletmez).
4. Bütün cevaplar gelince merkezi sistem cevapları karşılaştırır: ortak noktalar,
   farklı görüşler, çelişkiler, eksik bilgiler ve tutarlılık puanı.
5. Tek bir ortak cevap oluşturulur ve hangi cevaplardan yararlanıldığı gösterilir.
6. Kullanıcı cevaplara ve ortak cevaba geri bildirim verir; her şey kaydedilir.

Yapay zekâlar birbiriyle haberleşmez; bütün işlemleri merkezi uygulama yönetir.

## Gereksinimler

- Python 3.11 veya daha yeni (https://www.python.org/downloads/)
  Kurulumda **"Add python.exe to PATH"** kutusunu işaretleyin.
- İnternet bağlantısı (paket kurulumu ve bulut yapay zekâ servisleri için)
- Proje klasörü çok uzun bir yolda olmamalı (Windows'un 260 karakter sınırı).

Ayrı bir web sunucusu (Apache vb.) veya veritabanı sunucusu **gerekmez**
(sunucu: Uvicorn, veritabanı: SQLite dosyası `data/app.db`).

## Kurulum (Windows)

1. `kurulum.bat` dosyasına çift tıklayın.
2. Oluşan `.env` dosyasını Not Defteri ile açıp API anahtarlarınızı yazın.
3. `baslat.bat` dosyasına çift tıklayın. Tarayıcı otomatik açılır: http://127.0.0.1:8000

macOS / Linux: `./kurulum.sh`, ardından `./baslat.sh`

## Başka bilgisayara / hocaya teslim

```
paketle.bat                  -> teslim\CokluAI_teslim_<tarih>.zip (API anahtarı içermez)
paketle.bat --anahtarlarla   -> .env de eklenir; YALNIZCA hocaya özel teslim için
```

Anahtarlı pakete `.env` dosyasının yalnızca uygulamanın kullandığı anahtarları konur.
Paket `.venv`, `data` ve `logs` içermez; karşı bilgisayarda zip kısa bir yola çıkarılır,
`kurulum.bat` ve `baslat.bat` çalıştırılır. Proje `.venv` ile kopyalanmış olsa bile
kurulum bozuk sanal ortamı algılayıp yeniden oluşturur. 8000 portu doluysa uygulama
sıradaki boş portu kullanır.

## API anahtarları

Anahtarlar yalnızca `.env` dosyasında durur, tarayıcıya gönderilmez ve **GitHub'a yüklenmez**.
Anahtarı girilmeyen sistem uygulamada "Anahtar yok" olarak görünür, diğerleri çalışmaya devam eder.

| Sistem | Nereden alınır | Ücret |
|---|---|---|
| Google Gemini | https://aistudio.google.com/apikey | Ücretsiz |
| OpenAI gpt-oss + Alibaba Qwen (Groq) | https://console.groq.com/keys | Ücretsiz |
| Meta Llama + Mistral (Cloudflare Workers AI) | https://dash.cloudflare.com | Ücretsiz |
| Yerel model (Ollama) | https://ollama.com/download | Anahtar gerekmez |
| ChatGPT | https://platform.openai.com/api-keys | Ücretli (isteğe bağlı) |
| Claude | https://console.anthropic.com | Ücretli (isteğe bağlı) |

Yeni bir yapay zekâ eklemek için `providers.json` dosyasına bir kayıt eklemek yeterlidir.

## Testler

```
.venv\Scripts\python -m pip install -r requirements-dev.txt
.venv\Scripts\python -m pytest
```

Testlerde yapay zekâ servisleri taklit edilir (internete istek gitmez). Bu taklit cevaplar
yalnızca testlerde kullanılır; uygulama hiçbir zaman sahte cevap göstermez.

## Klasör yapısı

```
app/
  config.py        .env ve providers.json okuma
  providers.py     Yapay zekâ servislerine bağlantı ve hata sınıflandırma
  orchestrator.py  Soruyu bütün sistemlere aynı anda gönderme
  compare.py       Karşılaştırma ve ortak cevap
  db.py            SQLite veritabanı (sorgular, cevaplar, ortak cevaplar, geri bildirimler)
  main.py          Web sunucusu ve API uçları
static/            Arayüz (HTML, CSS, JavaScript)
tests/             Otomatik testler
providers.json     Yapay zekâ sistemleri listesi
.env.example       Anahtar şablonu (.env dosyasına kopyalanır)
kurulum.bat        Windows kurulumu
baslat.bat         Windows'ta başlatma
run.py             Başlatma betiği
```
