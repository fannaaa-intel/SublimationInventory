Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Forms
Imports SublimationInventory.UI
''' <summary>Application entry point (custom Sub Main).</summary>
Module Program

    <STAThread>
    Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)

        ' Any error on a screen (usually MySQL being stopped mid-session) gets a readable
        ' message instead of the raw .NET crash dialog, and the app keeps running.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException, Sub(s, e) AppModal.ErrorBox(Nothing, FriendlyError(e.Exception), "Something went wrong")

        ' Create the LocalDB database, schema and seed data on first run.
        Try
            Database.Initialize()
        Catch ex As Exception
            AppModal.ErrorBox(Nothing,
                "Could not connect to the database." & vbCrLf & vbCrLf & ex.Message & vbCrLf & vbCrLf &
                "Check that MySQL is running (start Apache + MySQL in the XAMPP Control Panel) " &
                "and that the connection details in App.config are correct.",
                "Startup error")
            Return
        End Try

        Using login As New LoginForm()
            If login.ShowDialog() = DialogResult.OK Then
                Application.Run(New MainForm(login.AuthenticatedUser))
            End If
        End Using
    End Sub

    Friend Function FriendlyError(ex As Exception) As String
        Dim root = ex
        While root.InnerException IsNot Nothing : root = root.InnerException : End While
        If TypeOf ex Is MySql.Data.MySqlClient.MySqlException OrElse TypeOf root Is MySql.Data.MySqlClient.MySqlException Then
            Return "The database could not be reached, so the last action was not completed." & vbCrLf & vbCrLf &
                   "Check that MySQL is running in the XAMPP Control Panel, then try again." & vbCrLf & vbCrLf &
                   "Details: " & root.Message
        End If
        Return "The last action could not be completed." & vbCrLf & vbCrLf & "Details: " & root.Message
    End Function

End Module
