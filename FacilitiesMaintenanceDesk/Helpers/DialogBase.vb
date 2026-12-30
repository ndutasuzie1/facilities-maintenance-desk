Imports System.ComponentModel

''' <summary>
''' Base class for small dialogs: a title, fields from top to bottom, and buttons at the bottom right.
''' </summary>
<DesignerCategory("Code")>
Public Class DialogBase
    Inherits Form

    Private Const SideMargin As Integer = 26
    Private Const FieldWidth As Integer = 440
    Private _nextTop As Integer = 22

    Protected Sub New(title As String)
        UIHelper.StyleForm(Me)
        Text = title
        BackColor = Color.White
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        AddText(title, UIHelper.TitleFont, UIHelper.TextDark, 36)
    End Sub

    Protected Sub AddText(text As String, font As Font, color As Color, height As Integer)
        Dim label = UIHelper.CreateLabel(text, font, color)
        label.AutoSize = False
        label.SetBounds(SideMargin, _nextTop, FieldWidth, height)
        Controls.Add(label)
        _nextTop += height + 8
    End Sub

    Protected Sub AddField(caption As String, input As Control, Optional height As Integer = 38)
        Dim label = UIHelper.CreateLabel(caption, UIHelper.BoldFont)
        label.Location = New Point(SideMargin, _nextTop)
        Dim frame = UIHelper.FrameInput(input, FieldWidth, height)
        frame.Location = New Point(SideMargin, _nextTop + 22)
        Controls.Add(label)
        Controls.Add(frame)
        _nextTop += 22 + height + 12
    End Sub

    ''' <summary>Adds the buttons and sets the final height. Call this last.</summary>
    Protected Sub AddButtons(actionText As String, action As Action, Optional cancelText As String = "Cancel")
        Dim actionButton = UIHelper.CreatePrimaryButton(actionText)
        Dim cancelButton = UIHelper.CreateSecondaryButton(cancelText)
        actionButton.Location = New Point(SideMargin + FieldWidth - actionButton.Width, _nextTop + 8)
        cancelButton.Location = New Point(actionButton.Left - cancelButton.Width - 10, _nextTop + 8)
        cancelButton.DialogResult = DialogResult.Cancel
        AddHandler actionButton.Click, Sub(sender, e) If UIHelper.RunSafely(Me, action) Then DialogResult = DialogResult.OK
        Controls.Add(actionButton)
        Controls.Add(cancelButton)
        AcceptButton = actionButton
        Me.CancelButton = cancelButton
        ClientSize = New Size(FieldWidth + SideMargin * 2, _nextTop + 8 + actionButton.Height + 22)
    End Sub

End Class
