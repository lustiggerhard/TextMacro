' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : PhraseRunner.vb
' Version : 1.0.11
' Verlauf : 1.0.11 (2026-12-19) {input:...} ueber eigenen Dialog (InputDialog) statt VB-InputBox, der hinter anderen Fenstern haengen blieb
' Verlauf : 1.0.10 (2026-12-05) Kommentar: Hotkey/Phrasenliste statt Popup
' Verlauf : 1.0.9 (2026-12-04) Markierter Text wird beim Ausloesen per Hotkey/Popup in die Zwischenablage kopiert und bleibt dort
' Verlauf : 1.0.8 (2026-12-04) {#clipboard -copy/-cut} ueberschreibt die Zwischenablage dauerhaft (kein Wiederherstellen)
' Verlauf : 1.0.7 (2026-12-04) Zwischenablage nur unformatiert (Inserter.SetPlainText)
' Verlauf : 1.0.6 (2026-12-04) Standard-Einfuegemethode aus Einstellung TypeText (Taste fuer Taste; Outlook verfaelschte Zeichen beim Einfuegen per Zwischenablage)
' Verlauf : 1.0.5 (2026-12-04) Fix BC36943: Await nicht in Finally, Wartezeit vor Wiederherstellung am Ende des Try-Blocks
' Verlauf : 1.0.4 (2026-12-04) Einfuegen: Wartezeit nach Strg+V und vor dem Wiederherstellen der Zwischenablage nach Textlaenge (Fix: abgeschnittener Text)
' Verlauf : 1.0.3 (2026-12-04) {#date} {#time} {#datetime} mit -f Format (PhraseExpress-Schreibweise: mm = Monat, nn = Minuten)
' Verlauf : 1.0.2 (2026-12-04) Zeilenumbrueche normalisiert (gemischte CR/LF-Folgen ergaben doppelte Leerzeilen)
' Verlauf : 1.0.1 (2026-12-04) {#cursor}: vor dem Zuruecksetzen warten, bis das Zielfenster den Text verarbeitet hat
' Verlauf : 1.0.0 (2026-12-04) Erstversion: sequentielle Ausfuehrung der Makros
' ==============================================================================
Imports System.Globalization
Imports System.Text

