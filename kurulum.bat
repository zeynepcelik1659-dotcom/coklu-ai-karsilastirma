@echo off
cd /d "%~dp0"
echo.
echo ===== Coklu AI Karsilastirma - Kurulum =====
echo.

set "PY="
where python >nul 2>nul && set "PY=python"
if not defined PY (
    where py >nul 2>nul && set "PY=py -3"
)
if not defined PY (
    echo [HATA] Python bulunamadi.
    echo https://www.python.org/downloads/ adresinden Python 3.11 veya daha yeni bir surum kurun.
    echo Kurulum ekraninda "Add python.exe to PATH" kutusunu isaretlemeyi unutmayin.
    pause
    exit /b 1
)

%PY% -c "import sys; sys.exit(0 if sys.version_info >= (3, 11) else 1)" 2>nul
if errorlevel 1 (
    echo [HATA] Python 3.11 veya daha yeni bir surum gerekli. Bulunan:
    %PY% --version
    pause
    exit /b 1
)

%PY% -c "import os, sys; sys.exit(1 if len(os.getcwd()) > 120 else 0)"
if errorlevel 1 (
    echo [UYARI] Proje klasorunun yolu cok uzun. Windows 260 karakter sinirina takilabilir.
    echo         Projeyi C:\Projeler\coklu-ai gibi kisa bir yola tasimaniz onerilir.
    echo.
)

echo [1/3] Sanal ortam hazirlaniyor (.venv)...
if not exist ".venv\Scripts\python.exe" %PY% -m venv .venv
if errorlevel 1 (
    echo [HATA] Sanal ortam olusturulamadi.
    pause
    exit /b 1
)

echo [2/3] Gerekli paketler kuruluyor (internet gerekir)...
".venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r requirements.txt
if errorlevel 1 (
    echo [HATA] Paketler kurulamadi. Internet baglantinizi kontrol edip tekrar deneyin.
    pause
    exit /b 1
)

echo [3/3] Ayar dosyasi hazirlaniyor...
if not exist ".env" (
    copy ".env.example" ".env" >nul
    echo .env dosyasi olusturuldu.
) else (
    echo .env dosyasi zaten var, degistirilmedi.
)

echo.
echo Kurulum tamamlandi.
echo Simdi .env dosyasini Not Defteri ile acip API anahtarlarinizi yazin,
echo ardindan baslat.bat dosyasini calistirin.
echo.
pause
