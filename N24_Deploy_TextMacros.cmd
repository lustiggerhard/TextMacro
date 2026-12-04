@echo off
REM ==============================================================================
REM Projekt : N24_TextMacros
REM Datei   : N24_Deploy_TextMacros.cmd
REM Version : 1.0.1
REM Verlauf : 1.0.1 (2026-12-04) Fix MSB1001: --no-incremental ist bei dotnet publish ungueltig, stattdessen dotnet clean vorher
REM Verlauf : 1.0.0 (2026-12-04) Erstversion: alle TextMacros-Prozesse beenden, sauber bauen, nach D:\#Programme\TextMakro deployen, neu starten
REM Aufruf  : N24_Deploy_TextMacros.cmd [/nopause] [/nostart]
REM ==============================================================================
setlocal EnableExtensions

REM Zielordner des Deployments (ohne abschliessenden Backslash)
set "TARGET=D:\#Programme\TextMakro"
REM Projektdatei liegt neben diesem Skript
set "PROJ=%~dp0TextMacros.vbproj"
set "NOPAUSE=0"
set "NOSTART=0"
if /i "%~1"=="/nopause" set "NOPAUSE=1"
if /i "%~2"=="/nopause" set "NOPAUSE=1"
if /i "%~1"=="/nostart" set "NOSTART=1"
if /i "%~2"=="/nostart" set "NOSTART=1"

REM dotnet SDK vorhanden?
where dotnet >nul 2>&1
if errorlevel 1 (
    echo FEHLER: dotnet SDK nicht gefunden.
    goto :fail
)

REM Projektdatei vorhanden?
if not exist "%PROJ%" (
    echo FEHLER: Projektdatei fehlt: %PROJ%
    goto :fail
)

REM Version aus der vbproj lesen (nur Anzeige)
set "VER=?"
for /f "tokens=3 delims=<>" %%v in ('findstr /r "<Version>" "%PROJ%"') do set "VER=%%v"
echo TextMacros Version %VER% wird nach %TARGET% deployt ...

REM Schritt 1: alle laufenden TextMacros-Prozesse beenden (auch alle Instanzen aller Benutzersitzungen)
echo [1/4] Beende laufende TextMacros-Prozesse ...
taskkill /F /T /IM TextMacros.exe >nul 2>&1

REM Warten, bis wirklich kein Prozess mehr laeuft (max. 10 s)
set "TRIES=0"
:waitkill
tasklist /FI "IMAGENAME eq TextMacros.exe" 2>nul | find /i "TextMacros.exe" >nul
if errorlevel 1 goto :killed
set /a TRIES+=1
if %TRIES% GEQ 10 (
    echo FEHLER: TextMacros.exe laesst sich nicht beenden.
    goto :fail
)
taskkill /F /T /IM TextMacros.exe >nul 2>&1
timeout /t 1 /nobreak >nul
goto :waitkill
:killed

REM Build-Server beenden, damit keine Datei im Zielordner oder in obj/bin gesperrt bleibt
dotnet build-server shutdown >nul 2>&1

REM Schritt 2: Zielordner anlegen
echo [2/4] Bereite Zielordner vor ...
if not exist "%TARGET%" mkdir "%TARGET%"

REM Schritt 3: sauber bauen und deployen (Release, win-x64, framework-dependent, Single-File, ohne PDB)
echo [3/4] Baue und deploye ...
dotnet clean "%PROJ%" -c Release --nologo >nul 2>&1
dotnet publish "%PROJ%" -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o "%TARGET%" --nologo
if errorlevel 1 (
    echo FEHLER: dotnet publish fehlgeschlagen.
    goto :fail
)

REM Ergebnis pruefen
if not exist "%TARGET%\TextMacros.exe" (
    echo FEHLER: TextMacros.exe fehlt im Zielordner.
    goto :fail
)

REM Schritt 4: Anwendung neu starten
if "%NOSTART%"=="1" (
    echo [4/4] Start uebersprungen /nostart
) else (
    echo [4/4] Starte TextMacros ...
    start "" "%TARGET%\TextMacros.exe"
)

echo Fertig: %TARGET%\TextMacros.exe
set "RC=0"
goto :end

:fail
set "RC=1"

:end
if "%NOPAUSE%"=="0" pause
endlocal & exit /b %RC%
