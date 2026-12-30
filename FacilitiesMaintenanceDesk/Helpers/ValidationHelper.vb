Imports System.Text.RegularExpressions

''' <summary>Input checks. Each one throws a BusinessRuleException with a message for the user.</summary>
Public Module ValidationHelper

    Public Sub RequireText(value As String, fieldName As String, maximumLength As Integer)
        If String.IsNullOrWhiteSpace(value) Then
            Throw New BusinessRuleException($"{fieldName} is required.")
        End If
        EnsureMaximumLength(value, fieldName, maximumLength)
    End Sub

    Public Sub EnsureMaximumLength(value As String, fieldName As String, maximumLength As Integer)
        If If(value, "").Trim().Length > maximumLength Then
            Throw New BusinessRuleException($"{fieldName} can have at most {maximumLength} characters.")
        End If
    End Sub

    Public Sub EnsureUsername(username As String)
        If Not Regex.IsMatch(If(username, ""), "^[A-Za-z0-9._-]{3,50}\z") Then
            Throw New BusinessRuleException(
                "The user name must have 3 to 50 characters: letters, numbers, dots, dashes or underscores.")
        End If
    End Sub

    ''' <summary>The email address is optional, but must be valid when given.</summary>
    Public Sub EnsureEmail(email As String)
        If String.IsNullOrWhiteSpace(email) Then Return
        EnsureMaximumLength(email, "Email address", 100)
        If Not Regex.IsMatch(email.Trim(), "^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+\z") Then
            Throw New BusinessRuleException("Enter a valid email address, for example name@example.com.")
        End If
    End Sub

    ''' <summary>The phone number is optional, but must be valid when given.</summary>
    Public Sub EnsurePhone(phone As String)
        If String.IsNullOrWhiteSpace(phone) Then Return
        Dim text = phone.Trim()
        Dim digitCount = text.Count(Function(c) c >= "0"c AndAlso c <= "9"c)
        If text.Length > 20 OrElse digitCount < 7 OrElse digitCount > 15 OrElse
           Not Regex.IsMatch(text, "^\+?[0-9() -]+\z") Then
            Throw New BusinessRuleException(
                "Enter a valid phone number with 7 to 15 digits, for example +254 700 000 101.")
        End If
    End Sub

    Public Sub EnsureDateRange(fromDate As Date?, toDate As Date?)
        If fromDate.HasValue AndAlso toDate.HasValue AndAlso fromDate.Value.Date > toDate.Value.Date Then
            Throw New BusinessRuleException("The start date must not be later than the end date.")
        End If
    End Sub

End Module
