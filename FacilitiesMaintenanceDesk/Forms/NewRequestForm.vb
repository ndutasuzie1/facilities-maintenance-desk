Imports System.ComponentModel

''' <summary>Page where a requester reports a maintenance issue.</summary>
<DesignerCategory("Code")>
Public Class NewRequestForm
    Inherits PageForm

    Private ReadOnly _onSubmitted As Action
    Private ReadOnly _locationBox As TextBox
    Private ReadOnly _categoryBox As ComboBox
    Private ReadOnly _priorityBox As ComboBox
    Private ReadOnly _descriptionBox As TextBox

    Public Sub New(onSubmitted As Action)
        Me.New(onSubmitted, New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)})
    End Sub

    Private Sub New(onSubmitted As Action, content As Panel)
        MyBase.New("New maintenance request", "Describe the problem so that the maintenance team can act on it.", content)
        _onSubmitted = onSubmitted
        _locationBox = UIHelper.CreateTextBox("Location", MaintenanceRequest.MaximumLocationLength, "For example: Block B, 2nd floor, Room 204")
        _categoryBox = UIHelper.CreateComboBox("Issue category", MaintenanceRequest.Categories.Cast(Of Object)().ToArray())
        _priorityBox = UIHelper.CreateComboBox("Priority level", "Low", "Medium", "Urgent")
        _descriptionBox = UIHelper.CreateMultilineTextBox("Issue description", MaintenanceRequest.MaximumDescriptionLength)

        Dim card As New CardPanel With {.Size = New Size(760, 500)}
        AddField(card, "Location *", _locationBox, 28, 22, 704)
        AddField(card, "Issue category *", _categoryBox, 28, 98, 340)
        AddField(card, "Priority level *", _priorityBox, 392, 98, 340)
        AddField(card, $"Issue description * (at least {MaintenanceRequest.MinimumDescriptionLength} characters)", _descriptionBox, 28, 174, 704, 150)

        Dim dateLabel = UIHelper.CreateLabel("Date reported", UIHelper.BoldFont)
        dateLabel.Location = New Point(28, 366)
        Dim dateText = UIHelper.CreateLabel($"{Date.Today:dd MMMM yyyy}  (recorded automatically when you submit)", UIHelper.BodyFont, UIHelper.TextMuted)
        dateText.Location = New Point(28, 390)

        Dim submitButton = UIHelper.CreatePrimaryButton("Submit request", Glyphs.Check)
        submitButton.Location = New Point(28, 434)
        Dim clearButton = UIHelper.CreateSecondaryButton("Clear")
        clearButton.Location = New Point(submitButton.Right + 10, 434)
        AddHandler submitButton.Click, AddressOf SubmitButton_Click
        AddHandler clearButton.Click, Sub(sender, e) ClearFields()

        card.Controls.AddRange({dateLabel, dateText, submitButton, clearButton})
        content.AutoScroll = True
        content.Controls.Add(card)
    End Sub

    Private Shared Sub AddField(card As CardPanel, caption As String, input As Control, left As Integer, top As Integer,
                                width As Integer, Optional height As Integer = 38)
        Dim label = UIHelper.CreateLabel(caption, UIHelper.BoldFont)
        label.Location = New Point(left, top)
        Dim frame = UIHelper.FrameInput(input, width, height)
        frame.Location = New Point(left, top + 24)
        card.Controls.Add(label)
        card.Controls.Add(frame)
    End Sub

    Private Sub SubmitButton_Click(sender As Object, e As EventArgs)
        Dim priority As RequestPriority? = Nothing
        If _priorityBox.SelectedIndex >= 0 Then priority = CType(_priorityBox.SelectedIndex, RequestPriority)

        Dim requestId = 0
        If UIHelper.RunSafely(Me, Sub() requestId = New RequestService().SubmitRequest(
                                  _locationBox.Text, Convert.ToString(_categoryBox.SelectedItem), _descriptionBox.Text, priority)) Then
            UIHelper.ShowSuccess(Me, $"Your request was submitted. The request number is {requestId}.")
            _onSubmitted()
        End If
    End Sub

    Private Sub ClearFields()
        _locationBox.Clear()
        _descriptionBox.Clear()
        _categoryBox.SelectedIndex = -1
        _priorityBox.SelectedIndex = -1
        _locationBox.Focus()
    End Sub

End Class
