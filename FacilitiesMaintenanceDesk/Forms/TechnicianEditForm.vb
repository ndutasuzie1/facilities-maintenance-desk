Imports System.ComponentModel

''' <summary>Adds a technician, or edits an existing one.</summary>
<DesignerCategory("Code")>
Public Class TechnicianEditForm
    Inherits DialogBase

    ''' <param name="technician">The technician to edit, or Nothing to add a new one.</param>
    Public Sub New(technician As Technician)
        MyBase.New(If(technician Is Nothing, "Add technician", "Edit technician"))
        Dim nameBox = UIHelper.CreateTextBox("Full name", 100)
        Dim phoneBox = UIHelper.CreateTextBox("Phone number", 20)
        Dim emailBox = UIHelper.CreateTextBox("Email address", 100)
        Dim specializationBox = UIHelper.CreateComboBox("Specialization", Technician.Specializations.Cast(Of Object)().ToArray())
        If technician IsNot Nothing Then
            nameBox.Text = technician.FullName
            phoneBox.Text = technician.Phone
            emailBox.Text = technician.Email
            specializationBox.SelectedItem = technician.Specialization
        End If

        AddField("Full name", nameBox)
        AddField("Phone number (optional)", phoneBox)
        AddField("Email address (optional)", emailBox)
        AddField("Specialization", specializationBox)
        AddButtons("Save technician",
                   Sub()
                       Dim service As New TechnicianService()
                       Dim specialization = Convert.ToString(specializationBox.SelectedItem)
                       If technician Is Nothing Then
                           service.AddTechnician(New Technician(nameBox.Text, phoneBox.Text, emailBox.Text, specialization))
                       Else
                           service.UpdateTechnician(New Technician(technician.TechnicianId, nameBox.Text, phoneBox.Text,
                                                                   emailBox.Text, specialization, technician.IsActive))
                       End If
                   End Sub)
    End Sub

End Class
