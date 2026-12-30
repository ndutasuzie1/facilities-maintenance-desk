Imports MySql.Data.MySqlClient

''' <summary>Reads and writes the technicians table.</summary>
Public Class TechnicianRepository

    Private Shared Function MapTechnician(reader As MySqlDataReader) As Technician
        Return New Technician(reader.GetInt32("technician_id"), reader.GetText("full_name"), reader.GetText("phone"),
                              reader.GetText("email"), reader.GetText("specialization"), reader.GetBoolean("is_active"))
    End Function

    Public Function Search(searchText As String, activeOnly As Boolean) As List(Of Technician)
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "SELECT technician_id, full_name, phone, email, specialization, is_active
                     FROM technicians
                     WHERE (@activeOnly = FALSE OR is_active = TRUE)
                       AND (INSTR(full_name, @text) > 0 OR INSTR(COALESCE(specialization, ''), @text) > 0
                            OR INSTR(COALESCE(phone, ''), @text) > 0 OR INSTR(COALESCE(email, ''), @text) > 0)
                     ORDER BY full_name"
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@activeOnly", activeOnly)
                    command.Parameters.AddWithValue("@text", If(searchText, "").Trim())
                    Return command.ReadAll(AddressOf MapTechnician)
                End Using
            End Function)
    End Function

    Public Function CountActive() As Integer
        Return DatabaseConnection.Execute(
            Function(connection)
                Using command As New MySqlCommand("SELECT COUNT(*) FROM technicians WHERE is_active = TRUE", connection)
                    Return Convert.ToInt32(command.ExecuteScalar())
                End Using
            End Function)
    End Function

    Public Function Create(technician As Technician) As Integer
        Return DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "INSERT INTO technicians (full_name, phone, email, specialization)
                     VALUES (@fullName, @phone, @email, @specialization)"
                Using command As New MySqlCommand(sql, connection)
                    AddDetails(command, technician)
                    command.ExecuteNonQuery()
                    Return CInt(command.LastInsertedId)
                End Using
            End Function)
    End Function

    Public Sub Update(technician As Technician)
        DatabaseConnection.Execute(
            Function(connection)
                Const sql As String =
                    "UPDATE technicians
                     SET full_name = @fullName, phone = @phone, email = @email, specialization = @specialization
                     WHERE technician_id = @id"
                Using command As New MySqlCommand(sql, connection)
                    AddDetails(command, technician)
                    command.Parameters.AddWithValue("@id", technician.TechnicianId)
                    Return command.ExecuteNonQuery()
                End Using
            End Function)
    End Sub

    Public Sub SetActive(technicianId As Integer, isActive As Boolean)
        DatabaseConnection.Execute(
            Function(connection)
                Const sql As String = "UPDATE technicians SET is_active = @active WHERE technician_id = @id"
                Using command As New MySqlCommand(sql, connection)
                    command.Parameters.AddWithValue("@active", isActive)
                    command.Parameters.AddWithValue("@id", technicianId)
                    Return command.ExecuteNonQuery()
                End Using
            End Function)
    End Sub

    Private Shared Sub AddDetails(command As MySqlCommand, technician As Technician)
        command.Parameters.AddWithValue("@fullName", technician.FullName)
        command.Parameters.AddWithValue("@phone", NullIfEmpty(technician.Phone))
        command.Parameters.AddWithValue("@email", NullIfEmpty(technician.Email))
        command.Parameters.AddWithValue("@specialization", NullIfEmpty(technician.Specialization))
    End Sub

End Class
