' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Hotkeys.vb
' Version : 1.0.2
' Verlauf : 1.0.2 (2026-12-04) HotkeyWindow.LastError: Win32-Fehlercode bei fehlgeschlagener Registrierung
' Verlauf : 1.0.1 (2026-12-04) Fix BC30203 (Me.ReadOnly)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.Runtime.InteropServices

' Hotkey-Text (z. B. "Ctrl+Alt+K") in Modifier und Virtual-Key zerlegen
Friend Module Hotkeys

    Friend Function TryParse(text As String, ByRef mods As UInteger, ByRef vk As UInteger) As Boolean
        mods = 0UI
        vk = 0UI
        If String.IsNullOrWhiteSpace(text) Then Return False
        Dim parts = text.Split("+"c)
        For i = 0 To parts.Length - 1
            Dim p = parts(i).Trim()
            If i < parts.Length - 1 Then
                Select Case p.ToLowerInvariant()
                    Case "ctrl", "strg"
                        mods = mods Or 2UI
                    Case "alt"
                        mods = mods Or 1UI
                    Case "shift"
                        mods = mods Or 4UI
                    Case "win"
                        mods = mods Or 8UI
                    Case Else
                        Return False
                End Select
            Else
                Dim k As Keys
                If Not [Enum].TryParse(Of Keys)(p, True, k) Then Return False
                vk = CUInt(CInt(k And Keys.KeyCode))
            End If
        Next
        Return mods <> 0UI AndAlso vk <> 0UI
    End Function

End Module

' Verstecktes Fenster für WM_HOTKEY
Friend Class HotkeyWindow
    Inherits NativeWindow
    Implements IDisposable

    Public Event HotkeyPressed(id As Integer)
    Private ReadOnly _ids As New List(Of Integer)

    ' Win32-Fehlercode der letzten fehlgeschlagenen Registrierung (0 = Hotkey-Text ungültig)
    Public Property LastError As Integer

    Public Sub New()
        CreateHandle(New CreateParams())
    End Sub

    Public Function Register(id As Integer, hotkey As String) As Boolean
        Dim m As UInteger, vk As UInteger
        LastError = 0
        If Not Hotkeys.TryParse(hotkey, m, vk) Then Return False
        ' 0x4000 = MOD_NOREPEAT
        If Native.RegisterHotKey(Handle, id, m Or &H4000UI, vk) Then
            _ids.Add(id)
            Return True
        End If
        LastError = Marshal.GetLastWin32Error()
        Return False
    End Function

    Public Sub UnregisterAll()
        For Each id In _ids
            Native.UnregisterHotKey(Handle, id)
        Next
        _ids.Clear()
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = Native.WM_HOTKEY Then
            RaiseEvent HotkeyPressed(m.WParam.ToInt32())
        End If
        MyBase.WndProc(m)
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        UnregisterAll()
        If Handle <> IntPtr.Zero Then DestroyHandle()
    End Sub
End Class

' Textfeld zum Aufzeichnen einer Tastenkombination
Friend Class HotkeyBox
    Inherits TextBox

    Public Sub New()
        Me.ReadOnly = True
        BackColor = SystemColors.Window
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If Not Focused Then Return MyBase.ProcessCmdKey(msg, keyData)
        ' Tab, Enter und Escape bleiben für die Dialogsteuerung erhalten
        Select Case keyData
            Case Keys.Tab, Keys.Tab Or Keys.Shift, Keys.Enter, Keys.Escape
                Return MyBase.ProcessCmdKey(msg, keyData)
        End Select
        Dim code = keyData And Keys.KeyCode
        Select Case code
            Case Keys.ControlKey, Keys.ShiftKey, Keys.Menu, Keys.LWin, Keys.RWin
                Return True
            Case Keys.Back, Keys.Delete
                If (keyData And Keys.Modifiers) = Keys.None Then
                    Text = ""
                    Return True
                End If
        End Select
        Dim t = ""
        If (keyData And Keys.Control) = Keys.Control Then t &= "Ctrl+"
        If (keyData And Keys.Alt) = Keys.Alt Then t &= "Alt+"
        If (keyData And Keys.Shift) = Keys.Shift Then t &= "Shift+"
        If t = "" Then Return True
        Text = t & code.ToString()
        Return True
    End Function
End Class
