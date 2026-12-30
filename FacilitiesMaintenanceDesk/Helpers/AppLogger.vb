Imports System.IO
Imports System.Text

''' <summary>Writes technical errors to a daily log file. Never pass passwords or connection strings to it.</summary>
Public Module AppLogger

    Private ReadOnly SyncRoot As New Object()

    Public ReadOnly Property LogFolder As String
        Get
            Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "FacilitiesMaintenanceDesk", "Logs")
        End Get
    End Property

    Public Sub LogError(context As String, ex As Exception)
        Dim text As New StringBuilder()
        text.AppendLine($"{Date.Now:yyyy-MM-dd HH:mm:ss} ERROR {context}")
        Dim current = ex
        While current IsNot Nothing
            text.AppendLine($"  {current.GetType().Name}: {current.Message}")
            current = current.InnerException
        End While
        If ex.StackTrace IsNot Nothing Then text.AppendLine(ex.StackTrace)

        Try
            SyncLock SyncRoot
                Directory.CreateDirectory(LogFolder)
                File.AppendAllText(Path.Combine(LogFolder, $"{Date.Today:yyyy-MM-dd}.log"), text.ToString())
            End SyncLock
        Catch ioError As Exception When TypeOf ioError Is IOException OrElse TypeOf ioError Is UnauthorizedAccessException
            ' A full or read-only disk must not stop the application.
            Debug.WriteLine(ioError.Message)
        End Try
    End Sub

End Module
