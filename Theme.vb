' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Theme.vb
' Version : 1.1.0
' Verlauf : 1.1.0 (2026-12-05) Eingabefelder mit Innenabstand (InputBox, Rahmen wird bei Fokus blau)
' Verlauf : 1.0.1 (2026-12-05) Haekchen im Tray-Menue wieder sichtbar (Check-Rand, eigener Haken)
' Verlauf : 1.0.0 (2026-12-05) Erstversion: helles/dunkles Design nach Windows-Einstellung, flache Controls, Menue-Renderer, Baum-Icons
' ==============================================================================
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports Microsoft.Win32

' Einheitliches Design aller Fenster (folgt der Windows-Einstellung "Apps: hell/dunkel", Auswertung beim Programmstart)
Friend Module Theme

    <DllImport("dwmapi.dll")>
    Private Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function

    <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
    Private Function SetWindowTheme(hwnd As IntPtr, subApp As String, subIdList As String) As Integer
    End Function

    ' True = Windows verwendet fuer Apps das dunkle Design
    Friend ReadOnly IsDark As Boolean = DetectDark()

    ' Fensterhintergrund
    Friend ReadOnly Back As Color = If(IsDark, Color.FromArgb(32, 32, 32), Color.FromArgb(243, 243, 243))
    ' Hintergrund von Eingabefeldern, Listen und Menues
    Friend ReadOnly Surface As Color = If(IsDark, Color.FromArgb(43, 43, 43), Color.White)
    ' Rahmen und Trennlinien
    Friend ReadOnly Border As Color = If(IsDark, Color.FromArgb(72, 72, 72), Color.FromArgb(214, 214, 214))
    ' Normaler Text
    Friend ReadOnly Fore As Color = If(IsDark, Color.FromArgb(240, 240, 240), Color.FromArgb(32, 32, 32))
    ' Beschriftungen und Hinweise
    Friend ReadOnly Muted As Color = If(IsDark, Color.FromArgb(160, 160, 160), Color.FromArgb(105, 105, 105))
    ' Hover-Farbe (Menues, Buttons, Werkzeugleiste)
    Friend ReadOnly Hover As Color = If(IsDark, Color.FromArgb(64, 64, 64), Color.FromArgb(229, 229, 229))
    ' Akzentfarbe (Standard-Button)
    Friend ReadOnly Accent As Color = Color.FromArgb(0, 120, 215)

    Friend ReadOnly UiFont As New Font("Segoe UI", 10.0F)
    Friend ReadOnly TitleFont As New Font("Segoe UI Semibold", 15.0F)
    Friend ReadOnly SectionFont As New Font("Segoe UI Semibold", 10.5F)
    Friend ReadOnly MonoFont As New Font("Consolas", 10.5F)

    Private Function DetectDark() As Boolean
        Try
            Using k = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", False)
                If k Is Nothing Then Return False
                Dim v = k.GetValue("AppsUseLightTheme")
                Return v IsNot Nothing AndAlso Convert.ToInt32(v) = 0
            End Using
        Catch
            Return False
        End Try
    End Function

    ' Einmal beim Programmstart: Menue-Renderer fuer alle Menues und Leisten
    Friend Sub Init()
        ToolStripManager.Renderer = New ThemeRenderer()
    End Sub

    ' Fenster samt aller Controls einfaerben (nach dem Aufbau der Oberflaeche aufrufen)
    Friend Sub Apply(f As Form)
        f.BackColor = Back
        f.ForeColor = Fore
        If f.IsHandleCreated Then
            DarkTitleBar(f)
        Else
            AddHandler f.HandleCreated, Sub(s As Object, e As EventArgs) DarkTitleBar(f)
        End If
        StyleControls(f.Controls)
    End Sub

    ' Dunkle Titelleiste (Attribut 20, auf aelteren Windows-10-Staenden 19)
    Private Sub DarkTitleBar(f As Form)
        If Not IsDark Then Return
        Dim v = 1
        If DwmSetWindowAttribute(f.Handle, 20, v, 4) <> 0 Then DwmSetWindowAttribute(f.Handle, 19, v, 4)
    End Sub

    ' Natives Windows-Design (z. B. dunkle Scrollbars) setzen, sobald das Handle existiert
    Private Sub NativeTheme(c As Control, subApp As String, subIdList As String)
        If c.IsHandleCreated Then
            SetWindowTheme(c.Handle, subApp, subIdList)
        Else
            AddHandler c.HandleCreated, Sub(s As Object, e As EventArgs) SetWindowTheme(c.Handle, subApp, subIdList)
        End If
    End Sub

    Private Sub StyleControls(controls As Control.ControlCollection)
        For Each c As Control In controls
            StyleControl(c)
            If c.HasChildren AndAlso Not (TypeOf c Is ToolStrip) AndAlso Not (TypeOf c Is NumericUpDown) Then StyleControls(c.Controls)
        Next
    End Sub

    Private Sub StyleControl(c As Control)
        If TypeOf c Is ToolStrip Then
            Dim t = CType(c, ToolStrip)
            t.Renderer = New ThemeRenderer()
            t.BackColor = Back
            t.ForeColor = Fore
        ElseIf TypeOf c Is TextBox Then
            Dim t = CType(c, TextBox)
            t.BackColor = Surface
            t.ForeColor = Fore
            t.BorderStyle = If(TypeOf t.Parent Is InputBox, BorderStyle.None, BorderStyle.FixedSingle)
            If IsDark Then NativeTheme(t, If(t.Multiline, "DarkMode_Explorer", "DarkMode_CFD"), If(t.Multiline, Nothing, "Combobox"))
        ElseIf TypeOf c Is NumericUpDown Then
            Dim n = CType(c, NumericUpDown)
            n.BackColor = Surface
            n.ForeColor = Fore
            n.BorderStyle = BorderStyle.FixedSingle
        ElseIf TypeOf c Is Button Then
            StyleButton(CType(c, Button))
        ElseIf TypeOf c Is Label Then
            c.ForeColor = If(Convert.ToString(c.Tag) = "muted", Muted, Fore)
        ElseIf TypeOf c Is CheckBox OrElse TypeOf c Is RadioButton OrElse TypeOf c Is GroupBox Then
            c.ForeColor = Fore
        ElseIf TypeOf c Is TreeView Then
            Dim tv = CType(c, TreeView)
            tv.BackColor = Surface
            tv.ForeColor = Fore
            tv.LineColor = Border
            tv.BorderStyle = BorderStyle.None
            NativeTheme(tv, If(IsDark, "DarkMode_Explorer", "Explorer"), Nothing)
        ElseIf TypeOf c Is ListView Then
            Dim lv = CType(c, ListView)
            lv.BackColor = Surface
            lv.ForeColor = Fore
            lv.BorderStyle = BorderStyle.None
            NativeTheme(lv, If(IsDark, "DarkMode_ItemsView", "Explorer"), Nothing)
        ElseIf TypeOf c Is SplitContainer Then
            c.BackColor = Border
        End If
    End Sub

    Private Sub StyleButton(b As Button)
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.FlatAppearance.BorderSize = 1
        b.AutoSize = True
        b.MinimumSize = New Size(96, 34)
        b.Cursor = Cursors.Hand
        If Convert.ToString(b.Tag) = "primary" OrElse b.DialogResult = DialogResult.OK Then
            b.BackColor = Accent
            b.ForeColor = Color.White
            b.FlatAppearance.BorderColor = Accent
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(16, 110, 190)
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(0, 90, 158)
        Else
            b.BackColor = Surface
            b.ForeColor = Fore
            b.FlatAppearance.BorderColor = Border
            b.FlatAppearance.MouseOverBackColor = Hover
            b.FlatAppearance.MouseDownBackColor = Border
        End If
    End Sub

    ' Textfeld in einen Rahmen mit Innenabstand packen (Text klebt sonst am Feldrand)
    Friend Function WrapInput(tb As TextBox) As Control
        Return New InputBox(tb)
    End Function

    ' Kontextmenue/Dropdown einheitlich gestalten (Renderer kommt aus ToolStripManager)
    Friend Sub StyleMenu(m As ToolStripDropDown, Optional withChecks As Boolean = False)
        m.Renderer = New ThemeRenderer()
        m.BackColor = Surface
        m.Font = UiFont
        Dim dm = TryCast(m, ToolStripDropDownMenu)
        If dm IsNot Nothing Then
            dm.ShowImageMargin = False
            dm.ShowCheckMargin = withChecks
        End If
    End Sub

    ' Symbole fuer den Phrasenbaum: Index 0 = Ordner, Index 1 = Phrase
    Friend Function BuildTreeImages() As ImageList
        Dim il As New ImageList() With {.ColorDepth = ColorDepth.Depth32Bit, .ImageSize = New Size(18, 18)}
        il.Images.Add("folder", DrawFolder())
        il.Images.Add("doc", DrawDoc())
        Return il
    End Function

    Private Function DrawFolder() As Bitmap
        Dim bmp As New Bitmap(18, 18)
        Using g = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using back1 As New SolidBrush(Color.FromArgb(222, 160, 36))
                g.FillRectangle(back1, 1, 3, 7, 3)
                g.FillRectangle(back1, 1, 5, 16, 10)
            End Using
            Using front As New SolidBrush(Color.FromArgb(247, 204, 92))
                g.FillRectangle(front, 1, 7, 16, 8)
            End Using
        End Using
        Return bmp
    End Function

    Private Function DrawDoc() As Bitmap
        Dim bmp As New Bitmap(18, 18)
        Using g = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using fill As New SolidBrush(If(IsDark, Color.FromArgb(70, 70, 70), Color.White))
                g.FillRectangle(fill, 4, 2, 10, 14)
            End Using
            Using pen As New Pen(Accent, 1.5F)
                g.DrawRectangle(pen, 4, 2, 10, 14)
            End Using
            Using line As New Pen(Accent, 1.0F)
                g.DrawLine(line, 6, 6, 12, 6)
                g.DrawLine(line, 6, 9, 12, 9)
                g.DrawLine(line, 6, 12, 10, 12)
            End Using
        End Using
        Return bmp
    End Function

