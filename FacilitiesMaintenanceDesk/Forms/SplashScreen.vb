Imports System.ComponentModel

''' <summary>Startup window. Every loading step it shows is work that is really being done.</summary>
<DesignerCategory("Code")>
Public Class SplashScreen
    Inherits Form

    Private Const StepCount As Integer = 4
    Private Const MinimumDisplayMilliseconds As Integer = 1200

    Private ReadOnly _statusLabel As Label
    Private ReadOnly _progress As New Panel With {.BackColor = Color.FromArgb(96, 165, 250), .Bounds = New Rectangle(0, 0, 0, 5)}
    Private ReadOnly _progressTrack As New Panel With {.BackColor = UIHelper.NavyLight, .Bounds = New Rectangle(60, 296, 440, 5)}
    Private ReadOnly _retryButton As RoundedButton = UIHelper.CreatePrimaryButton("Retry", Glyphs.Refresh)
    Private ReadOnly _exitButton As RoundedButton = UIHelper.CreateSecondaryButton("Exit")
    Private _isFirstOfficerNeeded As Boolean

    ''' <summary>True when the database has no maintenance officer yet.</summary>
    Public ReadOnly Property IsFirstOfficerNeeded As Boolean
        Get
            Return _isFirstOfficerNeeded
        End Get
    End Property

    Public Sub New()
        UIHelper.StyleForm(Me)
        Text = "Facilities Maintenance Request Desk"
        BackColor = UIHelper.Navy
        FormBorderStyle = FormBorderStyle.None
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(560, 400)

        Dim logo = UIHelper.CreateLogo(92)
        logo.Location = New Point(234, 38)
        Controls.Add(logo)
        AddCentered("Facilities Maintenance Request Desk", UIHelper.TitleFont, Color.White, 144, 36)
        AddCentered("Building Maintenance Management System", UIHelper.BodyFont, Color.FromArgb(191, 204, 224), 182, 24)
        _statusLabel = AddCentered("Starting...", UIHelper.BodyFont, Color.White, 218, 70)

        _progressTrack.Controls.Add(_progress)
        Controls.Add(_progressTrack)

        _retryButton.SetBounds(166, 308, 110, 38)
        _exitButton.SetBounds(286, 308, 110, 38)
        AddHandler _retryButton.Click, Async Sub(sender, e) Await InitializeAsync()
        AddHandler _exitButton.Click, Sub(sender, e) DialogResult = DialogResult.Cancel
        Controls.Add(_retryButton)
        Controls.Add(_exitButton)
        ShowButtons(False)

        Dim version = GetType(SplashScreen).Assembly.GetName().Version
        AddCentered($"Version {version.ToString(3)}     © {Date.Today.Year} Facilities Maintenance Request Desk",
                    UIHelper.SmallFont, Color.FromArgb(160, 176, 201), 362, 22)
    End Sub

    Private Function AddCentered(text As String, font As Font, color As Color, top As Integer, height As Integer) As Label
        Dim label = UIHelper.CreateLabel(text, font, color)
        label.AutoSize = False
        label.TextAlign = ContentAlignment.MiddleCenter
        label.SetBounds(40, top, 480, height)
        Controls.Add(label)
        Return label
    End Function

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Await InitializeAsync()
    End Sub

    Private Async Function InitializeAsync() As Task
        ShowButtons(False)
        Try
            Dim minimumDisplay = Task.Delay(MinimumDisplayMilliseconds)
            ShowStep(0, "Reading application settings...")
            DatabaseConnection.Configure(Await Task.Run(Function() AppConfiguration.LoadConnectionString()))

            ShowStep(1, "Connecting to the MySQL database...")
            Await Task.Run(Sub() DatabaseConnection.EnsureSchemaExists())

            ShowStep(2, "Checking user accounts...")
            _isFirstOfficerNeeded = Await Task.Run(Function() New AuthenticationService().IsFirstOfficerNeeded())

            ShowStep(3, "Loading resources...")
            Dim resourcesLoaded = UIHelper.Logo IsNot Nothing AndAlso UIHelper.AppIcon IsNot Nothing
            Debug.Assert(resourcesLoaded)

            ShowStep(StepCount, "Ready")
            Await minimumDisplay ' Keeps the window readable when everything loads at once.
            DialogResult = DialogResult.OK
        Catch ex As AppException
            _statusLabel.Text = ex.Message
            ShowButtons(True)
            _retryButton.Focus()
        End Try
    End Function

    Private Sub ShowStep(completedSteps As Integer, message As String)
        _statusLabel.Text = message
        _progress.Width = _progressTrack.Width * completedSteps \ StepCount
        Update()
    End Sub

    Private Sub ShowButtons(visible As Boolean)
        _retryButton.Visible = visible
        _exitButton.Visible = visible
        _progressTrack.Visible = Not visible
    End Sub

End Class
