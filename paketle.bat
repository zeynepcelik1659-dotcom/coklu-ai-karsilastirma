@echo off
cd /d "%~dp0"
rem Kullanim: paketle.bat               (anahtarsiz paket)
rem           paketle.bat --anahtarlarla (.env dahil; yalnizca hocaya ozel teslim icin)
".venv\Scripts\python.exe" paketle.py %*
pause
