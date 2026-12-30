Imports System.ComponentModel

''' <summary>Sign-in window.</summary>
<DesignerCategory("Code")>
Public Class LoginForm
    Inherits Form

    Private ReadOnly _authentication As New AuthenticationService()
    Private ReadOnly _usernameBox As TextBox = UIHelper.CreateTextBox("User name", 50)
    Private ReadOnly _passwordBox As TextBox = UIHelper.CreatePasswordBox("Password")
    Private ReadOnly _showPassword As New CheckBox With {.Text = "Show password", .AutoSize = True, .Location = New Point(400, 292)}
    Private ReadOnly _errorLabel As Label = UIHelper.CreateLabel("", UIHelper.BodyFont, UIHelper.Red)
    Private ReadOnly _loginButton As RoundedButton = UIHelper.CreatePrimaryButton("Log in")
    Private ReadOnly _exitButton As RoundedButton = UIHelper.CreateSecondaryButton("Exit")

    Public Sub New()
        UIHelper.StyleForm(Me)
        Text = "Log in - Facilities Maintenance Request Desk"
        BackColor = Color.White
        FormBorderStyle = FormBorderStyle.FixedSingle
        MaximizeBox = False
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(780, 460)

        BuildBrandPanel()
        BuildSignInArea()
        AcceptButton = _loginButton
        CancelButton = _exitButton
    End Sub

    Private Sub BuildBrandPanel()
        Dim panel As New Panel With {.BackColor = UIHelper.Navy, .Dock = DockStyle.Left, .Width = 340}
        Dim logo = UIHelper.CreateLogo(84)
        logo.Location = New Point(128, 110)
        Dim title = UIHelper.CreateLabel("Facilities Maintenance" & vbLf & "Request Desk", UIHelper.TitleFont, Color.White)
        title.AutoSize = False
        title.TextAlign = ContentAlignment.MiddleCenter
        title.SetBounds(10, 212, 320, 72)
        Dim subtitle = UIHelper.CreateLabel("Building Maintenance Management System", UIHelper.BodyFont, Color.FromArgb(191, 204, 224))
        subtitle.AutoSize = False
        subtitle.TextAlign = ContentAlignment.MiddleCenter
        subtitle.SetBounds(10, 290, 320, 24)
        panel.Controls.AddRange({logo, title, subtitle})
        Controls.Add(panel)
    End Sub

    Private Sub BuildSignInArea()
        AddLabel("Welcome", UIHelper.TitleFont, 60)
        AddLabel("Log in with your account to continue.", UIHelper.BodyFont, 98)
        AddLabel("User name", UIHelper.BoldFont, 142)
        AddLabel("Password", UIHelper.BoldFont, 222)

        Dim usernameFrame = UIHelper.FrameInput(_usernameBox, 320)
        usernameFrame.Location = New Point(400, 166)
        Dim passwordFrame = UIHelper.FrameInput(_passwordBox, 320)
        passwordFrame.Location = New Point(400, 246)

        _errorLabel.AutoSize = False
        _errorLabel.SetBounds(400, 320, 320, 44)
        _loginButton.SetBounds(400, 372, 200, 40)
        _exitButton.SetBounds(610, 372, 110, 40)
        _exitButton.DialogResult = DialogResult.Cancel

        AddHandler _showPassword.CheckedChanged, Sub(sender, e) _passwordBox.UseSystemPasswordChar = Not _showPassword.Checked
        AddHandler _loginButton.Click, AddressOf LoginButton_Click
        Controls.AddRange({usernameFrame, passwordFrame, _showPassword, _errorLabel, _loginButton, _exitButton})
    End Sub

    Private Sub AddLabel(text As String, font As Font, top As Integer)
        Dim label = UIHelper.CreateLabel(text, font)
        label.Location = New Point(If(font Is UIHelper.TitleFont, 396, 400), top)
        Controls.Add(label)
    End Sub

    Private Async Sub LoginButton_Click(sender As Object, e As EventArgs)
        Dim username = _usernameBox.Text
        Dim password = _passwordBox.Text
        _errorLabel.Text = ""
        SetBusy(True)
        Try
            ' BCrypt is slow by design, so it runs outside the user interface thread.
            Dim user = Await Task.Run(Function() _authentication.Authenticate(username, password))
            SessionModule.StartSession(user)
            DialogResult = DialogResult.OK
        Catch ex As AppException
            _errorLabel.Text = ex.Message
            SetBusy(False)
            _passwordBox.Clear()
            If username.Trim() = "" Then _usernameBox.Focus() Else _passwordBox.Focus()
        End Try
    End Sub

    Private Sub SetBusy(busy As Boolean)
        _loginButton.Enabled = Not busy
        _exitButton.Enabled = Not busy
        _usernameBox.Enabled = Not busy
        _passwordBox.Enabled = Not busy
        UseWaitCursor = busy
    End Sub

End Class
