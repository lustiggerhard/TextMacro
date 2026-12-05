# N24_TextMacros

Text-Expander für Windows im Stil von PhraseExpress: Tray-Anwendung mit Autotext-Kürzeln, globalen Hotkeys,
Phrasenliste per Tray-Klick, Phrasenverwaltung (Baum mit Drag und Drop) und PhraseExpress-kompatiblen Makros.
VB.NET, WinForms, .NET 10.

## Funktionen

- Autotext: Kürzel (z. B. `;mfg`) werden beim Tippen ersetzt, optional sofort ohne Trennzeichen; ist ein Kürzel der Anfang eines längeren, löst es nach 700 ms ohne weitere Taste (oder sofort per Leertaste/Enter/Tab) aus
- Linksklick auf das Tray-Icon zeigt die Liste aller Phrasen, ein Klick fügt den Text im zuvor aktiven Fenster ein
- Globale Hotkeys pro Phrase, Hotkey für die Phrasenliste, Hotkey „Neue Phrase aus Auswahl“
- Kürzel/Hotkeys pro Anwendung beschränkbar (exe-Name), globale Ausschlussliste
- Markierter Text wird beim Auslösen per Hotkey in die Zwischenablage kopiert (für `{#insertclipboard}`)
- Eingabe Taste für Taste (Standard) oder über die Zwischenablage, einstellbare Tipp-Verzögerung

## Makros

PhraseExpress-Syntax `{#name -parameter wert}` (verschachtelbar):

| Makro | Wirkung |
|---|---|
| `{#randomtext A\|B\|C}` | zufällige Option |
| `{#insertclipboard}` | Text der Zwischenablage |
| `{#date -f yyyy-mm-dd}`, `{#time -f hh:nn}`, `{#datetime -f ...}` | Datum/Uhrzeit (`mm` Monat, `nn` Minuten) |
| `{#clipboard -copy}`, `-cut`, `-paste` | Strg+C / Strg+X / Strg+V im Zielfenster |
| `{#pasteoptions -method kbk\|clipboard -variablename X}` | Einfügemethode |
| `{#CTRL -chars {#HOME}}`, `{#ALT ...}`, `{#SHIFT ...}` | Tastenkombination |
| `{#HOME}`, `{#END}`, `{#ENTER}`, `{#TAB}`, `{#F1}` … | einzelne Tasten |
| `{#settemp -name X -content T}`, `{#gettemp X}` | temporäre Variablen |
| `{#cursor}` | Cursor nach dem Einfügen hierher setzen |

Kurzsyntax: `{date}`, `{time}`, `{datetime}`, `{clipboard}`, `{user}`, `{machine}`, `{newline}`, `{tab}`, `{cursor}`, `{input:Frage}`.
Die vollständige Liste steht im Programm unter Hilfe > Makros.

## Bauen und Deployen

Voraussetzung: .NET 10 SDK (zum Ausführen die .NET 10 Desktop Runtime).

```
dotnet build TextMacros.vbproj -c Release
```

`N24_Deploy_TextMacros.cmd` beendet laufende Instanzen, baut als Single-File (framework-dependent) und startet neu.
Zielordner ggf. in der Datei anpassen (`TARGET`).

## Daten

Phrasen und Einstellungen liegen unter `%APPDATA%\TextMacros\` (`phrases.json`, `settings.json`).

## Lizenz

MIT, siehe `LICENSE`.
