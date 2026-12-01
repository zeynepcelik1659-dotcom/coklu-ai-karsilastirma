@echo off
cd /d "%~dp0"
echo.
echo ===== Coklu AI Karsilastirma - Kurulum =====
echo.

rem --- Python 3.11+ bul: once py baslaticisi, sonra python, sonra python3 ---
rem (Microsoft Store kisayolu gercek Python olmadigi icin surum testinden gecemez)
set "PY="
for %%C in ("py -3" "python" "python3") do (
    if not defined PY (
        %%~C -c "import sys; sys.exit(0 if sys.version_info >= (3, 11) else 1)" >nul 2>nul && set "PY=%%~C"
    )
)
if not defined PY (
    echo [HATA] Python 3.11 veya daha yeni bir surum bulunamadi.
    echo https://www.python.org/downloads/ adresinden Python'u kurun.
    echo Kurulum ekraninda "Add python.exe to PATH" kutusunu isaretlemeyi unutmayin.
    echo Microsoft Store aciliyorsa: Ayarlar ^> Uygulamalar ^> Gelismis uygulama ayarlari ^>
    echo Uygulama yurutme diger adlari bolumunden python.exe kisayollarini kapatin.
    pause
    exit /b 1
)
echo Kullanilan Python:
%PY% --version
echo.

%PY% -c "import os, sys; sys.exit(1 if len(os.getcwd()) > 120 else 0)"
if errorlevel 1 (
    echo [UYARI] Proje klasorunun yolu cok uzun. Windows 260 karakter sinirina takilabilir.
    echo         Projeyi C:\Projeler\coklu-ai gibi kisa bir yola tasimaniz onerilir.
    echo.
)

echo [1/3] Sanal ortam hazirlaniyor (.venv)...
rem Baska bilgisayardan kopyalanan .venv calismaz; bozuksa silinip yeniden olusturulur.
if exist ".venv\Scripts\python.exe" (
    ".venv\Scripts\python.exe" -c "import sys" >nul 2>nul || (
        echo Baska bilgisayardan kopyalanmis veya bozuk sanal ortam bulundu, yeniden olusturuluyor...
        rmdir /s /q ".venv"
    )
)
if not exist ".venv\Scripts\python.exe" (
    %PY% -m venv .venv || (
        echo [HATA] Sanal ortam olusturulamadi.
        pause
        exit /b 1
    )
)

echo [2/3] Gerekli paketler kuruluyor (internet gerekir)...
".venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r requirements.txt
if errorlevel 1 (
    echo [HATA] Paketler kurulamadi. Internet baglantinizi kontrol edip tekrar deneyin.
    pause
    exit /b 1
)

echo [3/3] Ayar dosyasi hazirlaniyor...
set "ENVNEW="
if not exist ".env" (
    copy ".env.example" ".env" >nul
    set "ENVNEW=1"
    echo .env dosyasi olusturuldu.
) else (
    echo .env dosyasi zaten var, degistirilmedi.
)

echo.
echo Kurulum tamamlandi.
if defined ENVNEW (
    echo Simdi .env dosyasini Not Defteri ile acip API anahtarlarinizi yazin,
    echo ardindan baslat.bat dosyasini calistirin.
) else (
    echo Uygulamayi acmak icin baslat.bat dosyasini calistirin.
)
echo.
pause
