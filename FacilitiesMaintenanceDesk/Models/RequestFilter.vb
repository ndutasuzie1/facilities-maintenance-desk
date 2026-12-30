''' <summary>Search criteria for a list of requests. Empty criteria are ignored.</summary>
Public Class RequestFilter
    Public Property SearchText As String = ""
    Public Property Status As RequestStatus?
    Public Property Priority As RequestPriority?
    Public Property FromDate As Date?
    Public Property ToDate As Date?
    Public Property ReportedBy As Integer?
    Public Property MaximumRows As Integer?
End Class
