' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Inserter.vb
' Version : 1.3.0
' Verlauf : 1.3.0 (2026-12-04) TryCopySelectionAsync; gehaltene Modifier werden freigegeben und bis zum Ende der Ausfuehrung unterdrueckt
' Verlauf : 1.2.0 (2026-12-04) Zwischenablage nur als unformatierter Text: PlainText bereinigt, SetPlainText legt nur Text ab
' Verlauf : 1.1.1 (2026-12-04) Aktion laeuft auch bei gehaltenen Modifier-Tasten (kurz warten, dann synthetisch loslassen)
' Verlauf : 1.1.0 (2026-12-04) Ausfuehrung ueber PhraseRunner, Hilfsfunktionen intern sichtbar
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================

' Einfuegen von Phrasen und Hilfsfunktionen fuer Zwischenablage und Modifier
Friend Module Inserter

    ' deleteChars: vorher per Backspace zu loeschende Zeichen (Autotext-Kuerzel)
    Public Async Function InsertAsync(content As String, deleteChars As Integer, trailing As String, trailingVk As Integer) As Task
        Await PhraseRunner.RunAsync(content, deleteChars, trailing, trailingVk)
    End Function

    ' Markierten Text ueber Strg+C lesen (Zwischenablage wird danach wiederhergestellt)
    Public Async Function CopySelectionAsync() As Task(Of String)
        Await WaitModifiersReleasedAsync()
        Dim backup = SnapshotClipboard()
        Try
            Clipboard.Clear()
        Catch
        End Try
        Native.SendCtrlC()
        Await Task.Delay(200)
        Dim t = ClipboardText()
        RestoreClipboard(backup)
        KeyboardHook.BlockUntil = 0
        Return t
    End Function

    ' Zwischenablage als unformatierter Text (kein RTF/HTML), bereinigt
    Friend Function ClipboardText() As String
        Try
            If Clipboard.ContainsText(TextDataFormat.UnicodeText) Then Return PlainText(Clipboard.GetText(TextDataFormat.UnicodeText))
            If Clipboard.ContainsText() Then Return PlainText(Clipboard.GetText())
        Catch
        End Try
        Return ""
    End Function

    ' Text bereinigen: geschuetzte Leerzeichen, Nullbreiten- und Objektzeichen entfernen, Umbrueche vereinheitlichen
    Friend Function PlainText(t As String) As String
        If String.IsNullOrEmpty(t) Then Return ""
        Dim sb As New System.Text.StringBuilder(t.Length)
        Dim k = 0
        While k < t.Length
            Dim c = t(k)
            Select Case c
                Case ChrW(&HA0), ChrW(&H2007), ChrW(&H202F)
                    sb.Append(" "c)
                Case ChrW(&HFFFC), ChrW(&H200B), ChrW(&H200C), ChrW(&H200D), ChrW(&HFEFF), ChrW(&HAD), ChrW(0)
                    ' entfernen
                Case ChrW(&H2028), ChrW(&H2029), ChrW(&HB), ChrW(&HC)
                    sb.Append(vbCrLf)
                Case ControlChars.Cr
                    sb.Append(vbCrLf)
                    If k + 1 < t.Length AndAlso t(k + 1) = ControlChars.Lf Then k += 1
                Case ControlChars.Lf
                    sb.Append(vbCrLf)
                Case ControlChars.Tab
                    sb.Append(c)
                Case Else
                    If Not Char.IsControl(c) Then sb.Append(c)
            End Select
            k += 1
        End While
        Return sb.ToString()
    End Function

    ' Nur reinen Text in die Zwischenablage legen (keine anderen Formate)
    Friend Sub SetPlainText(t As String)
        Dim d As New DataObject()
        d.SetText(t, TextDataFormat.UnicodeText)
        Clipboard.SetDataObject(d, True, 10, 30)
    End Sub

    ' Kurz auf das Loslassen von Strg/Umschalt/Alt/Win warten (max. 300 ms). Werden sie noch gehalten, loslassen und
    ' die echten Tasten bis zum Ende der Ausfuehrung unterdruecken (sonst wiederholt die gehaltene Taste sich und Home wird zu Umschalt+Pos1)
    Friend Async Function WaitModifiersReleasedAsync() As Task
        For i = 1 To 6
            If Not AnyModifierDown() Then Return
            Await Task.Delay(50)
        Next
        If AnyModifierDown() Then
            KeyboardHook.BlockUntil = Environment.TickCount64 + 15000
            Native.ReleaseModifiers()
            Await Task.Delay(40)
        End If
    End Function

    ' Markierten Text per Strg+C holen. Liefert "" wenn nichts markiert ist (Zwischenablage bleibt dann unveraendert)
    Friend Async Function TryCopySelectionAsync() As Task(Of String)
        Dim snap = SnapshotClipboard()
        Try
            Clipboard.Clear()
        Catch
        End Try
        Native.SendCtrlC()
        For n = 1 To 8
            Await Task.Delay(50)
            Dim t = ClipboardText()
            If t <> "" Then Return t
        Next
        RestoreClipboard(snap)
        Return ""
    End Function

    Private Function AnyModifierDown() As Boolean
        Return Native.IsDown(&H10) OrElse Native.IsDown(&H11) OrElse Native.IsDown(&H12) OrElse Native.IsDown(&H5B) OrElse Native.IsDown(&H5C)
    End Function

    Friend Function SnapshotClipboard() As DataObject
        Dim result As New DataObject()
        Try
            Dim src = Clipboard.GetDataObject()
            If src Is Nothing Then Return result
            For Each f In src.GetFormats(False)
                Try
                    Dim d = src.GetData(f, False)
                    If d IsNot Nothing Then result.SetData(f, d)
                Catch
                End Try
            Next
        Catch
        End Try
        Return result
    End Function

    Friend Sub RestoreClipboard(backup As DataObject)
        Try
            If backup.GetFormats().Length = 0 Then
                Clipboard.Clear()
            Else
                Clipboard.SetDataObject(backup, True, 10, 30)
            End If
        Catch
        End Try
    End Sub

End Module