End Module

' Farbtabelle fuer Menues und Leisten
Friend Class ThemeColorTable
    Inherits ProfessionalColorTable

    Public Overrides ReadOnly Property ToolStripDropDownBackground As Color
        Get
            Return Theme.Surface
        End Get
    End Property
    Public Overrides ReadOnly Property ImageMarginGradientBegin As Color
        Get
            Return Theme.Surface
        End Get
    End Property
    Public Overrides ReadOnly Property ImageMarginGradientMiddle As Color
        Get
            Return Theme.Surface
        End Get
    End Property
    Public Overrides ReadOnly Property ImageMarginGradientEnd As Color
        Get
            Return Theme.Surface
        End Get
    End Property
    Public Overrides ReadOnly Property MenuBorder As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemBorder As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemSelected As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemSelectedGradientBegin As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemSelectedGradientEnd As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemPressedGradientBegin As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemPressedGradientMiddle As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuItemPressedGradientEnd As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property MenuStripGradientBegin As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property MenuStripGradientEnd As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property ToolStripGradientBegin As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property ToolStripGradientMiddle As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property ToolStripGradientEnd As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property ToolStripBorder As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property StatusStripGradientBegin As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property StatusStripGradientEnd As Color
        Get
            Return Theme.Back
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonSelectedBorder As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonSelectedGradientBegin As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonSelectedGradientMiddle As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonSelectedGradientEnd As Color
        Get
            Return Theme.Hover
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonPressedBorder As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonPressedGradientBegin As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonPressedGradientMiddle As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property ButtonPressedGradientEnd As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property SeparatorDark As Color
        Get
            Return Theme.Border
        End Get
    End Property
    Public Overrides ReadOnly Property SeparatorLight As Color
        Get
            Return Theme.Border
        End Get
    End Property
