Imports MySql.Data.MySqlClient

''' <summary>Reads and writes the users table.</summary>
Public Class UserRepository

    Private Const SelectColumns As String =
        "SELECT user_id, full_name, username, email, password_hash, role, is_active, created_at FROM users "

    Private Shared Function MapUser(reader As MySqlDataReader) As User
        Return New User(reader.GetInt32("user_id"), reader.GetText("full_name"), reader.GetText("username"),
                        reader.GetText("email"), ParseRole(reader.GetText("role")),
                        reader.GetBoolean("is_active"), reader.GetDateTime("created_at"))
    End Function

    Public Function GetById(userId As Integer) As User
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(SelectColumns & "WHERE user_id = @id", connection)
                    command.Parameters.AddWithValue("@id", userId)
                    Return command.ReadAll(AddressOf MapUser).SingleOrDefault()
                End Using
            End Function)
    End Function

    Public Function GetAll() As List(Of User)
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(SelectColumns & "ORDER BY full_name", connection)
                    Return command.ReadAll(AddressOf MapUser)
                End Using
            End Function)
    End Function

    ''' <summary>Finds a user together with the stored hash. Both are Nothing when the user name is unknown.</summary>
    Public Function FindForLogin(username As String) As (Account As User, PasswordHash As String)
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(SelectColumns & "WHERE username = @username", connection)
                    command.Parameters.AddWithValue("@username", username)
                    Return command.ReadAll(
                        Function(reader) (Account:=MapUser(reader), PasswordHash:=reader.GetText("password_hash"))
                        ).SingleOrDefault()
                End Using
            End Function)
    End Function

    Public Function GetPasswordHash(userId As Integer) As String
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand("SELECT password_hash FROM users WHERE user_id = @id", connection)
                    command.Parameters.AddWithValue("@id", userId)
                    Return Convert.ToString(command.ExecuteScalar())
                End Using
            End Function)
    End Function

    Public Function OfficerExists() As Boolean
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand("SELECT EXISTS (SELECT 1 FROM users WHERE role = 'OFFICER')", connection)
                    Return Convert.ToBoolean(command.ExecuteScalar())
                End Using
            End Function)
    End Function

    Public Sub Create(fullName As String, username As String, email As String, passwordHash As String, role As UserRole)
        Insert("INSERT INTO users (full_name, username, email, password_hash, role)
                VALUES (@fullName, @username, @email, @hash, @role)",
               fullName, username, email, passwordHash, role)
    End Sub

    ''' <summary>Creates the first officer. Returns False when an officer already exists.</summary>
    Public Function CreateFirstOfficer(fullName As String, username As String, email As String, passwordHash As String) As Boolean
        Return Insert("INSERT INTO users (full_name, username, email, password_hash, role)
                       SELECT @fullName, @username, @email, @hash, @role FROM DUAL
                       WHERE NOT EXISTS (SELECT 1 FROM users AS existing WHERE existing.role = 'OFFICER')",
                      fullName, username, email, passwordHash, UserRole.Officer) = 1
    End Function

    Private Shared Function Insert(sql As String, fullName As String, username As String, email As String,
                                   passwordHash As String, role As UserRole) As Integer
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@fullName", fullName.Trim())
                    command.Parameters.AddWithValue("@username", username.Trim())
                    command.Parameters.AddWithValue("@email", NullIfEmpty(email))
                    command.Parameters.AddWithValue("@hash", passwordHash)
                    command.Parameters.AddWithValue("@role", ToDbValue(role))
                    Try
                        Return command.ExecuteNonQuery()
                    Catch ex As MySqlException When DatabaseConnection.IsDuplicateKey(ex)
                        Throw New BusinessRuleException("This user name or email address is already in use.")
                    End Try
                End Using
            End Function)
    End Function

    Public Sub UpdatePassword(userId As Integer, passwordHash As String)
        Update("UPDATE users SET password_hash = @value WHERE user_id = @id", userId, passwordHash)
    End Sub

    Public Sub SetActive(userId As Integer, isActive As Boolean)
        Update("UPDATE users SET is_active = @value WHERE user_id = @id", userId, isActive)
    End Sub

    Private Shared Sub Update(sql As String, userId As Integer, value As Object)
        DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@value", value)
                    command.Parameters.AddWithValue("@id", userId)
                    Return command.ExecuteNonQuery()
                End Using
            End Function)
    End Sub

End Class
