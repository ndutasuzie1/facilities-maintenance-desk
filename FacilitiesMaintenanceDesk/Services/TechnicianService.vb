''' <summary>Technician management. Officers only.</summary>
Public Class TechnicianService

    Private ReadOnly _technicians As New TechnicianRepository()
    Private ReadOnly _authentication As New AuthenticationService()

    Public Function SearchTechnicians(searchText As String) As List(Of Technician)
        SessionModule.RequireRole(UserRole.Officer)
        Return _technicians.Search(searchText, activeOnly:=False)
    End Function

    Public Function GetActiveTechnicians() As List(Of Technician)
        SessionModule.RequireRole(UserRole.Officer)
        Return _technicians.Search("", activeOnly:=True)
    End Function

    Public Function CountActiveTechnicians() As Integer
        SessionModule.RequireRole(UserRole.Officer)
        Return _technicians.CountActive()
    End Function

    Public Function AddTechnician(technician As Technician) As Integer
        _authentication.RequireActiveUser(UserRole.Officer)
        Validate(technician)
        Return _technicians.Create(technician)
    End Function

    Public Sub UpdateTechnician(technician As Technician)
        _authentication.RequireActiveUser(UserRole.Officer)
        Validate(technician)
        _technicians.Update(technician)
    End Sub

    Public Sub SetTechnicianActive(technicianId As Integer, isActive As Boolean)
        _authentication.RequireActiveUser(UserRole.Officer)
        _technicians.SetActive(technicianId, isActive)
    End Sub

    Private Shared Sub Validate(technician As Technician)
        ValidationHelper.RequireText(technician.FullName, "Full name", 100)
        ValidationHelper.EnsurePhone(technician.Phone)
        ValidationHelper.EnsureEmail(technician.Email)
        If Not Technician.Specializations.Contains(technician.Specialization) Then
            Throw New BusinessRuleException("Select a specialization.")
        End If
    End Sub

End Class
