' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : InputDialog.vb
' Version : 1.1.0
' Verlauf : 1.1.0 (2026-12-19) Fokus erzwingen (AttachThreadInput), da Windows SetForegroundWindow aus dem Hintergrund ablehnt
' Verlauf : 1.0.0 (2026-12-19) Erstversion: eigener Eingabedialog fuer {input:Frage} (immer im Vordergrund, in der Taskleiste)
' ==============================================================================
Imports System.Runtime.InteropServices

' Eingabedialog fuer {input:Frage}. Der VB-InputBox konnte hinter anderen Fenstern erscheinen; dann blieb der Autotext
' pausiert, weil die Phrase auf die Antwort wartet.
Friend Class InputDialog
    Inherits Form

    Private ReadOnly _txt As New TextBox()

    <DllImport("user32.dll")>
    Private Shared Function AttachThreadInput(idAttach As UInteger, idAttachTo As UInteger, fAttach As Boolean) As Boolean
    End Function

    <DllImport("kernel32.dll")>
    Private Shared Function GetCurrentThreadId() As UInteger
    End Function

    Private Sub New(prompt As String)
        Text = "TextMacros"
        Icon = TrayContext.AppIcon
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = True
        TopMost = True
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(480, 190)
        Font = Theme.UiFont

        Dim body As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(24, 20, 24, 8)}
        Dim box = Theme.WrapInput(_txt)
        box.Dock = DockStyle.Top
        Dim lbl As New Label() With {.Text = prompt, .AutoSize = False, .Dock = DockStyle.Top, .Height = 56}
        body.Controls.Add(box)
        body.Controls.Add(lbl)

        Dim ok As New Button() With {.Text = "OK", .DialogResult = DialogResult.OK}
        Dim cancel As New Button() With {.Text = "Abbrechen", .DialogResult = DialogResult.Cancel}
        Dim bar As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 62, .FlowDirection = FlowDirection.RightToLeft, .Padding = New Padding(24, 12, 24, 12)}
        bar.Controls.Add(cancel)
        bar.Controls.Add(ok)
        AcceptButton = ok
        CancelButton = cancel
        Controls.Add(body)
        Controls.Add(bar)

        Theme.Apply(Me)
        AddHandler Shown, Sub(s As Object, e As EventArgs)
                              ForceForeground()
                              _txt.Focus()
                          End Sub
    End Sub

    ' Dialog sicher in den Vordergrund bringen: kurz an den Eingabe-Thread des aktuellen Vordergrundfensters ankoppeln
    Private Sub ForceForeground()
        Dim pid As UInteger
        Dim fgThread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), pid)
        Dim myThread = GetCurrentThreadId()
        Dim attached = fgThread <> 0UI AndAlso fgThread <> myThread AndAlso AttachThreadInput(myThread, fgThread, True)
        Try
            Native.SetForegroundWindow(Handle)
            BringToFront()
            Activate()
        Finally
            If attached Then AttachThreadInput(myThread, fgThread, False)
        End Try
    End Sub

    ' Fragt den Benutzer; bei Abbrechen wird "" geliefert
    Friend Shared Function Ask(prompt As String) As String
        Using f As New InputDialog(prompt)
            If f.ShowDialog() = DialogResult.OK Then Return f._txt.Text
        End Using
        Return ""
    End Function

End Class
