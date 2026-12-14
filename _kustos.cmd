@echo off
rem ------------------------------------------------------------------
rem Double-click to open Kustos: the web page, served by _kustos.py
rem on 127.0.0.1 and opened in Firefox (or the system's browser when
rem Firefox is not installed). A second double-click reuses the page
rem already served; it stops by itself a while after the page closes.
rem With arguments it runs them instead:  _kustos.cmd doctor
rem The Tk window: _kustos_tk.cmd.
rem Python 3.14, the version the program is tested with, comes first
rem when it is where the Python install manager puts it; otherwise the
rem Python on the PATH.
rem ------------------------------------------------------------------
setlocal
cd /d "%~dp0"

set "ARGS=%*"
if not defined ARGS set "ARGS=web --browser firefox"

set "PY314=%LOCALAPPDATA%\Python\pythoncore-3.14-64\pythonw.exe"
if exist "%PY314%" goto :py314
where pythonw >nul 2>&1 && goto :sem_console
where python  >nul 2>&1 && goto :com_console

echo.
echo   Python was not found on the PATH.
echo   Install Python 3.10 or newer, ticking
echo   "Add Python to PATH" during installation.
echo.
pause
exit /b 1

:py314
start "" "%PY314%" "_kustos.py" %ARGS%
exit /b 0

:sem_console
start "" pythonw "_kustos.py" %ARGS%
exit /b 0

:com_console
python "_kustos.py" %ARGS%
exit /b 0
