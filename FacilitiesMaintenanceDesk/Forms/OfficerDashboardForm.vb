Imports System.ComponentModel

''' <summary>Main window for maintenance officers.</summary>
<DesignerCategory("Code")>
Public Class OfficerDashboardForm
    Inherits DashboardShellForm

    Public Sub New()
        SessionModule.RequireRole(UserRole.Officer)
        Dim dashboardButton = AddNavigation("Dashboard", Glyphs.Home, Function() New OfficerHomePage())
        AddNavigation("All Requests", Glyphs.List, Function() New ManageRequestsForm(Nothing))
        AddNavigation("Open Requests", Glyphs.Inbox, Function() New ManageRequestsForm(RequestStatus.Open))
        AddNavigation("In Progress", Glyphs.Clock, Function() New ManageRequestsForm(RequestStatus.InProgress))
        AddNavigation("Resolved Requests", Glyphs.Check, Function() New ManageRequestsForm(RequestStatus.Resolved))
        AddNavigation("Technicians", Glyphs.Repair, Function() New TechniciansForm())
        AddNavigation("Reports", Glyphs.Report, Function() New ReportsForm())
        AddNavigation("User Accounts", Glyphs.People, Function() New UsersForm())
        AddHandler Shown, Sub(sender, e) dashboardButton.PerformClick()
    End Sub

End Class

''' <summary>The officer's dashboard page: counts, charts and recent activity.</summary>
<DesignerCategory("Code")>
Public Class OfficerHomePage
    Inherits PageForm

    Public Sub New()
        MyBase.New("Dashboard", $"Welcome, {SessionModule.RequireUser().FullName}. This is the current state of all requests.", BuildContent())
    End Sub

    Private Shared Function BuildContent() As Control
        Dim reports As New ReportService()
        Dim summary = reports.GetOverallSummary()

        Dim cards = UIHelper.CreateEqualRow(
            CreateCard("Total requests", UIHelper.TextDark, summary.TotalCount),
            CreateCard("Open", UIHelper.Blue, summary.OpenCount),
            CreateCard("In progress", UIHelper.Amber, summary.InProgressCount),
            CreateCard("Resolved", UIHelper.Green, summary.ResolvedCount),
            CreateCard("Urgent", UIHelper.Red, summary.UrgentCount),
            CreateCard("Active technicians", UIHelper.TextDark, New TechnicianService().CountActiveTechnicians()))

        Dim statusChart As New BarChart("Requests by status")
        statusChart.SetItems(New ChartItem("Open", summary.OpenCount, UIHelper.Blue),
                             New ChartItem("In progress", summary.InProgressCount, UIHelper.Amber),
                             New ChartItem("Resolved", summary.ResolvedCount, UIHelper.Green))
        Dim priorityChart As New BarChart("Requests by priority")
        priorityChart.SetItems(New ChartItem("Low", summary.LowCount, UIHelper.Slate),
                               New ChartItem("Medium", summary.MediumCount, UIHelper.Slate),
                               New ChartItem("Urgent", summary.UrgentCount, UIHelper.Red))

        Dim average = summary.AverageResolutionTime
        Dim averageTable = UIHelper.CreateTable({-100.0F}, {48.0F, 26.0F, -100.0F})
        averageTable.Controls.Add(UIHelper.CreateFillLabel(
            If(average.HasValue, $"{average.Value.TotalHours:0.0} hours", "No data"), UIHelper.NumberFont, UIHelper.Green), 0, 0)
        averageTable.Controls.Add(UIHelper.CreateFillLabel(
            If(average.HasValue, $"{average.Value.TotalDays:0.0} days", "No request is resolved yet"), UIHelper.BodyFont), 0, 1)
        averageTable.Controls.Add(UIHelper.CreateFillLabel(
            $"Based on {summary.ResolvedCount:N0} resolved requests", UIHelper.SmallFont, UIHelper.TextMuted, ContentAlignment.TopLeft), 0, 2)

        Dim grid = UIHelper.CreateGrid("Recent maintenance activities")
        UIHelper.AddColumn(grid, "OccurredAt", "Date", 80, 140, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(grid, "RequestId", "Request", 45, 76)
        UIHelper.AddColumn(grid, "Location", "Location", 120, 120)
        UIHelper.AddColumn(grid, "Description", "Activity", 150, 160)
        UIHelper.AddColumn(grid, "UserName", "By", 80, 110)
        grid.DataSource = reports.GetRecentActivity(12)

        Dim layout = UIHelper.CreateTable({-100.0F}, {104.0F, 194.0F, -100.0F})
        layout.Controls.Add(cards, 0, 0)
        layout.Controls.Add(UIHelper.CreateEqualRow(
            UIHelper.CreateSection("Requests by status", statusChart),
            UIHelper.CreateSection("Requests by priority", priorityChart),
            UIHelper.CreateSection("Average resolution time", averageTable)), 0, 1)
        layout.Controls.Add(UIHelper.CreateSection("Recent maintenance activities", grid), 0, 2)
        Return layout
    End Function

    Private Shared Function CreateCard(title As String, color As Color, value As Integer) As StatCard
        Dim card As New StatCard(title, color)
        card.SetValue(value)
        Return card
    End Function

End Class
