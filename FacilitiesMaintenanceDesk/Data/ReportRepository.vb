Imports MySql.Data.MySqlClient

''' <summary>Read-only queries for the dashboards and reports.</summary>
Public Class ReportRepository

    ' Limits a query to requests reported in the date range. NULL means no limit.
    Private Const DateRange As String =
        "(@fromDate IS NULL OR r.reported_date >= @fromDate) AND (@beforeDate IS NULL OR r.reported_date < @beforeDate) "

    Private Shared Sub AddDateRange(command As MySqlCommand, fromDate As Date?, toDate As Date?)
        command.Parameters.AddWithValue("@fromDate", If(fromDate.HasValue, CObj(fromDate.Value.Date), DBNull.Value))
        command.Parameters.AddWithValue("@beforeDate", If(toDate.HasValue, CObj(toDate.Value.Date.AddDays(1)), DBNull.Value))
    End Sub

    ''' <summary>Counts requests, optionally for one requester only.</summary>
    Public Function GetSummary(fromDate As Date?, toDate As Date?, reportedBy As Integer?) As RequestSummary
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT COALESCE(SUM(r.status = 'OPEN'), 0)        AS open_count,
                            COALESCE(SUM(r.status = 'IN_PROGRESS'), 0) AS in_progress_count,
                            COALESCE(SUM(r.status = 'RESOLVED'), 0)    AS resolved_count,
                            COALESCE(SUM(r.priority = 'LOW'), 0)       AS low_count,
                            COALESCE(SUM(r.priority = 'MEDIUM'), 0)    AS medium_count,
                            COALESCE(SUM(r.priority = 'URGENT'), 0)    AS urgent_count,
                            COALESCE(SUM(IF(r.status = 'RESOLVED',
                                TIMESTAMPDIFF(SECOND, r.reported_date, r.resolved_date), 0)), 0) AS resolution_seconds
                     FROM maintenance_requests r
                     WHERE (@reportedBy IS NULL OR r.reported_by = @reportedBy) AND " & DateRange
                Using command As New MySqlCommand(sql, connection)
                    AddDateRange(command, fromDate, toDate)
                    command.Parameters.AddWithValue("@reportedBy", If(reportedBy.HasValue, CObj(reportedBy.Value), DBNull.Value))
                    Return command.ReadAll(
                        Function(reader) New RequestSummary(
                            reader.GetInt32("open_count"), reader.GetInt32("in_progress_count"),
                            reader.GetInt32("resolved_count"), reader.GetInt32("low_count"),
                            reader.GetInt32("medium_count"), reader.GetInt32("urgent_count"),
                            TimeSpan.FromSeconds(reader.GetInt64("resolution_seconds")))).Single()
                End Using
            End Function)
    End Function

    ''' <summary>Requests are counted for the technician they are currently assigned to.</summary>
    Public Function GetTechnicianPerformance(fromDate As Date?, toDate As Date?) As List(Of TechnicianPerformance)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT t.full_name, t.specialization, t.is_active,
                            COUNT(r.request_id)                      AS assigned_count,
                            COALESCE(SUM(r.status = 'RESOLVED'), 0)  AS resolved_count,
                            COALESCE(SUM(r.status <> 'RESOLVED'), 0) AS active_count
                     FROM technicians t
                     LEFT JOIN maintenance_requests r ON r.technician_id = t.technician_id AND " & DateRange &
                    "GROUP BY t.technician_id, t.full_name, t.specialization, t.is_active
                     ORDER BY assigned_count DESC, t.full_name"
                Using command As New MySqlCommand(sql, connection)
                    AddDateRange(command, fromDate, toDate)
                    Return command.ReadAll(
                        Function(reader) New TechnicianPerformance(
                            reader.GetText("full_name"), reader.GetText("specialization"), reader.GetBoolean("is_active"),
                            reader.GetInt32("assigned_count"), reader.GetInt32("resolved_count"),
                            reader.GetInt32("active_count")))
                End Using
            End Function)
    End Function

    Public Function GetResolutions(fromDate As Date?, toDate As Date?) As List(Of ResolutionRecord)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT r.request_id, r.location, t.full_name AS technician_name, r.reported_date, r.resolved_date
                     FROM maintenance_requests r
                     LEFT JOIN technicians t ON t.technician_id = r.technician_id
                     WHERE r.status = 'RESOLVED' AND " & DateRange &
                    "ORDER BY r.resolved_date DESC, r.request_id DESC"
                Using command As New MySqlCommand(sql, connection)
                    AddDateRange(command, fromDate, toDate)
                    Return command.ReadAll(
                        Function(reader) New ResolutionRecord(
                            reader.GetInt32("request_id"), reader.GetText("location"), reader.GetText("technician_name"),
                            reader.GetDateTime("reported_date"), reader.GetDateTime("resolved_date")))
                End Using
            End Function)
    End Function

    ''' <summary>The latest status changes and technician assignments together, newest first.</summary>
    Public Function GetRecentActivity(maximumRows As Integer) As List(Of ActivityRecord)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT a.request_id, r.location, a.old_status, a.new_status, a.comments, a.technician_name,
                            u.full_name AS user_name, a.occurred_at
                     FROM (
                         (SELECT request_id, old_status, new_status, comments, NULL AS technician_name,
                                 changed_by AS user_id, changed_at AS occurred_at, 1 AS sort_group, history_id AS sort_id
                          FROM request_history ORDER BY changed_at DESC, history_id DESC LIMIT @maximumRows)
                         UNION ALL
                         (SELECT s.request_id, NULL, NULL, NULL, t.full_name, s.assigned_by, s.assigned_at, 0, s.assignment_id
                          FROM technician_assignments s
                          JOIN technicians t ON t.technician_id = s.technician_id
                          ORDER BY s.assigned_at DESC, s.assignment_id DESC LIMIT @maximumRows)
                     ) AS a
                     JOIN maintenance_requests r ON r.request_id = a.request_id
                     JOIN users u ON u.user_id = a.user_id
                     ORDER BY a.occurred_at DESC, a.sort_group DESC, a.sort_id DESC
                     LIMIT @maximumRows"
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@maximumRows", maximumRows)
                    Return command.ReadAll(
                        Function(reader) New ActivityRecord(
                            reader.GetInt32("request_id"), reader.GetText("location"), DescribeActivity(reader),
                            reader.GetText("user_name"), reader.GetDateTime("occurred_at")))
                End Using
            End Function)
    End Function

    Private Shared Function DescribeActivity(reader As MySqlDataReader) As String
        Dim technicianName = reader.GetText("technician_name")
        If technicianName <> "" Then Return $"Assigned to {technicianName}"

        Dim oldStatus = reader.GetText("old_status")
        Dim newStatus = reader.GetText("new_status")
        If oldStatus = "" Then Return "Request submitted"
        If oldStatus = newStatus Then Return reader.GetText("comments")
        Return $"Status changed to {ToDisplay(ParseStatus(newStatus))}"
    End Function

End Class
