Imports System.Text
Imports MySql.Data.MySqlClient

''' <summary>
''' Reads and writes maintenance requests, their status history and their technician assignments.
''' Each change locks the request row, checks the rules against the locked values, and saves the
''' change together with its history entry in one transaction.
''' </summary>
Public Class RequestRepository

    Private Const SelectRequests As String =
        "SELECT r.request_id, r.location, r.category, r.issue_description, r.reported_by,
                u.full_name AS reporter_name, r.reported_date, r.technician_id,
                t.full_name AS technician_name, r.priority, r.status, r.resolved_date
         FROM maintenance_requests r
         JOIN users u ON u.user_id = r.reported_by
         LEFT JOIN technicians t ON t.technician_id = r.technician_id "

    Private Shared Function MapRequest(reader As MySqlDataReader) As MaintenanceRequest
        Return New MaintenanceRequest(
            reader.GetInt32("request_id"), reader.GetText("location"), reader.GetText("category"),
            reader.GetText("issue_description"), reader.GetInt32("reported_by"), reader.GetText("reporter_name"),
            reader.GetDateTime("reported_date"), reader.GetNullableInt("technician_id"),
            reader.GetText("technician_name"), ParsePriority(reader.GetText("priority")),
            ParseStatus(reader.GetText("status")), reader.GetNullableDate("resolved_date"))
    End Function

    ' ---- Reading ----

    Public Function GetById(requestId As Integer) As MaintenanceRequest
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(SelectRequests & "WHERE r.request_id = @id", connection)
                    command.Parameters.AddWithValue("@id", requestId)
                    Return command.ReadAll(AddressOf MapRequest).SingleOrDefault()
                End Using
            End Function)
    End Function

    Public Function Search(filter As RequestFilter) As List(Of MaintenanceRequest)
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand("", connection)
                    Dim sql As New StringBuilder(SelectRequests)
                    sql.Append("WHERE 1 = 1 ")

                    If filter.ReportedBy.HasValue Then
                        sql.Append("AND r.reported_by = @reportedBy ")
                        command.Parameters.AddWithValue("@reportedBy", filter.ReportedBy.Value)
                    End If
                    If filter.Status.HasValue Then
                        sql.Append("AND r.status = @status ")
                        command.Parameters.AddWithValue("@status", ToDbValue(filter.Status.Value))
                    End If
                    If filter.Priority.HasValue Then
                        sql.Append("AND r.priority = @priority ")
                        command.Parameters.AddWithValue("@priority", ToDbValue(filter.Priority.Value))
                    End If
                    If filter.FromDate.HasValue Then
                        sql.Append("AND r.reported_date >= @fromDate ")
                        command.Parameters.AddWithValue("@fromDate", filter.FromDate.Value.Date)
                    End If
                    If filter.ToDate.HasValue Then
                        ' Includes the whole of the last day.
                        sql.Append("AND r.reported_date < @beforeDate ")
                        command.Parameters.AddWithValue("@beforeDate", filter.ToDate.Value.Date.AddDays(1))
                    End If

                    Dim text = If(filter.SearchText, "").Trim()
                    If text <> "" Then
                        ' "12" and "#12" both find request 12.
                        Dim requestId As Integer
                        If Integer.TryParse(text.TrimStart("#"c), requestId) Then
                            sql.Append("AND (r.request_id = @requestId OR INSTR(r.location, @text) > 0) ")
                            command.Parameters.AddWithValue("@requestId", requestId)
                        Else
                            sql.Append("AND INSTR(r.location, @text) > 0 ")
                        End If
                        command.Parameters.AddWithValue("@text", text)
                    End If

                    sql.Append("ORDER BY r.reported_date DESC, r.request_id DESC ")
                    If filter.MaximumRows.HasValue Then
                        sql.Append("LIMIT @maximumRows")
                        command.Parameters.AddWithValue("@maximumRows", filter.MaximumRows.Value)
                    End If

                    command.CommandText = sql.ToString()
                    Return command.ReadAll(AddressOf MapRequest)
                End Using
            End Function)
    End Function

    Public Function GetHistory(requestId As Integer) As List(Of RequestHistory)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT h.history_id, h.request_id, h.old_status, h.new_status,
                            u.full_name AS changed_by_name, h.comments, h.changed_at
                     FROM request_history h
                     JOIN users u ON u.user_id = h.changed_by
                     WHERE h.request_id = @id
                     ORDER BY h.history_id"
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@id", requestId)
                    Return command.ReadAll(
                        Function(reader)
                            Dim oldText = reader.GetText("old_status")
                            Dim oldStatus As RequestStatus? = Nothing
                            If oldText <> "" Then oldStatus = ParseStatus(oldText)
                            Return New RequestHistory(
                                reader.GetInt32("history_id"), reader.GetInt32("request_id"), oldStatus,
                                ParseStatus(reader.GetText("new_status")), reader.GetText("changed_by_name"),
                                reader.GetText("comments"), reader.GetDateTime("changed_at"))
                        End Function)
                End Using
            End Function)
    End Function

    Public Function GetAssignments(requestId As Integer) As List(Of TechnicianAssignment)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT a.assignment_id, a.request_id, a.technician_id, t.full_name AS technician_name,
                            u.full_name AS assigned_by_name, a.assigned_at, a.notes
                     FROM technician_assignments a
                     JOIN technicians t ON t.technician_id = a.technician_id
                     JOIN users u ON u.user_id = a.assigned_by
                     WHERE a.request_id = @id
                     ORDER BY a.assignment_id"
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@id", requestId)
                    Return command.ReadAll(
                        Function(reader) New TechnicianAssignment(
                            reader.GetInt32("assignment_id"), reader.GetInt32("request_id"),
                            reader.GetInt32("technician_id"), reader.GetText("technician_name"),
                            reader.GetText("assigned_by_name"), reader.GetDateTime("assigned_at"),
                            reader.GetText("notes")))
                End Using
            End Function)
    End Function

    ' ---- Writing ----

    ''' <summary>Saves a new request with status Open and returns its ID.</summary>
    Public Function Create(request As MaintenanceRequest) As Integer
        Return DatabaseConnection.ExecuteInTransaction(
            Function(connection, transaction)
                Const sql As String =
                    "INSERT INTO maintenance_requests (location, category, issue_description, reported_by, priority)
                     VALUES (@location, @category, @description, @reportedBy, @priority)"
                Dim requestId As Integer
                Using command As New MySqlCommand(sql, connection, transaction)
                    command.Parameters.AddWithValue("@location", request.Location)
                    command.Parameters.AddWithValue("@category", request.Category)
                    command.Parameters.AddWithValue("@description", request.IssueDescription)
                    command.Parameters.AddWithValue("@reportedBy", request.ReportedBy)
                    command.Parameters.AddWithValue("@priority", ToDbValue(request.Priority))
                    command.ExecuteNonQuery()
                    requestId = CInt(command.LastInsertedId)
                End Using
                InsertHistory(connection, transaction, requestId, Nothing, RequestStatus.Open,
                              request.ReportedBy, "Request submitted.")
                Return requestId
            End Function)
    End Function

    Public Sub ChangeStatus(requestId As Integer, newStatus As RequestStatus, userId As Integer, comments As String)
        DatabaseConnection.ExecuteInTransaction(
            Function(connection, transaction)
                Dim request = LockRequest(connection, transaction, requestId)
                request.EnsureCanChangeStatusTo(newStatus)

                Const sql As String =
                    "UPDATE maintenance_requests
                     SET status = @status, resolved_date = IF(@status = 'RESOLVED', NOW(), NULL)
                     WHERE request_id = @id"
                Using command As New MySqlCommand(sql, connection, transaction)
                    command.Parameters.AddWithValue("@status", ToDbValue(newStatus))
                    command.Parameters.AddWithValue("@id", requestId)
                    command.ExecuteNonQuery()
                End Using
                InsertHistory(connection, transaction, requestId, request.Status, newStatus, userId, comments)
                Return True
            End Function)
    End Sub

    Public Sub ChangePriority(requestId As Integer, newPriority As RequestPriority, userId As Integer)
        DatabaseConnection.ExecuteInTransaction(
            Function(connection, transaction)
                Dim request = LockRequest(connection, transaction, requestId)
                request.EnsureCanBeModified()
                If request.Priority = newPriority Then
                    Throw New BusinessRuleException($"The priority is already {ToDisplay(newPriority)}.")
                End If

                Const sql As String = "UPDATE maintenance_requests SET priority = @priority WHERE request_id = @id"
                Using command As New MySqlCommand(sql, connection, transaction)
                    command.Parameters.AddWithValue("@priority", ToDbValue(newPriority))
                    command.Parameters.AddWithValue("@id", requestId)
                    command.ExecuteNonQuery()
                End Using
                ' The status stays the same; the comment records what changed.
                InsertHistory(connection, transaction, requestId, request.Status, request.Status, userId,
                              $"Priority changed from {ToDisplay(request.Priority)} to {ToDisplay(newPriority)}.")
                Return True
            End Function)
    End Sub

    Public Sub AssignTechnician(requestId As Integer, technicianId As Integer, userId As Integer, notes As String)
        DatabaseConnection.ExecuteInTransaction(
            Function(connection, transaction)
                Dim request = LockRequest(connection, transaction, requestId)
                request.EnsureCanBeModified()
                If request.TechnicianId.HasValue AndAlso request.TechnicianId.Value = technicianId Then
                    Throw New BusinessRuleException("This technician is already assigned to the request.")
                End If
                EnsureTechnicianIsActive(connection, transaction, technicianId)

                Const updateSql As String =
                    "UPDATE maintenance_requests SET technician_id = @technicianId WHERE request_id = @id"
                Using command As New MySqlCommand(updateSql, connection, transaction)
                    command.Parameters.AddWithValue("@technicianId", technicianId)
                    command.Parameters.AddWithValue("@id", requestId)
                    command.ExecuteNonQuery()
                End Using

                Const insertSql As String =
                    "INSERT INTO technician_assignments (request_id, technician_id, assigned_by, notes)
                     VALUES (@id, @technicianId, @userId, @notes)"
                Using command As New MySqlCommand(insertSql, connection, transaction)
                    command.Parameters.AddWithValue("@id", requestId)
                    command.Parameters.AddWithValue("@technicianId", technicianId)
                    command.Parameters.AddWithValue("@userId", userId)
                    command.Parameters.AddWithValue("@notes", NullIfEmpty(notes))
                    command.ExecuteNonQuery()
                End Using
                Return True
            End Function)
    End Sub

    ''' <summary>Reads a request and locks its row until the transaction ends.</summary>
    Private Shared Function LockRequest(connection As MySqlConnection, transaction As MySqlTransaction,
                                        requestId As Integer) As MaintenanceRequest
        Const sql As String = SelectRequests & "WHERE r.request_id = @id FOR UPDATE OF r"
        Using command As New MySqlCommand(sql, connection, transaction)
            command.Parameters.AddWithValue("@id", requestId)
            Dim request = command.ReadAll(AddressOf MapRequest).SingleOrDefault()
            If request Is Nothing Then Throw New BusinessRuleException("The request no longer exists.")
            Return request
        End Using
    End Function

    ''' <summary>Locks the technician row, so nobody can deactivate the technician during the assignment.</summary>
    Private Shared Sub EnsureTechnicianIsActive(connection As MySqlConnection, transaction As MySqlTransaction,
                                                technicianId As Integer)
        Const sql As String = "SELECT is_active FROM technicians WHERE technician_id = @id FOR UPDATE"
        Using command As New MySqlCommand(sql, connection, transaction)
            command.Parameters.AddWithValue("@id", technicianId)
            Dim result = command.ExecuteScalar()
            If result Is Nothing Then Throw New BusinessRuleException("The selected technician does not exist.")
            If Not Convert.ToBoolean(result) Then
                Throw New BusinessRuleException("The selected technician is inactive and cannot receive new assignments.")
            End If
        End Using
    End Sub

    Private Shared Sub InsertHistory(connection As MySqlConnection, transaction As MySqlTransaction, requestId As Integer,
                                     oldStatus As RequestStatus?, newStatus As RequestStatus, userId As Integer,
                                     comments As String)
        Const sql As String =
            "INSERT INTO request_history (request_id, old_status, new_status, changed_by, comments)
             VALUES (@id, @oldStatus, @newStatus, @userId, @comments)"
        Using command As New MySqlCommand(sql, connection, transaction)
            command.Parameters.AddWithValue("@id", requestId)
            command.Parameters.AddWithValue("@oldStatus",
                                            If(oldStatus.HasValue, CObj(ToDbValue(oldStatus.Value)), DBNull.Value))
            command.Parameters.AddWithValue("@newStatus", ToDbValue(newStatus))
            command.Parameters.AddWithValue("@userId", userId)
            command.Parameters.AddWithValue("@comments", NullIfEmpty(comments))
            command.ExecuteNonQuery()
        End Using
    End Sub

End Class
