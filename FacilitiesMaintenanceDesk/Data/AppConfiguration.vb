Imports System.IO
Imports System.Text.Json
Imports MySql.Data.MySqlClient

''' <summary>
''' Reads the database settings from appsettings.local.json or, if that does not exist, appsettings.json.
''' The environment variable FACILITIES_DB_PASSWORD, when set, replaces the password in the file.
''' </summary>
Public Module AppConfiguration

    Private Const PasswordVariable As String = "FACILITIES_DB_PASSWORD"

    Public Function LoadConnectionString() As String
        Return LoadConnectionString(AppContext.BaseDirectory)
    End Function

    Public Function LoadConnectionString(folder As String) As String
        Dim filePath = Path.Combine(folder, "appsettings.local.json")
        If Not File.Exists(filePath) Then filePath = Path.Combine(folder, "appsettings.json")
        Dim fileName = Path.GetFileName(filePath)

        Try
            Using document = JsonDocument.Parse(File.ReadAllText(filePath))
                Dim database = document.RootElement.GetProperty("Database")
                Dim password = Environment.GetEnvironmentVariable(PasswordVariable)
                If String.IsNullOrEmpty(password) Then password = database.GetProperty("Password").GetString()

                Dim builder As New MySqlConnectionStringBuilder With {
                    .Server = database.GetProperty("Server").GetString(),
                    .Port = database.GetProperty("Port").GetUInt32(),
                    .Database = database.GetProperty("Name").GetString(),
                    .UserID = database.GetProperty("User").GetString(),
                    .Password = password,
                    .ConnectionTimeout = 8,
                    .CharacterSet = "utf8mb4"
                }
                Return builder.ConnectionString
            End Using
        Catch ex As FileNotFoundException
            Throw New DataAccessException($"The settings file {fileName} is missing from the application folder.", ex)
        Catch ex As Exception When TypeOf ex Is JsonException OrElse TypeOf ex Is KeyNotFoundException OrElse
                                   TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is FormatException OrElse
                                   TypeOf ex Is ArgumentException OrElse TypeOf ex Is IOException OrElse
                                   TypeOf ex Is UnauthorizedAccessException
            AppLogger.LogError($"Could not read {fileName}.", ex)
            Throw New DataAccessException(
                $"The settings file {fileName} could not be read. Check the Database section.", ex)
        End Try
    End Function

End Module
