Imports System.Text

''' <summary>Hashes and checks passwords with BCrypt.</summary>
Public Module PasswordHelper

    Private Const WorkFactor As Integer = 12

    ' Used when a user name does not exist, so that the reply takes equally long.
    Private ReadOnly DummyHash As New Lazy(Of String)(Function() BCrypt.Net.BCrypt.HashPassword("unused", WorkFactor))

    Public Function HashPassword(password As String) As String
        Return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor)
    End Function

    Public Function VerifyPassword(password As String, storedHash As String) As Boolean
        Try
            Return BCrypt.Net.BCrypt.Verify(password, storedHash)
        Catch ex As BCrypt.Net.SaltParseException
            AppLogger.LogError("A stored password hash is not valid.", ex)
            Return False
        End Try
    End Function

    Public Sub SimulateVerification(password As String)
        BCrypt.Net.BCrypt.Verify(password, DummyHash.Value)
    End Sub

    ''' <summary>Applies the password rules.</summary>
    Public Sub EnsureStrongPassword(password As String)
        If If(password, "").Length < 8 Then
            Throw New BusinessRuleException("The password must have at least 8 characters.")
        End If
        If Not password.Any(AddressOf Char.IsLetter) OrElse Not password.Any(AddressOf Char.IsDigit) Then
            Throw New BusinessRuleException("The password must contain at least one letter and one number.")
        End If
        ' BCrypt ignores everything after 72 bytes.
        If Encoding.UTF8.GetByteCount(password) > 72 Then
            Throw New BusinessRuleException("The password is too long. Use at most 72 characters.")
        End If
    End Sub

End Module
