@echo off
setlocal
cd /d "%~dp0"
set "URL=http://127.0.0.1:8765"

powershell -NoProfile -Command "try { $c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 8765); $c.Close(); exit 0 } catch { exit 1 }"
if %ERRORLEVEL% EQU 0 (
    start "" "%URL%"
    exit /b 0
)

where py >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    py -3 -c "import http.server" >nul 2>nul
    if %ERRORLEVEL% EQU 0 (
        start "" cmd /c "timeout /t 1 /nobreak >nul & start "" "%URL%""
        py -3 "%~dp0server.py"
        exit /b 0
    )
)

where python >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    python -c "import http.server" >nul 2>nul
    if %ERRORLEVEL% EQU 0 (
        start "" cmd /c "timeout /t 1 /nobreak >nul & start "" "%URL%""
        python "%~dp0server.py"
        exit /b 0
    )
)

echo Python 3 not detected; starting built-in Windows PowerShell server...
start "" cmd /c "timeout /t 1 /nobreak >nul & start "" "%URL%""
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0server_win_fallback.ps1"
