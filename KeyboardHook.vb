' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : KeyboardHook.vb
' Version : 1.1.0
' Verlauf : 1.1.0 (2026-12-04) BlockUntil: echte (nicht injizierte) Modifier-Tasten waehrend einer Phrasenausfuehrung unterdrueckt (gehaltene Tasten wiederholen sich sonst und verfaelschen Home/Pfeiltasten)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Text

' Globaler Low-Level-Keyboard-Hook für Autotext-Erkennung
Friend Class KeyboardHook
    Implements IDisposable

    Private _hook As IntPtr = IntPtr.Zero
    Private ReadOnly _proc As Native.LowLevelKeyboardProc
    Private ReadOnly _buf As New StringBuilder()

    ' Bis zu diesem Tick (Environment.TickCount64) werden echte Modifier-Tasten verworfen; 0 = aus
    Friend Shared BlockUntil As Long

    Public Property Enabled As Boolean = True
    Public Property Immediate As Boolean
    Public Property Suspended As Boolean
    Public Property Abbreviations As New Dictionary(Of String, PhraseItem)(StringComparer.OrdinalIgnoreCase)

    ' deleteCount: zu löschende Zeichen (Kürzel + ggf. Trennzeichen); trailing/trailingVk: Trennzeichen
    Public Event Expand(item As PhraseItem, deleteCount As Integer, trailing As String, trailingVk As Integer)

    Public Sub New()
        _proc = New Native.LowLevelKeyboardProc(AddressOf HookProc)
    End Sub

    Public Sub Install()
        Using p = Process.GetCurrentProcess()
            Using m = p.MainModule
                _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(m.ModuleName), 0UI)
            End Using
        End Using
        If _hook = IntPtr.Zero Then Throw New Win32Exception(Marshal.GetLastWin32Error())
    End Sub

    Public Sub ClearBuffer()
        _buf.Clear()
    End Sub

    Private Shared Function IsModifierVk(vk As Integer) As Boolean
        Return vk = &H10 OrElse vk = &H11 OrElse vk = &H12 OrElse (vk >= &HA0 AndAlso vk <= &HA5) OrElse vk = &H5B OrElse vk = &H5C
    End Function

    Private Function HookProc(nCode As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
        If nCode >= 0 AndAlso BlockUntil <> 0 Then
            If Environment.TickCount64 > BlockUntil Then
                BlockUntil = 0
            Else
                Dim bk = Marshal.PtrToStructure(Of Native.KBDLLHOOKSTRUCT)(lParam)
                If (bk.flags And Native.LLKHF_INJECTED) = 0UI AndAlso IsModifierVk(CInt(bk.vkCode)) Then Return New IntPtr(1)
            End If
        End If
        If nCode >= 0 AndAlso Enabled AndAlso Not Suspended Then
            Dim msg = wParam.ToInt32()
            If msg = Native.WM_KEYDOWN OrElse msg = Native.WM_SYSKEYDOWN Then
                Dim k = Marshal.PtrToStructure(Of Native.KBDLLHOOKSTRUCT)(lParam)
                ' Selbst erzeugte (injizierte) Tasten ignorieren
                If (k.flags And Native.LLKHF_INJECTED) = 0UI Then
                    Try
                        ProcessKey(CInt(k.vkCode), CInt(k.scanCode))
                    Catch
                        _buf.Clear()
                    End Try
                End If
            End If
        End If
        Return Native.CallNextHookEx(_hook, nCode, wParam, lParam)
    End Function

    Private Sub ProcessKey(vk As Integer, scan As Integer)
        Select Case vk
            Case &H10, &H11, &H12, &HA0 To &HA5, &H5B, &H5C, &H14, &H90, &H91
                ' Modifier und Lock-Tasten
                Return
            Case &H8
                If _buf.Length > 0 Then _buf.Length -= 1
                Return
            Case &H1B, &H21 To &H28, &H2D, &H2E
                ' Escape, Navigationstasten, Einfügen, Entfernen
                _buf.Clear()
                Return
        End Select

        Dim ctrl = Native.IsDown(&H11)
        Dim alt = Native.IsDown(&H12)
        ' Strg oder Alt allein = Shortcut; beide zusammen = AltGr
        If (ctrl Xor alt) OrElse Native.IsDown(&H5B) OrElse Native.IsDown(&H5C) Then
            _buf.Clear()
            Return
        End If

        If vk = &HD OrElse vk = &H9 Then
            TryExpandOnDelimiter("", vk)
            _buf.Clear()
            Return
        End If

        Dim ch = Native.TranslateKey(vk, scan)
        If ch = "" Then
            _buf.Clear()
            Return
        End If
        Dim c = ch(0)

        If Char.IsWhiteSpace(c) Then
            TryExpandOnDelimiter(ch, vk)
            _buf.Clear()
            Return
        End If

        ' Satzzeichen beenden ein Kürzel; fällt kein Treffer an, bleibt das Zeichen im Puffer (z. B. ";mfg")
        If ".,;:!?".IndexOf(c) >= 0 AndAlso Not Immediate Then
            If TryExpandOnDelimiter(ch, vk) Then
                _buf.Clear()
                Return
            End If
        End If

        _buf.Append(c)
        If _buf.Length > 64 Then _buf.Remove(0, _buf.Length - 64)
        If Immediate Then TryExpandImmediate()
    End Sub

    Private Function TryExpandOnDelimiter(delim As String, vk As Integer) As Boolean
        If Immediate OrElse _buf.Length = 0 Then Return False
        Dim item As PhraseItem = Nothing
        If Abbreviations.TryGetValue(_buf.ToString(), item) Then
            Dim n = _buf.Length + 1
            _buf.Clear()
            RaiseEvent Expand(item, n, delim, vk)
            Return True
        End If
        Return False
    End Function

    Private Sub TryExpandImmediate()
        Dim s = _buf.ToString()
        Dim best As String = Nothing
        For Each key In Abbreviations.Keys
            If s.EndsWith(key, StringComparison.OrdinalIgnoreCase) AndAlso (best Is Nothing OrElse key.Length > best.Length) Then
                best = key
            End If
        Next
        If best IsNot Nothing Then
            Dim item = Abbreviations(best)
            _buf.Clear()
            RaiseEvent Expand(item, best.Length, Nothing, 0)
        End If
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If _hook <> IntPtr.Zero Then
            Native.UnhookWindowsHookEx(_hook)
            _hook = IntPtr.Zero
        End If
    End Sub
End Class
