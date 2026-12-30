Imports System.ComponentModel

''' <summary>Page that lists the signed-in requester's own requests.</summary>
<DesignerCategory("Code")>
Public Class MyRequestsForm
    Inherits PageForm

    Private ReadOnly _requests As New RequestService()
    Private ReadOnly _grid As DataGridView = UIHelper.CreateGrid("My requests")
    Private ReadOnly _searchBox As TextBox = UIHelper.CreateTextBox("Search", 150, "Search by ID or location")
    Private ReadOnly _statusBox As ComboBox = UIHelper.CreateComboBox("Status filter", "All statuses", "Open", "In Progress", "Resolved")
    Private ReadOnly _priorityBox As ComboBox = UIHelper.CreateComboBox("Priority filter", "All priorities", "Low", "Medium", "Urgent")

    Public Sub New()
        Me.New(UIHelper.CreateTable({-100.0F}, {50.0F, -100.0F}))
    End Sub

    Private Sub New(layout As TableLayoutPanel)
        MyBase.New("My requests", "Follow the progress of the requests you submitted.", layout)
        _statusBox.SelectedIndex = 0
        _priorityBox.SelectedIndex = 0

        Dim refreshButton = UIHelper.CreateSecondaryButton("Refresh", Glyphs.Refresh)
        Dim detailsButton = UIHelper.CreatePrimaryButton("View details and history", Glyphs.View)
        layout.Controls.Add(UIHelper.CreateToolbar(
            UIHelper.FrameInput(_searchBox, 260), UIHelper.FrameInput(_statusBox, 150),
            UIHelper.FrameInput(_priorityBox, 150), refreshButton, detailsButton), 0, 0)

        UIHelper.AddColumn(_grid, "RequestId", "ID", 36, 56)
        UIHelper.AddColumn(_grid, "Location", "Location", 110, 120)
        UIHelper.AddColumn(_grid, "Category", "Category", 60, 90)
        UIHelper.AddColumn(_grid, "IssueDescription", "Issue description", 160, 140)
        UIHelper.AddColumn(_grid, "PriorityText", "Priority", 50, 84, badge:=True)
        UIHelper.AddColumn(_grid, "ReportedDate", "Reported date", 86, 140, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(_grid, "TechnicianText", "Technician", 80, 110)
        UIHelper.AddColumn(_grid, "StatusText", "Status", 60, 104, badge:=True)
        Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(10), .Margin = New Padding(0, 6, 0, 0)}
        card.Controls.Add(_grid)
        layout.Controls.Add(card, 0, 1)

        UIHelper.OnTypingPaused(_searchBox, AddressOf LoadRequests)
        AddHandler _statusBox.SelectedIndexChanged, Sub(sender, e) LoadRequests()
        AddHandler _priorityBox.SelectedIndexChanged, Sub(sender, e) LoadRequests()
        AddHandler refreshButton.Click, Sub(sender, e) LoadRequests()
        AddHandler detailsButton.Click, Sub(sender, e) OpenDetails()
        UIHelper.OnRowActivated(_grid, AddressOf OpenDetails)
        AddHandler Load, Sub(sender, e) LoadRequests()
        ' Start on the table, so that the hint in the search box stays visible.
        AddHandler Load, Sub(sender, e) BeginInvoke(Sub() _grid.Focus())
    End Sub

    Private Sub LoadRequests()
        Dim filter As New RequestFilter With {.SearchText = _searchBox.Text}
        If _statusBox.SelectedIndex > 0 Then filter.Status = CType(_statusBox.SelectedIndex - 1, RequestStatus)
        If _priorityBox.SelectedIndex > 0 Then filter.Priority = CType(_priorityBox.SelectedIndex - 1, RequestPriority)
        UIHelper.RunSafely(Me, Sub() UIHelper.BindRows(_grid, _requests.SearchMyRequests(filter), Function(item) item.RequestId))
    End Sub

    Private Sub OpenDetails()
        RequestDetailsForm.Open(Me, UIHelper.SelectedItem(Of MaintenanceRequest)(_grid))
    End Sub

End Class
