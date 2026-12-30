Imports System.Runtime.CompilerServices
Imports MySql.Data.MySqlClient

''' <summary>Small helpers for reading and writing values that may be NULL.</summary>
Friend Module DataExtensions

    <Extension>
    Public Function GetText(reader As MySqlDataReader, column As String) As String
        Dim index = reader.GetOrdinal(column)
        Return If(reader.IsDBNull(index), "", reader.GetString(index))
    End Function

    <Extension>
    Public Function GetNullableInt(reader As MySqlDataReader, column As String) As Integer?
        Dim index = reader.GetOrdinal(column)
        If reader.IsDBNull(index) Then Return Nothing
        Return reader.GetInt32(index)
    End Function

    <Extension>
    Public Function GetNullableDate(reader As MySqlDataReader, column As String) As Date?
        Dim index = reader.GetOrdinal(column)
        If reader.IsDBNull(index) Then Return Nothing
        Return reader.GetDateTime(index)
    End Function

    ''' <summary>Stores empty text as NULL.</summary>
    Public Function NullIfEmpty(value As String) As Object
        If String.IsNullOrWhiteSpace(value) Then Return DBNull.Value
        Return value.Trim()
    End Function

    ''' <summary>Runs a query and turns every row into an object.</summary>
    <Extension>
    Public Function ReadAll(Of T)(command As MySqlCommand, map As Func(Of MySqlDataReader, T)) As List(Of T)
        Dim items As New List(Of T)
        Using reader = command.ExecuteReader()
            While reader.Read()
                items.Add(map(reader))
            End While
        End Using
        Return items
    End Function

End Module
