Imports System.IO
Imports MySql.Data.MySqlClient
Imports SublimationInventory.Data

Namespace Services
    ''' <summary>Full database dump via mysqldump (ships with XAMPP).</summary>
    Public Module BackupService

        ''' <summary>mysqldump.exe from XAMPP or PATH, or Nothing.</summary>
        Public Function FindMySqlDump() As String
            Dim candidates As New List(Of String) From {
                "C:\xampp\mysql\bin\mysqldump.exe",
                "D:\xampp\mysql\bin\mysqldump.exe"}
            For Each folder In If(Environment.GetEnvironmentVariable("PATH"), "").Split(";"c)
                If folder.Trim() <> "" Then candidates.Add(Path.Combine(folder.Trim(), "mysqldump.exe"))
            Next
            Return candidates.FirstOrDefault(Function(p)
                                                 Try
                                                     Return File.Exists(p)
                                                 Catch
                                                     Return False
                                                 End Try
                                             End Function)
        End Function

        ''' <summary>Writes a full dump (structure + data) to targetFile. Returns Nothing on success, else a readable error.</summary>
        Public Function Run(targetFile As String) As String
            Dim exe = FindMySqlDump()
            If exe Is Nothing Then
                Return "mysqldump.exe was not found. It is normally in C:\xampp\mysql\bin." & vbCrLf &
                       "You can also export from phpMyAdmin: Export > Custom > Structure and data."
            End If

            Dim cs As New MySqlConnectionStringBuilder(Database.ConnectionString)
            Dim psi As New ProcessStartInfo(exe) With {
                .Arguments = String.Format("--host={0} --port={1} --user={2} --single-transaction --routines --add-drop-table " &
                                           "--default-character-set=utf8mb4 --result-file=""{3}"" {4}",
                                           cs.Server, cs.Port, cs.UserID, targetFile, cs.Database),
                .UseShellExecute = False, .CreateNoWindow = True,
                .RedirectStandardError = True, .RedirectStandardOutput = True}
            ' Password via the environment, not the command line (which other processes can read).
            If Not String.IsNullOrEmpty(cs.Password) Then psi.EnvironmentVariables("MYSQL_PWD") = cs.Password

            Try
                Using p = Process.Start(psi)
                    Dim errText = p.StandardError.ReadToEndAsync()
                    p.StandardOutput.ReadToEnd()
                    If Not p.WaitForExit(120000) Then
                        Try : p.Kill() : Catch : End Try
                        Return "The backup took longer than 2 minutes and was stopped."
                    End If
                    If p.ExitCode <> 0 Then Return "mysqldump reported an error:" & vbCrLf & errText.Result.Trim()
                End Using
            Catch ex As Exception
                Return "The backup could not be started: " & ex.Message
            End Try

            If Not File.Exists(targetFile) OrElse New FileInfo(targetFile).Length = 0 Then
                Return "The backup file was not written."
            End If
            Return Nothing
        End Function

        ''' <summary>mysql.exe (the client) - always installed beside mysqldump.exe.</summary>
        Public Function FindMySqlClient() As String
            Dim dump = FindMySqlDump()
            If dump Is Nothing Then Return Nothing
            Dim client = Path.Combine(Path.GetDirectoryName(dump), "mysql.exe")
            Return If(File.Exists(client), client, Nothing)
        End Function

        ''' <summary>
        ''' Loads a .sql backup into the database, replacing the tables it contains.
        ''' Returns Nothing on success, else a readable error. The caller should take a
        ''' safety backup first and re-run Database.Initialize() afterwards, so a backup
        ''' from an older version gains any columns added since.
        ''' </summary>
        Public Function Restore(sourceFile As String) As String
            If Not File.Exists(sourceFile) Then Return "The backup file was not found."
            Dim head As String
            Using r As New StreamReader(sourceFile)
                Dim buf(4095) As Char
                head = New String(buf, 0, r.Read(buf, 0, buf.Length))
            End Using
            If head.IndexOf("CREATE TABLE", StringComparison.OrdinalIgnoreCase) < 0 AndAlso
               head.IndexOf("dump", StringComparison.OrdinalIgnoreCase) < 0 Then
                Return "This file does not look like a database backup (.sql made by Back Up Now)."
            End If

            Dim exe = FindMySqlClient()
            If exe Is Nothing Then Return "mysql.exe was not found. It is normally in C:\xampp\mysql\bin."

            Dim cs As New MySqlConnectionStringBuilder(Database.ConnectionString)
            Dim psi As New ProcessStartInfo(exe) With {
                .Arguments = String.Format("--host={0} --port={1} --user={2} --default-character-set=utf8mb4 {3}",
                                           cs.Server, cs.Port, cs.UserID, cs.Database),
                .UseShellExecute = False, .CreateNoWindow = True,
                .RedirectStandardInput = True, .RedirectStandardError = True, .RedirectStandardOutput = True}
            If Not String.IsNullOrEmpty(cs.Password) Then psi.EnvironmentVariables("MYSQL_PWD") = cs.Password

            Try
                Using p = Process.Start(psi)
                    Dim errText = p.StandardError.ReadToEndAsync()
                    Dim outText = p.StandardOutput.ReadToEndAsync()
                    ' Raw bytes: the console encoding would mangle UTF-8 text such as the peso sign.
                    Using src = File.OpenRead(sourceFile)
                        src.CopyTo(p.StandardInput.BaseStream)
                    End Using
                    p.StandardInput.Close()
                    If Not p.WaitForExit(300000) Then
                        Try : p.Kill() : Catch : End Try
                        Return "The restore took longer than 5 minutes and was stopped."
                    End If
                    If p.ExitCode <> 0 Then Return "mysql reported an error:" & vbCrLf & errText.Result.Trim()
                End Using
            Catch ex As Exception
                Return "The restore could not be started: " & ex.Message
            End Try
            Return Nothing
        End Function
    End Module
End Namespace
