@echo off
rem ------------------------------------------------------------------
rem Double-click to open Kustos's Tk window: the program as it was
rem before the web page, which _kustos.cmd opens. Both can be open.
rem ------------------------------------------------------------------
setlocal
cd /d "%~dp0"

set "PY314=%LOCALAPPDATA%\Python\pythoncore-3.14-64\pythonw.exe"
if exist "%PY314%" (
    start "" "%PY314%" "_kustos.py"
    exit /b 0
)
where pythonw >nul 2>&1 && (
    start "" pythonw "_kustos.py"
    exit /b 0
)
python "_kustos.py"
