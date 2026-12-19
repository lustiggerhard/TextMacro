' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Models.vb
' Version : 1.0.7
' Verlauf : 1.0.7 (2026-12-05) Daten (phrases.json, settings.json) im Programmverzeichnis statt %APPDATA%, einmalige Uebernahme alter Daten
' Verlauf : 1.0.6 (2026-12-05) Kommentare: Popup-Liste durch Tray-Phrasenliste ersetzt
' Verlauf : 1.0.5 (2026-12-04) AppSettings.CopySelection
' Verlauf : 1.0.4 (2026-12-04) AppSettings.TypeText (Standard: Text per Tastatur tippen)
' Verlauf : 1.0.3 (2026-12-04) AppSettings.TypeDelayMs (Tipp-Verzoegerung)
' Verlauf : 1.0.2 (2026-12-04) PhraseItem.AllowedApps (Kuerzel/Hotkey nur in bestimmten Anwendungen)
' Verlauf : 1.0.1 (2026-12-04) Standard-Popup-Hotkey Ctrl+Alt+P (Ctrl+Alt+Space war belegt)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.IO
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json

' Eintrag im Phrasenbaum (Ordner oder Phrase)
Public Class PhraseItem
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property Name As String = ""
    Public Property IsFolder As Boolean
    Public Property Abbreviation As String = ""
    Public Property Hotkey As String = ""
    Public Property Description As String = ""
    Public Property Content As String = ""
    Public Property Children As New List(Of PhraseItem)
    ' Erlaubte Anwendungen (exe-Namen, getrennt durch ; , oder Zeilenumbruch). Leer = ueberall
    Public Property AllowedApps As String = ""

    ' Prueft, ob die Phrase in der Anwendung (z. B. "notepad++.exe") verwendet werden darf
    Public Function IsAllowedIn(exe As String) As Boolean
        If String.IsNullOrWhiteSpace(AllowedApps) Then Return True
        For Each a In AllowedApps.Split({";"c, ","c, ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
            Dim n = a.Trim()
            If n = "" Then Continue For
            If Not n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) Then n &= ".exe"
            If String.Equals(n, exe, StringComparison.OrdinalIgnoreCase) Then Return True
        Next
        Return False
    End Function

    ' Textdarstellung mit Kuerzel
    Public Overrides Function ToString() As String
        If Abbreviation <> "" Then Return Name & "   [" & Abbreviation & "]"
        Return Name
    End Function
End Class

' Programmeinstellungen (settings.json)
Public Class AppSettings
    Public Property AutotextEnabled As Boolean = True
    Public Property ExpandImmediately As Boolean = False
    Public Property RestoreClipboard As Boolean = True
    ' Phrasen Taste fuer Taste tippen statt ueber die Zwischenablage einfuegen (Standard; per {#pasteoptions -method clipboard} umschaltbar)
    Public Property TypeText As Boolean = True
    ' Beim Ausloesen per Hotkey/Phrasenliste markierten Text zuerst in die Zwischenablage kopieren (fuer {#insertclipboard})
    Public Property CopySelection As Boolean = True
    ' Hotkey fuer die Phrasenliste (Name PopupHotkey bleibt wegen settings.json erhalten)
    Public Property PopupHotkey As String = "Ctrl+Alt+P"
    Public Property NewPhraseHotkey As String = "Ctrl+Alt+N"
    Public Property ExcludedApps As New List(Of String)
    ' Pause pro getipptem Zeichen in ms (0 = so schnell wie moeglich)
    Public Property TypeDelayMs As Integer = 8

    Private Shared ReadOnly FilePath As String = Path.Combine(PhraseStore.DataDir, "settings.json")

    Public Shared Function Load() As AppSettings
        Try
            If File.Exists(FilePath) Then
                Dim s = JsonSerializer.Deserialize(Of AppSettings)(File.ReadAllText(FilePath, Encoding.UTF8), PhraseStore.Opts)
                If s IsNot Nothing Then Return s
            End If
        Catch
        End Try
        Return New AppSettings()
    End Function

    Public Sub Save()
        Try
            Directory.CreateDirectory(PhraseStore.DataDir)
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Me, PhraseStore.Opts), Encoding.UTF8)
        Catch
        End Try
    End Sub
End Class

