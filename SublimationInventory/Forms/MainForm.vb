Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>Shell window: persistent sidebar + swappable content panel.</summary>
    Public Class MainForm
        Inherits Form

        Private _user As User
        Private contentPanel As Panel
        Private ReadOnly navButtons As New List(Of NavButton)()
        Private _sidebar As Panel
        Private _current As String = ""

        ''' <summary>Sidebar geometry - every layout calculation derives from these.</summary>
        Private Const SidebarWidth As Integer = 248
        Private Const LogoSize As Integer = 46
        Private Const LogoTop As Integer = 24
        Private Const NavTop As Integer = 128
        Private Const NavPitch As Integer = 50
        Private Const LogoutHeight As Integer = 54
        Private Const UserCardHeight As Integer = 64

        Public Sub New(user As User)
            _user = user
            InitializeComponent()
            ShowScreen("Dashboard")
        End Sub

        Private Sub InitializeComponent()
            Me.Text = "RJA Sportswear - Inventory Management"
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.ClientSize = New Size(1280, 800)
            Me.MinimumSize = New Size(1100, 680)
            Me.BackColor = Theme.ContentBg
            Me.Font = Theme.AppFont(10.0F)
            Dim ico = Branding.CreateWindowIcon()
            If ico IsNot Nothing Then Me.Icon = ico
            ' Open filling the whole screen; the user can still restore/resize.
            Me.WindowState = FormWindowState.Maximized

            Me.KeyPreview = True
            _sidebar = New Panel With {.Dock = DockStyle.Left, .Width = SidebarWidth, .BackColor = Theme.SidebarBg,
                                       .Padding = New Padding(0, 0, 0, 12)}
            GetType(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).SetValue(_sidebar, True, Nothing)
            AddHandler _sidebar.Paint, AddressOf PaintSidebarProfile
            AddHandler _sidebar.Resize, Sub() _sidebar.Invalidate()
            Me.Controls.Add(_sidebar)

            contentPanel = New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.ContentBg}
            GetType(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).SetValue(contentPanel, True, Nothing)
            Me.Controls.Add(contentPanel)
            contentPanel.BringToFront()

            BuildNav()

            Dim btnLogout As New NavButton With {.Text = "Log Out", .Dock = DockStyle.Bottom, .Tag = "Logout",
                                                 .Danger = True, .Height = LogoutHeight}
            AddHandler btnLogout.Click, Sub(s, ev) DoLogout()
            _sidebar.Controls.Add(btnLogout)
        End Sub

        ''' <summary>
        ''' Sidebar buttons for the signed-in role. Admin: everything. Cashier: Dashboard,
        ''' Stock Out, Supplies (view only) and Settings (own account only).
        ''' Rebuilt whenever a different user signs in.
        ''' </summary>
        Private Sub BuildNav()
            For Each nb In navButtons
                _sidebar.Controls.Remove(nb)
                nb.Dispose()
            Next
            navButtons.Clear()

            Dim entries As List(Of Tuple(Of String, String))
            If _user.IsAdmin Then
                entries = New List(Of Tuple(Of String, String)) From {
                    Tuple.Create("Dashboard", "Dashboard"), Tuple.Create("Stock In/Out", "Stock"),
                    Tuple.Create("Supplies", "Supplies"), Tuple.Create("Reports", "Reports"), Tuple.Create("Settings", "Settings")}
            Else
                entries = New List(Of Tuple(Of String, String)) From {
                    Tuple.Create("Dashboard", "Dashboard"), Tuple.Create("Stock Out", "Stock"),
                    Tuple.Create("Supplies", "Supplies"), Tuple.Create("Settings", "Settings")}
            End If
            Dim y = NavTop
            Dim n = 1
            For Each en In entries
                Dim nb As New NavButton With {.Text = en.Item1, .Glyph = en.Item2, .Left = 0, .Top = y,
                                              .Width = _sidebar.Width, .Tag = en.Item1, .ShortcutHint = "Ctrl+" & n}
                AddHandler nb.Click, Sub(s, ev) ShowScreen(CStr(DirectCast(s, NavButton).Tag))
                _sidebar.Controls.Add(nb)
                navButtons.Add(nb)
                y += NavPitch
                n += 1
            Next
        End Sub

        ''' <summary>Ctrl+1..5 jumps between screens; F5 reloads the current one with fresh data.</summary>
        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            Dim key = keyData And Keys.KeyCode
            If (keyData And Keys.Modifiers) = Keys.Control AndAlso key >= Keys.D1 AndAlso key <= Keys.D9 Then
                Dim i = CInt(key) - CInt(Keys.D1)
                If i < navButtons.Count Then
                    ShowScreen(CStr(navButtons(i).Tag))
                    Return True
                End If
            End If
            If keyData = Keys.F5 AndAlso _current <> "" Then
                ShowScreen(_current)
                Return True
            End If
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        Private Sub PaintSidebarProfile(sender As Object, e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim w = _sidebar.Width

            ' --- Brand: logo + wordmark side by side ---
            Branding.DrawCircular(g, 22, LogoTop, LogoSize, Theme.Accent, 2.0F, "RJA")
            Dim textX = 22 + LogoSize + 12
            Using f = Theme.AppFont(12.5F, FontStyle.Bold)
                TextRenderer.DrawText(g, "RJA Sportswear", f, New Rectangle(textX, LogoTop + 3, w - textX - 10, 22),
                                      Theme.TextLight, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using
            Using f = Theme.AppFont(8.75F)
                TextRenderer.DrawText(g, "Inventory System", f, New Rectangle(textX, LogoTop + 25, w - textX - 10, 18),
                                      Theme.TextOnNavy, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using

            ' --- Divider + section label ---
            Dim divY = LogoTop + LogoSize + 20
            Using p As New Pen(Theme.SidebarDivider)
                g.DrawLine(p, 20, divY, w - 20, divY)
            End Using
            Using f = Theme.AppFont(8.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, "MENU", f, New Point(26, divY + 14), Color.FromArgb(130, 134, 172), TextFormatFlags.NoPrefix)
            End Using

            ' --- Signed-in user card, just above Log Out ---
            Dim nameText = If(String.IsNullOrWhiteSpace(_user.FullName), _user.Username, _user.FullName)
            Dim cardRect = New Rectangle(12, _sidebar.Height - _sidebar.Padding.Bottom - LogoutHeight - UserCardHeight - 6, w - 24, UserCardHeight)
            If cardRect.Y < NavTop + navButtons.Count * NavPitch Then Return   ' window too short - nav wins
            Using path = Theme.RoundedRect(cardRect, 12)
                Using b As New SolidBrush(Theme.NavHoverBg)
                    g.FillPath(b, path)
                End Using
            End Using
            Dim av = New Rectangle(cardRect.X + 12, cardRect.Y + (cardRect.Height - 38) \ 2, 38, 38)
            Using b As New SolidBrush(Theme.Accent)
                g.FillEllipse(b, av)
            End Using
            Using f = Theme.AppFont(10.5F, FontStyle.Bold)
                TextRenderer.DrawText(g, Theme.Initials(nameText), f, av, Theme.SidebarBg,
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
            End Using
            Dim tx = av.Right + 10
            Using f = Theme.AppFont(10.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, nameText, f, New Rectangle(tx, cardRect.Y + 13, cardRect.Right - tx - 8, 20),
                                      Color.White, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using
            Using f = Theme.AppFont(8.5F)
                Dim roleText = If(_user.IsAdmin, "Administrator", If(String.IsNullOrWhiteSpace(_user.Role), "Staff", _user.Role))
                ' Small status dot = signed in.
                Using b As New SolidBrush(Color.FromArgb(74, 200, 128))
                    g.FillEllipse(b, tx, cardRect.Y + 39, 7, 7)
                End Using
                TextRenderer.DrawText(g, roleText, f, New Rectangle(tx + 11, cardRect.Y + 34, cardRect.Right - tx - 19, 18),
                                      Theme.TextOnNavy, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using
        End Sub

        Private Sub ShowScreen(name As String)
            contentPanel.SuspendLayout()
            ' Dispose the old screen - Controls.Clear() alone leaks its grids, fonts and handles.
            Dim old = contentPanel.Controls.Cast(Of Control)().ToList()
            contentPanel.Controls.Clear()
            For Each c In old
                c.Dispose()
            Next
            Dim ctrl As Control = Nothing
            Select Case name
                Case "Dashboard" : ctrl = New DashboardControl()
                Case "Stock In/Out" : ctrl = New StockInOutControl(allowStockIn:=True)
                Case "Stock Out" : ctrl = New StockInOutControl(allowStockIn:=False)
                Case "Supplies" : ctrl = New SuppliesControl(canEdit:=_user.IsAdmin)
                Case "Reports" : If _user.IsAdmin Then ctrl = New ReportsControl()
                Case "Settings"
                    Dim sc As New SettingsControl(_user)
                    AddHandler sc.ProfileChanged, Sub(u)
                                                      _user = u
                                                      _sidebar.Invalidate()
                                                  End Sub
                    ' Deferred: the restore runs inside this screen's click handler.
                    AddHandler sc.DatabaseRestored, Sub() BeginInvoke(New Action(Sub() SignInAgain()))
                    ctrl = sc
            End Select
            If ctrl IsNot Nothing Then
                ctrl.Dock = DockStyle.Fill
                contentPanel.Controls.Add(ctrl)
            End If
            contentPanel.ResumeLayout()

            For Each nb In navButtons
                nb.Active = (CStr(nb.Tag) = name)
            Next
            _current = name
        End Sub

        Private Sub DoLogout()
            If Not AppModal.Confirm(Me, "Log out?", "You'll be returned to the login screen.", "Log Out") Then Return
            SignInAgain()
        End Sub

        Private Sub SignInAgain()
            Me.Hide()
            Using login As New LoginForm()
                If login.ShowDialog() = DialogResult.OK Then
                    ' Whoever logs in now owns the session - their role decides the sidebar.
                    _user = login.AuthenticatedUser
                    BuildNav()
                    _sidebar.Invalidate()
                    Me.Show()
                    ShowScreen("Dashboard")
                Else
                    Application.Exit()
                End If
            End Using
        End Sub
    End Class
End Namespace