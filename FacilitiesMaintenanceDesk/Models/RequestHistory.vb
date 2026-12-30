''' <summary>One entry in the audit trail of a request.</summary>
Public Class RequestHistory

    Private ReadOnly _historyId As Integer
    Private ReadOnly _requestId As Integer
    Private ReadOnly _oldStatus As RequestStatus?
    Private ReadOnly _newStatus As RequestStatus
    Private ReadOnly _changedByName As String
    Private ReadOnly _comments As String
    Private ReadOnly _changedAt As Date

    Public Sub New(historyId As Integer, requestId As Integer, oldStatus As RequestStatus?, newStatus As RequestStatus,
                   changedByName As String, comments As String, changedAt As Date)
        _historyId = historyId
        _requestId = requestId
        _oldStatus = oldStatus
        _newStatus = newStatus
        _changedByName = changedByName
        _comments = comments
        _changedAt = changedAt
    End Sub

    Public ReadOnly Property HistoryId As Integer
        Get
            Return _historyId
        End Get
    End Property

    Public ReadOnly Property RequestId As Integer
        Get
            Return _requestId
        End Get
    End Property

    Public ReadOnly Property OldStatus As RequestStatus?
        Get
            Return _oldStatus
        End Get
    End Property

    Public ReadOnly Property NewStatus As RequestStatus
        Get
            Return _newStatus
        End Get
    End Property

    Public ReadOnly Property ChangedByName As String
        Get
            Return _changedByName
        End Get
    End Property

    Public ReadOnly Property Comments As String
        Get
            Return _comments
        End Get
    End Property

    Public ReadOnly Property ChangedAt As Date
        Get
            Return _changedAt
        End Get
    End Property

    Public ReadOnly Property OldStatusText As String
        Get
            Return If(_oldStatus.HasValue, ToDisplay(_oldStatus.Value), "New")
        End Get
    End Property

    Public ReadOnly Property NewStatusText As String
        Get
            Return ToDisplay(_newStatus)
        End Get
    End Property

End Class
