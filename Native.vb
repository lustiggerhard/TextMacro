' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Native.vb
' Version : 1.2.0
' Verlauf : 1.2.0 (2026-12-05) ClassNameOf, IsWindow, IsAppWindow (Ziel-Fenster fuer das Tray-Menue ermitteln)
' Verlauf : 1.1.5 (2026-12-04) TypeDelayMs: Pause pro Zeichen/Taste beim Tippen und bei Cursor-Schritten
' Verlauf : 1.1.4 (2026-12-04) Tippen in kleinen Bloecken mit Pausen, nach Enter/Tab laengere Pause (Outlook/Word verschluckte Tasten)
' Verlauf : 1.1.3 (2026-12-04) ReleaseModifiers: gehaltene Strg/Umschalt/Alt/Win per Key-Up freigeben
' Verlauf : 1.1.2 (2026-12-04) ProcessNameOf(hwnd)
' Verlauf : 1.1.1 (2026-12-04) Strg+Taste und Chords zeitlich gestaffelt mit linken Modifier-Tasten (Fix: SYN-Zeichen statt Strg+V)
' Verlauf : 1.1.0 (2026-12-04) SendText, SendChord, SendCtrlX, VkKeyScan
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Text

' Win32-Interop: Keyboard-Hook, SendInput, Hotkeys, Fensterfunktionen
Friend Module Native

    Friend Const WH_KEYBOARD_LL As Integer = 13
    Friend Const WM_KEYDOWN As Integer = &H100
    Friend Const WM_SYSKEYDOWN As Integer = &H104
    Friend Const WM_HOTKEY As Integer = &H312
    Friend Const LLKHF_INJECTED As UInteger = &H10UI
    Friend Const INPUT_KEYBOARD As UInteger = 1UI
    Friend Const KEYEVENTF_EXTENDEDKEY As UInteger = 1UI
    Friend Const KEYEVENTF_KEYUP As UInteger = 2UI
    Friend Const KEYEVENTF_UNICODE As UInteger = 4UI
    Friend Const VK_BACK As UShort = &H8US
    Friend Const VK_TAB As UShort = &H9US
    Friend Const VK_RETURN As UShort = &HDUS
    Friend Const VK_CONTROL As UShort = &H11US
    Friend Const VK_LEFT As UShort = &H25US

    Friend Delegate Function LowLevelKeyboardProc(nCode As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure KBDLLHOOKSTRUCT
        Public vkCode As UInteger
        Public scanCode As UInteger
        Public flags As UInteger
        Public time As UInteger
        Public dwExtraInfo As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure MOUSEINPUT
        Public dx As Integer
        Public dy As Integer
        Public mouseData As UInteger
        Public dwFlags As UInteger
        Public time As UInteger
        Public dwExtraInfo As IntPtr
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure KEYBDINPUT
        Public wVk As UShort
        Public wScan As UShort
        Public dwFlags As UInteger
        Public time As UInteger
        Public dwExtraInfo As IntPtr
    End Structure

    <StructLayout(LayoutKind.Explicit)>
    Friend Structure INPUTUNION
        <FieldOffset(0)> Public mi As MOUSEINPUT
        <FieldOffset(0)> Public ki As KEYBDINPUT
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Friend Structure INPUT
        Public type As UInteger
        Public u As INPUTUNION
    End Structure

    <DllImport("user32.dll", EntryPoint:="SetWindowsHookExW", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Friend Function SetWindowsHookEx(idHook As Integer, lpfn As LowLevelKeyboardProc, hMod As IntPtr, dwThreadId As UInteger) As IntPtr
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Friend Function UnhookWindowsHookEx(hhk As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function CallNextHookEx(hhk As IntPtr, nCode As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    <DllImport("kernel32.dll", EntryPoint:="GetModuleHandleW", CharSet:=CharSet.Unicode)>
    Friend Function GetModuleHandle(lpModuleName As String) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function GetAsyncKeyState(vKey As Integer) As Short
    End Function

    <DllImport("user32.dll")>
    Friend Function GetKeyState(nVirtKey As Integer) As Short
    End Function

    <DllImport("user32.dll")>
    Friend Function GetKeyboardLayout(idThread As UInteger) As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function GetForegroundWindow() As IntPtr
    End Function

    <DllImport("user32.dll")>
    Friend Function SetForegroundWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll")>
    Friend Function IsWindow(hWnd As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll", EntryPoint:="GetClassNameW", CharSet:=CharSet.Unicode)>
    Friend Function GetClassName(hWnd As IntPtr, lpClassName As StringBuilder, nMaxCount As Integer) As Integer
    End Function

    <DllImport("user32.dll")>
    Friend Function GetWindowThreadProcessId(hWnd As IntPtr, ByRef lpdwProcessId As UInteger) As UInteger
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Friend Function ToUnicodeEx(wVirtKey As UInteger, wScanCode As UInteger, lpKeyState As Byte(),
                                <MarshalAs(UnmanagedType.LPWStr)> pwszBuff As StringBuilder,
                                cchBuff As Integer, wFlags As UInteger, dwhkl As IntPtr) As Integer
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Friend Function SendInput(nInputs As UInteger, pInputs As INPUT(), cbSize As Integer) As UInteger
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Friend Function RegisterHotKey(hWnd As IntPtr, id As Integer, fsModifiers As UInteger, vk As UInteger) As Boolean
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Friend Function UnregisterHotKey(hWnd As IntPtr, id As Integer) As Boolean
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Friend Function VkKeyScan(ch As Char) As Short
    End Function

    <DllImport("user32.dll")>
    Friend Function DestroyIcon(hIcon As IntPtr) As Boolean
    End Function

    ' Taste physisch gedrückt?
    Friend Function IsDown(vk As Integer) As Boolean
        Return GetAsyncKeyState(vk) < 0
    End Function

    ' Virtuellen Key in das erzeugte Zeichen (aktuelles Layout des Vordergrundfensters) übersetzen
    Friend Function TranslateKey(vk As Integer, scan As Integer) As String
        Dim st(255) As Byte
        If IsDown(&H10) Then st(&H10) = &H80
        If IsDown(&H11) Then st(&H11) = &H80
        If IsDown(&H12) Then st(&H12) = &H80
        If (GetKeyState(&H14) And 1) <> 0 Then st(&H14) = 1
        Dim pid As UInteger
        Dim tid = GetWindowThreadProcessId(GetForegroundWindow(), pid)
        Dim hkl = GetKeyboardLayout(tid)
        Dim sb As New StringBuilder(8)
        ' Flag 4: Tastaturstatus (Dead Keys) nicht verändern
        Dim r = ToUnicodeEx(CUInt(vk), CUInt(scan), st, sb, sb.Capacity, 4UI, hkl)
        If r > 0 Then Return sb.ToString(0, 1)
        Return ""
    End Function

    ' Noch gehaltene Modifier-Tasten synthetisch loslassen, damit die Aktion nicht durch sie verfaelscht wird
    Friend Sub ReleaseModifiers()
        For Each vk In New Integer() {&HA0, &HA1, &HA2, &HA3, &HA4, &HA5, &H5B, &H5C}
            If IsDown(vk) Then SendOne(CUShort(vk), True)
        Next
    End Sub

    Friend Function ForegroundProcessName() As String
        Return ProcessNameOf(GetForegroundWindow())
    End Function

    ' Prozessname ("name.exe") des Fensters
    Friend Function ProcessNameOf(hwnd As IntPtr) As String
        Try
            Dim pid As UInteger
            GetWindowThreadProcessId(hwnd, pid)
            If pid = 0UI Then Return ""
            Using p = Process.GetProcessById(CInt(pid))
                Return p.ProcessName & ".exe"
            End Using
        Catch
            Return ""
        End Try
    End Function

    ' Fensterklasse eines Fensters, "" bei Fehler
    Friend Function ClassNameOf(hwnd As IntPtr) As String
        Dim sb As New StringBuilder(256)
        If GetClassName(hwnd, sb, sb.Capacity) = 0 Then Return ""
        Return sb.ToString()
    End Function

    ' Fensterklassen der Windows-Shell (Taskleiste, Infobereich, Startmenue, Desktop): kein Ziel fuer das Einfuegen
    Private ReadOnly ShellClasses As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland",
        "XamlExplorerHostIslandWindow", "Windows.UI.Core.CoreWindow", "Progman", "WorkerW"}

    ' True = Fenster ist gueltig, gehoert nicht zu TextMacros und nicht zur Windows-Shell
    Friend Function IsAppWindow(hwnd As IntPtr) As Boolean
        If hwnd = IntPtr.Zero OrElse Not IsWindow(hwnd) Then Return False
        Dim pid As UInteger
        GetWindowThreadProcessId(hwnd, pid)
        If CInt(pid) = Environment.ProcessId Then Return False
        Return Not ShellClasses.Contains(ClassNameOf(hwnd))
    End Function

    Friend Function ForegroundIsOwnProcess() As Boolean
        Dim pid As UInteger
        GetWindowThreadProcessId(GetForegroundWindow(), pid)
        Return CInt(pid) = Environment.ProcessId
    End Function

    Private Function IsExtended(vk As UShort) As Boolean
        Return (vk >= &H21US AndAlso vk <= &H28US) OrElse vk = &H2DUS OrElse vk = &H2EUS
    End Function

    Private Function KeyInput(vk As UShort, up As Boolean) As INPUT
        Dim i As New INPUT
        i.type = INPUT_KEYBOARD
        i.u.ki.wVk = vk
        Dim f As UInteger = 0UI
        If up Then f = f Or KEYEVENTF_KEYUP
        If IsExtended(vk) Then f = f Or KEYEVENTF_EXTENDEDKEY
        i.u.ki.dwFlags = f
        Return i
    End Function

    Private Function UnicodeInput(c As Char, up As Boolean) As INPUT
        Dim i As New INPUT
        i.type = INPUT_KEYBOARD
        i.u.ki.wScan = AscW(c)
        i.u.ki.dwFlags = KEYEVENTF_UNICODE Or If(up, KEYEVENTF_KEYUP, 0UI)
        Return i
    End Function

    Private Sub Send(inputs As List(Of INPUT))
        If inputs.Count = 0 Then Return
        SendInput(CUInt(inputs.Count), inputs.ToArray(), Marshal.SizeOf(GetType(INPUT)))
    End Sub

    ' Eine Taste n-mal drücken (in Blöcken)
    ' Pause pro getipptem Zeichen in ms (aus den Einstellungen)
    Friend TypeDelayMs As Integer = 8

    Friend Sub SendKeyRepeat(vk As UShort, count As Integer)
        Dim remaining = count
        While remaining > 0
            Dim n = If(TypeDelayMs > 0, 1, Math.Min(remaining, 25))
            Dim l As New List(Of INPUT)
            For k = 1 To n
                l.Add(KeyInput(vk, False))
                l.Add(KeyInput(vk, True))
            Next
            Send(l)
            remaining -= n
            If remaining > 0 Then Threading.Thread.Sleep(If(TypeDelayMs > 0, TypeDelayMs, 10))
        End While
    End Sub

    ' Linke Variante der Modifier-Taste (VK_CONTROL/VK_MENU/VK_SHIFT -> VK_LCONTROL/VK_LMENU/VK_LSHIFT)
    Private Function LeftModifier(vk As UShort) As UShort
        Select Case vk
            Case &H11US
                Return &HA2US
            Case &H12US
                Return &HA4US
            Case &H10US
                Return &HA0US
        End Select
        Return vk
    End Function

    ' Eine Taste einzeln senden (down/up getrennt), damit das Zielfenster den Modifier sicher erkennt
    Private Sub SendOne(vk As UShort, up As Boolean)
        Send(New List(Of INPUT) From {KeyInput(vk, up)})
    End Sub

    Friend Sub SendCtrlCombo(key As UShort)
        SendChord(VK_CONTROL, New List(Of UShort) From {key})
    End Sub

    Friend Sub SendCtrlV()
        SendCtrlCombo(&H56US)
    End Sub

    Friend Sub SendCtrlC()
        SendCtrlCombo(&H43US)
    End Sub

    Friend Sub SendCtrlX()
        SendCtrlCombo(&H58US)
    End Sub

    ' Modifier halten, Tasten nacheinander druecken, Modifier loslassen
    Friend Sub SendChord(modifier As UShort, keys As List(Of UShort))
        If keys.Count = 0 Then Return
        Dim m = LeftModifier(modifier)
        SendOne(m, False)
        Threading.Thread.Sleep(25)
        For Each k In keys
            SendOne(k, False)
            Threading.Thread.Sleep(25)
            SendOne(k, True)
            Threading.Thread.Sleep(25)
        Next
        SendOne(m, True)
    End Sub

    ' Text Taste fuer Taste tippen (Unicode-Zeichen, Zeilenumbruch = Enter, Tab = Tab)
    Friend Sub SendText(text As String)
        Dim l As New List(Of INPUT)
        Dim i = 0
        While i < text.Length
            Dim c = text(i)
            Dim slow = False
            If c = ControlChars.Cr Then
                l.Add(KeyInput(VK_RETURN, False))
                l.Add(KeyInput(VK_RETURN, True))
                If i + 1 < text.Length AndAlso text(i + 1) = ControlChars.Lf Then i += 1
                slow = True
            ElseIf c = ControlChars.Lf Then
                l.Add(KeyInput(VK_RETURN, False))
                l.Add(KeyInput(VK_RETURN, True))
                slow = True
            ElseIf c = ControlChars.Tab Then
                l.Add(KeyInput(VK_TAB, False))
                l.Add(KeyInput(VK_TAB, True))
                slow = True
            Else
                l.Add(UnicodeInput(c, False))
                l.Add(UnicodeInput(c, True))
            End If
            i += 1
            ' Enter/Tab einzeln mit Pause, Text in kleinen Bloecken (sonst verschluckt z. B. Outlook Tasten)
            If slow Then
                Send(l)
                l.Clear()
                Threading.Thread.Sleep(Math.Max(40, TypeDelayMs * 4))
            ElseIf TypeDelayMs > 0 Then
                Send(l)
                l.Clear()
                Threading.Thread.Sleep(TypeDelayMs)
            ElseIf l.Count >= 48 Then
                Send(l)
                l.Clear()
                Threading.Thread.Sleep(10)
            End If
        End While
        Send(l)
    End Sub

    ' Trennzeichen nach der Expansion wieder eingeben
    Friend Sub SendTrailing(trailing As String, vk As Integer)
        If vk = VK_RETURN OrElse vk = VK_TAB Then
            SendKeyRepeat(CUShort(vk), 1)
        ElseIf Not String.IsNullOrEmpty(trailing) Then
            Dim l As New List(Of INPUT)
            For Each c In trailing
                l.Add(UnicodeInput(c, False))
                l.Add(UnicodeInput(c, True))
            Next
            Send(l)
        End If
    End Sub

End Module
