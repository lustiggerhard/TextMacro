' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : TrayContext.vb
' Version : 1.3.2
' Verlauf : 1.3.2 (2026-12-19) Diagnose-Log (Diag.Log) in Expansion und Einfuegen
' Verlauf : 1.3.1 (2026-12-05) Haekchen im Tray-Menue (Theme.StyleMenu mit Check-Rand)
' Verlauf : 1.3.0 (2026-12-05) Menues im neuen Design (Theme.StyleMenu)
' Verlauf : 1.2.1 (2026-12-05) Tooltip: Liste statt Popup
' Verlauf : 1.2.0 (2026-12-05) Alte Popup-Liste (PopupForm) und Menuepunkt "Phrasenliste oeffnen" entfernt; der Popup-Hotkey zeigt die Tray-Phrasenliste
' Verlauf : 1.1.1 (2026-12-05) Tray-Menue: flache Liste aller Phrasen ohne Ordner-Untermenues, keine Filterung nach Anwendung
' Verlauf : 1.1.0 (2026-12-05) Linksklick auf das Tray-Icon zeigt die Phrasenliste als Menue (Klick fuegt den Text im zuvor aktiven Fenster ein); Doppelklick entfernt
' Verlauf : 1.0.4 (2026-12-04) Modifier-Sperre nach der Ausfuehrung aufheben
' Verlauf : 1.0.3 (2026-12-04) Anwendungsbindung (AllowedApps) fuer Kuerzel und Hotkeys
' Verlauf : 1.0.2 (2026-12-04) Popup-Fehlerbehandlung, Hotkey im Tray-Tooltip
' Verlauf : 1.0.1 (2026-12-04) Hotkey-Fehlermeldung mit Win32-Fehlercode
' Verlauf : 1.0.0 (2026-12-04) Erstversion: Tray-Icon, Hotkeys, Autotext, Popup
' ==============================================================================
Imports System.Drawing.Drawing2D
Imports Microsoft.Win32

