''' <summary>Holds the signed-in user. Nothing outside this module can replace that user directly.</summary>
Public Module SessionModule

    Private _currentUser As User

    Public ReadOnly Property CurrentUser As User
        Get
            Return _currentUser
        End Get
    End Property

    Public Sub StartSession(user As User)
        ArgumentNullException.ThrowIfNull(user)
        _currentUser = user
    End Sub

    Public Sub EndSession()
        _currentUser = Nothing
    End Sub

    ''' <summary>Returns the signed-in user, or stops the operation when nobody is signed in.</summary>
    Public Function RequireUser() As User
        If _currentUser Is Nothing Then Throw New AccessDeniedException("Please sign in first.")
        Return _currentUser
    End Function

    ''' <summary>Returns the signed-in user, or stops the operation when the role does not match.</summary>
    Public Function RequireRole(role As UserRole) As User
        Dim user = RequireUser()
        If user.Role <> role Then Throw New AccessDeniedException()
        Return user
    End Function

End Module
