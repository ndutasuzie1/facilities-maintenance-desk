''' <summary>Request counts and resolution time for a set of requests.</summary>
Public Class RequestSummary

    Public Sub New(openCount As Integer, inProgressCount As Integer, resolvedCount As Integer,
                   lowCount As Integer, mediumCount As Integer, urgentCount As Integer,
                   totalResolutionTime As TimeSpan)
        Me.OpenCount = openCount
        Me.InProgressCount = inProgressCount
        Me.ResolvedCount = resolvedCount
        Me.LowCount = lowCount
        Me.MediumCount = mediumCount
        Me.UrgentCount = urgentCount
        Me.TotalResolutionTime = totalResolutionTime
    End Sub

    Public ReadOnly Property OpenCount As Integer
    Public ReadOnly Property InProgressCount As Integer
    Public ReadOnly Property ResolvedCount As Integer
    Public ReadOnly Property LowCount As Integer
    Public ReadOnly Property MediumCount As Integer
    Public ReadOnly Property UrgentCount As Integer
    Public ReadOnly Property TotalResolutionTime As TimeSpan

    Public ReadOnly Property TotalCount As Integer
        Get
            Return OpenCount + InProgressCount + ResolvedCount
        End Get
    End Property

    ''' <summary>Total resolution time / number of resolved requests. Nothing when none are resolved.</summary>
    Public ReadOnly Property AverageResolutionTime As TimeSpan?
        Get
            If ResolvedCount = 0 Then Return Nothing
            Return TimeSpan.FromSeconds(TotalResolutionTime.TotalSeconds / ResolvedCount)
        End Get
    End Property

End Class

''' <summary>One row of the technician performance report.</summary>
Public Class TechnicianPerformance

    Public Sub New(technicianName As String, specialization As String, isActive As Boolean,
                   assignedCount As Integer, resolvedCount As Integer, activeCount As Integer)
        Me.TechnicianName = technicianName
        Me.Specialization = specialization
        Me.IsActive = isActive
        Me.AssignedCount = assignedCount
        Me.ResolvedCount = resolvedCount
        Me.ActiveCount = activeCount
    End Sub

    Public ReadOnly Property TechnicianName As String
    Public ReadOnly Property Specialization As String
    Public ReadOnly Property IsActive As Boolean
    Public ReadOnly Property AssignedCount As Integer
    Public ReadOnly Property ResolvedCount As Integer
    Public ReadOnly Property ActiveCount As Integer

    Public ReadOnly Property StatusText As String
        Get
            Return If(IsActive, "Active", "Inactive")
        End Get
    End Property

End Class

''' <summary>One row of the resolution time report.</summary>
Public Class ResolutionRecord

    Public Sub New(requestId As Integer, location As String, technicianName As String,
                   reportedDate As Date, resolvedDate As Date)
        Me.RequestId = requestId
        Me.Location = location
        Me.TechnicianName = technicianName
        Me.ReportedDate = reportedDate
        Me.ResolvedDate = resolvedDate
    End Sub

    Public ReadOnly Property RequestId As Integer
    Public ReadOnly Property Location As String
    Public ReadOnly Property TechnicianName As String
    Public ReadOnly Property ReportedDate As Date
    Public ReadOnly Property ResolvedDate As Date

    Public ReadOnly Property ResolutionHours As Double
        Get
            Return (ResolvedDate - ReportedDate).TotalHours
        End Get
    End Property

    Public ReadOnly Property ResolutionDays As Double
        Get
            Return (ResolvedDate - ReportedDate).TotalDays
        End Get
    End Property

End Class

''' <summary>One line in the dashboard's recent activity list.</summary>
Public Class ActivityRecord

    Public Sub New(requestId As Integer, location As String, description As String, userName As String, occurredAt As Date)
        Me.RequestId = requestId
        Me.Location = location
        Me.Description = description
        Me.UserName = userName
        Me.OccurredAt = occurredAt
    End Sub

    Public ReadOnly Property RequestId As Integer
    Public ReadOnly Property Location As String
    Public ReadOnly Property Description As String
    Public ReadOnly Property UserName As String
    Public ReadOnly Property OccurredAt As Date

End Class

''' <summary>Everything shown on the Reports page, for one date range.</summary>
Public Class MaintenanceReport

    Public Sub New(fromDate As Date?, toDate As Date?, summary As RequestSummary,
                   technicians As IReadOnlyList(Of TechnicianPerformance),
                   resolutions As IReadOnlyList(Of ResolutionRecord))
        Me.FromDate = fromDate
        Me.ToDate = toDate
        Me.Summary = summary
        Me.Technicians = technicians
        Me.Resolutions = resolutions
    End Sub

    Public ReadOnly Property FromDate As Date?
    Public ReadOnly Property ToDate As Date?
    Public ReadOnly Property Summary As RequestSummary
    Public ReadOnly Property Technicians As IReadOnlyList(Of TechnicianPerformance)
    Public ReadOnly Property Resolutions As IReadOnlyList(Of ResolutionRecord)

End Class
