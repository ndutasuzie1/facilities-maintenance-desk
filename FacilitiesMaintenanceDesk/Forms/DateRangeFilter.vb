Imports System.ComponentModel

''' <summary>Two optional dates. A date counts only when its check box is ticked.</summary>
<DesignerCategory("Code")>
Public Class DateRangeFilter
    Inherits FlowLayoutPanel

    Private ReadOnly _fromPicker As DateTimePicker = CreatePicker("Reported from")
    Private ReadOnly _toPicker As DateTimePicker = CreatePicker("Reported to")

    Public Event RangeChanged As EventHandler

    Public Sub New()
        AutoSize = True
        WrapContents = False
        Dim fromLabel = UIHelper.CreateLabel("From", UIHelper.BodyFont, UIHelper.TextMuted)
        Dim toLabel = UIHelper.CreateLabel("To", UIHelper.BodyFont, UIHelper.TextMuted)
        fromLabel.Margin = New Padding(0, 9, 4, 0)
        toLabel.Margin = New Padding(8, 9, 4, 0)
        Controls.AddRange({fromLabel, _fromPicker, toLabel, _toPicker})
        AddHandler _fromPicker.ValueChanged, Sub(sender, e) RaiseEvent RangeChanged(Me, EventArgs.Empty)
        AddHandler _toPicker.ValueChanged, Sub(sender, e) RaiseEvent RangeChanged(Me, EventArgs.Empty)
    End Sub

    Private Shared Function CreatePicker(accessibleName As String) As DateTimePicker
        Return New DateTimePicker With {
            .AccessibleName = accessibleName, .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd MMM yyyy",
            .ShowCheckBox = True, .Checked = False, .Width = 138, .Font = UIHelper.BodyFont, .Margin = New Padding(0, 6, 0, 0)}
    End Function

    Public ReadOnly Property FromDate As Date?
        Get
            If Not _fromPicker.Checked Then Return Nothing
            Return _fromPicker.Value.Date
        End Get
    End Property

    Public ReadOnly Property ToDate As Date?
        Get
            If Not _toPicker.Checked Then Return Nothing
            Return _toPicker.Value.Date
        End Get
    End Property

End Class
