' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : HelpForm.vb
' Version : 1.2.1
' Verlauf : 1.2.1 (2026-12-05) Suchfeld mit Innenabstand (Theme.WrapInput)
' Verlauf : 1.2.0 (2026-12-05) Neues Design (Theme), hoehere Zeilen, ohne Gitternetz
' Verlauf : 1.1.1 (2026-12-04) {#date}/{#time}/{#datetime} -f ergaenzt
' Verlauf : 1.1.0 (2026-12-04) Tabellarische Hilfe mit Gruppen, Suche, Doppelklick kopiert das Makro
' Verlauf : 1.0.0 (2026-12-04) Erstversion: nicht-modales Hilfefenster fuer Makros
' ==============================================================================

' Nicht-modales Hilfefenster (Singleton, bleibt neben dem Verwaltungsfenster offen)
Friend Class HelpForm
    Inherits Form

    Private Shared _instance As HelpForm

    Private ReadOnly _search As New TextBox()
    Private ReadOnly _list As New ListView()
    Private ReadOnly _info As New Label()
    Private ReadOnly _entries As New List(Of (Grp As String, Macro As String, Desc As String))

    ' Zeigt das Fenster (oder holt das vorhandene in den Vordergrund)
    Public Shared Sub ShowHelp()
        If _instance Is Nothing OrElse _instance.IsDisposed Then _instance = New HelpForm()
        If Not _instance.Visible Then _instance.Show()
        If _instance.WindowState = FormWindowState.Minimized Then _instance.WindowState = FormWindowState.Normal
        _instance.Activate()
    End Sub

    Private Sub New()
        Text = "TextMacros – Makro-Hilfe"
        Icon = TrayContext.AppIcon
        Font = Theme.UiFont
        ClientSize = New Size(860, 640)
        MinimumSize = New Size(520, 320)
        StartPosition = FormStartPosition.CenterScreen

        FillEntries()

        Dim top As New Panel() With {.Dock = DockStyle.Top, .Height = 62, .Padding = New Padding(16, 12, 16, 10)}
        _search.PlaceholderText = "Suchen (Makro oder Beschreibung) …"
        Dim searchBox = Theme.WrapInput(_search)
        searchBox.Dock = DockStyle.Fill
        top.Controls.Add(searchBox)

        _info.Dock = DockStyle.Bottom
        _info.Height = 34
        _info.TextAlign = ContentAlignment.MiddleLeft
        _info.Padding = New Padding(16, 0, 0, 0)
        _info.Tag = "muted"
        _info.Text = "Doppelklick kopiert das Makro in die Zwischenablage. Mehrere Makros lassen sich beliebig kombinieren und verschachteln."

        _list.Dock = DockStyle.Fill
        _list.View = View.Details
        _list.FullRowSelect = True
        _list.GridLines = False
        ' Hoehere Zeilen ueber eine leere Bildliste
        _list.SmallImageList = New ImageList() With {.ImageSize = New Size(1, 30)}
        _list.HideSelection = False
        _list.ShowGroups = True
        _list.HeaderStyle = ColumnHeaderStyle.Nonclickable
        _list.Columns.Add("Makro", 380)
        _list.Columns.Add("Beschreibung", 400)
        _list.BorderStyle = BorderStyle.None

        Controls.Add(_list)
        Controls.Add(_info)
        Controls.Add(top)
        top.BringToFront()
        _list.BringToFront()

        AddHandler _search.TextChanged, Sub() Fill()
        Theme.Apply(Me)
        AddHandler _list.DoubleClick, Sub() CopySelected()
        AddHandler _list.Resize, Sub() FitColumns()
        Fill()
        FitColumns()
    End Sub

    Private Sub FitColumns()
        If _list.Columns.Count < 2 Then Return
        Dim w = Math.Max(300, _list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2)
        _list.Columns(0).Width = CInt(w * 0.47)
        _list.Columns(1).Width = w - _list.Columns(0).Width
    End Sub

    Private Sub Add(group As String, macro As String, desc As String)
        _entries.Add((group, macro, desc))
    End Sub

    Private Sub FillEntries()
        Const g1 = "Makros  {#name -parameter wert}  (verschachtelbar)"
        Add(g1, "{#randomtext A|B|C}", "Zufällige Option aus der Liste")
        Add(g1, "{#insertclipboard}", "Zuletzt kopierten Text einfügen")
        Add(g1, "{#date -f yyyy-mm-dd}", "Datum mit Format (mm = Monat, nn = Minuten, hh = Stunde)")
        Add(g1, "{#time -f hh:nn:ss}", "Uhrzeit mit Format")
        Add(g1, "{#datetime -f dd.mm.yyyy hh:nn}", "Datum und Uhrzeit mit Format")
        Add(g1, "{#clipboard -copy}", "Strg+C im Zielfenster (Markierung kopieren)")
        Add(g1, "{#clipboard -cut}", "Strg+X im Zielfenster")
        Add(g1, "{#clipboard -paste}", "Strg+V im Zielfenster")
        Add(g1, "{#pasteoptions -method kbk -variablename Name}", "Einfügemethode (kbk = Taste für Taste)")
        Add(g1, "{#settemp -name X -content Text}", "Temporäre Variable setzen")
        Add(g1, "{#gettemp X}", "Temporäre Variable einfügen")
        Add(g1, "{#cursor}", "Cursor nach dem Einfügen hierher setzen (letzter Schritt)")

        Const g2 = "Tasten und Tastenkombinationen"
        Add(g2, "{#CTRL -chars {#HOME}}", "Strg + Taste, z. B. an den Textanfang")
        Add(g2, "{#ALT -chars x}", "Alt + Taste")
        Add(g2, "{#SHIFT -chars {#END}}", "Umschalt + Taste, z. B. bis Zeilenende markieren")
        Add(g2, "{#HOME}  {#END}", "Pos1 / Ende")
        Add(g2, "{#ENTER}  {#TAB}  {#SPACE}  {#ESC}", "Enter, Tabulator, Leertaste, Escape")
        Add(g2, "{#DEL}  {#BKSP}  {#INS}", "Entf, Rücktaste, Einfg")
        Add(g2, "{#LEFT}  {#RIGHT}  {#UP}  {#DOWN}", "Pfeiltasten")
        Add(g2, "{#PGUP}  {#PGDN}", "Bild auf / Bild ab")
        Add(g2, "{#F1} … {#F16}", "Funktionstasten")

        Const g3 = "Kurzsyntax  {name}"
        Add(g3, "{date}  {date+7}  {date:yyyy-MM-dd}", "Datum (Offset in Tagen, optional Format)")
        Add(g3, "{time}  {time+30}  {time:HH:mm:ss}", "Uhrzeit (Offset in Minuten, optional Format)")
        Add(g3, "{datetime}", "Datum und Uhrzeit")
        Add(g3, "{clipboard}", "Zwischenablage-Text")
        Add(g3, "{user}  {machine}", "Benutzer- und Computername")
        Add(g3, "{newline}  {tab}", "Zeilenumbruch und Tabulator")
        Add(g3, "{cursor}", "Cursor nach dem Einfügen hierher setzen")
        Add(g3, "{input:Frage}", "Eingabedialog, die Antwort wird eingesetzt")
    End Sub

    Private Sub Fill()
        Dim q = _search.Text.Trim()
        _list.BeginUpdate()
        _list.Items.Clear()
        _list.Groups.Clear()
        Dim groups As New Dictionary(Of String, ListViewGroup)
        For Each e In _entries
            If q <> "" AndAlso e.Macro.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 AndAlso e.Desc.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 Then Continue For
            If Not groups.ContainsKey(e.Grp) Then
                Dim g As New ListViewGroup(e.Grp)
                groups(e.Grp) = g
                _list.Groups.Add(g)
            End If
            Dim it As New ListViewItem(e.Macro) With {.Group = groups(e.Grp), .UseItemStyleForSubItems = False, .Tag = e.Macro}
            it.Font = Theme.MonoFont
            it.SubItems.Add(e.Desc)
            it.SubItems(1).ForeColor = Theme.Muted
            _list.Items.Add(it)
        Next
        _list.EndUpdate()
    End Sub

    Private Sub CopySelected()
        If _list.SelectedItems.Count = 0 Then Return
        Try
            Clipboard.SetText(CStr(_list.SelectedItems(0).Tag))
            _info.Text = "Kopiert: " & CStr(_list.SelectedItems(0).Tag)
        Catch
        End Try
    End Sub

End Class
