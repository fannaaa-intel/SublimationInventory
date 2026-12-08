Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    Public Class LoginForm
        Inherits Form

        Public Property AuthenticatedUser As User

        Private txtUser As TextBox
        Private txtPass As TextBox
        Private fbUser, fbPass As FieldBox
        Private lblError As Label
        Private lblCaps As Label
        Private btnLogin As Button

        Private Const FormX As Integer = 56
        Private Const FormW As Integer = 380

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub UpdateCapsHint()
            lblCaps.Visible = Control.IsKeyLocked(Keys.CapsLock)
            lblCaps.Left = fbPass.Right - lblCaps.Width
        End Sub

        Private Sub InitializeComponent()
            Me.Text = "RJA Sportswear Inventory - Log In"
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.FormBorderStyle = FormBorderStyle.FixedSingle
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ClientSize = New Size(880, 540)
            Me.BackColor = Theme.CardBg
            Me.Font = Theme.AppFont(10.0F)
            Dim ico = Branding.CreateWindowIcon()
            If ico IsNot Nothing Then Me.Icon = ico

            Dim brand As New Panel With {.Dock = DockStyle.Left, .Width = 380, .BackColor = Theme.SidebarBg}
            GetType(Panel).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic).SetValue(brand, True, Nothing)
            AddHandler brand.Paint, AddressOf PaintBrand
            Me.Controls.Add(brand)

            Dim rightPane As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.CardBg}
            Me.Controls.Add(rightPane)
            rightPane.BringToFront()

            ' --- Heading ---
            Dim y = 84
            rightPane.Controls.Add(New Label With {.Text = "Welcome back", .Font = Theme.AppFont(22.0F, FontStyle.Bold),
                                                   .ForeColor = Theme.TextDark, .AutoSize = True, .Location = New Point(FormX - 3, y)})
            rightPane.Controls.Add(New Label With {.Text = "Log in to manage your inventory.", .Font = Theme.AppFont(10.5F),
                                                   .ForeColor = Theme.TextMuted, .AutoSize = True, .Location = New Point(FormX, y + 44)})

            ' --- Username ---
            y = 172
            rightPane.Controls.Add(FieldCaption("Username", y))
            txtUser = New TextBox With {.Location = New Point(FormX, y + 24), .Width = FormW, .Font = Theme.AppFont(11.0F), .MaxLength = 50}
            rightPane.Controls.Add(txtUser)
            fbUser = FieldBox.Wrap(txtUser, FieldBox.GlyphUser, "Enter your username")

            ' --- Password ---
            y = 252
            rightPane.Controls.Add(FieldCaption("Password", y))
            txtPass = New TextBox With {.Location = New Point(FormX, y + 24), .Width = FormW, .Font = Theme.AppFont(11.0F),
                                        .UseSystemPasswordChar = True, .MaxLength = 100}
            rightPane.Controls.Add(txtPass)
            fbPass = FieldBox.Wrap(txtPass, FieldBox.GlyphLock, "Enter your password")
            PasswordToggle.Attach(txtPass)

            ' Caps Lock is the usual reason a correct password is "wrong" - say so up front.
            lblCaps = New Label With {.ForeColor = Theme.AccentDeep, .AutoSize = True, .Font = Theme.AppFont(8.75F, FontStyle.Bold),
                                      .Location = New Point(FormX + 250, y + 2), .Text = "Caps Lock is on", .Visible = False}
            rightPane.Controls.Add(lblCaps)
            AddHandler txtPass.KeyUp, Sub() UpdateCapsHint()
            AddHandler txtPass.Enter, Sub() UpdateCapsHint()
            AddHandler txtPass.Leave, Sub() lblCaps.Visible = False
            AddHandler txtUser.TextChanged, Sub() ClearProblem()
            AddHandler txtPass.TextChanged, Sub() ClearProblem()

            lblError = New Label With {.ForeColor = Theme.DangerRed, .AutoSize = True, .Location = New Point(FormX, fbPass.Bottom + 10), .Text = "",
                                       .Font = Theme.AppFont(9.5F, FontStyle.Bold)}
            rightPane.Controls.Add(lblError)

            btnLogin = New Button With {.Text = "Log In", .Location = New Point(FormX, fbPass.Bottom + 40), .Width = FormW}
            UiHelpers.StyleAccentButton(btnLogin)
            btnLogin.Height = 46
            btnLogin.Font = Theme.AppFont(11.0F, FontStyle.Bold)
            AddHandler btnLogin.Click, AddressOf OnLogin
            rightPane.Controls.Add(btnLogin)
            Me.AcceptButton = btnLogin

            rightPane.Controls.Add(New Label With {.Text = "Press Enter to log in  ·  Forgot your password? Ask an administrator.",
                                                   .Font = Theme.AppFont(8.75F), .ForeColor = Theme.TextMuted, .AutoSize = True,
                                                   .Location = New Point(FormX, btnLogin.Bottom + 16)})

            Me.ActiveControl = txtUser
        End Sub

        Private Function FieldCaption(text As String, y As Integer) As Label
            Return New Label With {.Text = text, .ForeColor = Theme.TextDark, .AutoSize = True,
                                   .Font = Theme.AppFont(9.5F, FontStyle.Bold), .Location = New Point(FormX, y)}
        End Function

        Private Sub ClearProblem()
            lblError.Text = ""
            fbUser.HasError = False
            fbPass.HasError = False
        End Sub

        Private Sub PaintBrand(sender As Object, e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim panel = DirectCast(sender, Panel)
            Dim w = panel.Width, h = panel.Height

            ' Soft diagonal gradient + two faint gold rings for depth.
            Using lg As New LinearGradientBrush(New Rectangle(0, 0, w, h), Theme.Shift(Theme.SidebarBg, 0.08F), Theme.SidebarBgDarker, 60.0F)
                g.FillRectangle(lg, 0, 0, w, h)
            End Using
            Using p As New Pen(Color.FromArgb(26, Theme.Accent), 26.0F)
                g.DrawEllipse(p, w - 150, -120, 300, 300)
            End Using
            Using p As New Pen(Color.FromArgb(18, Theme.Accent), 18.0F)
                g.DrawEllipse(p, -110, h - 170, 240, 240)
            End Using

            ' --- Company logo ---
            Dim d = 120
            Dim cx = (w - d) \ 2
            Dim cy = 92
            Branding.DrawCircular(g, cx, cy, d, Theme.Accent, 3.0F, "RJA")

            ' --- Wordmark ---
            Using f = Theme.AppFont(22.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, "RJA", f, New Rectangle(0, cy + d + 24, w, 34),
                                      Theme.TextLight, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
            End Using
            Using f = Theme.AppFont(12.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, "S P O R T S W E A R", f, New Rectangle(0, cy + d + 60, w, 22),
                                      Theme.Accent, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
            End Using

            Dim lineY = cy + d + 100
            Using p As New Pen(Color.FromArgb(80, Theme.Accent), 1.0F)
                g.DrawLine(p, w \ 2 - 40, lineY, w \ 2 + 40, lineY)
            End Using
            Using f = Theme.AppFont(10.0F)
                TextRenderer.DrawText(g, "Inventory Management System", f,
                                      New Rectangle(0, lineY + 14, w, 20),
                                      Theme.TextOnNavy, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
            End Using
            Using f = Theme.AppFont(8.5F)
                TextRenderer.DrawText(g, "Stock in · Stock out · Supplies · Reports", f,
                                      New Rectangle(0, h - 44, w, 18),
                                      Color.FromArgb(130, 134, 172), TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
            End Using
        End Sub

        Private Sub OnLogin(sender As Object, e As EventArgs)
            ClearProblem()
            Dim u = txtUser.Text.Trim()
            Dim p = txtPass.Text
            If u = "" OrElse p = "" Then
                lblError.Text = "Please enter a username and password."
                If u = "" Then
                    fbUser.HasError = True
                    txtUser.Focus()
                Else
                    fbPass.HasError = True
                    txtPass.Focus()
                End If
                Return
            End If

            btnLogin.Enabled = False
            btnLogin.Text = "Logging in..."
            btnLogin.Update()
            Dim user As User
            Try
                user = AuthService.Authenticate(u, p)
            Finally
                btnLogin.Text = "Log In"
                btnLogin.Enabled = True
            End Try
            If user Is Nothing Then
                ' Clear first: clearing fires TextChanged, which would wipe the message.
                txtPass.Clear()
                lblError.Text = "Invalid username or password."
                fbUser.HasError = True
                fbPass.HasError = True
                txtPass.Focus()
                Return
            End If

            AuthenticatedUser = user
            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class
End Namespace
