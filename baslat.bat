@echo off
cd /d "%~dp0"
".venv\Scripts\python.exe" -c "import fastapi, uvicorn, httpx, dotenv" >nul 2>nul
if errorlevel 1 (
    echo Uygulama bu bilgisayarda henuz kurulmamis veya kurulum bozuk.
    echo Lutfen once kurulum.bat dosyasini calistirin.
    pause
    exit /b 1
)
".venv\Scripts\python.exe" run.py
pause