' Tray-Anwendung: Icon, Menü, globale Hotkeys, Autotext-Hook, Phrasenliste
Friend Class TrayContext
    Inherits ApplicationContext

    Friend Shared Exiting As Boolean
    Friend Shared ReadOnly AppIcon As Icon = BuildIcon()

    Private Const RunKey As String = "Software\Microsoft\Windows\CurrentVersion\Run"
    Private Const RunName As String = "N24_TextMacros"

    Private ReadOnly _ui As New Control()
    Private ReadOnly _notify As NotifyIcon
    Private ReadOnly _hook As New KeyboardHook()
    Private ReadOnly _hk As New HotkeyWindow()
    Private ReadOnly _hotkeyMap As New Dictionary(Of Integer, PhraseItem)
    Private ReadOnly _miAuto As ToolStripMenuItem
    Private ReadOnly _miImmediate As ToolStripMenuItem
    Private ReadOnly _miStartup As ToolStripMenuItem
    Private _manager As Form1
    Private _busy As Boolean
    ' Zuletzt aktives Fenster einer fremden Anwendung (Ziel fuer das Tray-Menue)
    Private _lastTarget As IntPtr
    Private ReadOnly _targetTimer As New System.Windows.Forms.Timer() With {.Interval = 150}

    Public Sub New()
        Dim h = _ui.Handle   ' Handle erzwingen, damit BeginInvoke funktioniert

        Dim menu As New ContextMenuStrip()
        Theme.StyleMenu(menu, True)
        menu.Items.Add("Phrasen verwalten …", Nothing, Sub() ShowManager())
        menu.Items.Add(New ToolStripSeparator())
        _miAuto = New ToolStripMenuItem("Autotext aktiv")
        _miImmediate = New ToolStripMenuItem("Sofort expandieren")
        _miStartup = New ToolStripMenuItem("Mit Windows starten")
        AddHandler _miAuto.Click, Sub()
                                      Program.Settings.AutotextEnabled = Not Program.Settings.AutotextEnabled
                                      ApplySettings()
                                  End Sub
        AddHandler _miImmediate.Click, Sub()
                                           Program.Settings.ExpandImmediately = Not Program.Settings.ExpandImmediately
                                           ApplySettings()
                                       End Sub
        AddHandler _miStartup.Click, Sub()
                                         SetAutostart(Not IsAutostart())
                                         _miStartup.Checked = IsAutostart()
                                     End Sub
        menu.Items.Add(_miAuto)
        menu.Items.Add(_miImmediate)
        menu.Items.Add(_miStartup)
        menu.Items.Add(New ToolStripSeparator())
        menu.Items.Add("Beenden", Nothing, Sub() ExitApp())

        _notify = New NotifyIcon() With {.Icon = AppIcon, .Text = "TextMacros", .ContextMenuStrip = menu, .Visible = True}
        ' Linksklick: Phrasenliste als Menue anzeigen (Verwalten ueber das Kontextmenue)
        AddHandler _notify.MouseUp, Sub(sender, e)
                                        If e.Button = MouseButtons.Left Then ShowPhraseMenu()
                                    End Sub

        ' Aktives Fremdfenster laufend merken, da der Klick auf das Tray-Icon den Fokus auf die Taskleiste legt
        AddHandler _targetTimer.Tick, Sub()
                                          Dim w = Native.GetForegroundWindow()
                                          If Native.IsAppWindow(w) Then _lastTarget = w
                                      End Sub
        _targetTimer.Start()

        AddHandler _hook.Expand, AddressOf OnExpand
        AddHandler _hk.HotkeyPressed, AddressOf OnHotkey
        AddHandler Program.Store.Changed, Sub() Rebuild()

        Try
            _hook.Install()
        Catch ex As Exception
            MessageBox.Show("Keyboard-Hook konnte nicht installiert werden: " & ex.Message, "TextMacros", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
        Rebuild()
    End Sub

    ' Einstellungen speichern und anwenden
    Public Sub ApplySettings()
        Program.Settings.Save()
        Rebuild()
    End Sub

    Private Sub Rebuild()
        Dim abbr As New Dictionary(Of String, PhraseItem)(StringComparer.OrdinalIgnoreCase)
        Dim failed As New List(Of String)
        Dim s = Program.Settings

        _hk.UnregisterAll()
        _hotkeyMap.Clear()
        If s.PopupHotkey <> "" AndAlso Not _hk.Register(1, s.PopupHotkey) Then failed.Add(s.PopupHotkey & " (Fehler " & _hk.LastError & ")")
        If s.NewPhraseHotkey <> "" AndAlso Not _hk.Register(2, s.NewPhraseHotkey) Then failed.Add(s.NewPhraseHotkey & " (Fehler " & _hk.LastError & ")")

        Dim nextId = 100
        For Each p In Program.Store.AllPhrases()
            If p.Abbreviation <> "" AndAlso Not abbr.ContainsKey(p.Abbreviation) Then abbr(p.Abbreviation) = p
            If p.Hotkey <> "" Then
                If _hk.Register(nextId, p.Hotkey) Then
                    _hotkeyMap(nextId) = p
                Else
                    failed.Add(p.Hotkey & " (Fehler " & _hk.LastError & ")")
                End If
                nextId += 1
            End If
        Next

        _hook.Abbreviations = abbr
        _hook.Enabled = s.AutotextEnabled
        _hook.Immediate = s.ExpandImmediately
        _hook.ClearBuffer()
        _miAuto.Checked = s.AutotextEnabled
        _miImmediate.Checked = s.ExpandImmediately
        _miStartup.Checked = IsAutostart()
        Dim tip = "TextMacros  Liste: " & s.PopupHotkey & "  Neu: " & s.NewPhraseHotkey
        If tip.Length > 120 Then tip = tip.Substring(0, 120)
        _notify.Text = tip

        If failed.Count > 0 Then
            _notify.ShowBalloonTip(5000, "TextMacros", "Hotkey nicht registrierbar (1409 = belegt, 0 = ungültig): " & String.Join(", ", failed), ToolTipIcon.Warning)
        End If
    End Sub

    ' ---------- Autotext ----------

    Private Sub OnExpand(item As PhraseItem, deleteCount As Integer, trailing As String, trailingVk As Integer)
        ' Nicht im Hook-Callback arbeiten: asynchron auf dem UI-Thread ausführen
        _ui.BeginInvoke(New Action(Sub() RunExpansion(item, deleteCount, trailing, trailingVk)))
    End Sub

    Private Sub RunExpansion(item As PhraseItem, deleteCount As Integer, trailing As String, trailingVk As Integer)
        If Native.ForegroundIsOwnProcess() Then
            Diag.Log("Expansion verworfen: eigenes Fenster im Vordergrund")
            Return
        End If
        Dim exe = Native.ForegroundProcessName()
        If Program.Settings.ExcludedApps.Any(Function(a) String.Equals(a.Trim(), exe, StringComparison.OrdinalIgnoreCase)) Then
            Diag.Log("Expansion verworfen: Anwendung ausgeschlossen " & exe)
            Return
        End If
        If Not item.IsAllowedIn(exe) Then
            Diag.Log("Expansion verworfen: nicht erlaubt in " & exe)
            Return
        End If
        RunInsert(item.Content, deleteCount, trailing, trailingVk)
    End Sub

    Private Async Sub RunInsert(content As String, deleteCount As Integer, trailing As String, trailingVk As Integer)
        If _busy Then
            Diag.Log("Einfuegen uebersprungen: busy")
            Return
        End If
        _busy = True
        _hook.Suspended = True
        Diag.Log("Einfuegen Start loeschen=" & deleteCount)
        Try
            Await Inserter.InsertAsync(content, deleteCount, trailing, trailingVk)
            Diag.Log("Einfuegen Ende")
        Catch ex As Exception
            Diag.Log("Einfuegen Fehler: " & ex.Message)
            _notify.ShowBalloonTip(4000, "TextMacros", ex.Message, ToolTipIcon.Error)
        Finally
            KeyboardHook.BlockUntil = 0
            _hook.ClearBuffer()
            _hook.Suspended = False
            _busy = False
        End Try
    End Sub

    ' ---------- Hotkeys ----------

    Private Sub OnHotkey(id As Integer)
        Select Case id
            Case 1
                ShowPhraseMenu()
            Case 2
                NewPhraseFromSelection()
            Case Else
                Dim item As PhraseItem = Nothing
                If _hotkeyMap.TryGetValue(id, item) AndAlso item.IsAllowedIn(Native.ForegroundProcessName()) Then RunInsert(item.Content, 0, Nothing, 0)
        End Select
    End Sub

    ' Flache Liste aller Phrasen (ohne Ordner, ohne Filter) am Mauszeiger anzeigen
    Private Sub ShowPhraseMenu()
        Try
            ' Bei Hotkey ist das Zielfenster noch im Vordergrund, beim Tray-Klick gilt das zuletzt gemerkte
            Dim fg = Native.GetForegroundWindow()
            If Native.IsAppWindow(fg) Then _lastTarget = fg
            Dim target = _lastTarget
            If Not Native.IsAppWindow(target) Then target = IntPtr.Zero

            Dim m As New ContextMenuStrip()
            Theme.StyleMenu(m)
            AddMenuItems(m.Items, target)
            If m.Items.Count = 0 Then
                Dim empty = m.Items.Add("(keine Phrasen)")
                empty.Enabled = False
            End If
            ' Menue nach dem Schliessen freigeben (nach dem Click-Ereignis)
            AddHandler m.Closed, Sub() _ui.BeginInvoke(New Action(Sub() m.Dispose()))

            ' Eigenes Fenster in den Vordergrund, sonst schliesst das Menue bei Klick daneben nicht
            Native.SetForegroundWindow(_ui.Handle)
            m.Show(Cursor.Position)
        Catch ex As Exception
            _notify.ShowBalloonTip(5000, "TextMacros", "Menue-Fehler: " & ex.Message, ToolTipIcon.Error)
        End Try
    End Sub

    ' Alle Phrasen in Baumreihenfolge als einfache Eintraege (Kuerzel rechts daneben)
    Private Sub AddMenuItems(items As ToolStripItemCollection, target As IntPtr)
        For Each c In Program.Store.AllPhrases().ToList()
            Dim it = c
            Dim label = If(it.Name, "").Replace("&", "&&")
            Dim mi As New ToolStripMenuItem(label) With {.ShortcutKeyDisplayString = it.Abbreviation}
            AddHandler mi.Click, Sub()
                                     If target = IntPtr.Zero Then
                                         _notify.ShowBalloonTip(3000, "TextMacros", "Kein Zielfenster gefunden.", ToolTipIcon.Info)
                                     Else
                                         OnPhraseChosen(it, target)
                                     End If
                                 End Sub
            items.Add(mi)
        Next
    End Sub

    Private Async Sub OnPhraseChosen(item As PhraseItem, previousWindow As IntPtr)
        Try
            If previousWindow <> IntPtr.Zero Then Native.SetForegroundWindow(previousWindow)
            Await Task.Delay(120)
        Catch
        End Try
        RunInsert(item.Content, 0, Nothing, 0)
    End Sub

    Private Async Sub NewPhraseFromSelection()
        Try
            Dim t = Await Inserter.CopySelectionAsync()
            If String.IsNullOrEmpty(t) Then
                _notify.ShowBalloonTip(2500, "TextMacros", "Kein Text markiert.", ToolTipIcon.Info)
                Return
            End If
            ShowManager()
            _manager.AddPhraseFromText(t)
        Catch ex As Exception
            _notify.ShowBalloonTip(4000, "TextMacros", ex.Message, ToolTipIcon.Error)
        End Try
    End Sub

    ' ---------- Fenster ----------

    Public Sub ShowManager()
        If _manager Is Nothing OrElse _manager.IsDisposed Then _manager = New Form1()
        If Not _manager.Visible Then _manager.Show()
        If _manager.WindowState = FormWindowState.Minimized Then _manager.WindowState = FormWindowState.Normal
        _manager.Activate()
    End Sub

    Public Sub ExitApp()
        Exiting = True
        _notify.Visible = False
        If _manager IsNot Nothing AndAlso Not _manager.IsDisposed Then _manager.Close()
        ExitThread()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _targetTimer.Dispose()
            _hook.Dispose()
            _hk.Dispose()
            _notify.Dispose()
            _ui.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    ' ---------- Autostart ----------

    Private Shared Function IsAutostart() As Boolean
        Try
            Using k = Registry.CurrentUser.OpenSubKey(RunKey, False)
                Return k IsNot Nothing AndAlso k.GetValue(RunName) IsNot Nothing
            End Using
        Catch
            Return False
        End Try
    End Function

    Private Shared Sub SetAutostart(enable As Boolean)
        Try
            Using k = Registry.CurrentUser.OpenSubKey(RunKey, True)
                If k Is Nothing Then Return
                If enable Then
                    k.SetValue(RunName, """" & Application.ExecutablePath & """")
                Else
                    k.DeleteValue(RunName, False)
                End If
            End Using
        Catch
        End Try
    End Sub

    ' ---------- Icon ----------

    Private Shared Function BuildIcon() As Icon
        Using bmp As New Bitmap(32, 32)
            Using g = Graphics.FromImage(bmp)
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.Clear(Color.Transparent)
                Using br As New SolidBrush(Color.FromArgb(0, 120, 215))
                    g.FillRectangle(br, 1, 1, 30, 30)
                End Using
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit
                Using f As New Font("Segoe UI", 20.0F, FontStyle.Bold, GraphicsUnit.Pixel)
                    g.DrawString("T", f, Brushes.White, 6.0F, 3.0F)
                End Using
            End Using
            Dim hIcon = bmp.GetHicon()
            Dim ico = CType(Icon.FromHandle(hIcon).Clone(), Icon)
            Native.DestroyIcon(hIcon)
            Return ico
        End Using
    End Function

End Class
