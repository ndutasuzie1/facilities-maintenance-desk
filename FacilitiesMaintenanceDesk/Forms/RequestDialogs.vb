Imports System.ComponentModel

''' <summary>Assigns an active technician to a request.</summary>
<DesignerCategory("Code")>
Public Class AssignTechnicianForm
    Inherits DialogBase

    Public Sub New(request As MaintenanceRequest, technicians As List(Of Technician))
        MyBase.New("Assign technician")
        AddText($"Request #{request.RequestId}  -  {request.Location}", UIHelper.BoldFont, UIHelper.TextDark, 24)
        Dim descriptionBox = UIHelper.CreateMultilineTextBox("Issue description", 0)
        descriptionBox.Text = request.IssueDescription
        descriptionBox.ReadOnly = True
        descriptionBox.BackColor = Color.White
        descriptionBox.TabStop = False
        AddField("Issue description", descriptionBox, 90)
        AddText($"Current technician: {request.TechnicianText}", UIHelper.BodyFont, UIHelper.TextMuted, 24)

        Dim technicianBox = UIHelper.CreateComboBox("Technician", technicians.Cast(Of Object)().ToArray())
        Dim notesBox = UIHelper.CreateMultilineTextBox("Notes", 1000)
        AddField("Technician (active technicians only)", technicianBox)
        AddField("Notes (optional)", notesBox, 70)
        AddButtons("Assign technician",
                   Sub()
                       Dim technician = TryCast(technicianBox.SelectedItem, Technician)
                       If technician Is Nothing Then Throw New BusinessRuleException("Select a technician.")
                       Call New RequestService().AssignTechnician(request.RequestId, technician.TechnicianId, notesBox.Text)
                   End Sub)
    End Sub

End Class

''' <summary>Changes the priority of a request.</summary>
<DesignerCategory("Code")>
Public Class ChangePriorityForm
    Inherits DialogBase

    Public Sub New(request As MaintenanceRequest)
        MyBase.New("Change priority")
        AddText($"Request #{request.RequestId}  -  {request.Location}", UIHelper.BoldFont, UIHelper.TextDark, 24)
        Dim priorityBox = UIHelper.CreateComboBox("Priority", "Low", "Medium", "Urgent")
        priorityBox.SelectedIndex = CInt(request.Priority)
        AddField("Priority", priorityBox)
        AddButtons("Save priority",
                   Sub() Call New RequestService().ChangePriority(request.RequestId, CType(priorityBox.SelectedIndex, RequestPriority)))
    End Sub

End Class

''' <summary>Moves a request to the next status in the workflow.</summary>
<DesignerCategory("Code")>
Public Class UpdateStatusForm
    Inherits DialogBase

    Public Sub New(request As MaintenanceRequest, newStatus As RequestStatus)
        MyBase.New(If(newStatus = RequestStatus.Resolved, "Resolve request", "Start work"))
        AddText($"Request #{request.RequestId}  -  {request.Location}", UIHelper.BoldFont, UIHelper.TextDark, 24)
        AddText($"The status changes from {request.StatusText} to {ToDisplay(newStatus)}." &
                If(newStatus = RequestStatus.Resolved, " A resolved request cannot be reopened.", ""),
                UIHelper.BodyFont, UIHelper.TextMuted, 40)
        Dim commentsBox = UIHelper.CreateMultilineTextBox("Comments", 1000)
        AddField("Comments (optional)", commentsBox, 90)
        AddButtons(If(newStatus = RequestStatus.Resolved, "Mark as resolved", "Start work"),
                   Sub() Call New RequestService().ChangeStatus(request.RequestId, newStatus, commentsBox.Text))
    End Sub

End Class
