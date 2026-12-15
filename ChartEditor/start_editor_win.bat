@echo off
setlocal
cd /d "%~dp0"
set "URL=http://127.0.0.1:8765"

powershell -NoProfile -Command "try { $c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 8765); $c.Close(); exit 0 } catch { exit 1 }"
if "%ERRORLEVEL%"=="0" goto already_running

where py >nul 2>nul
if not "%ERRORLEVEL%"=="0" goto try_python
py -3 -c "import sys, http.server; sys.exit(0 if sys.version_info >= (3, 7) else 1)" >nul 2>nul
if not "%ERRORLEVEL%"=="0" goto try_python

call :launch_browser_async
py -3 "%~dp0server.py"
set "EXIT_CODE=%ERRORLEVEL%"
goto check_exit

:try_python
where python >nul 2>nul
if not "%ERRORLEVEL%"=="0" goto try_powershell
python -c "import sys, http.server; sys.exit(0 if sys.version_info >= (3, 7) else 1)" >nul 2>nul
if not "%ERRORLEVEL%"=="0" goto try_powershell

call :launch_browser_async
python "%~dp0server.py"
set "EXIT_CODE=%ERRORLEVEL%"
goto check_exit

:try_powershell
echo Python 3 not detected; starting built-in Windows PowerShell server...
call :launch_browser_async
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0server_win_fallback.ps1"
set "EXIT_CODE=%ERRORLEVEL%"
goto check_exit

:already_running
start "" "%URL%"
exit /b 0

:launch_browser_async
start "" /b powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command "for ($i = 0; $i -lt 60; $i++) { try { $c = New-Object System.Net.Sockets.TcpClient('127.0.0.1', 8765); $c.Close(); Start-Process 'http://127.0.0.1:8765'; break } catch { Start-Sleep -Milliseconds 250 } }"
exit /b 0

:check_exit
if not "%EXIT_CODE%"=="0" goto startup_failed
exit /b 0

:startup_failed
echo.
echo [Error] Chart Editor server exited with code %EXIT_CODE%.
pause
exit /b %EXIT_CODE%
