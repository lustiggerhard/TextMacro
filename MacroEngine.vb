' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : MacroEngine.vb
' Version : 1.1.1
' Verlauf : 1.1.1 (2026-12-04) Hilfetext: {#date} {#time} {#datetime} -f
' Verlauf : 1.1.0 (2026-12-04) Parser fuer {#name -param wert} (verschachtelt) und Altsyntax {name}
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.Globalization
Imports System.Text
Imports System.Text.RegularExpressions

' Knoten einer geparsten Phrase: Text oder Makro
Friend Class MacroNode
    Public Property IsMacro As Boolean
    ' Text-Inhalt oder Makroname (kleingeschrieben)
    Public Property Text As String = ""
    ' Rohargument nach dem Makronamen (nur {#...}) bzw. Argument nach ":" (Altsyntax)
    Public Property Arg As String = ""
    ' True = Altsyntax {name[+N][:arg]}
    Public Property Legacy As Boolean
    Public Property Offset As Integer
    ' Vorab ermittelter Wert ({input})
    Public Property Value As String
    ' Originaltext des Makros
    Public Property Raw As String = ""
End Class

Friend Module MacroEngine

    Private ReadOnly LegacyRx As New Regex("\G\{([A-Za-z]+)([+-]\d+)?(?::([^}]*))?\}", RegexOptions.Compiled)
    Private ReadOnly LegacyNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "date", "time", "datetime", "clipboard", "user", "machine", "newline", "tab", "cursor", "input"
    }

    Friend ReadOnly HelpText As String =
        "PhraseExpress-Syntax {#name -parameter wert} (verschachtelbar):" & vbCrLf &
        "{#randomtext A|B|C}   zufaellige Option" & vbCrLf &
        "{#clipboard -copy}  {#clipboard -cut}  {#clipboard -paste}   Strg+C / Strg+X / Strg+V im Zielfenster" & vbCrLf &
        "{#insertclipboard}   zuletzt kopierten Text einfuegen" & vbCrLf &
        "{#date -f yyyy-mm-dd}  {#time -f hh:nn}  {#datetime -f dd.mm.yyyy hh:nn}   Datum/Uhrzeit (mm = Monat, nn = Minuten)" & vbCrLf &
        "{#cursor}   Cursor nach dem Einfuegen hierher setzen" & vbCrLf &
        "{#pasteoptions -method kbk -variablename Name}   Einfuegemethode (kbk = Taste fuer Taste)" & vbCrLf &
        "{#CTRL -chars {#HOME}}  {#ALT -chars x}  {#SHIFT -chars {#END}}   Tastenkombination" & vbCrLf &
        "{#HOME} {#END} {#ENTER} {#TAB} {#DEL} {#BKSP} {#ESC} {#SPACE} {#LEFT} {#RIGHT} {#UP} {#DOWN} {#PGUP} {#PGDN} {#INS} {#F1}-{#F16}   Taste druecken" & vbCrLf &
        "{#settemp -name X -content Text}  {#gettemp X}   temporaere Variable" & vbCrLf & vbCrLf &
        "Kurzsyntax:" & vbCrLf &
        "{date}  {date+7}  {date:yyyy-MM-dd}   Datum (Offset in Tagen, optional Format)" & vbCrLf &
        "{time}  {time+30}  {time:HH:mm:ss}   Uhrzeit (Offset in Minuten)" & vbCrLf &
        "{datetime}   Datum und Uhrzeit" & vbCrLf &
        "{clipboard}   Zwischenablage-Text" & vbCrLf &
        "{user}  {machine}   Benutzer- und Computername" & vbCrLf &
        "{newline}  {tab}   Zeilenumbruch und Tabulator" & vbCrLf &
        "{cursor}   Cursor nach dem Einfuegen hierher setzen" & vbCrLf &
        "{input:Frage}   Eingabedialog, Antwort wird eingesetzt"

    ' Phrase in Text- und Makroknoten zerlegen
    Public Function Parse(input As String) As List(Of MacroNode)
        Dim res As New List(Of MacroNode)
        Dim sb As New StringBuilder()
        Dim s = If(input, "")
        Dim i = 0
        While i < s.Length
            Dim c = s(i)
            If c = "{"c Then
                If i + 1 < s.Length AndAlso s(i + 1) = "#"c Then
                    Dim j = FindClose(s, i)
                    If j > i Then
                        FlushText(res, sb)
                        Dim inner = s.Substring(i + 2, j - i - 2)
                        Dim m = Regex.Match(inner, "^[A-Za-z0-9]+")
                        res.Add(New MacroNode With {
                            .IsMacro = True,
                            .Text = m.Value.ToLowerInvariant(),
                            .Arg = inner.Substring(m.Length).TrimStart(),
                            .Raw = s.Substring(i, j - i + 1)
                        })
                        i = j + 1
                        Continue While
                    End If
                Else
                    Dim lm = LegacyRx.Match(s, i)
                    If lm.Success AndAlso LegacyNames.Contains(lm.Groups(1).Value) Then
                        FlushText(res, sb)
                        Dim off = 0
                        If lm.Groups(2).Success Then off = Integer.Parse(lm.Groups(2).Value, CultureInfo.InvariantCulture)
                        res.Add(New MacroNode With {
                            .IsMacro = True,
                            .Legacy = True,
                            .Text = lm.Groups(1).Value.ToLowerInvariant(),
                            .Arg = If(lm.Groups(3).Success, lm.Groups(3).Value, ""),
                            .Offset = off,
                            .Raw = lm.Value
                        })
                        i += lm.Length
                        Continue While
                    End If
                End If
            End If
            sb.Append(c)
            i += 1
        End While
        FlushText(res, sb)
        Return res
    End Function

    Private Sub FlushText(res As List(Of MacroNode), sb As StringBuilder)
        If sb.Length = 0 Then Return
        res.Add(New MacroNode With {.Text = sb.ToString()})
        sb.Clear()
    End Sub

    ' Index der passenden schliessenden Klammer (oder -1)
    Private Function FindClose(s As String, start As Integer) As Integer
        Dim depth = 0
        For k = start To s.Length - 1
            If s(k) = "{"c Then
                depth += 1
            ElseIf s(k) = "}"c Then
                depth -= 1
                If depth = 0 Then Return k
            End If
        Next
        Return -1
    End Function

    ' Parameter "-name wert -name2 wert2" (auf oberster Klammerebene) in ein Dictionary zerlegen
    Public Function ParseParams(arg As String) As Dictionary(Of String, String)
        Dim d As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim starts As New List(Of Integer)
        Dim nameEnds As New List(Of Integer)
        Dim depth = 0
        Dim k = 0
        While k < arg.Length
            Dim c = arg(k)
            If c = "{"c Then
                depth += 1
            ElseIf c = "}"c Then
                depth -= 1
            ElseIf depth = 0 AndAlso c = "-"c AndAlso (k = 0 OrElse Char.IsWhiteSpace(arg(k - 1))) AndAlso k + 1 < arg.Length AndAlso Char.IsLetter(arg(k + 1)) Then
                Dim e = k + 1
                While e < arg.Length AndAlso Char.IsLetterOrDigit(arg(e))
                    e += 1
                End While
                starts.Add(k)
                nameEnds.Add(e)
                k = e
                Continue While
            End If
            k += 1
        End While
        For n = 0 To starts.Count - 1
            Dim name = arg.Substring(starts(n) + 1, nameEnds(n) - starts(n) - 1)
            Dim valueEnd = If(n + 1 < starts.Count, starts(n + 1), arg.Length)
            d(name) = arg.Substring(nameEnds(n), valueEnd - nameEnds(n)).Trim()
        Next
        Return d
    End Function

End Module
