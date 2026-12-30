Imports System.Threading

''' <summary>Application entry point: splash screen, sign-in, then the dashboard for the user's role.</summary>
Public Module Program

    <STAThread>
    Public Sub Main()
        Using instanceLock As New Mutex(initiallyOwned:=False, "FacilitiesMaintenanceDesk.SingleInstance")
            Dim isOnlyInstance As Boolean
            Try
                isOnlyInstance = instanceLock.WaitOne(0)
            Catch ex As AbandonedMutexException
                isOnlyInstance = True ' The previous instance ended unexpectedly.
            End Try

            If Not isOnlyInstance Then
                MessageBox.Show("Facilities Maintenance Request Desk is already running.", "Already running",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Try
                RunApplication()
            Finally
                instanceLock.ReleaseMutex()
            End Try
        End Using
    End Sub

    Private Sub RunApplication()
        Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException, Sub(sender, e) ReportUnexpectedError(e.Exception)
        AddHandler AppDomain.CurrentDomain.UnhandledException,
            Sub(sender, e) AppLogger.LogError("Unhandled error.", TryCast(e.ExceptionObject, Exception))

        Using splash As New SplashScreen()
            If splash.ShowDialog() <> DialogResult.OK Then Return
            If splash.IsFirstOfficerNeeded Then
                Using setup As New FirstOfficerForm()
                    If setup.ShowDialog() <> DialogResult.OK Then Return
                End Using
            End If
        End Using

        ' Signing out returns to the sign-in window; closing a window ends the application.
        Dim continueRunning = True
        While continueRunning
            Using login As New LoginForm()
                If login.ShowDialog() <> DialogResult.OK Then Return
            End Using
            Using dashboard = CreateDashboard()
                dashboard.ShowDialog()
                continueRunning = dashboard.IsLogoutRequested
            End Using
            SessionModule.EndSession()
        End While
    End Sub

    Private Function CreateDashboard() As DashboardShellForm
        If SessionModule.RequireUser().Role = UserRole.Officer Then Return New OfficerDashboardForm()
        Return New RequesterDashboardForm()
    End Function

    Private Sub ReportUnexpectedError(ex As Exception)
        AppLogger.LogError("Unexpected error.", ex)
        MessageBox.Show("Something went wrong, and the last action may not have been completed. " &
                        "The technical details were saved to the log file.",
                        "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Module
