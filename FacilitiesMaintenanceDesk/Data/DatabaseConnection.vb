Imports MySql.Data.MySqlClient

''' <summary>
''' The single place where MySQL connections are opened, closed and checked for errors.
''' Repositories pass their work to Execute or ExecuteInTransaction.
''' </summary>
Public NotInheritable Class DatabaseConnection

    Private Const DuplicateKeyError As Integer = 1062

    Private Shared _connectionString As String

    Private Sub New()
    End Sub

    Public Shared Sub Configure(connectionString As String)
        _connectionString = connectionString
    End Sub

    ''' <summary>Opens a connection. The caller must dispose it with a Using block.</summary>
    Private Shared Function OpenConnection() As MySqlConnection
        If String.IsNullOrEmpty(_connectionString) Then
            Throw New DataAccessException("The database connection has not been configured.")
        End If
        Dim connection As New MySqlConnection(_connectionString)
        Try
            connection.Open()
            Return connection
        Catch
            connection.Dispose()
            Throw
        End Try
    End Function

    ''' <summary>Runs work on an open connection, then always closes it.</summary>
    Public Shared Function Execute(Of T)(work As Func(Of MySqlConnection, T)) As T
        Try
            Using connection = OpenConnection()
                Return work(connection)
            End Using
        Catch ex As AppException
            Throw
        Catch ex As Exception
            AppLogger.LogError("Database operation failed.", ex)
            Throw New DataAccessException(DescribeError(ex), ex)
        End Try
    End Function

    ''' <summary>Runs work in a transaction: either every change is saved, or none is.</summary>
    Public Shared Function ExecuteInTransaction(Of T)(work As Func(Of MySqlConnection, MySqlTransaction, T)) As T
        Return Execute(
            Function(connection)
                ' Disposing a transaction that was not committed rolls it back.
                Using transaction = connection.BeginTransaction()
                    Dim result = work(connection, transaction)
                    transaction.Commit()
                    Return result
                End Using
            End Function)
    End Function

    ''' <summary>Checks that the server answers and that all tables exist.</summary>
    Public Shared Sub EnsureSchemaExists()
        Dim tableCount = Execute(
            Function(connection)
                Const sql As String =
                    "SELECT COUNT(*) FROM information_schema.tables
                     WHERE table_schema = DATABASE()
                       AND table_name IN ('users', 'technicians', 'maintenance_requests',
                                          'request_history', 'technician_assignments')"
                Using command As New MySqlCommand(sql, connection)
                    Return Convert.ToInt32(command.ExecuteScalar())
                End Using
            End Function)
        If tableCount < 5 Then
            Throw New DataAccessException(
                "The database does not contain all required tables, or this account cannot see them. " &
                "Run facilities_maintenance_db.sql in MySQL Workbench and check the account's permissions.")
        End If
    End Sub

    Public Shared Function IsDuplicateKey(ex As MySqlException) As Boolean
        Return ex.Number = DuplicateKeyError
    End Function

    ''' <summary>Turns a technical error into a message a user can act on.</summary>
    Private Shared Function DescribeError(ex As Exception) As String
        Dim current = ex
        While current IsNot Nothing
            Dim mySqlError = TryCast(current, MySqlException)
            If mySqlError IsNot Nothing Then
                Select Case mySqlError.Number
                    Case 1044, 1045
                        Return "MySQL refused the user name or password. Check the database settings file."
                    Case 1049
                        Return "The database does not exist yet. Run facilities_maintenance_db.sql in MySQL Workbench."
                    Case 1042, 2002, 2003
                        Return "The MySQL server cannot be reached. Check that the MySQL service is running " &
                               "and that the server name and port in the settings file are correct."
                    Case 1142, 1143
                        Return "The database account does not have the required permissions."
                    Case 1205, 1213
                        Return "Another user is changing the same record. Please try again."
                End Select
            End If
            current = current.InnerException
        End While
        Return "The database operation could not be completed. Please try again. " &
               "If the problem continues, contact your administrator."
    End Function

End Class