End Class

' Flacher Renderer fuer Menues, Werkzeug- und Statusleiste
Friend Class ThemeRenderer
    Inherits ToolStripProfessionalRenderer

    Public Sub New()
        MyBase.New(New ThemeColorTable())
        RoundedEdges = False
    End Sub

    Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
        If Not e.Item.Enabled Then
            e.TextColor = Theme.Muted
        ElseIf TypeOf e.ToolStrip Is StatusStrip Then
            e.TextColor = Theme.Muted
        Else
            e.TextColor = Theme.Fore
        End If
        MyBase.OnRenderItemText(e)
    End Sub

    Protected Overrides Sub OnRenderArrow(e As ToolStripArrowRenderEventArgs)
        e.ArrowColor = Theme.Fore
        MyBase.OnRenderArrow(e)
    End Sub

    ' Haekchen in Akzentfarbe zeichnen (Standardhaken ist im dunklen Design unsichtbar)
    Protected Overrides Sub OnRenderItemCheck(e As ToolStripItemImageRenderEventArgs)
        Dim r = e.ImageRectangle
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using pen As New Pen(Theme.Accent, 2.0F)
            Dim x = r.Left + r.Width / 2.0F
            Dim y = r.Top + r.Height / 2.0F
            g.DrawLines(pen, New PointF() {New PointF(x - 4.5F, y), New PointF(x - 1.5F, y + 3.5F), New PointF(x + 4.5F, y - 4.0F)})
        End Using
    End Sub

    ' Keine Rahmenlinie unter Menue-, Werkzeug- und Statusleiste (flacher Eindruck), nur bei Dropdowns
    Protected Overrides Sub OnRenderToolStripBorder(e As ToolStripRenderEventArgs)
        If TypeOf e.ToolStrip Is ToolStripDropDown Then MyBase.OnRenderToolStripBorder(e)
    End Sub

End Class

' Rahmen mit Innenabstand um ein Textfeld; Rahmenfarbe wird bei Fokus zur Akzentfarbe
Friend Class InputBox
    Inherits Panel

    Private ReadOnly _tb As TextBox

    Public Sub New(tb As TextBox)
        _tb = tb
        DoubleBuffered = True
        ResizeRedraw = True
        BackColor = Theme.Surface
        Margin = New Padding(0)
        If tb.Multiline Then
            Padding = New Padding(10, 8, 4, 8)
        Else
            Padding = New Padding(10, 7, 10, 7)
            Height = Theme.UiFont.Height + 16
        End If
        tb.BorderStyle = BorderStyle.None
        tb.Dock = DockStyle.Fill
        Controls.Add(tb)
        AddHandler tb.GotFocus, Sub(s As Object, e As EventArgs) Invalidate()
        AddHandler tb.LostFocus, Sub(s As Object, e As EventArgs) Invalidate()
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        _tb.Focus()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Using p As New Pen(If(_tb.Focused, Theme.Accent, Theme.Border))
            e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1)
        End Using
    End Sub
End Class
