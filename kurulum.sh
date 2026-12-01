#!/usr/bin/env bash
# macOS / Linux kurulumu
set -e
cd "$(dirname "$0")"
echo
echo "===== Coklu AI Karsilastirma - Kurulum ====="
echo

if ! command -v python3 >/dev/null 2>&1; then
    echo "[HATA] python3 bulunamadi. Python 3.11 veya daha yeni bir surum kurun."
    exit 1
fi

if ! python3 -c "import sys; sys.exit(0 if sys.version_info >= (3, 11) else 1)"; then
    echo "[HATA] Python 3.11 veya daha yeni bir surum gerekli. Bulunan: $(python3 --version)"
    exit 1
fi
echo "Kullanilan Python: $(python3 --version)"

echo "[1/3] Sanal ortam hazirlaniyor (.venv)..."
# Baska bilgisayardan kopyalanan .venv calismaz; bozuksa silinip yeniden olusturulur.
if [ -e .venv/bin/python ] && ! .venv/bin/python -c "import sys" >/dev/null 2>&1; then
    echo "Baska bilgisayardan kopyalanmis veya bozuk sanal ortam bulundu, yeniden olusturuluyor..."
    rm -rf .venv
fi
[ -x .venv/bin/python ] || python3 -m venv .venv

echo "[2/3] Gerekli paketler kuruluyor (internet gerekir)..."
.venv/bin/python -m pip install --disable-pip-version-check -q -r requirements.txt

echo "[3/3] Ayar dosyasi hazirlaniyor..."
if [ ! -f .env ]; then
    cp .env.example .env
    echo ".env dosyasi olusturuldu."
    echo
    echo "Kurulum tamamlandi. .env dosyasina API anahtarlarinizi yazin, sonra ./baslat.sh calistirin."
else
    echo ".env dosyasi zaten var, degistirilmedi."
    echo
    echo "Kurulum tamamlandi. Uygulamayi acmak icin ./baslat.sh calistirin."
fi
