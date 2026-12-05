' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : SettingsForm.vb
' Version : 1.3.1
' Verlauf : 1.3.1 (2026-12-05) Beschriftung Hotkey Phrasenliste statt Popup-Hotkey
' Verlauf : 1.3.0 (2026-12-04) Option: Markierung vor dem Einfuegen kopieren
' Verlauf : 1.2.0 (2026-12-04) Option: Text tippen statt einfuegen
' Verlauf : 1.1.0 (2026-12-04) Tipp-Verzoegerung (ms pro Zeichen)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================

' Einstellungsdialog
Friend Class SettingsForm
    Inherits Form

    Private ReadOnly _chkAuto As New CheckBox() With {.Text = "Autotext aktiv", .AutoSize = True}
    Private ReadOnly _chkImmediate As New CheckBox() With {.Text = "Sofort expandieren (ohne Trennzeichen)", .AutoSize = True}
    Private ReadOnly _chkType As New CheckBox() With {.Text = "Text Taste für Taste tippen (statt Einfügen über die Zwischenablage)", .AutoSize = True}
    Private ReadOnly _chkSel As New CheckBox() With {.Text = "Markierten Text beim Auslösen per Hotkey in die Zwischenablage kopieren", .AutoSize = True}
    Private ReadOnly _chkRestore As New CheckBox() With {.Text = "Zwischenablage nach dem Einfügen wiederherstellen", .AutoSize = True}
    Private ReadOnly _hkPopup As New HotkeyBox()
    Private ReadOnly _hkNew As New HotkeyBox()
    Private ReadOnly _numDelay As New NumericUpDown() With {.Minimum = 0, .Maximum = 200, .Width = 70}
    Private ReadOnly _txtExcluded As New TextBox() With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .Height = 110}

    Public Sub New()
        Text = "Einstellungen"
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(520, 510)
        Font = New Font("Segoe UI", 9.5F)

        Dim tl As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .Padding = New Padding(12)}
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))

        Dim r = 0
        For Each c As CheckBox In New CheckBox() {_chkAuto, _chkImmediate, _chkType, _chkSel, _chkRestore}
            tl.Controls.Add(c, 0, r)
            tl.SetColumnSpan(c, 2)
            r += 1
        Next
        AddRow(tl, r, "Hotkey Phrasenliste", _hkPopup)
        AddRow(tl, r + 1, "Neue Phrase aus Auswahl", _hkNew)
        AddRow(tl, r + 2, "Tipp-Verzögerung (ms/Zeichen)", _numDelay)
        _numDelay.Dock = DockStyle.Left
        Dim lbl As New Label() With {.Text = "Ausgeschlossene Programme (eine .exe pro Zeile, z. B. keepass.exe)", .AutoSize = True, .Margin = New Padding(0, 10, 0, 2)}
        tl.Controls.Add(lbl, 0, r + 3)
        tl.SetColumnSpan(lbl, 2)
        _txtExcluded.Dock = DockStyle.Fill
        tl.Controls.Add(_txtExcluded, 0, r + 4)
        tl.SetColumnSpan(_txtExcluded, 2)

        Dim ok As New Button() With {.Text = "OK", .DialogResult = DialogResult.OK, .Anchor = AnchorStyles.Bottom Or AnchorStyles.Right, .Location = New Point(340, 470)}
        Dim cancel As New Button() With {.Text = "Abbrechen", .DialogResult = DialogResult.Cancel, .Anchor = AnchorStyles.Bottom Or AnchorStyles.Right, .Location = New Point(426, 470)}
        AcceptButton = ok
        CancelButton = cancel
        Controls.Add(ok)
        Controls.Add(cancel)
        Controls.Add(tl)
        tl.SendToBack()
        tl.Dock = DockStyle.Top
        tl.Height = 450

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
    End Sub

    Private Sub AddRow(tl As TableLayoutPanel, row As Integer, caption As String, ctrl As Control)
        tl.Controls.Add(New Label() With {.Text = caption, .AutoSize = True, .Margin = New Padding(0, 6, 10, 0)}, 0, row)
        ctrl.Dock = DockStyle.Fill
        tl.Controls.Add(ctrl, 1, row)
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
