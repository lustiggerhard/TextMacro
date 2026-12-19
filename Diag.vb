' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Diag.vb
' Version : 1.0.0
' Verlauf : 1.0.0 (2026-12-19) Erstversion: einfache Logdatei textmacros.log im Programmverzeichnis (Fehlersuche Autotext)
' ==============================================================================
Imports System.IO
Imports System.Text

' Einfache Diagnose-Logdatei (max. 512 KB, danach neu begonnen); Fehler beim Schreiben werden ignoriert
Friend Module Diag

    Private ReadOnly _lock As New Object()

    Friend Sub Log(msg As String)
        Try
            SyncLock _lock
                Dim p As String = Path.Combine(PhraseStore.DataDir, "textmacros.log")
                If File.Exists(p) AndAlso New FileInfo(p).Length > 524288 Then File.Delete(p)
                File.AppendAllText(p, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") & "  " & msg & vbCrLf, Encoding.UTF8)
            End SyncLock
        Catch
        End Try
    End Sub

End Module
