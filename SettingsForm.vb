' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : SettingsForm.vb
' Version : 1.4.1
' Verlauf : 1.4.1 (2026-12-05) Textfelder mit Innenabstand (Theme.WrapInput)
' Verlauf : 1.4.0 (2026-12-05) Neues Design (Theme): Abschnitte, Buttonleiste unten, Beschriftungen ueber den Feldern
' Verlauf : 1.3.1 (2026-12-05) Beschriftung Hotkey Phrasenliste statt Popup-Hotkey
' Verlauf : 1.3.0 (2026-12-04) Option: Markierung vor dem Einfuegen kopieren
' Verlauf : 1.2.0 (2026-12-04) Option: Text tippen statt einfuegen
' Verlauf : 1.1.0 (2026-12-04) Tipp-Verzoegerung (ms pro Zeichen)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================

' Einstellungsdialog
Friend Class SettingsForm
    Inherits Form

    Private ReadOnly _chkAuto As New CheckBox() With {.Text = "Autotext aktiv", .AutoSize = True, .Margin = New Padding(0, 3, 0, 3)}
    Private ReadOnly _chkImmediate As New CheckBox() With {.Text = "Sofort expandieren (ohne Trennzeichen)", .AutoSize = True, .Margin = New Padding(0, 3, 0, 3)}
    Private ReadOnly _chkType As New CheckBox() With {.Text = "Text Taste für Taste tippen (statt Einfügen über die Zwischenablage)", .AutoSize = True, .Margin = New Padding(0, 3, 0, 3)}
    Private ReadOnly _chkSel As New CheckBox() With {.Text = "Markierten Text beim Auslösen per Hotkey in die Zwischenablage kopieren", .AutoSize = True, .Margin = New Padding(0, 3, 0, 3)}
    Private ReadOnly _chkRestore As New CheckBox() With {.Text = "Zwischenablage nach dem Einfügen wiederherstellen", .AutoSize = True, .Margin = New Padding(0, 3, 0, 3)}
    Private ReadOnly _hkPopup As New HotkeyBox()
    Private ReadOnly _hkNew As New HotkeyBox()
    Private ReadOnly _numDelay As New NumericUpDown() With {.Minimum = 0, .Maximum = 200, .Width = 80}
    Private ReadOnly _txtExcluded As New TextBox() With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .Height = 110}

    Public Sub New()
        Text = "Einstellungen"
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(600, 650)
        Font = Theme.UiFont

        ' Hauptbereich: Abschnitte untereinander
        Dim tl As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .Padding = New Padding(28, 14, 28, 8)}
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))

        Dim r = 0
        AddSection(tl, r, "Autotext")
        AddCheck(tl, r, _chkAuto)
        AddCheck(tl, r, _chkImmediate)
        AddSection(tl, r, "Einfügen")
        AddCheck(tl, r, _chkType)
        AddCheck(tl, r, _chkSel)
        AddCheck(tl, r, _chkRestore)
        AddRow(tl, r, "Tipp-Verzögerung (ms/Zeichen)", _numDelay)
        _numDelay.Dock = DockStyle.Left
        AddSection(tl, r, "Hotkeys")
        AddRow(tl, r, "Phrasenliste", _hkPopup)
        AddRow(tl, r, "Neue Phrase aus Auswahl", _hkNew)
        AddSection(tl, r, "Ausgeschlossene Programme")
        Dim lbl As New Label() With {.Text = "Eine .exe pro Zeile, z. B. keepass.exe", .AutoSize = True, .Tag = "muted", .Margin = New Padding(0, 0, 0, 4)}
        tl.Controls.Add(lbl, 0, r)
        tl.SetColumnSpan(lbl, 2)
        r += 1
        Dim exBox = Theme.WrapInput(_txtExcluded)
        exBox.Dock = DockStyle.Fill
        exBox.Margin = New Padding(0)
        tl.Controls.Add(exBox, 0, r)
        tl.SetColumnSpan(exBox, 2)

        ' Buttonleiste unten
        Dim ok As New Button() With {.Text = "OK", .DialogResult = DialogResult.OK}
        Dim cancel As New Button() With {.Text = "Abbrechen", .DialogResult = DialogResult.Cancel}
        Dim bar As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 62, .FlowDirection = FlowDirection.RightToLeft, .Padding = New Padding(24, 12, 24, 12)}
        bar.Controls.Add(cancel)
        bar.Controls.Add(ok)
        AcceptButton = ok
        CancelButton = cancel
        Controls.Add(tl)
        Controls.Add(bar)
        tl.BringToFront()

        Dim s = Program.Settings
        _chkAuto.Checked = s.AutotextEnabled
        _chkImmediate.Checked = s.ExpandImmediately
        _chkRestore.Checked = s.RestoreClipboard
        _chkType.Checked = s.TypeText
        _chkSel.Checked = s.CopySelection
        _hkPopup.Text = s.PopupHotkey
        _hkNew.Text = s.NewPhraseHotkey
        _numDelay.Value = Math.Max(0, Math.Min(200, s.TypeDelayMs))
        _txtExcluded.Text = String.Join(vbCrLf, s.ExcludedApps)

        AddHandler ok.Click, Sub() Apply()
        Theme.Apply(Me)
    End Sub

    ' Abschnittsüberschrift über beide Spalten
    Private Shared Sub AddSection(tl As TableLayoutPanel, ByRef row As Integer, caption As String)
        Dim l As New Label() With {.Text = caption, .AutoSize = True, .Font = Theme.SectionFont, .Margin = New Padding(0, 14, 0, 4)}
        tl.Controls.Add(l, 0, row)
        tl.SetColumnSpan(l, 2)
        row += 1
    End Sub

    ' Kontrollkästchen über beide Spalten
    Private Shared Sub AddCheck(tl As TableLayoutPanel, ByRef row As Integer, c As CheckBox)
        tl.Controls.Add(c, 0, row)
        tl.SetColumnSpan(c, 2)
        row += 1
    End Sub

    Private Shared Sub AddRow(tl As TableLayoutPanel, ByRef row As Integer, caption As String, ctrl As Control)
        tl.Controls.Add(New Label() With {.Text = caption, .AutoSize = True, .Margin = New Padding(0, 6, 16, 0)}, 0, row)
        If TypeOf ctrl Is TextBox Then ctrl = Theme.WrapInput(CType(ctrl, TextBox))
        ctrl.Dock = DockStyle.Fill
        ctrl.Margin = New Padding(0, 2, 0, 2)
        tl.Controls.Add(ctrl, 1, row)
        row += 1
    End Sub

    Private Sub Apply()
        Dim s = Program.Settings
        s.AutotextEnabled = _chkAuto.Checked
        s.ExpandImmediately = _chkImmediate.Checked
        s.RestoreClipboard = _chkRestore.Checked
        s.TypeText = _chkType.Checked
        s.CopySelection = _chkSel.Checked
        s.PopupHotkey = _hkPopup.Text
        s.NewPhraseHotkey = _hkNew.Text
        s.TypeDelayMs = CInt(_numDelay.Value)
        s.ExcludedApps = _txtExcluded.Lines.Select(Function(l) l.Trim()).Where(Function(l) l <> "").ToList()
        s.Save()
        Program.Tray.ApplySettings()
    End Sub
End Class
