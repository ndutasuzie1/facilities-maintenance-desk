''' <summary>One technician assignment. Earlier assignments are kept when the technician changes.</summary>
Public Class TechnicianAssignment

    Private ReadOnly _assignmentId As Integer
    Private ReadOnly _requestId As Integer
    Private ReadOnly _technicianId As Integer
    Private ReadOnly _technicianName As String
    Private ReadOnly _assignedByName As String
    Private ReadOnly _assignedAt As Date
    Private ReadOnly _notes As String

    Public Sub New(assignmentId As Integer, requestId As Integer, technicianId As Integer, technicianName As String,
                   assignedByName As String, assignedAt As Date, notes As String)
        _assignmentId = assignmentId
        _requestId = requestId
        _technicianId = technicianId
        _technicianName = technicianName
        _assignedByName = assignedByName
        _assignedAt = assignedAt
        _notes = notes
    End Sub

    Public ReadOnly Property AssignmentId As Integer
        Get
            Return _assignmentId
        End Get
    End Property

    Public ReadOnly Property RequestId As Integer
        Get
            Return _requestId
        End Get
    End Property

    Public ReadOnly Property TechnicianId As Integer
        Get
            Return _technicianId
        End Get
    End Property

    Public ReadOnly Property TechnicianName As String
        Get
            Return _technicianName
        End Get
    End Property

    Public ReadOnly Property AssignedByName As String
        Get
            Return _assignedByName
        End Get
    End Property

    Public ReadOnly Property AssignedAt As Date
        Get
            Return _assignedAt
        End Get
    End Property

    Public ReadOnly Property Notes As String
        Get
            Return _notes
        End Get
    End Property

End Class
