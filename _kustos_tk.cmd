@echo off
rem ------------------------------------------------------------------
rem Double-click to open Kustos's Tk window (the window of before the
rem web page; it keeps the monads, the timeline and the logbook until
rem the page has them).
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
