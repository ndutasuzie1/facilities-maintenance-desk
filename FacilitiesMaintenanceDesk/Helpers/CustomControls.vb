Imports System.ComponentModel
Imports System.Drawing.Drawing2D

''' <summary>A white panel with rounded corners and a thin border.</summary>
<DesignerCategory("Code")>
Public Class CardPanel
    Inherits Panel

    Private ReadOnly _radius As Integer
    Private _borderColor As Color = UIHelper.Border

    Public Sub New()
        Me.New(10)
    End Sub

    Public Sub New(radius As Integer)
        _radius = radius
        BackColor = Color.White
        SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
    End Sub

    Public Sub SetBorderColor(color As Color)
        _borderColor = color
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, UIHelper.PageBackground, Parent.BackColor))
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Using path = UIHelper.RoundedRectangle(New Rectangle(0, 0, Width - 1, Height - 1), _radius),
              brush As New SolidBrush(BackColor), pen As New Pen(_borderColor)
            e.Graphics.FillPath(brush, path)
            e.Graphics.DrawPath(pen, path)
        End Using
    End Sub

End Class

''' <summary>A flat button with rounded corners and an optional icon.</summary>
<DesignerCategory("Code")>
Public Class RoundedButton
    Inherits Button

    Private ReadOnly _glyph As String
    Private ReadOnly _fill As Color
    Private ReadOnly _textColor As Color
    Private ReadOnly _borderColor As Color
    Private _isHovered As Boolean

    Public Sub New(text As String, glyph As String, fill As Color, textColor As Color, borderColor As Color)
        _glyph = glyph
        _fill = fill
        _textColor = textColor
        _borderColor = borderColor
        Me.Text = text
        Font = UIHelper.BoldFont
        Cursor = Cursors.Hand
        Size = New Size(TextRenderer.MeasureText(text, Font).Width + If(glyph = "", 32, 54), 38)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _isHovered = True
        MyBase.OnMouseEnter(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _isHovered = False
        MyBase.OnMouseLeave(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim fill = _fill
        Dim textColor = _textColor
        Dim border = _borderColor
        If Not Enabled Then
            fill = Color.FromArgb(233, 237, 243)
            textColor = Color.FromArgb(138, 149, 167)
            border = fill
        ElseIf _isHovered Then
            fill = If(_fill = Color.White, Color.FromArgb(238, 242, 248), ControlPaint.Dark(_fill, 0.02F))
        End If

        e.Graphics.Clear(Parent.BackColor)
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Using path = UIHelper.RoundedRectangle(New Rectangle(0, 0, Width - 1, Height - 1), 7),
              brush As New SolidBrush(fill), pen As New Pen(border)
            e.Graphics.FillPath(brush, path)
            e.Graphics.DrawPath(pen, path)
        End Using

        Dim textArea = ClientRectangle
        If _glyph <> "" Then
            Dim contentWidth = TextRenderer.MeasureText(Text, Font).Width + 22
            Dim left = Math.Max(8, (Width - contentWidth) \ 2)
            TextRenderer.DrawText(e.Graphics, _glyph, UIHelper.IconFont, New Rectangle(left, 1, 22, Height), textColor,
                                  TextFormatFlags.VerticalCenter Or TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
            textArea = New Rectangle(left + 22, 0, Width - left - 22, Height)
            TextRenderer.DrawText(e.Graphics, Text, Font, textArea, textColor,
                                  TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.NoPrefix)
        Else
            TextRenderer.DrawText(e.Graphics, Text, Font, textArea, textColor,
                                  TextFormatFlags.VerticalCenter Or TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
        End If

        If Focused AndAlso ShowFocusCues Then
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), textColor, fill)
        End If
    End Sub

End Class

''' <summary>A navigation item in the dark sidebar.</summary>
<DesignerCategory("Code")>
Public Class SidebarButton
    Inherits Button

    Private ReadOnly _glyph As String
    Private _isSelected As Boolean
    Private _isHovered As Boolean

    Public Sub New(text As String, glyph As String)
        _glyph = glyph
        Me.Text = text
        Font = UIHelper.BodyFont
        Cursor = Cursors.Hand
        Size = New Size(206, 42)
        Margin = New Padding(12, 2, 12, 2)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
    End Sub

    Public Sub SetSelected(selected As Boolean)
        _isSelected = selected
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _isHovered = True
        MyBase.OnMouseEnter(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _isHovered = False
        MyBase.OnMouseLeave(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(UIHelper.Navy)
        If _isSelected OrElse _isHovered Then
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
            Using path = UIHelper.RoundedRectangle(New Rectangle(0, 0, Width - 1, Height - 1), 7),
                  brush As New SolidBrush(If(_isSelected, UIHelper.Blue, UIHelper.NavyLight))
                e.Graphics.FillPath(brush, path)
            End Using
        End If
        Dim color = If(_isSelected OrElse _isHovered, System.Drawing.Color.White, System.Drawing.Color.FromArgb(203, 213, 225))
        TextRenderer.DrawText(e.Graphics, _glyph, UIHelper.IconFont, New Rectangle(10, 1, 28, Height), color,
                              TextFormatFlags.VerticalCenter Or TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
        TextRenderer.DrawText(e.Graphics, Text, Font, New Rectangle(44, 0, Width - 46, Height), color,
                              TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.NoPrefix)
        If Focused AndAlso ShowFocusCues Then
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), color, UIHelper.Navy)
        End If
    End Sub

End Class

''' <summary>A card that shows one statistic.</summary>
<DesignerCategory("Code")>
Public Class StatCard
    Inherits CardPanel

    Private ReadOnly _valueLabel As Label

    Public Sub New(title As String, color As Color)
        Padding = New Padding(16, 10, 8, 8)
        _valueLabel = UIHelper.CreateFillLabel("0", UIHelper.NumberFont, color)
        Dim table = UIHelper.CreateTable({-100.0F}, {24.0F, -100.0F})
        table.Controls.Add(UIHelper.CreateFillLabel(title, UIHelper.BodyFont, UIHelper.TextMuted), 0, 0)
        table.Controls.Add(_valueLabel, 0, 1)
        Controls.Add(table)
    End Sub

    Public Sub SetValue(value As Integer)
        _valueLabel.Text = value.ToString("N0")
    End Sub

    Public Sub SetText(value As String)
        _valueLabel.Font = UIHelper.SectionFont
        _valueLabel.Text = value
    End Sub

End Class

''' <summary>A label with a colored background for a status or priority.</summary>
<DesignerCategory("Code")>
Public Class StatusBadge
    Inherits Control

    Public Sub New(text As String)
        Me.Text = text
        Size = UIHelper.MeasureBadge(text)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        TabStop = False
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(Parent.BackColor)
        UIHelper.DrawBadge(e.Graphics, Text, New Point(0, 0))
    End Sub

End Class

Public Class ChartItem

    Public Sub New(label As String, value As Integer, color As Color)
        Me.Label = label
        Me.Value = value
        Me.Color = color
    End Sub

    Public ReadOnly Property Label As String
    Public ReadOnly Property Value As Integer
    Public ReadOnly Property Color As Color

End Class

''' <summary>
''' A horizontal bar chart. .NET no longer contains the old Chart control, so the application draws its own.
''' </summary>
<DesignerCategory("Code")>
Public Class BarChart
    Inherits Control

    Private _items As IReadOnlyList(Of ChartItem) = Array.Empty(Of ChartItem)()

    Public Sub New(accessibleName As String)
        Me.AccessibleName = accessibleName
        BackColor = Color.White
        TabStop = False
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw, True)
    End Sub

    Public Sub SetItems(ParamArray items As ChartItem())
        _items = items
        AccessibleDescription = String.Join(", ", items.Select(Function(item) $"{item.Label}: {item.Value}"))
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(BackColor)
        If _items.Count = 0 Then Return
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias

        Const labelWidth As Integer = 88
        Const valueWidth As Integer = 48
        Const barHeight As Integer = 18
        Dim largest = Math.Max(1, _items.Max(Function(item) item.Value))
        Dim barSpace = Math.Max(10, Width - labelWidth - valueWidth)
        Dim rowHeight = Math.Min(48, Height \ _items.Count)

        For index = 0 To _items.Count - 1
            Dim item = _items(index)
            Dim top = index * rowHeight
            TextRenderer.DrawText(e.Graphics, item.Label, UIHelper.BodyFont, New Rectangle(0, top, labelWidth, rowHeight),
                                  UIHelper.TextDark, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)

            Dim barTop = top + (rowHeight - barHeight) \ 2
            Dim barWidth = CInt(barSpace * CLng(item.Value) \ largest)
            Using track As New SolidBrush(UIHelper.PageBackground)
                e.Graphics.FillRectangle(track, labelWidth, barTop, barSpace, barHeight)
            End Using
            If barWidth > 0 Then
                Using bar As New SolidBrush(item.Color)
                    e.Graphics.FillRectangle(bar, labelWidth, barTop, barWidth, barHeight)
                End Using
            End If
            TextRenderer.DrawText(e.Graphics, item.Value.ToString("N0"), UIHelper.BoldFont,
                                  New Rectangle(labelWidth + barSpace + 6, top, valueWidth - 6, rowHeight),
                                  UIHelper.TextDark, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
        Next
    End Sub

End Class
