''' <summary>All actions on maintenance requests, with permission checks and validation.</summary>
Public Class RequestService

    Private ReadOnly _requests As New RequestRepository()
    Private ReadOnly _authentication As New AuthenticationService()

    ' ---- Requesters ----

    ''' <summary>Submits a request for the signed-in requester and returns the new request ID.</summary>
    Public Function SubmitRequest(location As String, category As String, description As String,
                                  priority As RequestPriority?) As Integer
        Dim user = _authentication.RequireActiveUser(UserRole.Requester)

        ValidationHelper.RequireText(location, "Location", MaintenanceRequest.MaximumLocationLength)
        If Not MaintenanceRequest.Categories.Contains(If(category, "")) Then
            Throw New BusinessRuleException("Select an issue category.")
        End If
        ValidationHelper.RequireText(description, "Issue description", MaintenanceRequest.MaximumDescriptionLength)
        If description.Trim().Length < MaintenanceRequest.MinimumDescriptionLength Then
            Throw New BusinessRuleException(
                $"Describe the issue in at least {MaintenanceRequest.MinimumDescriptionLength} characters.")
        End If
        If Not priority.HasValue Then Throw New BusinessRuleException("Select a priority level.")

        Return _requests.Create(New MaintenanceRequest(location, category, description, priority.Value, user.UserId))
    End Function

    ''' <summary>Searches the signed-in requester's own requests. The filter cannot widen this.</summary>
    Public Function SearchMyRequests(filter As RequestFilter) As List(Of MaintenanceRequest)
        filter.ReportedBy = SessionModule.RequireRole(UserRole.Requester).UserId
        Return _requests.Search(filter)
    End Function

    ' ---- Officers ----

    Public Function SearchAllRequests(filter As RequestFilter) As List(Of MaintenanceRequest)
        SessionModule.RequireRole(UserRole.Officer)
        ValidationHelper.EnsureDateRange(filter.FromDate, filter.ToDate)
        Return _requests.Search(filter)
    End Function

    Public Sub AssignTechnician(requestId As Integer, technicianId As Integer, notes As String)
        Dim user = _authentication.RequireActiveUser(UserRole.Officer)
        ValidationHelper.EnsureMaximumLength(notes, "Notes", 1000)
        _requests.AssignTechnician(requestId, technicianId, user.UserId, notes)
    End Sub

    Public Sub ChangePriority(requestId As Integer, priority As RequestPriority)
        Dim user = _authentication.RequireActiveUser(UserRole.Officer)
        _requests.ChangePriority(requestId, priority, user.UserId)
    End Sub

    Public Sub ChangeStatus(requestId As Integer, status As RequestStatus, comments As String)
        Dim user = _authentication.RequireActiveUser(UserRole.Officer)
        ValidationHelper.EnsureMaximumLength(comments, "Comments", 1000)
        _requests.ChangeStatus(requestId, status, user.UserId, comments)
    End Sub

    ' ---- Both roles; requesters see only their own requests ----

    Public Function GetRequest(requestId As Integer) As MaintenanceRequest
        Dim user = SessionModule.RequireUser()
        Dim request = _requests.GetById(requestId)
        If request Is Nothing Then Throw New BusinessRuleException("The request does not exist.")
        If user.Role <> UserRole.Officer AndAlso request.ReportedBy <> user.UserId Then
            Throw New AccessDeniedException("You can only view your own requests.")
        End If
        Return request
    End Function

    Public Function GetHistory(requestId As Integer) As List(Of RequestHistory)
        GetRequest(requestId)
        Return _requests.GetHistory(requestId)
    End Function

    Public Function GetAssignments(requestId As Integer) As List(Of TechnicianAssignment)
        GetRequest(requestId)
        Return _requests.GetAssignments(requestId)
    End Function

End Class
