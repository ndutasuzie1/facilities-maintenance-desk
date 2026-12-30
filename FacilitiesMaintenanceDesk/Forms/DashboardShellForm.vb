Imports System.ComponentModel

''' <summary>The main window: sidebar on the left, the selected page on the right. Each role has its own version.</summary>
<DesignerCategory("Code")>
Public MustInherit Class DashboardShellForm
    Inherits Form

    Private ReadOnly _navigation As New FlowLayoutPanel With {
        .Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Padding = New Padding(0, 6, 0, 0)}
    Private ReadOnly _content As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(24, 18, 24, 12)}
    Private _isLogoutRequested As Boolean

    Protected Sub New()
        UIHelper.StyleForm(Me)
        Text = "Facilities Maintenance Request Desk"
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(1280, 760)
        MinimumSize = New Size(1240, 660)

        ' The control added first gets the space that remains.
        Controls.Add(_content)
        Controls.Add(BuildSidebar())
        AddHandler Load, Sub(sender, e) UIHelper.FitToScreen(Me)
    End Sub

    ''' <summary>True when the user chose Logout instead of closing the window.</summary>
    Public ReadOnly Property IsLogoutRequested As Boolean
        Get
            Return _isLogoutRequested
        End Get
    End Property

    Private Function BuildSidebar() As Panel
        Dim user = SessionModule.RequireUser()
        Dim sidebar As New Panel With {.Dock = DockStyle.Left, .Width = 230, .BackColor = UIHelper.Navy}

        Dim brand As New Panel With {.Dock = DockStyle.Top, .Height = 84}
        Dim logo = UIHelper.CreateLogo(42)
        logo.Location = New Point(18, 20)
        Dim title = UIHelper.CreateLabel("Maintenance" & vbLf & "Request Desk", UIHelper.SectionFont, Color.White)
        title.Location = New Point(68, 18)
        brand.Controls.AddRange({logo, title})

        Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 118}
        Dim nameLabel = UIHelper.CreateFillLabel(user.FullName, UIHelper.BoldFont, Color.White)
        nameLabel.Dock = DockStyle.None
        nameLabel.SetBounds(20, 8, 196, 22)
        Dim roleLabel = UIHelper.CreateLabel(user.RoleText, UIHelper.SmallFont, Color.FromArgb(191, 204, 224))
        roleLabel.Location = New Point(20, 31)
        Dim logoutButton As New SidebarButton("Logout", Glyphs.SignOut) With {.Location = New Point(12, 62)}
        AddHandler logoutButton.Click,
            Sub(sender, e)
                If UIHelper.Confirm(Me, "Do you want to log out?") Then
                    _isLogoutRequested = True
                    Close()
                End If
            End Sub
        footer.Controls.AddRange({nameLabel, roleLabel, logoutButton})

        sidebar.Controls.Add(_navigation)
        sidebar.Controls.Add(brand)
        sidebar.Controls.Add(footer)
        Return sidebar
    End Function

    ''' <summary>Adds a sidebar item that opens a page.</summary>
    Protected Function AddNavigation(text As String, glyph As String, createPage As Func(Of Form)) As SidebarButton
        Dim button As New SidebarButton(text, glyph)
        AddHandler button.Click, Sub(sender, e) OpenPage(button, createPage)
        _navigation.Controls.Add(button)
        Return button
    End Function

    Private Sub OpenPage(button As SidebarButton, createPage As Func(Of Form))
        Dim page As Form = Nothing
        If Not UIHelper.RunSafely(Me, Sub() page = createPage()) Then Return

        For Each item In _navigation.Controls.OfType(Of SidebarButton)()
            item.SetSelected(item Is button)
        Next
        Dim oldPages = _content.Controls.Cast(Of Control)().ToArray()
        page.TopLevel = False
        page.FormBorderStyle = FormBorderStyle.None
        page.Dock = DockStyle.Fill
        _content.Controls.Add(page)
        page.Show()
        For Each oldPage In oldPages
            oldPage.Dispose()
        Next
    End Sub

End Class

''' <summary>Base class for the pages shown inside the main window: a heading, a subtitle and the page content.</summary>
<DesignerCategory("Code")>
Public Class PageForm
    Inherits Form

    Protected Sub New(title As String, subtitle As String, content As Control, Optional headerButton As Control = Nothing)
        UIHelper.StyleForm(Me)
        Text = title
        Dim header = UIHelper.CreateTable({-100.0F, 230.0F}, {36.0F, 28.0F})
        header.Controls.Add(UIHelper.CreateFillLabel(title, UIHelper.TitleFont), 0, 0)
        header.Controls.Add(UIHelper.CreateFillLabel(subtitle, UIHelper.BodyFont, UIHelper.TextMuted, ContentAlignment.TopLeft), 0, 1)
        If headerButton IsNot Nothing Then
            headerButton.Anchor = AnchorStyles.Right
            headerButton.Margin = New Padding(0)
            header.Controls.Add(headerButton, 1, 0)
            header.SetRowSpan(headerButton, 2)
        End If

        Dim layout = UIHelper.CreateTable({-100.0F}, {74.0F, -100.0F})
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(content, 0, 1)
        Controls.Add(layout)
    End Sub

End Class
