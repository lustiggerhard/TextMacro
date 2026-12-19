' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Form1.vb
' Version : 1.3.4
' Verlauf : 1.3.4 (2026-12-19) Startgroesse 1100x860, Mindestgroesse 860x760
' Verlauf : 1.3.3 (2026-12-19) Fenster hoeher (Startgroesse 1100x780, Mindestgroesse 860x700), damit das Inhaltsfeld sichtbar ist
' Verlauf : 1.3.2 (2026-12-05) Einstellungen hinter Zahnrad in der letzten Zeile des linken Bereichs, Menue Extras entfernt
' Verlauf : 1.3.1 (2026-12-05) Textfelder mit Innenabstand (Theme.WrapInput)
' Verlauf : 1.3.0 (2026-12-05) Neues Design: Theme (hell/dunkel), Baum mit Symbolen, Editor mit Beschriftung ueber den Feldern und Titelzeile
' Verlauf : 1.2.0 (2026-12-04) Baumhandling: neue Eintraege an der gewaehlten Stelle, Kontextmenue, Drag und Drop davor/darin/danach mit Markierung, Entf-Taste
' Verlauf : 1.1.0 (2026-12-04) Feld "Nur in Anwendung" (AllowedApps) mit Prozessauswahl; Hilfe > Makros als nicht-modales Fenster
' Verlauf : 1.0.0 (2026-12-04) Erstversion: Phrasenbaum, Editor, Drag und Drop
' ==============================================================================

