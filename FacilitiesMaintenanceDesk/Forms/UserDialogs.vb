Imports System.ComponentModel

''' <summary>Shown once, when the database has no maintenance officer. Creates the first account.</summary>
<DesignerCategory("Code")>
Public Class FirstOfficerForm
    Inherits DialogBase

    Public Sub New()
        MyBase.New("Create the first officer account")
        ShowInTaskbar = True
        StartPosition = FormStartPosition.CenterScreen
        AddText("There is no maintenance officer yet. This account can manage requests, technicians and users.",
                UIHelper.BodyFont, UIHelper.TextMuted, 40)

        Dim nameBox = UIHelper.CreateTextBox("Full name", 100)
        Dim usernameBox = UIHelper.CreateTextBox("User name", 50)
        Dim emailBox = UIHelper.CreateTextBox("Email address", 100)
        Dim passwordBox = UIHelper.CreatePasswordBox("Password")
        Dim confirmBox = UIHelper.CreatePasswordBox("Repeat password")
        AddField("Full name", nameBox)
        AddField("User name", usernameBox)
        AddField("Email address (optional)", emailBox)
        AddField("Password (8 or more characters, with a letter and a number)", passwordBox)
        AddField("Repeat password", confirmBox)
        AddButtons("Create account",
                   Sub() Call New AuthenticationService().CreateFirstOfficer(
                       nameBox.Text, usernameBox.Text, emailBox.Text, passwordBox.Text, confirmBox.Text),
                   "Exit")
    End Sub

End Class

''' <summary>Lets an officer add a requester or another officer.</summary>
<DesignerCategory("Code")>
Public Class UserEditForm
    Inherits DialogBase

    Public Sub New()
        MyBase.New("Add user account")
        Dim nameBox = UIHelper.CreateTextBox("Full name", 100)
        Dim usernameBox = UIHelper.CreateTextBox("User name", 50)
        Dim emailBox = UIHelper.CreateTextBox("Email address", 100)
        Dim roleBox = UIHelper.CreateComboBox("Role", ToDisplay(UserRole.Requester), ToDisplay(UserRole.Officer))
        roleBox.SelectedIndex = 0
        Dim passwordBox = UIHelper.CreatePasswordBox("Password")
        Dim confirmBox = UIHelper.CreatePasswordBox("Repeat password")
        AddField("Full name", nameBox)
        AddField("User name", usernameBox)
        AddField("Email address (optional)", emailBox)
        AddField("Role", roleBox)
        AddField("Password (8 or more characters, with a letter and a number)", passwordBox)
        AddField("Repeat password", confirmBox)
        AddButtons("Add user",
                   Sub() Call New AuthenticationService().CreateUser(
                       nameBox.Text, usernameBox.Text, emailBox.Text, CType(roleBox.SelectedIndex, UserRole),
                       passwordBox.Text, confirmBox.Text))
    End Sub

End Class

''' <summary>Lets an officer set a new password for a user.</summary>
<DesignerCategory("Code")>
Public Class ResetPasswordForm
    Inherits DialogBase

    Public Sub New(user As User)
        MyBase.New("Reset password")
        AddText($"Set a new password for {user.FullName} ({user.Username}).", UIHelper.BodyFont, UIHelper.TextMuted, 24)
        Dim passwordBox = UIHelper.CreatePasswordBox("New password")
        Dim confirmBox = UIHelper.CreatePasswordBox("Repeat new password")
        AddField("New password (8 or more characters, with a letter and a number)", passwordBox)
        AddField("Repeat new password", confirmBox)
        AddButtons("Reset password",
                   Sub() Call New AuthenticationService().ResetPassword(user.UserId, passwordBox.Text, confirmBox.Text))
    End Sub

End Class
