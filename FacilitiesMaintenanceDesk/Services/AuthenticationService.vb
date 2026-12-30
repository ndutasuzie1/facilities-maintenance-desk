''' <summary>Signing in, and managing user accounts.</summary>
Public Class AuthenticationService

    Private ReadOnly _users As New UserRepository()

    ''' <summary>Checks the credentials and returns the user. Wrong user name and wrong password give the same message.</summary>
    Public Function Authenticate(username As String, password As String) As User
        If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
            Throw New BusinessRuleException("Enter your user name and password.")
        End If

        Dim match = _users.FindForLogin(username.Trim())
        If match.Account Is Nothing Then
            PasswordHelper.SimulateVerification(password)
            Throw New BusinessRuleException("The user name or password is incorrect.")
        End If
        If Not PasswordHelper.VerifyPassword(password, match.PasswordHash) Then
            Throw New BusinessRuleException("The user name or password is incorrect.")
        End If
        If Not match.Account.IsActive Then
            Throw New BusinessRuleException("This account is inactive. Contact a maintenance officer.")
        End If
        Return match.Account
    End Function

    ''' <summary>
    ''' Used before every change. Checks the session role, and also that the account is still active in the database.
    ''' </summary>
    Public Function RequireActiveUser(role As UserRole) As User
        Dim sessionUser = SessionModule.RequireRole(role)
        Dim storedUser = _users.GetById(sessionUser.UserId)
        If storedUser Is Nothing OrElse Not storedUser.IsActive OrElse storedUser.Role <> role Then
            Throw New AccessDeniedException("Your account is no longer active. Contact a maintenance officer.")
        End If
        Return storedUser
    End Function

    ' ---- First start ----

    Public Function IsFirstOfficerNeeded() As Boolean
        Return Not _users.OfficerExists()
    End Function

    Public Sub CreateFirstOfficer(fullName As String, username As String, email As String,
                                  password As String, confirmation As String)
        ValidateAccount(fullName, username, email)
        ValidateNewPassword(password, confirmation)
        If Not _users.CreateFirstOfficer(fullName, username, email, PasswordHelper.HashPassword(password)) Then
            Throw New AccessDeniedException("A maintenance officer account already exists. Please sign in.")
        End If
    End Sub

    ' ---- Account management by officers ----

    Public Function GetUsers() As List(Of User)
        SessionModule.RequireRole(UserRole.Officer)
        Return _users.GetAll()
    End Function

    Public Sub CreateUser(fullName As String, username As String, email As String, role As UserRole,
                          password As String, confirmation As String)
        RequireActiveUser(UserRole.Officer)
        ValidateAccount(fullName, username, email)
        ValidateNewPassword(password, confirmation)
        _users.Create(fullName, username, email, PasswordHelper.HashPassword(password), role)
    End Sub

    Public Sub SetUserActive(userId As Integer, isActive As Boolean)
        Dim officer = RequireActiveUser(UserRole.Officer)
        ' This also guarantees that at least one active officer always remains.
        If officer.UserId = userId Then
            Throw New BusinessRuleException("You cannot deactivate your own account.")
        End If
        _users.SetActive(userId, isActive)
    End Sub

    Public Sub ResetPassword(userId As Integer, password As String, confirmation As String)
        RequireActiveUser(UserRole.Officer)
        ValidateNewPassword(password, confirmation)
        _users.UpdatePassword(userId, PasswordHelper.HashPassword(password))
    End Sub

    ' ---- Own account ----

    Public Sub ChangeOwnPassword(currentPassword As String, newPassword As String, confirmation As String)
        Dim user = RequireActiveUser(SessionModule.RequireUser().Role)
        If Not PasswordHelper.VerifyPassword(If(currentPassword, ""), _users.GetPasswordHash(user.UserId)) Then
            Throw New BusinessRuleException("The current password is incorrect.")
        End If
        ValidateNewPassword(newPassword, confirmation)
        _users.UpdatePassword(user.UserId, PasswordHelper.HashPassword(newPassword))
    End Sub

    Private Shared Sub ValidateAccount(fullName As String, username As String, email As String)
        ValidationHelper.RequireText(fullName, "Full name", 100)
        ValidationHelper.EnsureUsername(If(username, "").Trim())
        ValidationHelper.EnsureEmail(email)
    End Sub

    Private Shared Sub ValidateNewPassword(password As String, confirmation As String)
        PasswordHelper.EnsureStrongPassword(password)
        If password <> confirmation Then Throw New BusinessRuleException("The two passwords are not the same.")
    End Sub

End Class
