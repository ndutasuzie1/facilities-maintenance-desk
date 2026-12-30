''' <summary>
''' A maintenance request, including the rules that decide which changes are allowed.
''' </summary>
Public Class MaintenanceRequest

    Public Const MinimumDescriptionLength As Integer = 10
    Public Const MaximumDescriptionLength As Integer = 2000
    Public Const MaximumLocationLength As Integer = 150

    Public Shared ReadOnly Property Categories As IReadOnlyList(Of String) =
        {"Electrical", "Plumbing", "Structural", "Furniture", "Cleaning", "HVAC", "Other"}

    Private ReadOnly _requestId As Integer
    Private ReadOnly _location As String
    Private ReadOnly _category As String
    Private ReadOnly _issueDescription As String
    Private ReadOnly _reportedBy As Integer
    Private ReadOnly _reporterName As String = ""
    Private ReadOnly _reportedDate As Date
    Private ReadOnly _technicianId As Integer?
    Private ReadOnly _technicianName As String = ""
    Private ReadOnly _priority As RequestPriority
    Private ReadOnly _status As RequestStatus
    Private ReadOnly _resolvedDate As Date?

    ''' <summary>Creates a new request. It always starts as Open; MySQL supplies the reported date.</summary>
    Public Sub New(location As String, category As String, issueDescription As String,
                   priority As RequestPriority, reportedBy As Integer)
        _location = If(location, "").Trim()
        _category = If(category, "").Trim()
        _issueDescription = If(issueDescription, "").Trim()
        _priority = priority
        _reportedBy = reportedBy
        _status = RequestStatus.Open
    End Sub

    ''' <summary>Recreates a request that was read from the database.</summary>
    Public Sub New(requestId As Integer, location As String, category As String, issueDescription As String,
                   reportedBy As Integer, reporterName As String, reportedDate As Date,
                   technicianId As Integer?, technicianName As String,
                   priority As RequestPriority, status As RequestStatus, resolvedDate As Date?)
        Me.New(location, category, issueDescription, priority, reportedBy)
        _requestId = requestId
        _reporterName = reporterName
        _reportedDate = reportedDate
        _technicianId = technicianId
        _technicianName = technicianName
        _status = status
        _resolvedDate = resolvedDate
    End Sub

    Public ReadOnly Property RequestId As Integer
        Get
            Return _requestId
        End Get
    End Property

    Public ReadOnly Property Location As String
        Get
            Return _location
        End Get
    End Property

    Public ReadOnly Property Category As String
        Get
            Return _category
        End Get
    End Property

    Public ReadOnly Property IssueDescription As String
        Get
            Return _issueDescription
        End Get
    End Property

    Public ReadOnly Property ReportedBy As Integer
        Get
            Return _reportedBy
        End Get
    End Property

    Public ReadOnly Property ReporterName As String
        Get
            Return _reporterName
        End Get
    End Property

    Public ReadOnly Property ReportedDate As Date
        Get
            Return _reportedDate
        End Get
    End Property

    Public ReadOnly Property TechnicianId As Integer?
        Get
            Return _technicianId
        End Get
    End Property

    Public ReadOnly Property Priority As RequestPriority
        Get
            Return _priority
        End Get
    End Property

    Public ReadOnly Property Status As RequestStatus
        Get
            Return _status
        End Get
    End Property

    Public ReadOnly Property ResolvedDate As Date?
        Get
            Return _resolvedDate
        End Get
    End Property

    ' ---- Text for the screen ----

    Public ReadOnly Property TechnicianText As String
        Get
            Return If(_technicianId.HasValue, _technicianName, "Unassigned")
        End Get
    End Property

    Public ReadOnly Property PriorityText As String
        Get
            Return ToDisplay(_priority)
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Return ToDisplay(_status)
        End Get
    End Property

    ' ---- Business rules ----

    ''' <summary>The only status that may follow the current one, or Nothing when resolved.</summary>
    Public ReadOnly Property NextStatus As RequestStatus?
        Get
            Select Case _status
                Case RequestStatus.Open : Return RequestStatus.InProgress
                Case RequestStatus.InProgress : Return RequestStatus.Resolved
                Case Else : Return Nothing
            End Select
        End Get
    End Property

    ''' <summary>Checks the workflow OPEN, IN PROGRESS, RESOLVED.</summary>
    Public Sub EnsureCanChangeStatusTo(newStatus As RequestStatus)
        If _status = RequestStatus.Resolved Then
            Throw New BusinessRuleException("This request is already resolved and cannot be reopened.")
        End If
        If Not NextStatus.HasValue OrElse NextStatus.Value <> newStatus Then
            Throw New BusinessRuleException(
                $"A request cannot change from {ToDisplay(_status)} to {ToDisplay(newStatus)}.")
        End If
        If Not _technicianId.HasValue Then
            Throw New BusinessRuleException("Assign a technician before starting work on this request.")
        End If
    End Sub

    ''' <summary>Resolved requests are final: no new technician and no new priority.</summary>
    Public Sub EnsureCanBeModified()
        If _status = RequestStatus.Resolved Then
            Throw New BusinessRuleException("This request is resolved and can no longer be changed.")
        End If
    End Sub

End Class