' Verwaltungsfenster: Phrasenbaum links, Editor rechts
Public Class Form1

    Private ReadOnly _store As PhraseStore = Program.Store
    Private ReadOnly _tree As New TreeView()
    Private ReadOnly _split As New SplitContainer()
    Private ReadOnly _txtName As New TextBox()
    Private ReadOnly _txtAbbr As New TextBox()
    Private ReadOnly _txtHotkey As New HotkeyBox()
    Private ReadOnly _txtDesc As New TextBox()
    Private ReadOnly _txtApps As New TextBox()
    Private ReadOnly _txtContent As New TextBox()
    Private ReadOnly _lblStatus As New ToolStripStatusLabel()
    Private ReadOnly _lblTitle As New Label() With {.AutoSize = True, .Font = Theme.TitleFont, .Margin = New Padding(0)}
    Private ReadOnly _lblKind As New Label() With {.AutoSize = True, .Tag = "muted", .Margin = New Padding(0, 2, 0, 6)}
    Private ReadOnly _images As ImageList = Theme.BuildTreeImages()
    Private ReadOnly _saveTimer As New Timer() With {.Interval = 500}
    Private _loading As Boolean
    Private _dirty As Boolean
    Private _selected As PhraseItem
    Private _dragNode As TreeNode
    Private _markNode As TreeNode

    Private Declare Auto Function SendMessage Lib "user32.dll" (hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    Private Const TVM_SETINSERTMARK As Integer = &H111A

    Public Sub New()
        InitializeComponent()
        BuildUi()
        RebuildTree(Nothing)
        ShowItem(Nothing)
    End Sub

    Private Sub BuildUi()
        Text = "TextMacros"
        Icon = TrayContext.AppIcon
        ClientSize = New Size(1100, 860)
        MinimumSize = New Size(860, 760)
        StartPosition = FormStartPosition.CenterScreen
        Font = Theme.UiFont

        ' Menü
        Dim menu As New MenuStrip() With {.Padding = New Padding(6, 3, 6, 3)}
        Dim mFile As New ToolStripMenuItem("&Datei")
        mFile.DropDownItems.Add("Fenster &schließen", Nothing, Sub() Hide())
        mFile.DropDownItems.Add("TextMacros &beenden", Nothing, Sub() Program.Tray.ExitApp())
        Dim mHelp As New ToolStripMenuItem("&Hilfe")
        mHelp.DropDownItems.Add("&Makros", Nothing, Sub() HelpForm.ShowHelp())
        menu.Items.AddRange({mFile, mHelp})
        MainMenuStrip = menu

        ' Werkzeugleiste
        Dim tools As New ToolStrip() With {.GripStyle = ToolStripGripStyle.Hidden, .Padding = New Padding(10, 4, 10, 6)}
        Dim bNew = tools.Items.Add("Neue Phrase", Nothing, Sub() AddItem(False))
        Dim bFolder = tools.Items.Add("Neuer Ordner", Nothing, Sub() AddItem(True))
        Dim bDel = tools.Items.Add("Löschen", Nothing, Sub() DeleteSelected())
        For Each b As ToolStripItem In New ToolStripItem() {bNew, bFolder, bDel}
            b.Padding = New Padding(10, 5, 10, 5)
        Next

        Dim status As New StatusStrip() With {.SizingGrip = False}
        status.Items.Add(_lblStatus)

        ' Baum
        _tree.Dock = DockStyle.Fill
        _tree.HideSelection = False
        _tree.AllowDrop = True
        _tree.ShowLines = False
        _tree.ShowRootLines = True
        _tree.FullRowSelect = True
        _tree.HotTracking = True
        _tree.ItemHeight = 30
        _tree.Indent = 22
        _tree.ImageList = _images
        AddHandler _tree.AfterSelect, Sub(s As Object, e As TreeViewEventArgs) ShowItem(TryCast(e.Node.Tag, PhraseItem))
        AddHandler _tree.ItemDrag, Sub(s As Object, e As ItemDragEventArgs)
                                       _dragNode = TryCast(e.Item, TreeNode)
                                       _tree.DoDragDrop(e.Item, DragDropEffects.Move)
                                   End Sub
        AddHandler _tree.DragEnter, Sub(s As Object, e As DragEventArgs) e.Effect = DragDropEffects.Move
        AddHandler _tree.DragOver, AddressOf TreeDragOver
        AddHandler _tree.DragLeave, Sub(s As Object, e As EventArgs) ClearDropMark()
        AddHandler _tree.DragDrop, AddressOf TreeDragDrop
        AddHandler _tree.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                      If e.KeyCode = Keys.Delete Then
                                          DeleteSelected()
                                          e.Handled = True
                                      End If
                                  End Sub
        Dim ctx As New ContextMenuStrip()
        Theme.StyleMenu(ctx)
        AddHandler ctx.Opening, Sub(s As Object, e As ComponentModel.CancelEventArgs) BuildTreeMenu(ctx)
        _tree.ContextMenuStrip = ctx
        _split.Dock = DockStyle.Fill
        _split.SplitterWidth = 1
        _split.Panel1.Padding = New Padding(6, 8, 0, 8)
        _split.Panel1.Controls.Add(_tree)

        ' Letzte Zeile des linken Bereichs: Zahnrad mit Menue (Einstellungen)
        Dim gearBar As New Panel() With {.Dock = DockStyle.Bottom, .Height = 36}
        Dim gearMenu As New ContextMenuStrip()
        Theme.StyleMenu(gearMenu)
        gearMenu.Items.Add("&Einstellungen …", Nothing, Sub() OpenSettings())
        Dim btnGear As New Button() With {
            .Text = ChrW(&H2699),
            .Font = New Font("Segoe UI Symbol", 13.0F),
            .Dock = DockStyle.Left,
            .Width = 40,
            .FlatStyle = FlatStyle.Flat,
            .TabStop = False,
            .Cursor = Cursors.Hand
        }
        btnGear.FlatAppearance.BorderSize = 0
        AddHandler btnGear.Click, Sub(s2 As Object, e2 As EventArgs) gearMenu.Show(btnGear, New Point(0, 0), ToolStripDropDownDirection.AboveRight)
        gearBar.Controls.Add(btnGear)
        _split.Panel1.Controls.Add(gearBar)

        ' Editor: Titelzeile, danach Felder mit Beschriftung darüber
        Dim ed As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 1, .Padding = New Padding(28, 22, 28, 16)}
        ed.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        AddEditorRow(ed, _lblTitle, False)
        AddEditorRow(ed, _lblKind, False)
        AddEditorRow(ed, Field("Name", _txtName, False), False)
        Dim pair As New TableLayoutPanel() With {.ColumnCount = 2, .AutoSize = True, .Margin = New Padding(0)}
        pair.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        pair.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        Dim fAbbr = Field("Abkürzung", _txtAbbr, False)
        fAbbr.Margin = New Padding(0, 0, 8, 0)
        fAbbr.Dock = DockStyle.Fill
        Dim fKey = Field("Hotkey", _txtHotkey, False)
        fKey.Margin = New Padding(8, 0, 0, 0)
        fKey.Dock = DockStyle.Fill
        pair.Controls.Add(fAbbr, 0, 0)
        pair.Controls.Add(fKey, 1, 0)
        AddEditorRow(ed, pair, False)
        AddEditorRow(ed, Field("Beschreibung", _txtDesc, False), False)
        ' Anwendungsbindung: exe-Namen getrennt durch ; (leer = überall)
        Dim appPanel As New Panel() With {.Height = Theme.UiFont.Height + 16}
        Dim btnApps As New Button() With {.Text = "Prozess …", .Dock = DockStyle.Right}
        Dim appBox = Theme.WrapInput(_txtApps)
        appBox.Dock = DockStyle.Fill
        appPanel.Controls.Add(appBox)
        appPanel.Controls.Add(btnApps)
        AddHandler btnApps.Click, Sub() PickProcess(btnApps)
        AddEditorRow(ed, Field("Nur in Anwendung (leer = überall)", appPanel, False), False)
        _txtContent.Multiline = True
        _txtContent.ScrollBars = ScrollBars.Both
        _txtContent.WordWrap = False
        _txtContent.AcceptsReturn = True
        _txtContent.AcceptsTab = True
        _txtContent.Font = Theme.MonoFont
        AddEditorRow(ed, Field("Inhalt", _txtContent, True), True)
        Dim hint As New Label() With {
            .AutoSize = True,
            .Tag = "muted",
            .Margin = New Padding(0, 8, 0, 0),
            .Text = "Makros: {date} {time} {datetime} {clipboard} {user} {machine} {newline} {tab} {cursor} {input:Frage}  (Hilfe > Makros)"
        }
        AddEditorRow(ed, hint, False)
        _split.Panel2.Controls.Add(ed)

        Controls.Add(_split)
        Controls.Add(status)
        Controls.Add(tools)
        Controls.Add(menu)

        For Each c As TextBox In New TextBox() {_txtName, _txtAbbr, _txtDesc, _txtApps, _txtContent}
            AddHandler c.TextChanged, Sub() FieldChanged()
        Next
        AddHandler _txtHotkey.TextChanged, Sub() FieldChanged()
        AddHandler _saveTimer.Tick, Sub() FlushSave()

        ' Design anwenden (nach dem Aufbau), danach die Bereiche des Teilers einfärben
        Theme.Apply(Me)
        _split.Panel1.BackColor = Theme.Surface
        _split.Panel2.BackColor = Theme.Back
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        _split.SplitterDistance = 300
    End Sub

    ' Zeile an die Editor-Tabelle anhängen (fill = Zeile füllt den Restplatz)
    Private Shared Sub AddEditorRow(tl As TableLayoutPanel, ctrl As Control, fill As Boolean)
        Dim r = tl.RowCount
        tl.RowCount += 1
        tl.RowStyles.Add(If(fill, New RowStyle(SizeType.Percent, 100.0F), New RowStyle(SizeType.AutoSize)))
        ctrl.Dock = DockStyle.Fill
        tl.Controls.Add(ctrl, 0, r)
    End Sub

    ' Feld mit Beschriftung darüber
    Private Shared Function Field(caption As String, ctrl As Control, fill As Boolean) As TableLayoutPanel
        Dim t As New TableLayoutPanel() With {.ColumnCount = 1, .RowCount = 2, .Margin = New Padding(0), .AutoSize = Not fill}
        t.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        t.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        t.RowStyles.Add(If(fill, New RowStyle(SizeType.Percent, 100.0F), New RowStyle(SizeType.AutoSize)))
        Dim l As New Label() With {.Text = caption, .AutoSize = True, .Tag = "muted", .Margin = New Padding(0, 12, 0, 4)}
        If TypeOf ctrl Is TextBox Then ctrl = Theme.WrapInput(CType(ctrl, TextBox))
        ctrl.Dock = DockStyle.Fill
        ctrl.Margin = New Padding(0)
        t.Controls.Add(l, 0, 0)
        t.Controls.Add(ctrl, 0, 1)
        Return t
    End Function

    ' ---------- Baum ----------

    Private Shared Function NodeText(item As PhraseItem) As String
        Return If(String.IsNullOrWhiteSpace(item.Name), "(ohne Namen)", item.Name)
    End Function

    Private Sub RebuildTree(select_ As PhraseItem)
        Dim expanded As New HashSet(Of String)
        CollectExpanded(_tree.Nodes, expanded)
        _tree.BeginUpdate()
        _tree.Nodes.Clear()
        AddNodes(_tree.Nodes, _store.Root, expanded)
        _tree.EndUpdate()
        Dim target = If(select_, _selected)
        If target IsNot Nothing Then
            Dim n = FindNode(_tree.Nodes, target)
            If n IsNot Nothing Then
                _tree.SelectedNode = n
                n.EnsureVisible()
            End If
        End If
    End Sub

    Private Sub CollectExpanded(nodes As TreeNodeCollection, set_ As HashSet(Of String))
        For Each n As TreeNode In nodes
            If n.IsExpanded AndAlso TypeOf n.Tag Is PhraseItem Then set_.Add(CType(n.Tag, PhraseItem).Id)
            CollectExpanded(n.Nodes, set_)
        Next
    End Sub

    Private Sub AddNodes(nodes As TreeNodeCollection, parent As PhraseItem, expanded As HashSet(Of String))
        For Each c In parent.Children
            Dim n As New TreeNode(NodeText(c)) With {.Tag = c, .ImageIndex = If(c.IsFolder, 0, 1), .SelectedImageIndex = If(c.IsFolder, 0, 1)}
            nodes.Add(n)
            If c.IsFolder Then
                AddNodes(n.Nodes, c, expanded)
                If expanded.Contains(c.Id) Then n.Expand()
            End If
        Next
    End Sub

    Private Function FindNode(nodes As TreeNodeCollection, item As PhraseItem) As TreeNode
        For Each n As TreeNode In nodes
            If n.Tag Is item Then Return n
            Dim r = FindNode(n.Nodes, item)
            If r IsNot Nothing Then Return r
        Next
        Return Nothing
    End Function

    ' Werkzeugleiste: an der gewählten Stelle (Ordner = darin, Phrase = dahinter)
    Private Sub AddItem(folder As Boolean)
        AddAt(folder, _selected, True)
    End Sub

    ' Neuen Eintrag anlegen: target Nothing = Stammebene (Ende); inside = in den Ordner target, sonst direkt hinter target
    Private Sub AddAt(folder As Boolean, target As PhraseItem, inside As Boolean)
        Dim item As New PhraseItem With {.IsFolder = folder, .Name = If(folder, "Neuer Ordner", "Neue Phrase")}
        If target Is Nothing Then
            _store.Root.Children.Add(item)
        ElseIf inside AndAlso target.IsFolder Then
            target.Children.Add(item)
        Else
            Dim parent = If(_store.FindParent(target), _store.Root)
            parent.Children.Insert(parent.Children.IndexOf(target) + 1, item)
        End If
        _store.NotifyChanged()
        RebuildTree(item)
        Dim pn = FindNode(_tree.Nodes, _store.FindParent(item))
        If pn IsNot Nothing Then pn.Expand()
        _txtName.Focus()
        _txtName.SelectAll()
    End Sub

    ' Kontextmenü passend zum Knoten unter dem Mauszeiger
    Private Sub BuildTreeMenu(ctx As ContextMenuStrip)
        ctx.Items.Clear()
        Dim node = _tree.GetNodeAt(_tree.PointToClient(Cursor.Position))
        Dim target As PhraseItem = Nothing
        If node IsNot Nothing Then
            _tree.SelectedNode = node
            target = TryCast(node.Tag, PhraseItem)
        End If
        If target Is Nothing Then
            ctx.Items.Add("Neue Phrase", Nothing, Sub() AddAt(False, Nothing, False))
            ctx.Items.Add("Neuer Ordner", Nothing, Sub() AddAt(True, Nothing, False))
            Return
        End If
        If target.IsFolder Then
            ctx.Items.Add("Neue Phrase im Ordner", Nothing, Sub() AddAt(False, target, True))
            ctx.Items.Add("Neuer Ordner im Ordner", Nothing, Sub() AddAt(True, target, True))
            ctx.Items.Add(New ToolStripSeparator())
        End If
        ctx.Items.Add("Neue Phrase danach", Nothing, Sub() AddAt(False, target, False))
        ctx.Items.Add("Neuer Ordner danach", Nothing, Sub() AddAt(True, target, False))
        ctx.Items.Add(New ToolStripSeparator())
        ctx.Items.Add("Löschen", Nothing, Sub() DeleteSelected())
    End Sub

    ' Phrase aus markiertem Text (Hotkey "Neue Phrase")
    Public Sub AddPhraseFromText(text As String)
        Dim first = text.Split({ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
        Dim name = If(first, "Neue Phrase").Trim()
        If name.Length > 40 Then name = name.Substring(0, 40)
        Dim item As New PhraseItem With {.Name = name, .Content = text}
        _store.Root.Children.Add(item)
        _store.NotifyChanged()
        RebuildTree(item)
        _txtName.Focus()
        _txtName.SelectAll()
    End Sub

    Private Sub DeleteSelected()
        If _selected Is Nothing Then Return
        Dim msg = If(_selected.IsFolder, "Ordner """ & _selected.Name & """ mit allen Inhalten löschen?", "Phrase """ & _selected.Name & """ löschen?")
        If MessageBox.Show(Me, msg, "Löschen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Dim p = _store.FindParent(_selected)
        If p IsNot Nothing Then p.Children.Remove(_selected)
        _selected = Nothing
        _store.NotifyChanged()
        RebuildTree(Nothing)
        ShowItem(Nothing)
    End Sub

    ' Ziel unter dem Mauszeiger: zone -1 = davor, 0 = hinein (nur Ordner), 1 = danach
    Private Function GetDropTarget(e As DragEventArgs, ByRef zone As Integer) As TreeNode
        Dim pt = _tree.PointToClient(New Point(e.X, e.Y))
        Dim node = _tree.GetNodeAt(pt)
        zone = 1
        If node Is Nothing Then Return Nothing
        Dim rel = (pt.Y - node.Bounds.Top) / Math.Max(1, node.Bounds.Height)
        Dim it = TryCast(node.Tag, PhraseItem)
        If it IsNot Nothing AndAlso it.IsFolder Then
            zone = If(rel < 0.25, -1, If(rel > 0.75, 1, 0))
        Else
            zone = If(rel < 0.5, -1, 1)
        End If
        Return node
    End Function

    Private Function DropAllowed(item As PhraseItem, node As TreeNode) As Boolean
        If item Is Nothing Then Return False
        If node Is Nothing Then Return True
        Dim dst = TryCast(node.Tag, PhraseItem)
        If dst Is Nothing OrElse dst Is item Then Return False
        Return Not PhraseStore.IsDescendant(item, dst)
    End Function

    Private Sub ClearDropMark()
        If _markNode IsNot Nothing Then
            _markNode.BackColor = Color.Empty
            _markNode.ForeColor = Color.Empty
            _markNode = Nothing
        End If
        SendMessage(_tree.Handle, TVM_SETINSERTMARK, IntPtr.Zero, IntPtr.Zero)
    End Sub

    Private Sub TreeDragOver(sender As Object, e As DragEventArgs)
        ClearDropMark()
        Dim zone As Integer
        Dim node = GetDropTarget(e, zone)
        If _dragNode Is Nothing OrElse Not DropAllowed(TryCast(_dragNode.Tag, PhraseItem), node) Then
            e.Effect = DragDropEffects.None
            Return
        End If
        e.Effect = DragDropEffects.Move
        If node Is Nothing Then Return
        Dim pt = _tree.PointToClient(New Point(e.X, e.Y))
        If pt.Y < 16 AndAlso node.PrevVisibleNode IsNot Nothing Then node.PrevVisibleNode.EnsureVisible()
        If pt.Y > _tree.Height - 16 AndAlso node.NextVisibleNode IsNot Nothing Then node.NextVisibleNode.EnsureVisible()
        If zone = 0 Then
            node.BackColor = SystemColors.Highlight
            node.ForeColor = SystemColors.HighlightText
            _markNode = node
        Else
            SendMessage(_tree.Handle, TVM_SETINSERTMARK, If(zone = 1, New IntPtr(1), IntPtr.Zero), node.Handle)
        End If
    End Sub

    Private Sub TreeDragDrop(sender As Object, e As DragEventArgs)
        ClearDropMark()
        If _dragNode Is Nothing Then Return
        Dim item = TryCast(_dragNode.Tag, PhraseItem)
        Dim zone As Integer
        Dim node = GetDropTarget(e, zone)
        _dragNode = Nothing
        If Not DropAllowed(item, node) Then Return
        Dim oldParent = _store.FindParent(item)
        If oldParent Is Nothing Then Return
        oldParent.Children.Remove(item)
        If node Is Nothing Then
            _store.Root.Children.Add(item)
        Else
            Dim dst = CType(node.Tag, PhraseItem)
            If zone = 0 Then
                dst.Children.Add(item)
            Else
                Dim np = If(_store.FindParent(dst), _store.Root)
                np.Children.Insert(np.Children.IndexOf(dst) + If(zone = 1, 1, 0), item)
            End If
        End If
        _store.NotifyChanged()
        RebuildTree(item)
        Dim pn = FindNode(_tree.Nodes, _store.FindParent(item))
        If pn IsNot Nothing Then pn.Expand()
    End Sub

    ' ---------- Editor ----------

    Private Sub ShowItem(item As PhraseItem)
        _loading = True
        _selected = item
        Dim has = item IsNot Nothing
        _txtName.Enabled = has
        _txtDesc.Enabled = has
        Dim isPhrase = has AndAlso Not item.IsFolder
        _txtAbbr.Enabled = isPhrase
        _txtHotkey.Enabled = isPhrase
        _txtApps.Enabled = isPhrase
        _txtContent.Enabled = isPhrase
        _txtName.Text = If(has, item.Name, "")
        _txtDesc.Text = If(has, item.Description, "")
        _txtAbbr.Text = If(isPhrase, item.Abbreviation, "")
        _txtHotkey.Text = If(isPhrase, item.Hotkey, "")
        _txtApps.Text = If(isPhrase, item.AllowedApps, "")
        _txtContent.Text = If(isPhrase, item.Content, "")
        _lblTitle.Text = If(has, NodeText(item), "Keine Auswahl")
        _lblKind.Text = If(has, If(item.IsFolder, "Ordner", "Phrase"), "Wähle links eine Phrase oder lege eine neue an")
        _loading = False
        UpdateStatus()
    End Sub

    Private Sub FieldChanged()
        If _loading OrElse _selected Is Nothing Then Return
        _selected.Name = _txtName.Text
        _selected.Description = _txtDesc.Text
        If Not _selected.IsFolder Then
            _selected.Abbreviation = _txtAbbr.Text.Trim()
            _selected.Hotkey = _txtHotkey.Text
            _selected.AllowedApps = _txtApps.Text.Trim()
            _selected.Content = _txtContent.Text
        End If
        Dim n = FindNode(_tree.Nodes, _selected)
        If n IsNot Nothing Then n.Text = NodeText(_selected)
        _lblTitle.Text = NodeText(_selected)
        _dirty = True
        _saveTimer.Stop()
        _saveTimer.Start()
    End Sub

    Private Sub FlushSave()
        _saveTimer.Stop()
        If _dirty Then
            _dirty = False
            _store.NotifyChanged()
        End If
        UpdateStatus()
    End Sub

    Private Sub UpdateStatus()
        Dim msg = "Bereit – Änderungen werden automatisch gespeichert"
        If _selected IsNot Nothing AndAlso Not _selected.IsFolder Then
            Dim sel = _selected
            If sel.Abbreviation <> "" AndAlso _store.AllPhrases().Any(Function(p) p IsNot sel AndAlso String.Equals(p.Abbreviation, sel.Abbreviation, StringComparison.OrdinalIgnoreCase)) Then
                msg = "Warnung: Abkürzung ist bereits vergeben"
            ElseIf sel.Hotkey <> "" AndAlso (_store.AllPhrases().Any(Function(p) p IsNot sel AndAlso String.Equals(p.Hotkey, sel.Hotkey, StringComparison.OrdinalIgnoreCase)) _
                    OrElse String.Equals(sel.Hotkey, Program.Settings.PopupHotkey, StringComparison.OrdinalIgnoreCase) _
                    OrElse String.Equals(sel.Hotkey, Program.Settings.NewPhraseHotkey, StringComparison.OrdinalIgnoreCase)) Then
                msg = "Warnung: Hotkey ist bereits vergeben"
            End If
        End If
        _lblStatus.Text = msg
    End Sub

    ' Menü mit laufenden Anwendungen (mit Fenster); Auswahl wird an die Liste angehängt
    Private Sub PickProcess(anchor As Control)
        Dim names = Process.GetProcesses().
            Where(Function(p) Not String.IsNullOrEmpty(p.MainWindowTitle)).
            Select(Function(p) p.ProcessName & ".exe").
            Distinct(StringComparer.OrdinalIgnoreCase).
            OrderBy(Function(n) n, StringComparer.OrdinalIgnoreCase).ToList()
        Dim cm As New ContextMenuStrip()
        Theme.StyleMenu(cm)
        For Each n In names
            Dim name = n
            cm.Items.Add(name, Nothing, Sub()
                                            Dim cur = _txtApps.Text.Trim()
                                            _txtApps.Text = If(cur = "", name, cur.TrimEnd(";"c) & ";" & name)
                                        End Sub)
        Next
        If names.Count = 0 Then cm.Items.Add("(keine Anwendungen gefunden)").Enabled = False
        cm.Show(anchor, New Point(0, anchor.Height))
    End Sub

    Private Sub OpenSettings()
        Using dlg As New SettingsForm()
            dlg.ShowDialog(Me)
        End Using
        UpdateStatus()
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        FlushSave()
        If Not TrayContext.Exiting AndAlso e.CloseReason = CloseReason.UserClosing Then
            e.Cancel = True
            Hide()
        End If
        MyBase.OnFormClosing(e)
    End Sub

End Class
