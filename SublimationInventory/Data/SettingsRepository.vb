Imports MySql.Data.MySqlClient

Namespace Data
    ''' <summary>Key/value store for system settings (Settings table).</summary>
    Public Module SettingsRepository

        Public Function GetAll() As Dictionary(Of String, String)
            Dim map As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Using conn = Database.GetConnection()
                conn.Open()
                Using cmd As New MySqlCommand("SELECT SettingKey, SettingValue FROM Settings", conn)
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            map(Convert.ToString(r("SettingKey"))) = If(IsDBNull(r("SettingValue")), "", Convert.ToString(r("SettingValue")))
                        End While
                    End Using
                End Using
            End Using
            Return map
        End Function

        Public Sub SetValue(key As String, value As String)
            Using conn = Database.GetConnection()
                conn.Open()
                Using cmd As New MySqlCommand("INSERT INTO Settings(SettingKey, SettingValue) VALUES(@k, @v) " &
                                              "ON DUPLICATE KEY UPDATE SettingValue=@v", conn)
                    cmd.Parameters.AddWithValue("@k", key)
                    cmd.Parameters.AddWithValue("@v", If(value, ""))
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        End Sub
    End Module
End Namespace
