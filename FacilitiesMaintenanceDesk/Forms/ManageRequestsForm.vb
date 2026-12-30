Imports System.ComponentModel

''' <summary>Page where officers search, assign, prioritise and progress all requests.</summary>
<DesignerCategory("Code")>
Public Class ManageRequestsForm
    Inherits PageForm

    Private ReadOnly _requests As New RequestService()
    Private ReadOnly _grid As DataGridView = UIHelper.CreateGrid("Maintenance requests")
    Private ReadOnly _searchBox As TextBox = UIHelper.CreateTextBox("Search", 150, "Search by ID or location")
    Private ReadOnly _statusBox As ComboBox = UIHelper.CreateComboBox("Status filter", "All statuses", "Open", "In Progress", "Resolved")
    Private ReadOnly _priorityBox As ComboBox = UIHelper.CreateComboBox("Priority filter", "All priorities", "Low", "Medium", "Urgent")
    Private ReadOnly _dateFilter As New DateRangeFilter()

    Private ReadOnly _detailsButton As RoundedButton = UIHelper.CreateSecondaryButton("View details and history", Glyphs.View)
    Private ReadOnly _assignButton As RoundedButton = UIHelper.CreatePrimaryButton("Assign technician", Glyphs.Person)
    Private ReadOnly _priorityButton As RoundedButton = UIHelper.CreateSecondaryButton("Change priority", Glyphs.Flag)
    Private ReadOnly _startButton As RoundedButton = UIHelper.CreateSecondaryButton("Start work", Glyphs.Play)
    Private ReadOnly _resolveButton As RoundedButton = UIHelper.CreateSecondaryButton("Mark as resolved", Glyphs.Check)

    ''' <param name="initialStatus">The status to filter on, or Nothing for all requests.</param>
    Public Sub New(initialStatus As RequestStatus?)
        Me.New(initialStatus, UIHelper.CreateTable({-100.0F}, {50.0F, -100.0F, 56.0F}))
    End Sub

    Private Sub New(initialStatus As RequestStatus?, layout As TableLayoutPanel)
        MyBase.New(If(initialStatus.HasValue, $"{ToDisplay(initialStatus.Value)} requests", "All requests"),
                   "Select a request, then choose an action below the table.", layout)
        _statusBox.SelectedIndex = If(initialStatus.HasValue, CInt(initialStatus.Value) + 1, 0)
        _priorityBox.SelectedIndex = 0

        Dim refreshButton = UIHelper.CreateSecondaryButton("Refresh", Glyphs.Refresh)
        layout.Controls.Add(UIHelper.CreateToolbar(
            UIHelper.FrameInput(_searchBox, 180), UIHelper.FrameInput(_statusBox, 126),
            UIHelper.FrameInput(_priorityBox, 126), _dateFilter, refreshButton), 0, 0)

        UIHelper.AddColumn(_grid, "RequestId", "ID", 32, 52)
        UIHelper.AddColumn(_grid, "Location", "Location", 100, 110)
        UIHelper.AddColumn(_grid, "Category", "Category", 54, 84)
        UIHelper.AddColumn(_grid, "IssueDescription", "Description", 130, 110)
        UIHelper.AddColumn(_grid, "ReporterName", "Reported by", 72, 100)
        UIHelper.AddColumn(_grid, "ReportedDate", "Reported date", 80, 138, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(_grid, "PriorityText", "Priority", 48, 82, badge:=True)
        UIHelper.AddColumn(_grid, "TechnicianText", "Technician", 72, 100)
        UIHelper.AddColumn(_grid, "StatusText", "Status", 58, 102, badge:=True)
        Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(10), .Margin = New Padding(0, 6, 0, 0)}
        card.Controls.Add(_grid)
        layout.Controls.Add(card, 0, 1)

        Dim actions = UIHelper.CreateToolbar(_assignButton, _startButton, _resolveButton, _priorityButton, _detailsButton)
        actions.Padding = New Padding(0, 6, 0, 0)
        layout.Controls.Add(actions, 0, 2)

        UIHelper.OnTypingPaused(_searchBox, AddressOf LoadRequests)
        AddHandler _statusBox.SelectedIndexChanged, Sub(sender, e) LoadRequests()
        AddHandler _priorityBox.SelectedIndexChanged, Sub(sender, e) LoadRequests()
        AddHandler _dateFilter.RangeChanged, Sub(sender, e) LoadRequests()
        AddHandler refreshButton.Click, Sub(sender, e) LoadRequests()
        AddHandler _grid.SelectionChanged, Sub(sender, e) UpdateButtons()
        AddHandler _detailsButton.Click, Sub(sender, e) OpenDetails()
        AddHandler _assignButton.Click, Sub(sender, e) AssignTechnician()
        AddHandler _priorityButton.Click, Sub(sender, e) ChangePriority()
        AddHandler _startButton.Click, Sub(sender, e) ChangeStatus(RequestStatus.InProgress)
        AddHandler _resolveButton.Click, Sub(sender, e) ChangeStatus(RequestStatus.Resolved)
        UIHelper.OnRowActivated(_grid, AddressOf OpenDetails)
        AddHandler Load, Sub(sender, e) LoadRequests()
        ' Start on the table, so that the hint in the search box stays visible.
        AddHandler Load, Sub(sender, e) BeginInvoke(Sub() _grid.Focus())
    End Sub

    Private Sub LoadRequests()
        Dim filter As New RequestFilter With {
            .SearchText = _searchBox.Text, .FromDate = _dateFilter.FromDate, .ToDate = _dateFilter.ToDate}
        If _statusBox.SelectedIndex > 0 Then filter.Status = CType(_statusBox.SelectedIndex - 1, RequestStatus)
        If _priorityBox.SelectedIndex > 0 Then filter.Priority = CType(_priorityBox.SelectedIndex - 1, RequestPriority)
        UIHelper.RunSafely(Me, Sub() UIHelper.BindRows(_grid, _requests.SearchAllRequests(filter), Function(item) item.RequestId))
        UpdateButtons()
    End Sub

    Private Function SelectedRequest() As MaintenanceRequest
        Return UIHelper.SelectedItem(Of MaintenanceRequest)(_grid)
    End Function

    ''' <summary>Enables only the actions that are possible. The service checks the same rules again.</summary>
    Private Sub UpdateButtons()
        Dim request = SelectedRequest()
        Dim canModify = request IsNot Nothing AndAlso request.Status <> RequestStatus.Resolved
        _detailsButton.Enabled = request IsNot Nothing
        _assignButton.Enabled = canModify
        _priorityButton.Enabled = canModify
        _startButton.Enabled = request IsNot Nothing AndAlso request.Status = RequestStatus.Open
        _resolveButton.Enabled = request IsNot Nothing AndAlso request.Status = RequestStatus.InProgress
    End Sub

    Private Sub OpenDetails()
        RequestDetailsForm.Open(Me, SelectedRequest())
    End Sub

    Private Sub AssignTechnician()
        Dim technicians As List(Of Technician) = Nothing
        If Not UIHelper.RunSafely(Me, Sub() technicians = New TechnicianService().GetActiveTechnicians()) Then Return
        ShowDialogAndRefresh(New AssignTechnicianForm(SelectedRequest(), technicians), "The technician was assigned.")
    End Sub

    Private Sub ChangePriority()
        ShowDialogAndRefresh(New ChangePriorityForm(SelectedRequest()), "The priority was changed.")
    End Sub

    Private Sub ChangeStatus(newStatus As RequestStatus)
        Dim request = SelectedRequest()
        If Not UIHelper.RunSafely(Me, Sub() request.EnsureCanChangeStatusTo(newStatus)) Then Return
        ShowDialogAndRefresh(New UpdateStatusForm(request, newStatus), $"The status was changed to {ToDisplay(newStatus)}.")
    End Sub

    Private Sub ShowDialogAndRefresh(dialog As DialogBase, successMessage As String)
        Using dialog
            Dim succeeded = dialog.ShowDialog(FindForm()) = DialogResult.OK
            ' Also refresh after Cancel: another officer may have changed the request.
            LoadRequests()
            If succeeded Then UIHelper.ShowSuccess(Me, successMessage)
        End Using
    End Sub

End Class
