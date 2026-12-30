Imports System.ComponentModel

''' <summary>Shows the signed-in user's details and changes the password.</summary>
<DesignerCategory("Code")>
Public Class ProfileForm
    Inherits PageForm

    Public Sub New()
        Me.New(New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0), .AutoScroll = True})
    End Sub

    Private Sub New(content As Panel)
        MyBase.New("Profile", "Your account details. Ask a maintenance officer if something is wrong.", content)
        Dim user = SessionModule.RequireUser()

        Dim details As New CardPanel With {.Size = New Size(400, 380), .Location = New Point(0, 0)}
        AddLine(details, "Account details", UIHelper.SectionFont, UIHelper.TextDark, 20)
        Dim top = 62
        For Each item In {("Full name", user.FullName), ("User name", user.Username),
                          ("Email address", If(user.Email = "", "Not set", user.Email)),
                          ("Role", user.RoleText), ("Member since", user.CreatedAt.ToString("dd MMMM yyyy"))}
            AddLine(details, item.Item1, UIHelper.SmallFont, UIHelper.TextMuted, top)
            AddLine(details, item.Item2, UIHelper.BoldFont, UIHelper.TextDark, top + 19)
            top += 60
        Next

        Dim passwordCard As New CardPanel With {.Size = New Size(400, 380), .Location = New Point(416, 0)}
        AddLine(passwordCard, "Change password", UIHelper.SectionFont, UIHelper.TextDark, 20)
        Dim currentBox = UIHelper.CreatePasswordBox("Current password")
        Dim newBox = UIHelper.CreatePasswordBox("New password")
        Dim confirmBox = UIHelper.CreatePasswordBox("Repeat new password")
        AddInput(passwordCard, "Current password", currentBox, 62)
        AddInput(passwordCard, "New password (8 or more, letter and number)", newBox, 140)
        AddInput(passwordCard, "Repeat new password", confirmBox, 218)

        Dim saveButton = UIHelper.CreatePrimaryButton("Change password", Glyphs.Key)
        saveButton.Location = New Point(24, 312)
        AddHandler saveButton.Click,
            Sub(sender, e)
                If UIHelper.RunSafely(Me, Sub() Call New AuthenticationService().ChangeOwnPassword(
                                          currentBox.Text, newBox.Text, confirmBox.Text)) Then
                    currentBox.Clear()
                    newBox.Clear()
                    confirmBox.Clear()
                    UIHelper.ShowSuccess(Me, "Your password was changed.")
                End If
            End Sub
        passwordCard.Controls.Add(saveButton)
        content.Controls.AddRange({details, passwordCard})
    End Sub

    Private Shared Sub AddLine(card As CardPanel, text As String, font As Font, color As Color, top As Integer)
        Dim label = UIHelper.CreateLabel(text, font, color)
        label.AutoSize = False
        label.AutoEllipsis = True
        label.SetBounds(24, top, 352, 24)
        card.Controls.Add(label)
    End Sub

    Private Shared Sub AddInput(card As CardPanel, caption As String, input As Control, top As Integer)
        AddLine(card, caption, UIHelper.BoldFont, UIHelper.TextDark, top)
        Dim frame = UIHelper.FrameInput(input, 352)
        frame.Location = New Point(24, top + 24)
        card.Controls.Add(frame)
    End Sub

End Class
