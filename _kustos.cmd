@echo off
rem ------------------------------------------------------------------
rem The one launcher of Kustos. Double-click it for the web page,
rem served by _kustos.py on 127.0.0.1 and opened in Firefox (or the
rem system's browser); a second double-click reuses the page served.
rem With a word it runs that instead:
rem
rem   _kustos.cmd tk               the Tk window, the program as it was
rem   _kustos.cmd logbook          the window's logbook (also graph,
rem                                timeline, monads, map, peritia)
rem   _kustos.cmd office           the base as a room of files (also
rem                                corpus, health), in the web page
rem   _kustos.cmd mens             what to know by heart, asked back (Mens)
rem   _kustos.cmd service [...]    the web app for your devices, behind
rem                                its login (status, stop, start, remove)
rem   _kustos.cmd backup [...]     the daily encrypted backup (status,
rem                                run, test, remove)
rem   _kustos.cmd doctor           ... and every other command:
rem   _kustos.cmd help             lists them
rem
rem The pages and windows open without a console; every other command
rem runs in the console it was typed in. Python 3.14, the version the
rem program is tested with, comes first when it is where the Python
rem install manager puts it; otherwise the Python on the PATH.
rem
rem The program is beside this file, unless a _kustos_program.txt here
rem says, in one line, in which folder it is (from this one, as in
rem ..\dev\project-kustos); then it works on the base of this folder.
rem ------------------------------------------------------------------
setlocal
cd /d "%~dp0"

set "PROG=."
set "ON="
if not exist "_kustos_program.txt" goto :found
set /p PROG=<"_kustos_program.txt"
set "ON=--base ."
:found
for %%I in ("%PROG%") do set "PROG=%%~fI"
if not exist "%PROG%\_kustos.py" goto :noprogram

set "ARGS=%*"
if not defined ARGS set "ARGS=web --browser firefox"
set "WORD=%~1"
if not defined WORD set "WORD=web"
set "WINDOW="
for %%W in (web office mens corpus health tk app logbook graph timeline monads map peritia) do if /i "%WORD%"=="%%W" set "WINDOW=1"

set "PYDIR=%LOCALAPPDATA%\Python\pythoncore-3.14-64"
set "PY=python"
set "PYW=pythonw"
if exist "%PYDIR%\python.exe" (
    set "PY=%PYDIR%\python.exe"
    set "PYW=%PYDIR%\pythonw.exe"
) else (
    where python >nul 2>&1 || goto :nopython
    where pythonw >nul 2>&1 || set "PYW="
)

if defined WINDOW if defined PYW (
    start "" "%PYW%" "%PROG%\_kustos.py" %ON% %ARGS%
    exit /b 0
)
"%PY%" "%PROG%\_kustos.py" %ON% %ARGS%
exit /b %errorlevel%

:noprogram
echo.
echo   The program _kustos.py is not in %PROG%
echo   If a _kustos_program.txt is here, its one line says where to look.
echo.
pause
exit /b 1

:nopython
echo.
echo   Python was not found on the PATH.
echo   Install Python 3.10 or newer, ticking
echo   "Add Python to PATH" during installation.
echo.
pause
exit /b 1
