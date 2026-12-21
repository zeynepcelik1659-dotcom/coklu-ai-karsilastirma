@echo off
rem C# teslim paketini olusturur. Anahtarli paket icin: paketle.bat -Anahtarlarla
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0paketle.ps1" %*
pause
