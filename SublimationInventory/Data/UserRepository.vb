Imports MySql.Data.MySqlClient
Imports SublimationInventory.Models

Namespace Data
    Public Module UserRepository

        Public Function GetByUsername(username As String) As User
            Return QueryOne("SELECT UserId,Username,PasswordHash,FullName,Role FROM Users WHERE Username=@p", username)
        End Function

        Public Function GetById(userId As Integer) As User
            Return QueryOne("SELECT UserId,Username,PasswordHash,FullName,Role FROM Users WHERE UserId=@p", userId)
        End Function

        Public Sub UpdateFullName(userId As Integer, fullName As String)
            Execute("UPDATE Users SET FullName=@v WHERE UserId=@id", userId,
                    If(String.IsNullOrWhiteSpace(fullName), CObj(DBNull.Value), fullName))
        End Sub

        Public Sub UpdatePasswordHash(userId As Integer, hash As String)
            Execute("UPDATE Users SET PasswordHash=@v WHERE UserId=@id", userId, hash)
        End Sub

        Private Function QueryOne(sql As String, param As Object) As User
            Using conn = Database.GetConnection()
                conn.Open()
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@p", param)
                    Using r = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New User With {
                                .UserId = Convert.ToInt32(r("UserId")),
                                .Username = Convert.ToString(r("Username")),
                                .PasswordHash = Convert.ToString(r("PasswordHash")),
                                .FullName = If(IsDBNull(r("FullName")), "", Convert.ToString(r("FullName"))),
                                .Role = If(IsDBNull(r("Role")), User.RoleAdmin, Convert.ToString(r("Role")))
                            }
                        End If
                    End Using
                End Using
            End Using
            Return Nothing
        End Function

        Private Sub Execute(sql As String, userId As Integer, value As Object)
            Using conn = Database.GetConnection()
                conn.Open()
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@v", value)
                    cmd.Parameters.AddWithValue("@id", userId)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        End Sub

    End Module
End Namespace
