' ==============================================================================
' Projekt : N24_TextMacros
' Datei   : Program.vb
' Version : 1.0.1
' Verlauf : 1.0.1 (2026-12-05) Theme.Init (Menue-Renderer)
' Verlauf : 1.0.0 (2026-12-04) Erstversion
' ==============================================================================
Imports System.Threading

' Einstiegspunkt: Einzelinstanz, Daten laden, Tray-Kontext starten
Friend Module Program

    Friend Store As PhraseStore
    Friend Settings As AppSettings
    Friend Tray As TrayContext

    <STAThread>
    Public Sub Main()
        Dim created As Boolean
        ' Nur eine Instanz pro Benutzersitzung
        Using mtx As New Mutex(True, "Local\N24_TextMacros_SingleInstance", created)
            If Not created Then Return
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
            Theme.Init()
            Store = PhraseStore.Load()
            Settings = AppSettings.Load()
            Tray = New TrayContext()
            Application.Run(Tray)
        End Using
    End Sub

End Module
