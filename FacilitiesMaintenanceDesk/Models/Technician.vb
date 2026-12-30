''' <summary>A technician who can be assigned to maintenance requests.</summary>
Public Class Technician

    Public Shared ReadOnly Property Specializations As IReadOnlyList(Of String) =
        {"Electrical", "Plumbing", "Carpentry", "HVAC", "General Maintenance"}

    Private ReadOnly _technicianId As Integer
    Private _fullName As String
    Private _phone As String
    Private _email As String
    Private _specialization As String
    Private ReadOnly _isActive As Boolean

    ''' <summary>Creates a new technician that is not in the database yet.</summary>
    Public Sub New(fullName As String, phone As String, email As String, specialization As String)
        Me.New(0, fullName, phone, email, specialization, True)
    End Sub

    Public Sub New(technicianId As Integer, fullName As String, phone As String, email As String,
                   specialization As String, isActive As Boolean)
        _technicianId = technicianId
        _isActive = isActive
        Me.FullName = fullName
        Me.Phone = phone
        Me.Email = email
        Me.Specialization = specialization
    End Sub

    Public ReadOnly Property TechnicianId As Integer
        Get
            Return _technicianId
        End Get
    End Property

    Public Property FullName As String
        Get
            Return _fullName
        End Get
        Set(value As String)
            _fullName = If(value, "").Trim()
        End Set
    End Property

    Public Property Phone As String
        Get
            Return _phone
        End Get
        Set(value As String)
            _phone = If(value, "").Trim()
        End Set
    End Property

    Public Property Email As String
        Get
            Return _email
        End Get
        Set(value As String)
            _email = If(value, "").Trim()
        End Set
    End Property

    Public Property Specialization As String
        Get
            Return _specialization
        End Get
        Set(value As String)
            _specialization = If(value, "").Trim()
        End Set
    End Property

    Public ReadOnly Property IsActive As Boolean
        Get
            Return _isActive
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Return If(_isActive, "Active", "Inactive")
        End Get
    End Property

    ''' <summary>Text shown in the technician list when assigning.</summary>
    Public Overrides Function ToString() As String
        Return If(_specialization = "", _fullName, $"{_fullName}  ({_specialization})")
    End Function

End Class