' Fuehrt eine Phrase Makro fuer Makro aus (Text, Tasten, Zwischenablage, Cursor)
Friend Class PhraseRunner

    ' Temporaere Variablen (bis zum Programmende)
    Private Shared ReadOnly Vars As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    Private Shared ReadOnly Rnd As New Random()

    Private ReadOnly _pending As New StringBuilder()
    ' True = Taste fuer Taste tippen, False = Zwischenablage (Strg+V)
    Private _kbk As Boolean
    Private _cursorSet As Boolean
    Private _after As Integer
    ' Gesetzt durch {#clipboard -copy/-cut}: Zwischenablage nicht wiederherstellen
    Private _keepClipboard As Boolean
    ' Zuletzt bekannter Zwischenablage-Text des Benutzers
    Private _clip As String = ""

    Public Shared Async Function RunAsync(content As String, deleteChars As Integer, trailing As String, trailingVk As Integer) As Task
        Dim r As New PhraseRunner()
        Await r.RunCoreAsync(content, deleteChars, trailing, trailingVk)
    End Function

    Private Async Function RunCoreAsync(content As String, deleteChars As Integer, trailing As String, trailingVk As Integer) As Task
        ' Jede Folge aus CR/LF = max(Anzahl CR, Anzahl LF) Zeilenumbrueche
        content = Text.RegularExpressions.Regex.Replace(content, "[\r\n]+", Function(m As Text.RegularExpressions.Match)
                                                                                 Dim cr = m.Value.Count(Function(c) c = ControlChars.Cr)
                                                                                 Dim lf = m.Value.Count(Function(c) c = ControlChars.Lf)
                                                                                 Return String.Concat(Enumerable.Repeat(vbCrLf, Math.Max(cr, lf)))
                                                                             End Function)
        Native.TypeDelayMs = Math.Max(0, Program.Settings.TypeDelayMs)
        _kbk = Program.Settings.TypeText
        Dim nodes = MacroEngine.Parse(content)
        Dim fg = Native.GetForegroundWindow()

        ' Eingabedialoge vorab, danach zurueck ins Zielfenster
        Dim asked = False
        For Each n In nodes
            If n.IsMacro AndAlso n.Legacy AndAlso n.Text = "input" Then
                n.Value = InputDialog.Ask(If(String.IsNullOrEmpty(n.Arg), "Eingabe", n.Arg))
                asked = True
            End If
        Next
        If asked Then
            Native.SetForegroundWindow(fg)
            Await Task.Delay(150)
        End If

        Await Inserter.WaitModifiersReleasedAsync()

        Dim backup As DataObject = Nothing
        If Program.Settings.RestoreClipboard Then backup = Inserter.SnapshotClipboard()
        _clip = Inserter.ClipboardText()
        Try
            ' Hotkey/Phrasenliste (kein Kuerzel): markierten Text in die Zwischenablage kopieren, er steht dann fuer {#insertclipboard} bereit
            If Program.Settings.CopySelection AndAlso deleteChars = 0 AndAlso trailing Is Nothing AndAlso trailingVk = 0 Then
                Dim sel = Await Inserter.TryCopySelectionAsync()
                If sel <> "" Then
                    _clip = sel
                    _keepClipboard = True
                End If
            End If
            If deleteChars > 0 Then
                Native.SendKeyRepeat(Native.VK_BACK, deleteChars)
                Await Task.Delay(40)
            End If

            For Each n In nodes
                If n.IsMacro Then
                    Await ExecMacroAsync(n)
                Else
                    Append(n.Text)
                End If
            Next
            Await FlushAsync()
            Await Task.Delay(150)

            If _cursorSet Then
                If _after > 0 Then
                    ' {#cursor} ist der letzte Schritt: erst warten, bis das Zielfenster alles verarbeitet hat
                    Await Task.Delay(Math.Min(2000, 150 + _after \ 2))
                    Native.SendKeyRepeat(Native.VK_LEFT, _after)
                End If
            ElseIf trailing IsNot Nothing OrElse trailingVk <> 0 Then
                Native.SendTrailing(trailing, trailingVk)
            End If
            Await Task.Delay(300)
        Finally
            If backup IsNot Nothing AndAlso Not _keepClipboard Then Inserter.RestoreClipboard(backup)
        End Try
    End Function

    Private Sub Append(s As String)
        If String.IsNullOrEmpty(s) Then Return
        _pending.Append(s)
        ' Zeichen nach {#cursor} mitzaehlen (CRLF = 1 Cursorschritt)
        If _cursorSet Then _after += s.Replace(vbCrLf, vbLf).Length
    End Sub

    ' Aufgelaufenen Text ausgeben (Zwischenablage oder Taste fuer Taste)
    Private Async Function FlushAsync() As Task
        If _pending.Length = 0 Then Return
        Dim t = _pending.ToString()
        _pending.Clear()
        If _kbk Then
            Native.SendText(t)
            Await Task.Delay(30)
        Else
            Inserter.SetPlainText(t)
            Native.SendCtrlV()
            ' Zielfenster (z. B. Outlook) liest die Zwischenablage verzoegert: laenger warten, je laenger der Text
            Await Task.Delay(Math.Min(3000, 400 + t.Length))
        End If
    End Function

    Private Async Function ExecMacroAsync(n As MacroNode) As Task
        Dim v = EvalValue(n)
        If v IsNot Nothing Then
            Append(v)
            Return
        End If

        Select Case n.Text
            Case "cursor"
                _cursorSet = True
                _after = 0

            Case "clipboard"
                Await ClipboardActionAsync(n.Arg)

            Case "pasteoptions"
                Dim po = MacroEngine.ParseParams(n.Arg)
                Dim method As String = Nothing
                If po.TryGetValue("method", method) Then
                    Dim prev = If(_kbk, "kbk", "clipboard")
                    _kbk = String.Equals(EvalString(method).Trim(), "kbk", StringComparison.OrdinalIgnoreCase)
                    Dim varName As String = Nothing
                    If po.TryGetValue("variablename", varName) Then
                        Dim vn = EvalString(varName).Trim()
                        If vn <> "" Then Vars(vn) = prev
                    End If
                End If

            Case "settemp"
                Dim ps = MacroEngine.ParseParams(n.Arg)
                Dim sName As String = Nothing
                Dim sContent As String = Nothing
                ps.TryGetValue("name", sName)
                ps.TryGetValue("content", sContent)
                If Not String.IsNullOrWhiteSpace(sName) Then Vars(EvalString(sName).Trim()) = EvalString(sContent)

            Case "ctrl", "alt", "shift"
                Dim pc = MacroEngine.ParseParams(n.Arg)
                Dim chars As String = Nothing
                If pc.TryGetValue("chars", chars) Then
                    Await FlushAsync()
                    SendChord(n.Text, chars)
                    Await Task.Delay(40)
                End If

            Case Else
                Dim vk = KeyVk(n.Text)
                If vk <> 0 Then
                    Await FlushAsync()
                    Native.SendKeyRepeat(CUShort(vk), 1)
                    Await Task.Delay(30)
                Else
                    ' Unbekanntes Makro unveraendert ausgeben
                    Append(n.Raw)
                End If
        End Select
    End Function

    Private Async Function ClipboardActionAsync(arg As String) As Task
        Dim a = arg.ToLowerInvariant()
        If a.Contains("-copy") OrElse a.Contains("-cut") Then
            Await FlushAsync()
            Try
                Clipboard.Clear()
            Catch
            End Try
            If a.Contains("-cut") Then Native.SendCtrlX() Else Native.SendCtrlC()
            Await Task.Delay(200)
            _clip = Inserter.ClipboardText()
            _keepClipboard = True
        ElseIf a.Contains("-paste") Then
            Await FlushAsync()
            If _clip <> "" Then Inserter.SetPlainText(_clip)
            Native.SendCtrlV()
            Await Task.Delay(150)
        End If
    End Function

    ' Makros, die einen Textwert liefern (Nothing = kein Wertmakro)
    Private Function EvalValue(n As MacroNode) As String
        Dim now = DateTime.Now
        Try
            If n.Legacy Then
                Select Case n.Text
                    Case "date"
                        Return now.AddDays(n.Offset).ToString(Fmt(n.Arg, "dd.MM.yyyy"), CultureInfo.CurrentCulture)
                    Case "time"
                        Return now.AddMinutes(n.Offset).ToString(Fmt(n.Arg, "HH:mm"), CultureInfo.CurrentCulture)
                    Case "datetime"
                        Return now.AddDays(n.Offset).ToString(Fmt(n.Arg, "dd.MM.yyyy HH:mm"), CultureInfo.CurrentCulture)
                    Case "clipboard"
                        Return _clip
                    Case "user"
                        Return Environment.UserName
                    Case "machine"
                        Return Environment.MachineName
                    Case "newline"
                        Return vbCrLf
                    Case "tab"
                        Return vbTab
                    Case "input"
                        Return If(n.Value, "")
                End Select
                Return Nothing
            End If

            Select Case n.Text
                Case "insertclipboard"
                    Return _clip
                Case "gettemp"
                    Dim val As String = Nothing
                    If Vars.TryGetValue(EvalString(n.Arg).Trim(), val) Then Return val
                    Return ""
                Case "date", "time", "datetime"
                    Dim dp = MacroEngine.ParseParams(n.Arg)
                    Dim f As String = Nothing
                    Dim def = If(n.Text = "date", "dd.MM.yyyy", If(n.Text = "time", "HH:mm", "dd.MM.yyyy HH:mm"))
                    Dim fmt2 = If(dp.TryGetValue("f", f) AndAlso EvalString(f).Trim() <> "", PeFormat(EvalString(f).Trim()), def)
                    Return now.ToString(fmt2, CultureInfo.CurrentCulture)
                Case "randomtext"
                    Dim opts = n.Arg.Split("|"c)
                    Return EvalString(opts(Rnd.Next(opts.Length)))
            End Select
        Catch
            Return n.Raw
        End Try
        Return Nothing
    End Function

    ' PhraseExpress-Datumsformat (yyyy-mm-dd, hh:nn:ss, am/pm) in ein .NET-Format umsetzen
    Private Shared Function PeFormat(f As String) As String
        Dim ampm = f.IndexOf("am/pm", StringComparison.OrdinalIgnoreCase) >= 0
        Dim s = Text.RegularExpressions.Regex.Replace(f, "am/pm|ampm", "tt", Text.RegularExpressions.RegexOptions.IgnoreCase)
        Dim sb As New StringBuilder()
        Dim lastHour = False
        Dim i = 0
        While i < s.Length
            Dim c = Char.ToLowerInvariant(s(i))
            Dim j = i
            While j < s.Length AndAlso Char.ToLowerInvariant(s(j)) = c
                j += 1
            End While
            Dim len = j - i
            Select Case c
                Case "y"c, "d"c, "s"c
                    sb.Append(c, len)
                    lastHour = False
                Case "h"c
                    sb.Append(If(ampm, "h"c, "H"c), len)
                    lastHour = True
                Case "m"c
                    sb.Append(If(lastHour, "m"c, "M"c), len)
                    lastHour = False
                Case "n"c
                    sb.Append("m"c, len)
                    lastHour = False
                Case "z"c
                    sb.Append("fff")
                    lastHour = False
                Case "t"c
                    sb.Append("tt")
                Case ":"c, "/"c
                    sb.Append("\").Append(c, len)
                Case Else
                    sb.Append(s, i, len)
                    If Char.IsLetter(c) Then lastHour = False
            End Select
            i = j
        End While
        Return sb.ToString()
    End Function

    Private Shared Function Fmt(arg As String, def As String) As String
        Return If(String.IsNullOrEmpty(arg), def, arg)
    End Function

    ' Text mit verschachtelten Wertmakros auswerten
    Private Function EvalString(raw As String) As String
        If String.IsNullOrEmpty(raw) Then Return ""
        Dim sb As New StringBuilder()
        For Each n In MacroEngine.Parse(raw)
            If Not n.IsMacro Then
                sb.Append(n.Text)
            Else
                Dim v = EvalValue(n)
                sb.Append(If(v, n.Raw))
            End If
        Next
        Return sb.ToString()
    End Function

    ' Modifier + Tasten (Zeichen oder {#TASTE}) gleichzeitig druecken
    Private Sub SendChord(modName As String, chars As String)
        Dim m As UShort
        Select Case modName
            Case "ctrl"
                m = &H11US
            Case "alt"
                m = &H12US
            Case Else
                m = &H10US
        End Select
        Dim keys As New List(Of UShort)
        For Each n In MacroEngine.Parse(chars)
            If n.IsMacro Then
                Dim vk = KeyVk(n.Text)
                If vk <> 0 Then keys.Add(CUShort(vk))
            Else
                For Each c In n.Text
                    Dim r = Native.VkKeyScan(c)
                    If r <> -1 Then keys.Add(CUShort(r And &HFF))
                Next
            End If
        Next
        Native.SendChord(m, keys)
    End Sub

    ' Tastenname (aus der PhraseExpress-Tastenliste) in Virtual-Key umsetzen, 0 = unbekannt
    Private Shared Function KeyVk(name As String) As Integer
        Select Case name
            Case "space" : Return &H20
            Case "bksp" : Return &H8
            Case "tab" : Return &H9
            Case "enter" : Return &HD
            Case "esc" : Return &H1B
            Case "del" : Return &H2E
            Case "ins" : Return &H2D
            Case "home" : Return &H24
            Case "end" : Return &H23
            Case "pgup" : Return &H21
            Case "pgdn" : Return &H22
            Case "left" : Return &H25
            Case "up" : Return &H26
            Case "right" : Return &H27
            Case "down" : Return &H28
            Case "prtsc" : Return &H2C
            Case "scrolllock" : Return &H91
            Case "numlock" : Return &H90
            Case "capslock" : Return &H14
            Case "lwin" : Return &H5B
            Case "rwin" : Return &H5C
            Case "multiply" : Return &H6A
            Case "add" : Return &H6B
            Case "separator" : Return &H6C
            Case "subtract" : Return &H6D
            Case "decimal" : Return &H6E
            Case "divide" : Return &H6F
        End Select
        Dim num As Integer
        If name.Length >= 2 AndAlso name(0) = "f"c AndAlso Integer.TryParse(name.Substring(1), num) AndAlso num >= 1 AndAlso num <= 16 Then
            Return &H70 + num - 1
        End If
        If name.StartsWith("numpad", StringComparison.Ordinal) AndAlso name.Length = 7 AndAlso Char.IsDigit(name(6)) Then
            Return &H60 + Integer.Parse(name.Substring(6), CultureInfo.InvariantCulture)
        End If
        Return 0
    End Function

End Class