' Phrasenspeicher (phrases.json im Programmverzeichnis)
Public Class PhraseStore
    Public Property Root As PhraseItem = New PhraseItem With {.Name = "Root", .IsFolder = True}

    ' Datenordner = Verzeichnis der exe (portable)
    Public Shared ReadOnly DataDir As String = InitDataDir()
    Public Shared ReadOnly Opts As New JsonSerializerOptions With {
        .WriteIndented = True,
        .PropertyNameCaseInsensitive = True,
        .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    }
    Private Shared ReadOnly FilePath As String = Path.Combine(DataDir, "phrases.json")

    ' Programmverzeichnis ermitteln; alte Dateien aus %APPDATA%\TextMacros einmalig uebernehmen
    Private Shared Function InitDataDir() As String
        Dim dir As String = Path.GetDirectoryName(Environment.ProcessPath)
        If String.IsNullOrEmpty(dir) Then dir = AppContext.BaseDirectory
        Try
            Dim oldDir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TextMacros")
            For Each fn As String In {"phrases.json", "settings.json"}
                Dim src As String = Path.Combine(oldDir, fn)
                Dim dst As String = Path.Combine(dir, fn)
                If File.Exists(src) AndAlso Not File.Exists(dst) Then File.Copy(src, dst)
            Next
        Catch
        End Try
        Return dir
    End Function

    Public Event Changed As EventHandler

    Public Shared Function Load() As PhraseStore
        Dim s As New PhraseStore()
        Try
            If File.Exists(FilePath) Then
                Dim r = JsonSerializer.Deserialize(Of PhraseItem)(File.ReadAllText(FilePath, Encoding.UTF8), Opts)
                If r IsNot Nothing Then
                    s.Root = r
                    s.Root.IsFolder = True
                    Return s
                End If
            End If
        Catch
            Try
                File.Copy(FilePath, FilePath & ".defekt", True)
            Catch
            End Try
        End Try
        s.CreateDefaults()
        Return s
    End Function

    Private Sub CreateDefaults()
        Dim f As New PhraseItem With {.Name = "Beispiele", .IsFolder = True}
        f.Children.Add(New PhraseItem With {.Name = "Grußformel", .Abbreviation = ";mfg", .Content = "Mit freundlichen Grüßen" & vbCrLf & "{user}"})
        f.Children.Add(New PhraseItem With {.Name = "Datum", .Abbreviation = ";dt", .Content = "{date}"})
        f.Children.Add(New PhraseItem With {.Name = "Datum und Uhrzeit", .Abbreviation = ";dtt", .Content = "{datetime}"})
        f.Children.Add(New PhraseItem With {.Name = "Antwort mit Cursor", .Abbreviation = ";hallo", .Content = "Hallo {input:Name}," & vbCrLf & vbCrLf & "{cursor}" & vbCrLf & vbCrLf & "Mit freundlichen Grüßen"})
        Root.Children.Add(f)
        Save()
    End Sub

    Public Sub Save()
        Try
            Directory.CreateDirectory(DataDir)
            Dim tmp = FilePath & ".tmp"
            File.WriteAllText(tmp, JsonSerializer.Serialize(Root, Opts), Encoding.UTF8)
            File.Move(tmp, FilePath, True)
        Catch
        End Try
    End Sub

    ' Speichern und Listener (Hotkeys, Autotext) informieren
    Public Sub NotifyChanged()
        Save()
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Sub

    Public Iterator Function AllItems() As IEnumerable(Of PhraseItem)
        For Each i In Walk(Root)
            Yield i
        Next
    End Function

    ' Alle Phrasen ohne Ordner
    Public Iterator Function AllPhrases() As IEnumerable(Of PhraseItem)
        For Each i In Walk(Root)
            If Not i.IsFolder Then Yield i
        Next
    End Function

    Private Iterator Function Walk(parent As PhraseItem) As IEnumerable(Of PhraseItem)
        For Each c In parent.Children.ToList()
            Yield c
            If c.IsFolder Then
                For Each d In Walk(c)
                    Yield d
                Next
            End If
        Next
    End Function

    Public Function FindParent(item As PhraseItem) As PhraseItem
        If Root.Children.Contains(item) Then Return Root
        For Each f In AllItems()
            If f.IsFolder AndAlso f.Children.Contains(item) Then Return f
        Next
        Return Nothing
    End Function

    Public Shared Function IsDescendant(root As PhraseItem, candidate As PhraseItem) As Boolean
        For Each c In root.Children
            If c Is candidate OrElse (c.IsFolder AndAlso IsDescendant(c, candidate)) Then Return True
        Next
        Return False
    End Function
End Class
