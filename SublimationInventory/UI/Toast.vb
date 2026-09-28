Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace UI
    ''' <summary>
    ''' Non-blocking notification that slides in at the bottom-right of the main
    ''' window and closes itself. Used for confirmations ("Stock out recorded") so the
    ''' user is not stopped by an OK button after every entry.
    ''' </summary>
    Public Class Toast
        Inherits Form

        Private Shared _current As Toast
        Private ReadOnly _timer As New Timer()
        Private ReadOnly _accent As Color
        Private ReadOnly _glyph As String

        ''' <summary>The heading and message most recently shown - read by the regression tests.</summary>
        Public Shared Property LastHeading As String
        Public Shared Property LastMessage As String
        Public Shared Property LastKind As ModalKind

        Private Sub New(kind As ModalKind, heading As String, message As String, durationMs As Integer)
            Me.FormBorderStyle = FormBorderStyle.None
            Me.ShowInTaskbar = False
            Me.StartPosition = FormStartPosition.Manual
            Me.BackColor = Theme.CardBg
            Me.Font = Theme.AppFont(10.0F)
            Me.TopMost = False
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)

            Select Case kind
                Case ModalKind.Success : _accent = Theme.OkGreen : _glyph = ChrW(&H2713)
                Case ModalKind.Warning : _accent = Theme.WarnAmber : _glyph = "!"
                Case ModalKind.Problem : _accent = Theme.DangerRed : _glyph = ChrW(&H2715)
                Case Else : _accent = Theme.SidebarBg : _glyph = "i"
            End Select

            Const W As Integer = 380
            Dim lblHead As New Label With {.Text = heading, .Font = Theme.AppFont(10.5F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                           .AutoSize = True, .Location = New Point(62, 14), .BackColor = Color.Transparent}
            Dim lblMsg As New Label With {.Text = message, .Font = Theme.AppFont(9.5F), .ForeColor = Theme.TextMuted,
                                          .AutoSize = True, .MaximumSize = New Size(W - 62 - 36, 0),
                                          .Location = New Point(62, 36), .BackColor = Color.Transparent}
            Dim btnClose As New Label With {.Text = ChrW(&H2715), .Font = Theme.AppFont(9.0F), .ForeColor = Theme.TextMuted,
                                            .AutoSize = True, .Cursor = Cursors.Hand, .BackColor = Color.Transparent}
            Me.Controls.Add(lblHead)
            Me.Controls.Add(lblMsg)
            Me.Controls.Add(btnClose)
            Me.ClientSize = New Size(W, Math.Max(68, lblMsg.Bottom + 14))
            btnClose.Location = New Point(W - 26, 10)

            For Each c As Control In New Control() {Me, lblHead, lblMsg, btnClose}
                AddHandler c.Click, Sub() Me.Close()
            Next

            _timer.Interval = durationMs
            AddHandler _timer.Tick, Sub()
                                        _timer.Stop()
                                        Me.Close()
                                    End Sub
        End Sub

        ''' <summary>Do not steal focus from the field the user is typing in.</summary>
        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property

        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            Using path = Theme.RoundedRect(New Rectangle(0, 0, Width, Height), 12)
                Me.Region = New Region(path)
            End Using
            _timer.Start()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using b As New SolidBrush(_accent)
                g.FillRectangle(b, 0, 0, 6, Height)
            End Using
            Using b As New SolidBrush(Color.FromArgb(32, _accent))
                g.FillEllipse(b, 18, 14, 34, 34)
            End Using
            Using f = Theme.AppFont(14.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, _glyph, f, New Rectangle(18, 14, 34, 34), _accent,
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            End Using
            Using p As New Pen(Theme.BorderStrong, 1.5F)
                Using path = Theme.RoundedRect(New Rectangle(0, 0, Width - 1, Height - 1), 12)
                    g.DrawPath(p, path)
                End Using
            End Using
        End Sub

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            _timer.Stop()
            If _current Is Me Then _current = Nothing
            MyBase.OnFormClosed(e)
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then _timer.Dispose()
            MyBase.Dispose(disposing)
        End Sub

        ''' <summary>Shows a toast over the window that contains <paramref name="anchor"/>.</summary>
        Public Shared Sub Notify(anchor As Control, kind As ModalKind, heading As String, message As String,
                               Optional durationMs As Integer = 4000)
            LastKind = kind : LastHeading = heading : LastMessage = message
            Dim host = If(anchor Is Nothing, Nothing, anchor.FindForm())
            If host Is Nothing OrElse Not host.Visible Then Return

            If _current IsNot Nothing AndAlso Not _current.IsDisposed Then _current.Close()

            Dim t As New Toast(kind, heading, message, durationMs)
            Dim client = host.RectangleToScreen(host.ClientRectangle)
            t.Location = New Point(client.Right - t.Width - 24, client.Bottom - t.Height - 24)
            _current = t
            t.Show(host)
        End Sub
    End Class
End Namespace
