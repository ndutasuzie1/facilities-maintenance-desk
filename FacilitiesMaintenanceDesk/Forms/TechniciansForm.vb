Imports System.ComponentModel

''' <summary>Page where officers manage technicians. Technicians are deactivated, never deleted.</summary>
<DesignerCategory("Code")>
Public Class TechniciansForm
    Inherits PageForm

    Private ReadOnly _technicians As New TechnicianService()
    Private ReadOnly _grid As DataGridView = UIHelper.CreateGrid("Technicians")
    Private ReadOnly _searchBox As TextBox = UIHelper.CreateTextBox("Search", 100, "Search technicians")
    Private ReadOnly _editButton As RoundedButton = UIHelper.CreateSecondaryButton("Edit", Glyphs.Edit)
    Private ReadOnly _activeButton As RoundedButton = UIHelper.CreateSecondaryButton("Activate or deactivate", Glyphs.Power)

    Public Sub New()
        Me.New(UIHelper.CreateTable({-100.0F}, {50.0F, -100.0F}))
    End Sub

    Private Sub New(layout As TableLayoutPanel)
        MyBase.New("Technicians", "Only active technicians can receive new assignments.", layout)
        Dim addButton = UIHelper.CreatePrimaryButton("Add technician", Glyphs.Add)
        layout.Controls.Add(UIHelper.CreateToolbar(UIHelper.FrameInput(_searchBox, 280), addButton, _editButton, _activeButton), 0, 0)

        UIHelper.AddColumn(_grid, "TechnicianId", "ID", 36, 56)
        UIHelper.AddColumn(_grid, "FullName", "Full name", 110, 130)
        UIHelper.AddColumn(_grid, "Phone", "Phone number", 90, 120)
        UIHelper.AddColumn(_grid, "Email", "Email address", 130, 150)
        UIHelper.AddColumn(_grid, "Specialization", "Specialization", 90, 120)
        UIHelper.AddColumn(_grid, "StatusText", "Employment status", 80, 130, badge:=True)
        Dim card As New CardPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(10), .Margin = New Padding(0, 6, 0, 0)}
        card.Controls.Add(_grid)
        layout.Controls.Add(card, 0, 1)

        UIHelper.OnTypingPaused(_searchBox, AddressOf LoadTechnicians)
        AddHandler addButton.Click, Sub(sender, e) OpenEditor(Nothing)
        AddHandler _editButton.Click, Sub(sender, e) OpenEditor(SelectedTechnician())
        AddHandler _activeButton.Click, Sub(sender, e) ToggleActive()
        UIHelper.OnRowActivated(_grid, Sub() OpenEditor(SelectedTechnician()))
        AddHandler Load, Sub(sender, e) LoadTechnicians()
        ' Start on the table, so that the hint in the search box stays visible.
        AddHandler Load, Sub(sender, e) BeginInvoke(Sub() _grid.Focus())
    End Sub

    Private Function SelectedTechnician() As Technician
        Return UIHelper.SelectedItem(Of Technician)(_grid)
    End Function

    Private Sub LoadTechnicians()
        UIHelper.RunSafely(Me, Sub() UIHelper.BindRows(_grid, _technicians.SearchTechnicians(_searchBox.Text),
                                                       Function(item) item.TechnicianId))
        _editButton.Enabled = _grid.RowCount > 0
        _activeButton.Enabled = _grid.RowCount > 0
    End Sub

    Private Sub OpenEditor(technician As Technician)
        Using editor As New TechnicianEditForm(technician)
            If editor.ShowDialog(FindForm()) = DialogResult.OK Then
                LoadTechnicians()
                UIHelper.ShowSuccess(Me, "The technician was saved.")
            End If
        End Using
    End Sub

    Private Sub ToggleActive()
        Dim technician = SelectedTechnician()
        If technician Is Nothing Then Return
        Dim question = If(technician.IsActive,
            $"Deactivate {technician.FullName}? Current requests and history stay unchanged, but no new requests can be assigned.",
            $"Activate {technician.FullName}?")
        If Not UIHelper.Confirm(Me, question) Then Return
        UIHelper.RunSafely(Me, Sub() _technicians.SetTechnicianActive(technician.TechnicianId, Not technician.IsActive))
        LoadTechnicians()
    End Sub

End Class
