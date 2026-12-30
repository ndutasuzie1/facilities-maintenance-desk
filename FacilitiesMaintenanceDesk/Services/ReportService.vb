Imports System.Globalization
Imports System.IO
Imports System.Text

''' <summary>Statistics for the dashboards, the reports, and CSV export.</summary>
Public Class ReportService

    Private ReadOnly _reports As New ReportRepository()

    Public Function GetMySummary() As RequestSummary
        Return _reports.GetSummary(Nothing, Nothing, SessionModule.RequireRole(UserRole.Requester).UserId)
    End Function

    Public Function GetOverallSummary() As RequestSummary
        SessionModule.RequireRole(UserRole.Officer)
        Return _reports.GetSummary(Nothing, Nothing, Nothing)
    End Function

    Public Function GetRecentActivity(maximumRows As Integer) As List(Of ActivityRecord)
        SessionModule.RequireRole(UserRole.Officer)
        Return _reports.GetRecentActivity(maximumRows)
    End Function

    ''' <summary>Builds the full report for requests reported in the date range (both days included).</summary>
    Public Function GetReport(fromDate As Date?, toDate As Date?) As MaintenanceReport
        SessionModule.RequireRole(UserRole.Officer)
        ValidationHelper.EnsureDateRange(fromDate, toDate)
        Return New MaintenanceReport(fromDate, toDate,
                                     _reports.GetSummary(fromDate, toDate, Nothing),
                                     _reports.GetTechnicianPerformance(fromDate, toDate),
                                     _reports.GetResolutions(fromDate, toDate))
    End Function

    ''' <summary>Text such as "5.3 h (0.2 days)".</summary>
    Public Shared Function FormatDuration(duration As TimeSpan?) As String
        If Not duration.HasValue Then Return "No data"
        Return $"{duration.Value.TotalHours:0.0} h ({duration.Value.TotalDays:0.0} days)"
    End Function

    ' ---- CSV ----

    Public Sub ExportToCsv(report As MaintenanceReport, filePath As String)
        SessionModule.RequireRole(UserRole.Officer)
        Try
            ' The byte order mark lets Excel recognise UTF-8.
            File.WriteAllText(filePath, BuildCsv(report), New UTF8Encoding(encoderShouldEmitUTF8Identifier:=True))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            AppLogger.LogError("CSV export failed.", ex)
            Throw New BusinessRuleException(
                "The file could not be saved. Close it if it is open in another program, or choose another folder.")
        End Try
    End Sub

    Public Shared Function BuildCsv(report As MaintenanceReport) As String
        Dim csv As New StringBuilder()
        Dim summary = report.Summary
        Dim average = summary.AverageResolutionTime

        AppendRow(csv, "Facilities Maintenance Report")
        AppendRow(csv, "Reported from", If(report.FromDate.HasValue, FormatDay(report.FromDate.Value), "All dates"))
        AppendRow(csv, "Reported to", If(report.ToDate.HasValue, FormatDay(report.ToDate.Value), "All dates"))
        csv.AppendLine()

        AppendRow(csv, "MAINTENANCE SUMMARY")
        AppendRow(csv, "Total requests", summary.TotalCount)
        AppendRow(csv, "Open", summary.OpenCount)
        AppendRow(csv, "In progress", summary.InProgressCount)
        AppendRow(csv, "Resolved", summary.ResolvedCount)
        csv.AppendLine()

        AppendRow(csv, "PRIORITY REPORT")
        AppendRow(csv, "Low", summary.LowCount)
        AppendRow(csv, "Medium", summary.MediumCount)
        AppendRow(csv, "Urgent", summary.UrgentCount)
        csv.AppendLine()

        AppendRow(csv, "TECHNICIAN PERFORMANCE")
        AppendRow(csv, "Technician", "Specialization", "Status", "Assigned", "Resolved", "Active assignments")
        For Each item In report.Technicians
            AppendRow(csv, item.TechnicianName, item.Specialization, item.StatusText,
                      item.AssignedCount, item.ResolvedCount, item.ActiveCount)
        Next
        csv.AppendLine()

        AppendRow(csv, "RESOLUTION TIME (resolved requests only)")
        AppendRow(csv, "Average (hours)", If(average.HasValue, FormatNumber(average.Value.TotalHours), "No data"))
        AppendRow(csv, "Average (days)", If(average.HasValue, FormatNumber(average.Value.TotalDays), "No data"))
        AppendRow(csv, "Request ID", "Location", "Technician", "Reported", "Resolved", "Hours", "Days")
        For Each item In report.Resolutions
            AppendRow(csv, item.RequestId, item.Location, item.TechnicianName, FormatTime(item.ReportedDate),
                      FormatTime(item.ResolvedDate), FormatNumber(item.ResolutionHours), FormatNumber(item.ResolutionDays))
        Next
        Return csv.ToString()
    End Function

    Private Shared Function FormatDay(value As Date) As String
        Return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    Private Shared Function FormatTime(value As Date) As String
        Return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
    End Function

    Private Shared Function FormatNumber(value As Double) As String
        Return value.ToString("0.00", CultureInfo.InvariantCulture)
    End Function

    Private Shared Sub AppendRow(csv As StringBuilder, ParamArray values As Object())
        csv.AppendLine(String.Join(",", values.Select(Function(value) EscapeCsv(Convert.ToString(value, CultureInfo.InvariantCulture)))))
    End Sub

    Private Shared Function EscapeCsv(value As String) As String
        ' Text such as "=1+1" would run as a formula in Excel. A leading apostrophe prevents that.
        If value.Length > 0 AndAlso "=+-@".Contains(value(0)) Then value = "'" & value
        If value.IndexOfAny({","c, """"c, ControlChars.Cr, ControlChars.Lf}) >= 0 Then
            value = """" & value.Replace("""", """""") & """"
        End If
        Return value
    End Function

End Class
