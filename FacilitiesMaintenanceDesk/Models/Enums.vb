Public Enum UserRole
    Requester
    Officer
End Enum

Public Enum RequestPriority
    Low
    Medium
    Urgent
End Enum

Public Enum RequestStatus
    Open
    InProgress
    Resolved
End Enum

''' <summary>Converts the enums to and from the values stored in MySQL, and to text for the screen.</summary>
Public Module EnumText

    Public Function ToDbValue(role As UserRole) As String
        Return If(role = UserRole.Officer, "OFFICER", "REQUESTER")
    End Function

    Public Function ToDbValue(priority As RequestPriority) As String
        Select Case priority
            Case RequestPriority.Low : Return "LOW"
            Case RequestPriority.Medium : Return "MEDIUM"
            Case RequestPriority.Urgent : Return "URGENT"
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(priority))
        End Select
    End Function

    Public Function ToDbValue(status As RequestStatus) As String
        Select Case status
            Case RequestStatus.Open : Return "OPEN"
            Case RequestStatus.InProgress : Return "IN_PROGRESS"
            Case RequestStatus.Resolved : Return "RESOLVED"
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(status))
        End Select
    End Function

    Public Function ParseRole(value As String) As UserRole
        Select Case value
            Case "OFFICER" : Return UserRole.Officer
            Case "REQUESTER" : Return UserRole.Requester
            Case Else : Throw New ArgumentException($"Unknown role '{value}'.")
        End Select
    End Function

    Public Function ParsePriority(value As String) As RequestPriority
        Select Case value
            Case "LOW" : Return RequestPriority.Low
            Case "MEDIUM" : Return RequestPriority.Medium
            Case "URGENT" : Return RequestPriority.Urgent
            Case Else : Throw New ArgumentException($"Unknown priority '{value}'.")
        End Select
    End Function

    Public Function ParseStatus(value As String) As RequestStatus
        Select Case value
            Case "OPEN" : Return RequestStatus.Open
            Case "IN_PROGRESS" : Return RequestStatus.InProgress
            Case "RESOLVED" : Return RequestStatus.Resolved
            Case Else : Throw New ArgumentException($"Unknown status '{value}'.")
        End Select
    End Function

    Public Function ToDisplay(role As UserRole) As String
        Return If(role = UserRole.Officer, "Maintenance Officer", "Requester")
    End Function

    Public Function ToDisplay(status As RequestStatus) As String
        Return If(status = RequestStatus.InProgress, "In Progress", status.ToString())
    End Function

    Public Function ToDisplay(priority As RequestPriority) As String
        Return priority.ToString()
    End Function

End Module
