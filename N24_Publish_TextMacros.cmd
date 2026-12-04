@echo off
REM ==============================================================================
REM Projekt : N24_TextMacros
REM Datei   : N24_Publish_TextMacros.cmd
REM Version : 1.0.0
REM Verlauf : 1.0.0 (2026-12-04) Erstversion: Publish nach D:\#Programme\TextMakro
REM Aufruf  : N24_Publish_TextMacros.cmd [/nopause]
REM ==============================================================================
setlocal

REM Zielordner des Publish (ohne abschliessenden Backslash)
set "TARGET=D:\#Programme\TextMakro"
REM Projektdatei liegt neben diesem Skript
set "PROJ=%~dp0TextMacros.vbproj"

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
echo TextMacros Version %VER% wird nach %TARGET% publisht ...

REM Laufende Instanz beenden, sonst ist die EXE gesperrt
taskkill /F /IM TextMacros.exe >nul 2>&1
timeout /t 2 /nobreak >nul

REM Zielordner anlegen
if not exist "%TARGET%" mkdir "%TARGET%"

REM Publish: Release, win-x64, framework-dependent (.NET 10 Desktop Runtime noetig), Single-File, ohne PDB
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

echo Fertig: %TARGET%\TextMacros.exe
set "RC=0"
goto :end

:fail
set "RC=1"

:end
if /i not "%~1"=="/nopause" pause
endlocal & exit /b %RC%