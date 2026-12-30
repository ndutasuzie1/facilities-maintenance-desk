Imports System.Drawing.Drawing2D
Imports System.Reflection

''' <summary>Colors, fonts and factory methods that keep every form looking the same.</summary>
Public Module UIHelper

    ' ---- Colors ----
    Public ReadOnly Navy As Color = Color.FromArgb(15, 30, 54)
    Public ReadOnly NavyLight As Color = Color.FromArgb(32, 52, 86)
    Public ReadOnly Blue As Color = Color.FromArgb(37, 99, 235)
    Public ReadOnly Green As Color = Color.FromArgb(21, 128, 61)
    Public ReadOnly Amber As Color = Color.FromArgb(180, 83, 9)
    Public ReadOnly Red As Color = Color.FromArgb(200, 30, 30)
    Public ReadOnly Slate As Color = Color.FromArgb(71, 85, 105)
    Public ReadOnly PageBackground As Color = Color.FromArgb(244, 246, 250)
    Public ReadOnly Border As Color = Color.FromArgb(218, 224, 233)
    Public ReadOnly TextDark As Color = Color.FromArgb(15, 23, 42)
    Public ReadOnly TextMuted As Color = Color.FromArgb(90, 103, 124)

    ' ---- Fonts ----
    Public ReadOnly BodyFont As New Font("Segoe UI", 9.75F)
    Public ReadOnly BoldFont As New Font("Segoe UI Semibold", 9.75F)
    Public ReadOnly SmallFont As New Font("Segoe UI", 9.0F)
    Public ReadOnly SectionFont As New Font("Segoe UI Semibold", 11.5F)
    Public ReadOnly TitleFont As New Font("Segoe UI Semibold", 17.0F)
    Public ReadOnly NumberFont As New Font("Segoe UI Semibold", 20.0F)
    Public ReadOnly IconFont As New Font("Segoe MDL2 Assets", 11.0F)

    ' ---- Application logo ----
    Private ReadOnly LogoImage As New Lazy(Of Image)(
        Function() Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("ApplicationLogo.png")))
    Private ReadOnly LogoIcon As New Lazy(Of Icon)(
        Function() New Icon(Assembly.GetExecutingAssembly().GetManifestResourceStream("ApplicationLogo.ico")))

    Public ReadOnly Property Logo As Image
        Get
            Return LogoImage.Value
        End Get
    End Property

    Public ReadOnly Property AppIcon As Icon
        Get
            Return LogoIcon.Value
        End Get
    End Property

    Public Function CreateLogo(size As Integer) As PictureBox
        Return New PictureBox With {
            .Image = Logo, .SizeMode = PictureBoxSizeMode.Zoom, .Size = New Size(size, size), .BackColor = Color.Transparent}
    End Function

    ' ---- Forms and labels ----

    Public Sub StyleForm(form As Form)
        form.Font = BodyFont
        form.ForeColor = TextDark
        form.BackColor = PageBackground
        form.Icon = AppIcon
        form.AutoScaleMode = AutoScaleMode.None
    End Sub

    ''' <summary>Makes a window smaller when it does not fit on the screen, and centers it.</summary>
    Public Sub FitToScreen(form As Form)
        Dim area = Screen.FromControl(form).WorkingArea
        If form.Width <= area.Width AndAlso form.Height <= area.Height Then Return
        form.MinimumSize = New Size(Math.Min(form.MinimumSize.Width, area.Width), Math.Min(form.MinimumSize.Height, area.Height))
        form.Size = New Size(Math.Min(form.Width, area.Width), Math.Min(form.Height, area.Height))
        form.Location = New Point(area.X + (area.Width - form.Width) \ 2, area.Y + (area.Height - form.Height) \ 2)
    End Sub

    Public Function CreateLabel(text As String, Optional font As Font = Nothing, Optional color As Color = Nothing) As Label
        Return New Label With {
            .Text = text, .Font = If(font, BodyFont), .ForeColor = If(color.IsEmpty, TextDark, color),
            .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0)}
    End Function

    ''' <summary>A label that fills its cell and shortens long text with "...".</summary>
    Public Function CreateFillLabel(text As String, Optional font As Font = Nothing, Optional color As Color = Nothing,
                                    Optional align As ContentAlignment = ContentAlignment.MiddleLeft) As Label
        Dim label = CreateLabel(text, font, color)
        label.AutoSize = False
        label.AutoEllipsis = True
        label.Dock = DockStyle.Fill
        label.TextAlign = align
        Return label
    End Function

    ' ---- Buttons ----

    Public Function CreatePrimaryButton(text As String, Optional glyph As String = "") As RoundedButton
        Return New RoundedButton(text, glyph, Blue, Color.White, Blue)
    End Function

    Public Function CreateSecondaryButton(text As String, Optional glyph As String = "") As RoundedButton
        Return New RoundedButton(text, glyph, Color.White, TextDark, Border)
    End Function

    ' ---- Layout ----

    ''' <summary>
    ''' Creates a table that fills its parent. Positive sizes are pixels, negative sizes are shares of the remaining space.
    ''' </summary>
    Public Function CreateTable(columns As Single(), rows As Single()) As TableLayoutPanel
        Dim table As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .Margin = New Padding(0), .ColumnCount = columns.Length, .RowCount = rows.Length}
        For Each size In columns
            table.ColumnStyles.Add(New ColumnStyle(If(size < 0, SizeType.Percent, SizeType.Absolute), Math.Abs(size)))
        Next
        For Each size In rows
            table.RowStyles.Add(New RowStyle(If(size < 0, SizeType.Percent, SizeType.Absolute), Math.Abs(size)))
        Next
        Return table
    End Function

    ''' <summary>Creates a row of equally wide cells with a gap between them.</summary>
    Public Function CreateEqualRow(ParamArray controls As Control()) As TableLayoutPanel
        Dim table = CreateTable(controls.Select(Function(control) -100.0F).ToArray(), {-100.0F})
        For index = 0 To controls.Length - 1
            controls(index).Dock = DockStyle.Fill
            controls(index).Margin = New Padding(If(index = 0, 0, 7), 0, If(index = controls.Length - 1, 0, 7), 14)
            table.Controls.Add(controls(index), index, 0)
        Next
        Return table
    End Function

    ''' <summary>Creates a left-to-right row of controls.</summary>
    Public Function CreateToolbar(ParamArray controls As Control()) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0), .WrapContents = False}
        For Each control In controls
            control.Margin = New Padding(0, 4, 10, 4)
            panel.Controls.Add(control)
        Next
        Return panel
    End Function

    ''' <summary>Creates a white rounded card with a heading above the content.</summary>
    Public Function CreateSection(title As String, content As Control) As CardPanel
        Dim card As New CardPanel With {.Padding = New Padding(16, 12, 16, 14), .Margin = New Padding(0), .Dock = DockStyle.Fill}
        Dim table = CreateTable({-100.0F}, {30.0F, -100.0F})
        table.Controls.Add(CreateFillLabel(title, SectionFont, align:=ContentAlignment.TopLeft), 0, 0)
        content.Dock = DockStyle.Fill
        content.Margin = New Padding(0)
        table.Controls.Add(content, 0, 1)
        card.Controls.Add(table)
        Return card
    End Function

    ' ---- Input controls ----

    ''' <summary>Puts a borderless input control inside a rounded frame.</summary>
    Public Function FrameInput(input As Control, width As Integer, Optional height As Integer = 38) As CardPanel
        Dim frame As New CardPanel(6) With {.Size = New Size(width, height)}
        Dim innerHeight = If(height > 38, height - 16, input.PreferredSize.Height)
        input.SetBounds(10, (height - innerHeight) \ 2, width - 20, innerHeight)
        input.Anchor = AnchorStyles.Left Or AnchorStyles.Right Or AnchorStyles.Top Or AnchorStyles.Bottom
        frame.Controls.Add(input)
        AddHandler frame.Click, Sub(sender, e) input.Focus()
        AddHandler input.Enter, Sub(sender, e) frame.SetBorderColor(Blue)
        AddHandler input.Leave, Sub(sender, e) frame.SetBorderColor(Border)
        Return frame
    End Function

    Public Function CreateTextBox(accessibleName As String, maximumLength As Integer, Optional placeholder As String = "") As TextBox
        Return New TextBox With {
            .BorderStyle = BorderStyle.None, .Font = BodyFont, .MaxLength = maximumLength,
            .PlaceholderText = placeholder, .AccessibleName = accessibleName}
    End Function

    Public Function CreateMultilineTextBox(accessibleName As String, maximumLength As Integer) As TextBox
        Dim box = CreateTextBox(accessibleName, maximumLength)
        box.Multiline = True
        box.AcceptsReturn = True
        box.ScrollBars = ScrollBars.Vertical
        Return box
    End Function

    Public Function CreatePasswordBox(accessibleName As String) As TextBox
        Dim box = CreateTextBox(accessibleName, 72)
        box.UseSystemPasswordChar = True
        Return box
    End Function

    Public Function CreateComboBox(accessibleName As String, ParamArray items As Object()) As ComboBox
        Dim box As New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat, .Font = BodyFont,
            .BackColor = Color.White, .AccessibleName = accessibleName}
        box.Items.AddRange(items)
        Return box
    End Function

    ''' <summary>Runs an action shortly after typing stops, instead of after every key.</summary>
    Public Sub OnTypingPaused(box As TextBox, action As Action)
        Dim timer As New Timer With {.Interval = 300}
        AddHandler box.TextChanged,
            Sub(sender, e)
                timer.Stop()
                timer.Start()
            End Sub
        AddHandler timer.Tick,
            Sub(sender, e)
                timer.Stop()
                action()
            End Sub
        AddHandler box.Disposed, Sub(sender, e) timer.Dispose()
    End Sub

    ' ---- Tables ----

    Public Function CreateGrid(accessibleName As String) As DataGridView
        Dim grid As New DataGridView With {
            .AccessibleName = accessibleName, .Dock = DockStyle.Fill, .Margin = New Padding(0),
            .AutoGenerateColumns = False, .ReadOnly = True, .AllowUserToAddRows = False, .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False, .AllowUserToOrderColumns = False, .MultiSelect = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .RowHeadersVisible = False,
            .BackgroundColor = Color.White, .BorderStyle = BorderStyle.None, .GridColor = Border,
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            .ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, .EnableHeadersVisualStyles = False,
            .ColumnHeadersHeight = 38, .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, .StandardTab = True}
        grid.RowTemplate.Height = 38
        grid.ColumnHeadersDefaultCellStyle = New DataGridViewCellStyle With {
            .BackColor = PageBackground, .ForeColor = TextMuted, .Font = BoldFont, .SelectionBackColor = PageBackground,
            .SelectionForeColor = TextMuted, .Alignment = DataGridViewContentAlignment.MiddleLeft,
            .Padding = New Padding(6, 0, 0, 0), .WrapMode = DataGridViewTriState.False}
        grid.DefaultCellStyle = New DataGridViewCellStyle With {
            .BackColor = Color.White, .ForeColor = TextDark, .Font = BodyFont,
            .SelectionBackColor = Color.FromArgb(239, 243, 249), .SelectionForeColor = TextDark,
            .Alignment = DataGridViewContentAlignment.MiddleLeft, .Padding = New Padding(6, 0, 4, 0)}
        AddHandler grid.CellPainting, AddressOf PaintBadgeCell
        AddHandler grid.Paint, AddressOf PaintEmptyMessage

        ' Reduces flicker; the property is protected, so it is set by reflection.
        GetType(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic).SetValue(grid, True)
        Return grid
    End Function

    ''' <summary>Adds a column. Weight is its share of the width; minimumWidth keeps it readable.</summary>
    Public Sub AddColumn(grid As DataGridView, propertyName As String, header As String, weight As Single,
                         Optional minimumWidth As Integer = 70, Optional format As String = "", Optional badge As Boolean = False)
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = propertyName, .DataPropertyName = propertyName, .HeaderText = header, .FillWeight = weight,
            .MinimumWidth = minimumWidth, .SortMode = DataGridViewColumnSortMode.NotSortable, .Tag = If(badge, "badge", Nothing)}
        If format <> "" Then column.DefaultCellStyle.Format = format
        grid.Columns.Add(column)
    End Sub

    Public Const DateTimeFormat As String = "dd MMM yyyy HH:mm"

    ''' <summary>Shows new rows and keeps the selected row selected when it is still in the list.</summary>
    Public Sub BindRows(Of T)(grid As DataGridView, rows As List(Of T), getId As Func(Of T, Integer))
        Dim selected = grid.CurrentRow?.DataBoundItem
        Dim selectedId = If(TypeOf selected Is T, getId(DirectCast(selected, T)), -1)
        grid.DataSource = rows
        Dim index = rows.FindIndex(Function(item) getId(item) = selectedId)
        If index > 0 Then grid.CurrentCell = grid.Rows(index).Cells(0)
        grid.Invalidate()
    End Sub

    Public Function SelectedItem(Of T As Class)(grid As DataGridView) As T
        Return TryCast(grid.CurrentRow?.DataBoundItem, T)
    End Function

    ''' <summary>Calls the action when a row is double-clicked or Enter is pressed.</summary>
    Public Sub OnRowActivated(grid As DataGridView, action As Action)
        AddHandler grid.CellDoubleClick, Sub(sender, e) If e.RowIndex >= 0 Then action()
        AddHandler grid.KeyDown,
            Sub(sender, e)
                If e.KeyCode = Keys.Enter AndAlso grid.CurrentRow IsNot Nothing Then
                    e.Handled = True
                    action()
                End If
            End Sub
    End Sub

    ''' <summary>The indicator color for a status or priority shown on the screen.</summary>
    Public Function StatusColor(text As String) As Color
        Select Case text
            Case "Resolved", "Active" : Return Green
            Case "In Progress" : Return Amber
            Case "Urgent" : Return Red
            Case "Open" : Return Blue
            Case Else : Return Slate
        End Select
    End Function

    Private Sub PaintBadgeCell(sender As Object, e As DataGridViewCellPaintingEventArgs)
        Dim grid = DirectCast(sender, DataGridView)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 OrElse Not "badge".Equals(grid.Columns(e.ColumnIndex).Tag) Then Return
        e.Paint(e.ClipBounds, DataGridViewPaintParts.All And Not DataGridViewPaintParts.ContentForeground)
        Dim text = Convert.ToString(e.FormattedValue)
        If text <> "" Then
            DrawBadge(e.Graphics, text, New Point(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 24) \ 2))
        End If
        e.Handled = True
    End Sub

    Public Function MeasureBadge(text As String) As Size
        Return New Size(TextRenderer.MeasureText(text, SmallFont).Width + 14, 24)
    End Function

    Public Sub DrawBadge(graphics As Graphics, text As String, location As Point)
        Dim color = StatusColor(text)
        Dim bounds As New Rectangle(location, MeasureBadge(text))
        Dim previousMode = graphics.SmoothingMode
        graphics.SmoothingMode = SmoothingMode.AntiAlias
        Using path = RoundedRectangle(bounds, 11), brush As New SolidBrush(Tint(color))
            graphics.FillPath(brush, path)
        End Using
        graphics.SmoothingMode = previousMode ' The table draws its lines with the same object.
        TextRenderer.DrawText(graphics, text, SmallFont, bounds, color,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
    End Sub

    Private Function Tint(color As Color) As Color
        Return Color.FromArgb(255 - (255 - color.R) \ 8, 255 - (255 - color.G) \ 8, 255 - (255 - color.B) \ 8)
    End Function

    Private Sub PaintEmptyMessage(sender As Object, e As PaintEventArgs)
        Dim grid = DirectCast(sender, DataGridView)
        If grid.RowCount > 0 Then Return
        Dim area As New Rectangle(0, grid.ColumnHeadersHeight, grid.Width, Math.Min(90, Math.Max(0, grid.Height - grid.ColumnHeadersHeight)))
        TextRenderer.DrawText(e.Graphics, "No records to show", BodyFont, area, TextMuted,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
    End Sub

    Public Function RoundedRectangle(bounds As Rectangle, radius As Integer) As GraphicsPath
        Dim diameter = radius * 2
        Dim path As New GraphicsPath()
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90)
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90)
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    ' ---- Messages and errors ----

    ''' <summary>
    ''' Runs an action and shows a clear message when it fails. Returns True when it succeeded.
    ''' </summary>
    Public Function RunSafely(owner As Control, action As Action) As Boolean
        Dim previousCursor = Cursor.Current
        Cursor.Current = Cursors.WaitCursor
        Try
            action()
            Return True
        Catch ex As DataAccessException
            ShowMessage(owner, ex.Message, "Database problem", MessageBoxIcon.Error)
        Catch ex As AccessDeniedException
            ShowMessage(owner, ex.Message, "Access denied", MessageBoxIcon.Warning)
        Catch ex As AppException
            ShowMessage(owner, ex.Message, "Please check", MessageBoxIcon.Warning)
        Finally
            Cursor.Current = previousCursor
        End Try
        Return False
    End Function

    Public Sub ShowSuccess(owner As Control, message As String)
        ShowMessage(owner, message, "Done", MessageBoxIcon.Information)
    End Sub

    Public Function Confirm(owner As Control, question As String) As Boolean
        Return MessageBox.Show(owner?.FindForm(), question, "Please confirm", MessageBoxButtons.YesNo,
                               MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    Private Sub ShowMessage(owner As Control, message As String, title As String, icon As MessageBoxIcon)
        MessageBox.Show(owner?.FindForm(), message, title, MessageBoxButtons.OK, icon)
    End Sub

End Module

''' <summary>Characters of the Segoe MDL2 Assets icon font, which is part of Windows 10 and 11.</summary>
Public Module Glyphs
    Public ReadOnly Home As String = ChrW(&HE80F)
    Public ReadOnly Add As String = ChrW(&HE710)
    Public ReadOnly List As String = ChrW(&HE8FD)
    Public ReadOnly Person As String = ChrW(&HE77B)
    Public ReadOnly People As String = ChrW(&HE716)
    Public ReadOnly SignOut As String = ChrW(&HF3B1)
    Public ReadOnly Inbox As String = ChrW(&HE8B7)
    Public ReadOnly Clock As String = ChrW(&HE823)
    Public ReadOnly Check As String = ChrW(&HE73E)
    Public ReadOnly Repair As String = ChrW(&HE90F)
    Public ReadOnly Report As String = ChrW(&HE9D2)
    Public ReadOnly Refresh As String = ChrW(&HE72C)
    Public ReadOnly Edit As String = ChrW(&HE70F)
    Public ReadOnly View As String = ChrW(&HE890)
    Public ReadOnly Save As String = ChrW(&HE74E)
    Public ReadOnly Flag As String = ChrW(&HE7C1)
    Public ReadOnly Play As String = ChrW(&HE768)
    Public ReadOnly Key As String = ChrW(&HE8D7)
    Public ReadOnly Power As String = ChrW(&HE7E8)
End Module
