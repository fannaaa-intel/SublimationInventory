Namespace Models
    Public Class User
        Public Const RoleAdmin As String = "Admin"
        Public Const RoleCashier As String = "Cashier"

        Public Property UserId As Integer
        Public Property Username As String
        Public Property PasswordHash As String
        Public Property FullName As String
        ''' <summary>"Admin" (everything) or "Cashier" (dashboard, stock out, view supplies, own account).</summary>
        Public Property Role As String = RoleAdmin

        Public ReadOnly Property IsAdmin As Boolean
            Get
                Return Not String.Equals(Role, RoleCashier, StringComparison.OrdinalIgnoreCase)
            End Get
        End Property
    End Class
End Namespace
