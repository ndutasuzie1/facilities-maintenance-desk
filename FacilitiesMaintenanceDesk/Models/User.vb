''' <summary>A person who can sign in. The password hash is deliberately not part of this class.</summary>
Public Class User

    Private ReadOnly _userId As Integer
    Private ReadOnly _fullName As String
    Private ReadOnly _username As String
    Private ReadOnly _email As String
    Private ReadOnly _role As UserRole
    Private ReadOnly _isActive As Boolean
    Private ReadOnly _createdAt As Date

    Public Sub New(userId As Integer, fullName As String, username As String, email As String,
                   role As UserRole, isActive As Boolean, createdAt As Date)
        _userId = userId
        _fullName = fullName
        _username = username
        _email = email
        _role = role
        _isActive = isActive
        _createdAt = createdAt
    End Sub

    Public ReadOnly Property UserId As Integer
        Get
            Return _userId
        End Get
    End Property

    Public ReadOnly Property FullName As String
        Get
            Return _fullName
        End Get
    End Property

    Public ReadOnly Property Username As String
        Get
            Return _username
        End Get
    End Property

    Public ReadOnly Property Email As String
        Get
            Return _email
        End Get
    End Property

    Public ReadOnly Property Role As UserRole
        Get
            Return _role
        End Get
    End Property

    Public ReadOnly Property IsActive As Boolean
        Get
            Return _isActive
        End Get
    End Property

    Public ReadOnly Property CreatedAt As Date
        Get
            Return _createdAt
        End Get
    End Property

    Public ReadOnly Property RoleText As String
        Get
            Return ToDisplay(_role)
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Return If(_isActive, "Active", "Inactive")
        End Get
    End Property

End Class
