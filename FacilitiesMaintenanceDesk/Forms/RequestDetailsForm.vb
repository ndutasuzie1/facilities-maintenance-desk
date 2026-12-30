Imports System.ComponentModel

''' <summary>Read-only view of one request with its status history and technician assignments.</summary>
<DesignerCategory("Code")>
Public Class RequestDetailsForm
    Inherits Form

    ''' <summary>Loads the request again and shows it. Does nothing when no request is selected.</summary>
    Public Shared Sub Open(owner As Control, selected As MaintenanceRequest)
        If selected Is Nothing Then Return
        UIHelper.RunSafely(owner,
            Sub()
                Dim service As New RequestService()
                Using form As New RequestDetailsForm(service.GetRequest(selected.RequestId),
                                                     service.GetHistory(selected.RequestId),
                                                     service.GetAssignments(selected.RequestId))
                    form.ShowDialog(owner.FindForm())
                End Using
            End Sub)
    End Sub

    Public Sub New(request As MaintenanceRequest, history As List(Of RequestHistory), assignments As List(Of TechnicianAssignment))
        UIHelper.StyleForm(Me)
        Text = $"Request #{request.RequestId}"
        ClientSize = New Size(900, 780)
        MinimumSize = New Size(760, 600)
        StartPosition = FormStartPosition.CenterParent
        ShowInTaskbar = False
        MinimizeBox = False
        Padding = New Padding(20, 14, 20, 14)

        Dim layout = UIHelper.CreateTable({-100.0F}, {48.0F, 212.0F, -60.0F, -40.0F, 46.0F})
        Dim heading = UIHelper.CreateToolbar(
            UIHelper.CreateLabel($"Request #{request.RequestId}", UIHelper.TitleFont),
            New StatusBadge(request.StatusText), New StatusBadge(request.PriorityText))
        heading.Controls(1).Margin = New Padding(4, 10, 8, 0)
        heading.Controls(2).Margin = New Padding(0, 10, 0, 0)
        layout.Controls.Add(heading, 0, 0)
        layout.Controls.Add(BuildInformation(request), 0, 1)

        Dim historyGrid = UIHelper.CreateGrid("Status history")
        UIHelper.AddColumn(historyGrid, "ChangedAt", "Date", 80, 140, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(historyGrid, "OldStatusText", "From", 55, 104, badge:=True)
        UIHelper.AddColumn(historyGrid, "NewStatusText", "To", 55, 104, badge:=True)
        UIHelper.AddColumn(historyGrid, "ChangedByName", "Changed by", 80, 110)
        UIHelper.AddColumn(historyGrid, "Comments", "Comments", 160, 140)
        historyGrid.DataSource = history
        layout.Controls.Add(AddGap(UIHelper.CreateSection("Status history", historyGrid)), 0, 2)

        Dim assignmentGrid = UIHelper.CreateGrid("Technician assignments")
        UIHelper.AddColumn(assignmentGrid, "AssignedAt", "Date", 80, 140, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(assignmentGrid, "TechnicianName", "Technician", 90, 110)
        UIHelper.AddColumn(assignmentGrid, "AssignedByName", "Assigned by", 80, 110)
        UIHelper.AddColumn(assignmentGrid, "Notes", "Notes", 180, 140)
        assignmentGrid.DataSource = assignments
        layout.Controls.Add(AddGap(UIHelper.CreateSection("Technician assignments", assignmentGrid)), 0, 3)

        Dim closeButton = UIHelper.CreatePrimaryButton("Close")
        closeButton.Anchor = AnchorStyles.Right
        closeButton.Margin = New Padding(0, 8, 0, 0)
        closeButton.DialogResult = DialogResult.Cancel
        layout.Controls.Add(closeButton, 0, 4)
        Controls.Add(layout)
        CancelButton = closeButton
        ActiveControl = closeButton
        AddHandler Load, Sub(sender, e) UIHelper.FitToScreen(Me)
    End Sub

    Private Shared Function BuildInformation(request As MaintenanceRequest) As CardPanel
        Dim table = UIHelper.CreateTable({-33.0F, -33.0F, -34.0F}, {20.0F, 28.0F, 20.0F, 28.0F, 20.0F, -100.0F})
        AddFact(table, 0, 0, "Location", request.Location)
        AddFact(table, 1, 0, "Category", request.Category)
        AddFact(table, 2, 0, "Reported by", request.ReporterName)
        AddFact(table, 0, 2, "Reported date", request.ReportedDate.ToString(UIHelper.DateTimeFormat))
        AddFact(table, 1, 2, "Assigned technician", request.TechnicianText)
        AddFact(table, 2, 2, "Resolved date",
                If(request.ResolvedDate.HasValue, request.ResolvedDate.Value.ToString(UIHelper.DateTimeFormat), "Not resolved yet"))

        table.Controls.Add(UIHelper.CreateFillLabel("Issue description", UIHelper.SmallFont, UIHelper.TextMuted), 0, 4)
        ' A text box, because a long description needs a scroll bar.
        Dim description = UIHelper.CreateMultilineTextBox("Issue description", 0)
        description.Text = request.IssueDescription
        description.ReadOnly = True
        description.BackColor = Color.White
        description.Dock = DockStyle.Fill
        table.Controls.Add(description, 0, 5)
        table.SetColumnSpan(description, 3)

        Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(16, 12, 16, 12)}
        card.Controls.Add(table)
        Return AddGap(card)
    End Function

    Private Shared Sub AddFact(table As TableLayoutPanel, column As Integer, row As Integer, caption As String, value As String)
        table.Controls.Add(UIHelper.CreateFillLabel(caption, UIHelper.SmallFont, UIHelper.TextMuted), column, row)
        table.Controls.Add(UIHelper.CreateFillLabel(value, UIHelper.BoldFont), column, row + 1)
    End Sub

    Private Shared Function AddGap(card As CardPanel) As CardPanel
        card.Margin = New Padding(0, 0, 0, 10)
        Return card
    End Function

End Class
