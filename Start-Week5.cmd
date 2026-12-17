@echo off
setlocal
cd /d "%~dp0backend"
if not exist ".venv\Scripts\python.exe" goto missing
if not exist ".env" goto missing
".venv\Scripts\python.exe" week5_demo.py
if errorlevel 1 pause
exit /b
:missing
echo Set up backend/.venv and backend/.env as described in README.md.
pause
exit /b 1
