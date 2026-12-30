Imports System.ComponentModel

''' <summary>Page where officers manage the accounts of requesters and officers.</summary>
<DesignerCategory("Code")>
Public Class UsersForm
    Inherits PageForm

    Private ReadOnly _authentication As New AuthenticationService()
    Private ReadOnly _grid As DataGridView = UIHelper.CreateGrid("User accounts")

    Public Sub New()
        Me.New(UIHelper.CreateTable({-100.0F}, {50.0F, -100.0F}))
    End Sub

    Private Sub New(layout As TableLayoutPanel)
        MyBase.New("User accounts", "Add the staff who report issues, and other maintenance officers.", layout)
        Dim addButton = UIHelper.CreatePrimaryButton("Add user", Glyphs.Add)
        Dim resetButton = UIHelper.CreateSecondaryButton("Reset password", Glyphs.Key)
        Dim activeButton = UIHelper.CreateSecondaryButton("Activate or deactivate", Glyphs.Power)
        layout.Controls.Add(UIHelper.CreateToolbar(addButton, resetButton, activeButton), 0, 0)

        UIHelper.AddColumn(_grid, "UserId", "ID", 36, 56)
        UIHelper.AddColumn(_grid, "FullName", "Full name", 110, 130)
        UIHelper.AddColumn(_grid, "Username", "User name", 90, 110)
        UIHelper.AddColumn(_grid, "Email", "Email address", 130, 150)
        UIHelper.AddColumn(_grid, "RoleText", "Role", 90, 130)
        UIHelper.AddColumn(_grid, "StatusText", "Account status", 70, 110, badge:=True)
        Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(10), .Margin = New Padding(0, 6, 0, 0)}
        card.Controls.Add(_grid)
        layout.Controls.Add(card, 0, 1)

        AddHandler addButton.Click, Sub(sender, e) ShowDialogAndRefresh(New UserEditForm(), "The user account was added.")
        AddHandler resetButton.Click, Sub(sender, e) ResetPassword()
        AddHandler activeButton.Click, Sub(sender, e) ToggleActive()
        AddHandler Load, Sub(sender, e) LoadUsers()
    End Sub

    Private Sub LoadUsers()
        UIHelper.RunSafely(Me, Sub() UIHelper.BindRows(_grid, _authentication.GetUsers(), Function(item) item.UserId))
    End Sub

    Private Sub ResetPassword()
        Dim user = UIHelper.SelectedItem(Of User)(_grid)
        If user IsNot Nothing Then ShowDialogAndRefresh(New ResetPasswordForm(user), "The password was reset.")
    End Sub

    Private Sub ToggleActive()
        Dim user = UIHelper.SelectedItem(Of User)(_grid)
        If user Is Nothing Then Return
        If Not UIHelper.Confirm(Me, $"{If(user.IsActive, "Deactivate", "Activate")} the account of {user.FullName}?") Then Return
        UIHelper.RunSafely(Me, Sub() _authentication.SetUserActive(user.UserId, Not user.IsActive))
        LoadUsers()
    End Sub

    Private Sub ShowDialogAndRefresh(dialog As DialogBase, successMessage As String)
        Using dialog
            If dialog.ShowDialog(FindForm()) = DialogResult.OK Then
                LoadUsers()
                UIHelper.ShowSuccess(Me, successMessage)
            End If
        End Using
    End Sub

End Class
