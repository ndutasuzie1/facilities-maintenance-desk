Imports System.ComponentModel

''' <summary>Main window for requesters.</summary>
<DesignerCategory("Code")>
Public Class RequesterDashboardForm
    Inherits DashboardShellForm

    Public Sub New()
        SessionModule.RequireRole(UserRole.Requester)
        Dim newRequestButton As SidebarButton = Nothing
        Dim myRequestsButton As SidebarButton = Nothing

        Dim dashboardButton = AddNavigation("Dashboard", Glyphs.Home,
            Function() New RequesterHomePage(Sub() newRequestButton.PerformClick()))
        newRequestButton = AddNavigation("New Maintenance Request", Glyphs.Add,
            Function() New NewRequestForm(Sub() myRequestsButton.PerformClick()))
        myRequestsButton = AddNavigation("My Requests", Glyphs.List, Function() New MyRequestsForm())
        AddNavigation("Profile", Glyphs.Person, Function() New ProfileForm())
        AddHandler Shown, Sub(sender, e) dashboardButton.PerformClick()
    End Sub

End Class

''' <summary>The requester's dashboard page: counts and recent requests.</summary>
<DesignerCategory("Code")>
Public Class RequesterHomePage
    Inherits PageForm

    Public Sub New(openNewRequest As Action)
        MyBase.New($"Welcome, {SessionModule.RequireUser().FullName}", "Here is an overview of your maintenance requests.",
                   BuildContent(), CreateNewRequestButton(openNewRequest))
    End Sub

    Private Shared Function CreateNewRequestButton(openNewRequest As Action) As RoundedButton
        Dim button = UIHelper.CreatePrimaryButton("New request", Glyphs.Add)
        AddHandler button.Click, Sub(sender, e) openNewRequest()
        Return button
    End Function

    Private Shared Function BuildContent() As Control
        Dim summary = New ReportService().GetMySummary()
        Dim totalCard As New StatCard("Total requests submitted", UIHelper.TextDark)
        Dim openCard As New StatCard("Open", UIHelper.Blue)
        Dim progressCard As New StatCard("In progress", UIHelper.Amber)
        Dim resolvedCard As New StatCard("Resolved", UIHelper.Green)
        totalCard.SetValue(summary.TotalCount)
        openCard.SetValue(summary.OpenCount)
        progressCard.SetValue(summary.InProgressCount)
        resolvedCard.SetValue(summary.ResolvedCount)

        Dim grid = UIHelper.CreateGrid("Recent requests")
        UIHelper.AddColumn(grid, "RequestId", "ID", 40, 56)
        UIHelper.AddColumn(grid, "Location", "Location", 130, 120)
        UIHelper.AddColumn(grid, "Category", "Category", 70, 90)
        UIHelper.AddColumn(grid, "ReportedDate", "Reported", 90, 140, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(grid, "TechnicianText", "Technician", 90, 110)
        UIHelper.AddColumn(grid, "PriorityText", "Priority", 60, 84, badge:=True)
        UIHelper.AddColumn(grid, "StatusText", "Status", 70, 104, badge:=True)
        grid.DataSource = New RequestService().SearchMyRequests(New RequestFilter With {.MaximumRows = 10})
        UIHelper.OnRowActivated(grid, Sub() RequestDetailsForm.Open(grid, UIHelper.SelectedItem(Of MaintenanceRequest)(grid)))

        Dim layout = UIHelper.CreateTable({-100.0F}, {104.0F, -100.0F})
        layout.Controls.Add(UIHelper.CreateEqualRow(totalCard, openCard, progressCard, resolvedCard), 0, 0)
        layout.Controls.Add(UIHelper.CreateSection("Recent requests", grid), 0, 1)
        Return layout
    End Function

End Class
