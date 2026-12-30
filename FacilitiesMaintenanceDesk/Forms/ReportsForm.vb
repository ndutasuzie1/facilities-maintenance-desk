Imports System.ComponentModel

''' <summary>Page with the summary, priority, technician and resolution time reports.</summary>
<DesignerCategory("Code")>
Public Class ReportsForm
    Inherits PageForm

    Private ReadOnly _reports As New ReportService()
    Private ReadOnly _dateFilter As New DateRangeFilter()
    Private ReadOnly _exportButton As RoundedButton = UIHelper.CreatePrimaryButton("Export to CSV", Glyphs.Save)
    Private ReadOnly _totalCard As New StatCard("Total requests", UIHelper.TextDark)
    Private ReadOnly _openCard As New StatCard("Open", UIHelper.Blue)
    Private ReadOnly _progressCard As New StatCard("In progress", UIHelper.Amber)
    Private ReadOnly _resolvedCard As New StatCard("Resolved", UIHelper.Green)
    Private ReadOnly _lowCard As New StatCard("Low priority", UIHelper.Slate)
    Private ReadOnly _mediumCard As New StatCard("Medium priority", UIHelper.Slate)
    Private ReadOnly _urgentCard As New StatCard("Urgent priority", UIHelper.Red)
    Private ReadOnly _averageCard As New StatCard("Average resolution time", UIHelper.Green)
    Private ReadOnly _technicianGrid As DataGridView = UIHelper.CreateGrid("Technician performance")
    Private ReadOnly _resolutionGrid As DataGridView = UIHelper.CreateGrid("Resolution times")
    Private _currentReport As MaintenanceReport

    Public Sub New()
        Me.New(UIHelper.CreateTable({-100.0F}, {54.0F, 96.0F, 96.0F, -100.0F}))
    End Sub

    Private Sub New(layout As TableLayoutPanel)
        MyBase.New("Reports", "All figures cover requests reported in the selected period. Tick a date to use it.", layout)
        Dim refreshButton = UIHelper.CreateSecondaryButton("Refresh", Glyphs.Refresh)
        layout.Controls.Add(UIHelper.CreateToolbar(_dateFilter, refreshButton, _exportButton), 0, 0)
        layout.Controls.Add(UIHelper.CreateEqualRow(_totalCard, _openCard, _progressCard, _resolvedCard), 0, 1)
        layout.Controls.Add(UIHelper.CreateEqualRow(_lowCard, _mediumCard, _urgentCard, _averageCard), 0, 2)

        UIHelper.AddColumn(_technicianGrid, "TechnicianName", "Technician", 120, 110)
        UIHelper.AddColumn(_technicianGrid, "StatusText", "Status", 60, 78, badge:=True)
        UIHelper.AddColumn(_technicianGrid, "AssignedCount", "Assigned", 60, 78)
        UIHelper.AddColumn(_technicianGrid, "ResolvedCount", "Resolved", 60, 78)
        UIHelper.AddColumn(_technicianGrid, "ActiveCount", "Active", 50, 64)

        UIHelper.AddColumn(_resolutionGrid, "RequestId", "ID", 36, 48)
        UIHelper.AddColumn(_resolutionGrid, "Location", "Location", 110, 100)
        UIHelper.AddColumn(_resolutionGrid, "ResolvedDate", "Resolved", 90, 138, UIHelper.DateTimeFormat)
        UIHelper.AddColumn(_resolutionGrid, "ResolutionHours", "Hours", 46, 60, "N1")
        UIHelper.AddColumn(_resolutionGrid, "ResolutionDays", "Days", 42, 54, "N1")

        layout.Controls.Add(UIHelper.CreateEqualRow(
            UIHelper.CreateSection("Technician performance", _technicianGrid),
            UIHelper.CreateSection("Resolution time per request", _resolutionGrid)), 0, 3)

        AddHandler _dateFilter.RangeChanged, Sub(sender, e) LoadReport()
        AddHandler refreshButton.Click, Sub(sender, e) LoadReport()
        AddHandler _exportButton.Click, Sub(sender, e) ExportReport()
        AddHandler Load, Sub(sender, e) LoadReport()
    End Sub

    Private Sub LoadReport()
        ' After an error there is no valid report for the chosen dates, so export stays disabled.
        _exportButton.Enabled = False
        If Not UIHelper.RunSafely(Me, Sub() _currentReport = _reports.GetReport(_dateFilter.FromDate, _dateFilter.ToDate)) Then Return
        _exportButton.Enabled = True

        Dim summary = _currentReport.Summary
        _totalCard.SetValue(summary.TotalCount)
        _openCard.SetValue(summary.OpenCount)
        _progressCard.SetValue(summary.InProgressCount)
        _resolvedCard.SetValue(summary.ResolvedCount)
        _lowCard.SetValue(summary.LowCount)
        _mediumCard.SetValue(summary.MediumCount)
        _urgentCard.SetValue(summary.UrgentCount)
        _averageCard.SetText(ReportService.FormatDuration(summary.AverageResolutionTime))
        _technicianGrid.DataSource = _currentReport.Technicians
        _resolutionGrid.DataSource = _currentReport.Resolutions
    End Sub

    Private Sub ExportReport()
        Using dialog As New SaveFileDialog With {
            .Title = "Export report", .Filter = "CSV file (*.csv)|*.csv", .DefaultExt = "csv",
            .FileName = $"Maintenance report {Date.Today:yyyy-MM-dd}.csv"}
            If dialog.ShowDialog(FindForm()) <> DialogResult.OK Then Return
            If UIHelper.RunSafely(Me, Sub() _reports.ExportToCsv(_currentReport, dialog.FileName)) Then
                UIHelper.ShowSuccess(Me, "The report was exported.")
            End If
        End Using
    End Sub

End Class
