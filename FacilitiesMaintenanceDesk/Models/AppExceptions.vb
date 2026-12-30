''' <summary>Base class for errors whose message is safe to show to the user.</summary>
Public MustInherit Class AppException
    Inherits Exception

    Protected Sub New(message As String, Optional inner As Exception = Nothing)
        MyBase.New(message, inner)
    End Sub
End Class

''' <summary>Input is invalid, or the action breaks a business rule.</summary>
Public Class BusinessRuleException
    Inherits AppException

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
End Class

''' <summary>The signed-in user may not do this.</summary>
Public Class AccessDeniedException
    Inherits AppException

    Public Sub New(Optional message As String = "You do not have permission to do this.")
        MyBase.New(message)
    End Sub
End Class

''' <summary>The database could not be used. Technical details are in the log, not in the message.</summary>
Public Class DataAccessException
    Inherits AppException

    Public Sub New(message As String, Optional inner As Exception = Nothing)
        MyBase.New(message, inner)
    End Sub
End Class
