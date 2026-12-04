' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : PopupForm.vb
' Version : 1.0.2
' Verlauf : 1.0.2 (2026-12-04) Nur Phrasen anzeigen, die in der Zielanwendung erlaubt sind
' Verlauf : 1.0.1 (2026-12-04) Kein Ausblenden in den ersten 400 ms nach dem Öffnen
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================

' Popup mit Suchfeld und Phrasenliste (wie PhraseExpress Quick Search)
Friend Class PopupForm
    Inherits Form

    Private ReadOnly _txt As New TextBox()
    Private ReadOnly _lst As New ListBox()
    Private _prev As IntPtr
    Private _exe As String = ""
    Private _shownAt As Long

    Public Event PhraseChosen(item As PhraseItem, previousWindow As IntPtr)

    Public Sub New()
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        StartPosition = FormStartPosition.Manual
        TopMost = True
        Size = New Size(380, 320)
        BackColor = Color.SteelBlue
        Padding = New Padding(1)
        Font = New Font("Segoe UI", 10.0F)

        _txt.Dock = DockStyle.Top
        _txt.BorderStyle = BorderStyle.FixedSingle
        _lst.Dock = DockStyle.Fill
        _lst.BorderStyle = BorderStyle.None
        _lst.IntegralHeight = False
        Controls.Add(_lst)
        Controls.Add(_txt)

        AddHandler _txt.TextChanged, Sub() Refill()
        AddHandler _txt.KeyDown, AddressOf TxtKeyDown
        AddHandler _lst.DoubleClick, Sub() Choose()
    End Sub

    ' Aus dem Taskwechsel ausblenden
    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim cp = MyBase.CreateParams
            cp.ExStyle = cp.ExStyle Or &H80
            Return cp
        End Get
    End Property

    Public Sub ShowAt(pt As Point, previousWindow As IntPtr)
        _prev = previousWindow
        _exe = Native.ProcessNameOf(previousWindow)
        _txt.Clear()
        Refill()
        Dim wa = Screen.FromPoint(pt).WorkingArea
        Location = New Point(Math.Max(wa.Left, Math.Min(pt.X, wa.Right - Width)), Math.Max(wa.Top, Math.Min(pt.Y, wa.Bottom - Height)))
        _shownAt = Environment.TickCount64
        Show()
        Native.SetForegroundWindow(Handle)
        Activate()
        _txt.Focus()
    End Sub

    Private Sub Refill()
        Dim q = _txt.Text.Trim()
        _lst.BeginUpdate()
        _lst.Items.Clear()
        For Each p In Program.Store.AllPhrases()
            If Not p.IsAllowedIn(_exe) Then Continue For
            If q = "" OrElse Has(p.Name, q) OrElse Has(p.Abbreviation, q) OrElse Has(p.Content, q) Then _lst.Items.Add(p)
        Next
        _lst.EndUpdate()
        If _lst.Items.Count > 0 Then _lst.SelectedIndex = 0
    End Sub

    Private Shared Function Has(s As String, q As String) As Boolean
        Return s IsNot Nothing AndAlso s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    Private Sub TxtKeyDown(sender As Object, e As KeyEventArgs)
        Select Case e.KeyCode
            Case Keys.Down
                If _lst.SelectedIndex < _lst.Items.Count - 1 Then _lst.SelectedIndex += 1
                e.SuppressKeyPress = True
            Case Keys.Up
                If _lst.SelectedIndex > 0 Then _lst.SelectedIndex -= 1
                e.SuppressKeyPress = True
            Case Keys.Enter
                Choose()
                e.SuppressKeyPress = True
            Case Keys.Escape
                Hide()
                e.SuppressKeyPress = True
        End Select
    End Sub

    Private Sub Choose()
        Dim item = TryCast(_lst.SelectedItem, PhraseItem)
        Hide()
        If item IsNot Nothing Then RaiseEvent PhraseChosen(item, _prev)
    End Sub

    Protected Overrides Sub OnDeactivate(e As EventArgs)
        MyBase.OnDeactivate(e)
        ' Direkt nach dem Öffnen nicht ausblenden (Fokuswechsel durch Hotkey)
        If Visible AndAlso Environment.TickCount64 - _shownAt > 400 Then Hide()
    End Sub
End Class
