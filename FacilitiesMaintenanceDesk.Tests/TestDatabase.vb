Imports System.IO
Imports System.Security.Cryptography
Imports System.Text.RegularExpressions
Imports MySql.Data.MySqlClient

''' <summary>
''' Creates a separate test database from facilities_maintenance_db.sql and removes it afterwards.
''' The real database is never touched.
''' </summary>
Public Class TestDatabase
    Implements IDisposable

    Private Const RealName As String = "facilities_maintenance_db"
    Private Const TestName As String = "facilities_maintenance_test_db"
    Private Const TestAccount As String = "fmd_test_app"

    Private ReadOnly _adminConnection As String
    Private ReadOnly _script As String

    Public Sub New(adminConnection As String)
        _adminConnection = adminConnection
        _script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "facilities_maintenance_db.sql")).
            Replace(RealName, TestName).Replace("fmd_app", TestAccount)
        RemoveAll()
        RunScript(_script)
        RunScript(_script) ' Running it twice must be harmless.

        ' Use the limited account from the script, so that its permissions are tested as well.
        Dim password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) & "aA1!"
        RunScript(CommentBlock("CREATE USER").Replace("REPLACE_WITH_A_STRONG_PASSWORD", password))
        Dim builder As New MySqlConnectionStringBuilder(adminConnection) With {
            .Database = TestName, .UserID = TestAccount, .Password = password}
        AppConnection = builder.ConnectionString
    End Sub

    Public ReadOnly Property AppConnection As String

    ''' <summary>The example queries at the end of the SQL script.</summary>
    Public Function ExampleQueries() As String()
        Dim block = Regex.Replace(CommentBlock("-- 1. All requests"), "^--.*$", "", RegexOptions.Multiline)
        Return block.Split(";"c).Select(Function(query) query.Trim()).Where(Function(query) query <> "").ToArray()
    End Function

    Private Function CommentBlock(containing As String) As String
        Return Regex.Matches(_script, "/\*(.*?)\*/", RegexOptions.Singleline).
            Select(Function(match) match.Groups(1).Value).Single(Function(text) text.Contains(containing))
    End Function

    ''' <summary>Runs SQL as administrator, for test preparation and direct checks.</summary>
    Public Function Scalar(sql As String) As Object
        Using connection As New MySqlConnection(_adminConnection)
            connection.Open()
            connection.ChangeDatabase(TestName)
            Using command As New MySqlCommand(sql, connection)
                Return command.ExecuteScalar()
            End Using
        End Using
    End Function

    Private Sub RunScript(sql As String)
        Using connection As New MySqlConnection(_adminConnection)
            connection.Open()
            Call New MySqlScript(connection, sql).Execute()
        End Using
    End Sub

    Private Sub RemoveAll()
        RunScript($"DROP DATABASE IF EXISTS {TestName}; DROP USER IF EXISTS '{TestAccount}'@'localhost';")
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        MySqlConnection.ClearAllPools()
        RemoveAll()
    End Sub

End Class
